using System.ComponentModel;
using EiePro.WinUsbTest;
using Xunit;

namespace EiePro.WinUsbTest.Tests;

// The abort is the safety net of the program: after a wrong response, a failing
// transfer or Ctrl+C nothing else may go to the device.
public class StartSequenceRunnerTests
{
    private sealed class FakeDevice : IDeviceControl
    {
        private readonly Func<ControlCommand, byte[]> respond;

        public FakeDevice(Func<ControlCommand, byte[]> respond) => this.respond = respond;

        public List<string> Sent { get; } = [];

        public Action? OnSend { get; set; }

        public byte[] Send(ControlCommand command)
        {
            Sent.Add(command.Source);
            OnSend?.Invoke();
            return respond(command);
        }

        public void SelectAlternateSetting1() => Sent.Add("SET_INTERFACE");

        public void AbortAndResetBulkInPipe() => Sent.Add("Reset 0x86");
    }

    /// <summary>Answers like the device in capture B.</summary>
    private static byte[] AsInCapture(ControlCommand c) =>
        c.ExpectedResponse?.ToArray() ?? (c.IsIn ? new byte[c.Length > 3 ? 3 : c.Length] : []);

    private static bool Run(FakeDevice device, CancellationToken token = default) =>
        new StartSequenceRunner(device, _ => { }).Run(Commands.StartSequence, token);

    [Fact]
    public void RunsAllStepsWhenEveryResponseMatches()
    {
        var device = new FakeDevice(AsInCapture);
        Assert.True(Run(device));
        Assert.Equal(13 + 2, device.Sent.Count);
        Assert.Equal("Reset 0x86", device.Sent[^1]);
    }

    [Theory]
    [InlineData("A 608, B 98613", new byte[] { 0x31, 0x01, 0x05 })]
    [InlineData("A 624, B 98727", new byte[] { 0x33 })]
    [InlineData("B 99041", new byte[] { 0x80, 0xBB, 0x00 })]
    [InlineData("B 99043", new byte[] { })]
    public void StopsRightAfterAWrongResponse(string source, byte[] wrong)
    {
        var device = new FakeDevice(c => c.Source == source ? wrong : AsInCapture(c));
        Assert.False(Run(device));
        Assert.Equal(source, device.Sent[^1]);
        Assert.DoesNotContain("Reset 0x86", device.Sent);
    }

    [Fact]
    public void FailingTransferEndsTheSequence()
    {
        var device = new FakeDevice(c => c.Source == "B 98789" ? throw new Win32Exception(31) : AsInCapture(c));
        Assert.Throws<Win32Exception>(() => Run(device));
        Assert.Equal("B 98789", device.Sent[^1]);
    }

    [Fact]
    public void CtrlCStopsBeforeTheNextStep()
    {
        using var cancel = new CancellationTokenSource();
        var device = new FakeDevice(AsInCapture);
        device.OnSend = () =>
        {
            if (device.Sent.Count == 4)
            {
                cancel.Cancel();
            }
        };

        Assert.False(Run(device, cancel.Token));
        Assert.Equal(4, device.Sent.Count);
    }
}

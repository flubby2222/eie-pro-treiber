using EiePro.WinUsbTest;
using Xunit;

namespace EiePro.WinUsbTest.Tests;

// Expected values: docs/messung-02-mitschnitte.md, parts 2 and 3, and the table in
// docs/versuche/01-winusb-isochron.md ("Was an das Gerät geht").
public class CommandsTests
{
    [Fact]
    public void ReadVersionMatchesCapture()
    {
        ControlCommand v = Commands.ReadVersion;
        Assert.Equal((byte)0xC0, v.RequestType);
        Assert.Equal((byte)0x56, v.Request);
        Assert.Equal((ushort)0, v.Value);
        Assert.Equal((ushort)0, v.Index);
        Assert.Equal((ushort)16, v.Length);
        Assert.Equal(new byte[] { 0x31, 0x01, 0x04 }, v.ExpectedResponse);
    }

    [Fact]
    public void SetRateIsSentSevenTimesAlternatingBetween86And02()
    {
        Assert.Equal(
            new ushort[] { 0x86, 0x02, 0x86, 0x02, 0x86, 0x02, 0x86 },
            Commands.SetRateSequence.Select(c => c.Index));
        Assert.All(Commands.SetRateSequence, c =>
        {
            Assert.Equal((byte)0x22, c.RequestType);
            Assert.Equal((byte)0x01, c.Request);
            Assert.Equal((ushort)0x0100, c.Value);
            Assert.Equal((ushort)3, c.Length);
            Assert.Equal(new byte[] { 0x44, 0xAC, 0x00 }, c.Data);
        });
    }

    [Fact]
    public void CommandsToAnEndpointGoThroughTheHandleOfItsInterface()
    {
        Assert.All(Commands.All.Where(c => c.Index == 0x86), c => Assert.Equal(Target.Interface1, c.Target));
        Assert.All(Commands.All.Where(c => c.Index is 0x02 or 0x00), c => Assert.Equal(Target.Interface0, c.Target));
    }

    [Fact]
    public void StartSequenceFollowsTheTable()
    {
        var expected = new List<string> { "1 'V' lesen", "2 SET_INTERFACE", "3 'I' lesen", "4 GET_CUR Abtastrate" };
        for (int i = 0; i < 7; i++)
        {
            if (i > 0)
            {
                expected.Add("5 Pause 27");
            }

            expected.Add($"5 SET_CUR Abtastrate an 0x{(i % 2 == 0 ? 0x86 : 0x02):X2}");
        }

        expected.AddRange(["6 GET_CUR Abtastrate an 0x86", "7 'I' lesen", "7 'I' schreiben", "8 Pipe 0x86 zurücksetzen"]);

        var actual = Commands.StartSequence.Select(s => s switch
        {
            ControlStep c => $"{c.Number} {c.Command.Name}",
            SelectAlternateSettingsStep a => $"{a.Number} SET_INTERFACE",
            PauseStep p => $"{p.Number} Pause {p.Milliseconds}",
            ResetBulkInPipeStep r => $"{r.Number} Pipe 0x86 zurücksetzen",
            _ => "?",
        });
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void StateIsWrittenOnlyAfterAReadThatMustReturn32()
    {
        var controls = Commands.StartSequence.OfType<ControlStep>().Select(s => s.Command).ToList();
        int write = controls.IndexOf(Commands.WriteState);
        Assert.Same(Commands.ReadStateAgain, controls[write - 1]);
        Assert.Equal(new byte[] { 0x32 }, Commands.ReadStateAgain.ExpectedResponse);
        Assert.Equal((ushort)0x0032, Commands.WriteState.Value);
        Assert.Equal((byte)0x40, Commands.WriteState.RequestType);
    }

    [Fact]
    public void DataAndLengthsAreConsistent()
    {
        Assert.All(Commands.All, c =>
        {
            if (c.IsIn)
            {
                Assert.Empty(c.Data);
                Assert.True(c.ExpectedResponse is null || c.ExpectedResponse.Count <= c.Length);
            }
            else
            {
                Assert.Equal(c.Length, c.Data.Count);
                Assert.Null(c.ExpectedResponse);
            }
        });
    }

    [Fact]
    public void AcceptsOnlyTheExactResponse()
    {
        Assert.True(Commands.ReadVersion.Accepts([0x31, 0x01, 0x04]));
        Assert.False(Commands.ReadVersion.Accepts([0x31, 0x01, 0x05]));
        Assert.False(Commands.ReadVersion.Accepts([0x31, 0x01]));
        Assert.False(Commands.ReadVersion.Accepts([0x31, 0x01, 0x04, 0x00]));
        Assert.False(Commands.ReadVersion.Accepts([]));
    }

    [Fact]
    public void CommandsWithoutExpectedResponseAcceptAnything()
    {
        Assert.True(Commands.GetRate.Accepts([0x80, 0xBB, 0x00]));
        Assert.True(Commands.GetRate.Accepts([]));
    }
}

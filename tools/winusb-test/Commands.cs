namespace EiePro.WinUsbTest;

/// <summary>Which WinUSB handle a control transfer goes through.</summary>
public enum Target
{
    /// <summary>Handle from WinUsb_Initialize (interface 0, endpoints 0x02, 0x83, 0x04).</summary>
    Interface0,

    /// <summary>Handle from WinUsb_GetAssociatedInterface (interface 1, endpoints 0x81, 0x86).</summary>
    Interface1,
}

/// <summary>
/// One control transfer exactly as the original driver sent it. Instances exist only in
/// <see cref="Commands"/>; the program has no way to build a command from user input.
/// </summary>
public sealed class ControlCommand
{
    internal ControlCommand(
        string name, byte requestType, byte request, ushort value, ushort index, ushort length,
        byte[] data, byte[]? expectedResponse, Target target, string source)
    {
        Name = name;
        RequestType = requestType;
        Request = request;
        Value = value;
        Index = index;
        Length = length;
        Data = data;
        ExpectedResponse = expectedResponse;
        Target = target;
        Source = source;
    }

    public string Name { get; }
    public byte RequestType { get; }
    public byte Request { get; }
    public ushort Value { get; }
    public ushort Index { get; }
    public ushort Length { get; }

    /// <summary>Payload of an OUT transfer; empty for IN transfers.</summary>
    public IReadOnlyList<byte> Data { get; }

    /// <summary>Exact response from the capture; null means: only log the response.</summary>
    public IReadOnlyList<byte>? ExpectedResponse { get; }

    public Target Target { get; }

    /// <summary>Packet numbers in capture A and B (Messung 02).</summary>
    public string Source { get; }

    public bool IsIn => (RequestType & 0x80) != 0;

    /// <summary>True when the response matches the capture byte for byte (or nothing is expected).</summary>
    public bool Accepts(ReadOnlySpan<byte> response)
    {
        if (ExpectedResponse is null)
        {
            return true;
        }

        if (response.Length != ExpectedResponse.Count)
        {
            return false;
        }

        for (int i = 0; i < response.Length; i++)
        {
            if (response[i] != ExpectedResponse[i])
            {
                return false;
            }
        }

        return true;
    }

    public override string ToString() =>
        $"{Name}: bmRequestType 0x{RequestType:X2}, bRequest 0x{Request:X2}, wValue 0x{Value:X4}, " +
        $"wIndex 0x{Index:X4}, wLength {Length}" +
        (Data.Count > 0 ? $", Daten {Hex(Data)}" : string.Empty) +
        $" ({Source})";

    public static string Hex(IEnumerable<byte> bytes) => string.Join(" ", bytes.Select(b => b.ToString("X2")));
}

/// <summary>A step of the start sequence (docs/versuche/01-winusb-isochron.md, table "Was an das Geraet geht").</summary>
public abstract record Step(int Number);

public sealed record ControlStep(int Number, ControlCommand Command) : Step(Number);

/// <summary>SET_INTERFACE to alternate setting 1 on both interfaces. Not in the capture; needs its own approval.</summary>
public sealed record SelectAlternateSettingsStep(int Number) : Step(Number);

public sealed record PauseStep(int Number, int Milliseconds) : Step(Number);

/// <summary>WinUsb_AbortPipe, then WinUsb_ResetPipe on 0x86 (A 644-647, B 99047-99050).</summary>
public sealed record ResetBulkInPipeStep(int Number) : Step(Number);

/// <summary>
/// The fixed command table. Every value comes from capture B (restart into 44.1 kHz),
/// see docs/messung-02-mitschnitte.md, parts 2 and 3.
/// </summary>
public static class Commands
{
    public const byte IsoOutPipe = 0x02;
    public const byte FeedbackPipe = 0x81;
    public const byte BulkInPipe = 0x86;

    /// <summary>Gap between the SET_CUR transfers in capture B (about 27 ms).</summary>
    public const int SetRatePauseMilliseconds = 27;

    private static readonly byte[] Rate44100 = [0x44, 0xAC, 0x00];

    public static readonly ControlCommand ReadVersion = new(
        "'V' lesen", 0xC0, 0x56, 0x0000, 0x0000, 16, [], [0x31, 0x01, 0x04], Target.Interface0, "A 608, B 98613");

    public static readonly ControlCommand ReadState = new(
        "'I' lesen", 0xC0, 0x49, 0x0000, 0x0000, 1, [], [0x32], Target.Interface0, "A 624, B 98727");

    public static readonly ControlCommand GetRate = new(
        "GET_CUR Abtastrate", 0xA2, 0x81, 0x0100, 0x0000, 3, [], null, Target.Interface0, "A 626, B 98729");

    /// <summary>Seven SET_CUR transfers, alternating 0x86 and 0x02 (B 98733-99035).</summary>
    public static readonly IReadOnlyList<ControlCommand> SetRateSequence =
    [
        SetRate(BulkInPipe, "B 98733"),
        SetRate(IsoOutPipe, "B 98789"),
        SetRate(BulkInPipe, "B 98851"),
        SetRate(IsoOutPipe, "B 98907"),
        SetRate(BulkInPipe, "B 98963"),
        SetRate(IsoOutPipe, "B 99011"),
        SetRate(BulkInPipe, "B 99035"),
    ];

    public static readonly ControlCommand GetRateAt86 = new(
        "GET_CUR Abtastrate an 0x86", 0xA2, 0x81, 0x0100, BulkInPipe, 3, [], Rate44100, Target.Interface1, "B 99041");

    public static readonly ControlCommand ReadStateAgain = new(
        "'I' lesen", 0xC0, 0x49, 0x0000, 0x0000, 1, [], [0x32], Target.Interface0, "B 99043");

    public static readonly ControlCommand WriteState = new(
        "'I' schreiben", 0x40, 0x49, 0x0032, 0x0000, 0, [], null, Target.Interface0, "B 99045");

    /// <summary>Steps 1 to 8 in order. Step 9 (streaming) is the variant.</summary>
    public static IReadOnlyList<Step> StartSequence { get; } = BuildStartSequence();

    /// <summary>Every control transfer the program can send.</summary>
    public static IEnumerable<ControlCommand> All =>
        StartSequence.OfType<ControlStep>().Select(s => s.Command);

    private static ControlCommand SetRate(byte endpoint, string source) => new(
        $"SET_CUR Abtastrate an 0x{endpoint:X2}", 0x22, 0x01, 0x0100, endpoint, 3, Rate44100, null,
        endpoint == BulkInPipe ? Target.Interface1 : Target.Interface0, source);

    private static List<Step> BuildStartSequence()
    {
        var steps = new List<Step>
        {
            new ControlStep(1, ReadVersion),
            new SelectAlternateSettingsStep(2),
            new ControlStep(3, ReadState),
            new ControlStep(4, GetRate),
        };

        for (int i = 0; i < SetRateSequence.Count; i++)
        {
            if (i > 0)
            {
                steps.Add(new PauseStep(5, SetRatePauseMilliseconds));
            }

            steps.Add(new ControlStep(5, SetRateSequence[i]));
        }

        steps.Add(new ControlStep(6, GetRateAt86));

        // Step 7: the write only happens after the read returned 0x32, because a
        // mismatching response aborts the sequence before the next step.
        steps.Add(new ControlStep(7, ReadStateAgain));
        steps.Add(new ControlStep(7, WriteState));
        steps.Add(new ResetBulkInPipeStep(8));
        return steps;
    }
}

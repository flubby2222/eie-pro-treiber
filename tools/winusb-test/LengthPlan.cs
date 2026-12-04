namespace EiePro.WinUsbTest;

/// <summary>
/// Pure rule: frames per millisecond (byte 0 of the feedback on 0x81) to the
/// lengths of the eight isochronous OUT packets on 0x02 in that millisecond.
/// Sources: docs/messung-02-mitschnitte.md, part 3 (12 bytes per frame, packets of
/// 60 and 72 bytes, groups of 8 packets in capture B).
/// </summary>
public static class LengthPlan
{
    /// <summary>72 = 6 x 12 and 60 = 5 x 12 (Messung 02, packet 695 and part 3).</summary>
    public const int BytesPerFrame = 12;

    public const int MicroframesPerMillisecond = 8;

    /// <summary>Every packet carries 5 or 6 frames, so a millisecond carries 40 to 48 frames.</summary>
    public const int MinFramesPerMillisecond = 5 * MicroframesPerMillisecond;
    public const int MaxFramesPerMillisecond = 6 * MicroframesPerMillisecond;

    /// <summary>Start value before the first feedback arrives: 44 frames (44.1 kHz).</summary>
    public const int DefaultFramesPerMillisecond = 44;

    /// <summary>
    /// Spreads the frames evenly over eight microframes: packet i ends at
    /// ceil((i + 1) * frames / 8). For 44 frames this gives exactly the order seen in
    /// capture B (72 60 72 60 72 60 72 60). For 45 frames the counts match the capture
    /// (five times 72, three times 60), the order does not: capture B shows
    /// 72 72 60 72 60 72 60 72, this rule gives 72 72 60 72 72 60 72 60. Assumption:
    /// the device only counts frames, the order inside a millisecond does not matter.
    /// </summary>
    public static int[] PacketLengths(int framesPerMillisecond)
    {
        if (framesPerMillisecond < MinFramesPerMillisecond || framesPerMillisecond > MaxFramesPerMillisecond)
        {
            throw new ArgumentOutOfRangeException(
                nameof(framesPerMillisecond),
                framesPerMillisecond,
                $"Only {MinFramesPerMillisecond} to {MaxFramesPerMillisecond} frames fit into packets of 5 or 6 frames.");
        }

        var lengths = new int[MicroframesPerMillisecond];
        int previousEnd = 0;
        for (int i = 0; i < MicroframesPerMillisecond; i++)
        {
            int end = ((i + 1) * framesPerMillisecond + MicroframesPerMillisecond - 1) / MicroframesPerMillisecond;
            lengths[i] = (end - previousEnd) * BytesPerFrame;
            previousEnd = end;
        }

        return lengths;
    }

    /// <summary>
    /// New frame count from one feedback packet on 0x81. Uses byte 0 only, like the
    /// original driver (Messung 02, part 3). A packet that is not 3 bytes long or whose
    /// byte 0 is outside 40..48 leaves the current value unchanged.
    /// </summary>
    public static int NextFrames(int current, ReadOnlySpan<byte> feedbackPacket)
    {
        if (feedbackPacket.Length != 3)
        {
            return current;
        }

        int frames = feedbackPacket[0];
        return frames is >= MinFramesPerMillisecond and <= MaxFramesPerMillisecond ? frames : current;
    }
}

using EiePro.WinUsbTest;
using Xunit;

namespace EiePro.WinUsbTest.Tests;

// Expected values: docs/messung-02-mitschnitte.md, part 3 ("0x02 in Gruppen zu 8 Paketen").
public class LengthPlanTests
{
    [Fact]
    public void FortyFourFramesGiveTheOrderFromCaptureB()
    {
        // 14 214 of 14 252 groups with 44 frames in capture B.
        Assert.Equal([72, 60, 72, 60, 72, 60, 72, 60], LengthPlan.PacketLengths(44));
    }

    [Fact]
    public void FortyFiveFramesGiveFiveLongAndThreeShortPackets()
    {
        // 1552 groups with 45 frames in capture B, all five times 72 and three times 60.
        int[] lengths = LengthPlan.PacketLengths(45);
        Assert.Equal(5, lengths.Count(l => l == 72));
        Assert.Equal(3, lengths.Count(l => l == 60));
    }

    [Fact]
    public void FortyThreeFramesGiveThreeLongAndFiveShortPackets()
    {
        // One group with 43 frames in capture B.
        int[] lengths = LengthPlan.PacketLengths(43);
        Assert.Equal(3, lengths.Count(l => l == 72));
        Assert.Equal(5, lengths.Count(l => l == 60));
    }

    [Theory]
    [InlineData(40)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(43)]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(46)]
    [InlineData(47)]
    [InlineData(48)]
    public void EveryPlanCarriesExactlyTheFramesInPacketsOfSixtyOrSeventyTwo(int frames)
    {
        int[] lengths = LengthPlan.PacketLengths(frames);
        Assert.Equal(8, lengths.Length);
        Assert.All(lengths, l => Assert.True(l is 60 or 72, $"length {l}"));
        Assert.Equal(frames * 12, lengths.Sum());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(39)]
    [InlineData(49)]
    [InlineData(255)]
    public void FrameCountsThatDoNotFitAreRejected(int frames)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LengthPlan.PacketLengths(frames));
    }

    [Fact]
    public void NextFramesUsesByteZeroOnly()
    {
        Assert.Equal(45, LengthPlan.NextFrames(44, [0x2D, 0x2C, 0x2C]));
        Assert.Equal(44, LengthPlan.NextFrames(45, [0x2C, 0x2D, 0x2D]));
    }

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 0x2D, 0x2C })]
    [InlineData(new byte[] { 0x2D, 0x2C, 0x2C, 0x2C })]
    [InlineData(new byte[] { 0x00, 0x00, 0x00 })]
    [InlineData(new byte[] { 0x27, 0x2C, 0x2C })]
    [InlineData(new byte[] { 0x31, 0x2C, 0x2C })]
    public void NextFramesKeepsTheCurrentValueForUnusablePackets(byte[] packet)
    {
        Assert.Equal(44, LengthPlan.NextFrames(44, packet));
    }
}

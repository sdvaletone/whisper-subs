using WhisperSubs.Providers;
using Xunit;

namespace WhisperSubs.Tests;

public class CapCueDurationTests
{
    [Fact]
    public void LongCue_EndMovesEarlier_EverythingElseIsUntouched()
    {
        var srt = "7\n00:59:58,500 --> 01:02:00,000\nHello\nworld\n\n8\n01:02:00,000 --> 01:02:07,000\nBye\n";

        var result = WhisperProvider.CapCueDuration(srt, 7);

        Assert.Equal(
            "7\n00:59:58,500 --> 01:00:05,500\nHello\nworld\n\n8\n01:02:00,000 --> 01:02:07,000\nBye\n",
            result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a subtitle")]
    [InlineData("1\r\n00:00:01,000 --> 00:00:03,000\r\nShort\r\n")]
    [InlineData("1\n00:00:01,000 --> 00:00:03,000\nshe wrote 00:00:01,000 --> 00:09:00,000 on the wall\n")]
    public void NothingToShorten_ReturnsInputUnchanged(string srt)
        => Assert.Equal(srt, WhisperProvider.CapCueDuration(srt, 7));

    [Fact]
    public void WindowsLineEndings_AreKept()
        => Assert.Equal(
            "1\r\n00:00:01,000 --> 00:00:08,000\r\nHi\r\n",
            WhisperProvider.CapCueDuration("1\r\n00:00:01,000 --> 00:01:00,000\r\nHi\r\n", 7));

    [Fact]
    public void OnlyLongLines_MoveToTheSpeech_BeforeTheLimitApplies()
    {
        var srt = "1\n00:00:00,000 --> 00:00:05,000\nShort\n\n2\n00:00:06,000 --> 00:00:28,000\nLong\n\n";
        var speech = new List<(double Start, double End)> { (3, 5), (25, 28) };

        var result = WhisperProvider.CapCueDuration(WhisperProvider.AlignSrtToSpeech(srt, speech, onlyLongerThan: 7), 7);

        Assert.Contains("00:00:00,000 --> 00:00:05,000", result);
        Assert.Contains("00:00:25,000 --> 00:00:28,000", result);
    }
}

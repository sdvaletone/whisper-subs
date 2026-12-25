using WhisperSubs.Providers;
using Xunit;

namespace WhisperSubs.Tests;

public class SplitLongCuesTests
{
    [Theory]
    [InlineData("")]
    [InlineData("1\n00:00:01,000 --> 00:00:03,000\nShort line.\n\n")]
    public void NothingToDo_ReturnsInputUnchanged(string srt)
        => Assert.Equal(srt, WhisperProvider.SplitLongCues(srt, 84));

    [Fact]
    public void LongCue_SplitsAfterPunctuation_SharesTime_AndRenumbers()
    {
        var first = "I told you yesterday that the meeting had moved to Friday afternoon,";
        var second = "but nobody seems to have written it down anywhere at all.";
        var srt = $"5\n00:00:10,000 --> 00:00:16,000\n{first} {second}\n\n6\n00:00:17,000 --> 00:00:18,000\nOk.\n\n";

        var blocks = WhisperProvider.SplitLongCues(srt, 84).Split("\n\n", System.StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, blocks.Length);
        var a = blocks[0].Split('\n');
        var b = blocks[1].Split('\n');
        Assert.Equal("1", a[0]);
        Assert.Equal(first, a[2] + " " + a[3]);
        Assert.Equal(second, b[2] + " " + b[3]);
        Assert.All(new[] { a[2], a[3], b[2], b[3] }, line => Assert.True(line.Length <= 42, line));
        Assert.StartsWith("00:00:10,000 --> ", a[1]);
        Assert.Equal(a[1].Split(" --> ")[1], b[1].Split(" --> ")[0]);
        Assert.EndsWith(" --> 00:00:16,000", b[1]);
        Assert.Equal("3\n00:00:17,000 --> 00:00:18,000\nOk.", blocks[2]);
    }

    [Fact]
    public void TextWithoutSpaces_StaysWhole()
    {
        var text = new string('字', 100);
        var srt = $"1\n00:00:01,000 --> 00:00:03,000\n{text}\n\n";

        Assert.Equal(srt, WhisperProvider.SplitLongCues(srt, 84));
    }

    [Fact]
    public void StretchedCue_DoesNotShowItsSecondHalfMuchLater()
    {
        var text = string.Join(' ', System.Linq.Enumerable.Repeat("word", 30));

        var result = WhisperProvider.SplitLongCues($"1\n00:00:10,000 --> 00:01:10,000\n{text}\n\n", 84, 7);

        Assert.EndsWith(" --> 00:00:19,933", result.Trim().Split("\n\n")[^1].Split('\n')[1]);
    }

    [Fact]
    public void FullWidthSpaces_AreBreaks_NotBlankLines()
    {
        var result = WhisperProvider.SplitLongCues("1\n00:00:01,000 --> 00:00:03,000\nab\n\u3000\ncd\n\n", 84);

        Assert.DoesNotContain("\u3000", result);
    }

    [Fact]
    public void FirstSpaceBeyondTheLimit_StillSplitsThere()
    {
        var text = new string('a', 100) + " " + new string('b', 20);

        var result = WhisperProvider.SplitLongCues($"1\n00:00:01,000 --> 00:00:05,000\n{text}\n\n", 84);

        Assert.Equal(2, result.Trim().Split("\n\n").Length);
    }

    [Fact]
    public void BlankLookingLines_AreDropped_BeforeAnythingReadsTheEntries()
        => Assert.Equal(
            "1\r\n00:00:01,000 --> 00:00:03,000\r\nab\r\ncd\r\n\r\n",
            WhisperProvider.DropBlankLookingLines("1\r\n00:00:01,000 --> 00:00:03,000\r\nab\r\n\u3000 \r\ncd\r\n\r\n"));
}

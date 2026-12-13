using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.Tests;

public sealed class GoProFileNameTests
{
    [Theory]
    [InlineData("GH012833.MP4", "GH", 1, "2833")]
    [InlineData("GX100042.Mp4", "GX", 10, "0042")]
    [InlineData("gh990000.mp4", "GH", 99, "0000")]
    [InlineData("gx001234.mp4", "GX", 0, "1234")]
    public void ParsesSupportedNames(string fileName, string prefix, int chapter, string id)
    {
        Assert.True(GoProFileName.TryParse(fileName, out GoProFileName parsed));
        Assert.Equal(new GoProFileName(prefix, chapter, id), parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("GOPR2833.MP4")]
    [InlineData("GH12833.MP4")]
    [InlineData("GH0128330.MP4")]
    [InlineData("GH012833.MOV")]
    [InlineData("GH012833.MP4.bak")]
    [InlineData("Copy of GH012833.MP4")]
    [InlineData("GH012833.MP4\n")]
    [InlineData("GH๐๑๒๘๓๓.MP4")]
    [InlineData("DCIM/GH012833.MP4")]
    public void RejectsUnsupportedNames(string? fileName)
    {
        Assert.False(GoProFileName.TryParse(fileName, out _));
    }
}

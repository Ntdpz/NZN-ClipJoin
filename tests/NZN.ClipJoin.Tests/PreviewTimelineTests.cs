using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.Tests;

public sealed class PreviewTimelineTests
{
    private static readonly PreviewTimeline Timeline = new([
        (new RecordingChapter(1, "GH012833.MP4"), TimeSpan.FromSeconds(6)),
        (new RecordingChapter(2, "GH022833.MP4"), TimeSpan.FromSeconds(2)),
        (new RecordingChapter(3, "GH032833.MP4"), TimeSpan.FromSeconds(5))
    ]);

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(5.5, 0, 5.5)]
    [InlineData(6, 1, 0)]
    [InlineData(8.5, 2, 0.5)]
    [InlineData(99, 2, 5)]
    public void LocatesPositionsAcrossCutsAndClampsToTheRecording(double seek, int chapterIndex, double offset)
    {
        PreviewPosition position = Timeline.Locate(TimeSpan.FromSeconds(seek));

        Assert.Equal(chapterIndex, position.ChapterIndex);
        Assert.Equal(TimeSpan.FromSeconds(offset), position.Offset);
    }

    [Fact]
    public void TransitionPreviewStaysWithinThePreviousChapter()
    {
        Assert.Equal(TimeSpan.FromSeconds(13), Timeline.Duration);
        Assert.Equal(TimeSpan.FromSeconds(3), Timeline.TransitionStart(1));
        Assert.Equal(TimeSpan.FromSeconds(6), Timeline.TransitionStart(2));
    }
}

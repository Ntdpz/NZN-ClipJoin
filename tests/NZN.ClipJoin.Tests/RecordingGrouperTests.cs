using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.Tests;

public sealed class RecordingGrouperTests
{
    private static readonly string Source = Path.Combine(Path.GetTempPath(), "NZN ClipJoin (การ์ด #1)'", "100GOPRO");

    [Fact]
    public void GroupsAllTwentyHero7NamesIntoFiveRecordings()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "GoProHero7Filenames.txt");
        string[] names = File.ReadAllLines(fixture);

        GroupingResult result = RecordingGrouper.GroupFiles(names.Reverse().Select(name => Path.Combine(Source, name)));

        Assert.Equal(20, names.Length);
        Assert.Empty(result.UnsupportedFiles);
        Assert.Collection(
            result.Recordings,
            group => AssertRecording(group, "2833", 6),
            group => AssertRecording(group, "2834", 1),
            group => AssertRecording(group, "2835", 2),
            group => AssertRecording(group, "2836", 7),
            group => AssertRecording(group, "2837", 4));
        Assert.Equal(20, result.Recordings.Sum(group => group.Chapters.Count));
    }

    [Fact]
    public void UsesSourceDirectoryAndPrefixAsPartOfTheRecordingKey()
    {
        string anotherSource = Path.Combine(Path.GetTempPath(), "Card 2", "100GOPRO");
        string differentDirectoryCase = Path.Combine(Path.GetDirectoryName(Source)!, "100gopro");
        GroupingResult result = RecordingGrouper.GroupFiles([
            Path.Combine(Source, "GH012833.MP4"),
            Path.Combine(Source, ".", "gh022833.mp4"),
            Path.Combine(Source, "GX012833.MP4"),
            Path.Combine(anotherSource, "GH012833.MP4"),
            Path.Combine(differentDirectoryCase, "GH012833.MP4"),
        ]);

        Assert.Equal(4, result.Recordings.Count);
        RecordingGroup merged = Assert.Single(result.Recordings, group => group.Chapters.Count == 2);
        AssertRecording(merged, "2833", 2);
        Assert.Equal(
            new[]
            {
                new RecordingKey(anotherSource, "GH", "2833"),
                new RecordingKey(Source, "GH", "2833"),
                new RecordingKey(Source, "GX", "2833"),
                new RecordingKey(differentDirectoryCase, "GH", "2833"),
            }.OrderBy(key => key.SourceDirectory, StringComparer.Ordinal).ThenBy(key => key.Prefix),
            result.Recordings.Select(group => group.Key));
    }

    [Fact]
    public void ReportsInternalGapsAndEachDuplicateNumberOnceInNumericOrder()
    {
        GroupingResult result = GroupNames(
            "GH101234.MP4", "GH031234.MP4", "GH021234.MP4", "GH101234.mp4", "GH021234.mp4", "gh021234.MP4");

        RecordingGroup group = Assert.Single(result.Recordings);
        Assert.True(group.HasChapterIssues);
        Assert.Equal(new[] { 2, 2, 2, 3, 10, 10 }, group.Chapters.Select(chapter => chapter.Number));
        Assert.Equal(Enumerable.Range(4, 6), group.MissingChapters);
        Assert.Equal(new[] { 2, 10 }, group.DuplicateChapters);
    }

    [Fact]
    public void ReturnsUnsupportedPathsSeparatelyAndPreservesTheSourcePath()
    {
        GroupingResult result = GroupNames("GH012833.Mp4", "notes.txt", "GH022833.MOV");

        RecordingGroup group = Assert.Single(result.Recordings);
        RecordingChapter chapter = Assert.Single(group.Chapters);
        Assert.Equal(Path.Combine(Source, "GH012833.Mp4"), chapter.FullPath);
        Assert.Equal(
            new[] { Path.Combine(Source, "notes.txt"), Path.Combine(Source, "GH022833.MOV") },
            result.UnsupportedFiles);
    }

    [Fact]
    public void ReturnsAnEmptyResultForNoFiles()
    {
        GroupingResult result = RecordingGrouper.GroupFiles([]);

        Assert.Empty(result.Recordings);
        Assert.Empty(result.UnsupportedFiles);
    }

    [Fact]
    public void PlansDistinctOutputNamesForTheSameRecordingId()
    {
        string otherSource = Path.Combine(Path.GetTempPath(), "another", "100GOPRO");
        var groups = RecordingGrouper.GroupFiles([
            Path.Combine(Source, "GH012833.MP4"),
            Path.Combine(Source, "GX012833.MP4"),
            Path.Combine(otherSource, "GH012833.MP4"),
            Path.Combine(Source, "GH012835.MP4")
        ]).Recordings;

        var jobs = MergeJob.Plan(groups.Select(group => (group, 100L)), Path.GetTempPath());

        Assert.Equal(new[] { "GoPro_2835.mp4", "GoPro_GH_2833.mp4", "GoPro_GH_2833_2.mp4", "GoPro_GX_2833.mp4" },
            jobs.Select(job => Path.GetFileName(job.OutputPath)).Order(StringComparer.Ordinal));
    }

    private static GroupingResult GroupNames(params string[] names) =>
        RecordingGrouper.GroupFiles(names.Select(name => Path.Combine(Source, name)));

    private static void AssertRecording(RecordingGroup group, string id, int chapterCount)
    {
        Assert.Equal(new RecordingKey(Source, "GH", id), group.Key);
        Assert.Equal(Enumerable.Range(1, chapterCount), group.Chapters.Select(chapter => chapter.Number));
        Assert.Empty(group.MissingChapters);
        Assert.Empty(group.DuplicateChapters);
        Assert.False(group.HasChapterIssues);
    }
}

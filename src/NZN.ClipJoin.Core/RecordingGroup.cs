namespace NZN.ClipJoin.Core;

public sealed record RecordingKey(string SourceDirectory, string Prefix, string RecordingId);

public sealed record RecordingChapter(int Number, string FullPath);

public sealed record RecordingGroup(
    RecordingKey Key,
    IReadOnlyList<RecordingChapter> Chapters,
    IReadOnlyList<int> MissingChapters,
    IReadOnlyList<int> DuplicateChapters)
{
    public bool HasChapterIssues => MissingChapters.Count > 0 || DuplicateChapters.Count > 0;
}

public sealed record GroupingResult(
    IReadOnlyList<RecordingGroup> Recordings,
    IReadOnlyList<string> UnsupportedFiles);

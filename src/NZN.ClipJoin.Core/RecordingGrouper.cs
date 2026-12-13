namespace NZN.ClipJoin.Core;

public static class RecordingGrouper
{
    public static GroupingResult GroupFiles(IEnumerable<string> filePaths)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        string baseDirectory = Directory.GetCurrentDirectory();
        var recordings = new Dictionary<RecordingKey, List<RecordingChapter>>();
        var unsupportedFiles = new List<string>();

        foreach (string filePath in filePaths)
        {
            string fullPath = Path.GetFullPath(filePath, baseDirectory);
            if (!GoProFileName.TryParse(Path.GetFileName(fullPath), out GoProFileName parsed))
            {
                unsupportedFiles.Add(fullPath);
                continue;
            }

            // The record's ordinal directory comparison keeps distinct case-sensitive directories apart.
            var key = new RecordingKey(Path.GetDirectoryName(fullPath)!, parsed.Prefix, parsed.RecordingId);
            if (!recordings.TryGetValue(key, out List<RecordingChapter>? chapters))
            {
                chapters = [];
                recordings.Add(key, chapters);
            }

            chapters.Add(new RecordingChapter(parsed.ChapterNumber, fullPath));
        }

        RecordingGroup[] groups = recordings
            .OrderBy(recording => recording.Key.SourceDirectory, StringComparer.Ordinal)
            .ThenBy(recording => recording.Key.Prefix, StringComparer.Ordinal)
            .ThenBy(recording => recording.Key.RecordingId, StringComparer.Ordinal)
            .Select(recording => CreateGroup(recording.Key, recording.Value))
            .ToArray();

        return new GroupingResult(Array.AsReadOnly(groups), unsupportedFiles.AsReadOnly());
    }

    private static RecordingGroup CreateGroup(RecordingKey key, List<RecordingChapter> chapters)
    {
        RecordingChapter[] ordered = chapters
            .OrderBy(chapter => chapter.Number)
            .ThenBy(chapter => chapter.FullPath, StringComparer.Ordinal)
            .ToArray();
        Dictionary<int, int> counts = ordered.CountBy(chapter => chapter.Number).ToDictionary();
        var missing = new List<int>();
        var duplicates = new List<int>();

        for (int chapter = ordered[0].Number; chapter <= ordered[^1].Number; chapter++)
        {
            int count = counts.GetValueOrDefault(chapter);
            if (count == 0)
            {
                missing.Add(chapter);
            }
            else if (count > 1)
            {
                duplicates.Add(chapter);
            }
        }

        return new RecordingGroup(key, Array.AsReadOnly(ordered), missing.AsReadOnly(), duplicates.AsReadOnly());
    }
}

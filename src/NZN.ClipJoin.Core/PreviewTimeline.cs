namespace NZN.ClipJoin.Core;

public sealed record PreviewChapter(RecordingChapter Chapter, TimeSpan Start, TimeSpan Duration);

public readonly record struct PreviewPosition(int ChapterIndex, TimeSpan Offset);

public sealed class PreviewTimeline
{
    public PreviewTimeline(IEnumerable<(RecordingChapter Chapter, TimeSpan Duration)> chapters)
    {
        var ordered = new List<PreviewChapter>();
        TimeSpan start = TimeSpan.Zero;
        foreach (var (chapter, duration) in chapters)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
            ordered.Add(new PreviewChapter(chapter, start, duration));
            start += duration;
        }

        if (ordered.Count == 0)
        {
            throw new ArgumentException("A preview needs at least one chapter.", nameof(chapters));
        }

        Chapters = ordered.AsReadOnly();
        Duration = start;
    }

    public IReadOnlyList<PreviewChapter> Chapters { get; }
    public TimeSpan Duration { get; }

    public PreviewPosition Locate(TimeSpan time)
    {
        time = time < TimeSpan.Zero ? TimeSpan.Zero : time > Duration ? Duration : time;
        int index = 0;
        while (index + 1 < Chapters.Count && Chapters[index + 1].Start <= time)
        {
            index++;
        }

        return new PreviewPosition(index, time - Chapters[index].Start);
    }

    public TimeSpan TransitionStart(int nextChapter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nextChapter, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(nextChapter, Chapters.Count);
        var previous = Chapters[nextChapter - 1];
        TimeSpan lead = TimeSpan.FromSeconds(3);
        return previous.Duration < lead ? previous.Start : Chapters[nextChapter].Start - lead;
    }
}

using System.Globalization;
using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.Infrastructure;

public sealed class PreviewMedia(FfmpegTools tools)
{
    private readonly FfprobeInspector _inspector = new(tools);

    public async Task<PreviewTimeline> InspectAsync(RecordingGroup group, CancellationToken token)
    {
        var chapters = new List<(RecordingChapter Chapter, TimeSpan Duration)>(group.Chapters.Count);
        foreach (RecordingChapter chapter in group.Chapters)
        {
            try
            {
                MediaInfo clip = await _inspector.InspectAsync(chapter.FullPath, token).ConfigureAwait(false);
                chapters.Add((chapter, TimeSpan.FromSeconds(clip.DurationSeconds)));
            }
            catch (IOException error)
            {
                throw new IOException($"Could not read {Path.GetFileName(chapter.FullPath)}. {error.Message}", error);
            }
        }

        return new PreviewTimeline(chapters);
    }

    public Task<byte[]> ReadThumbnailAsync(PreviewChapter chapter, CancellationToken token)
    {
        string seconds = Math.Min(1, chapter.Duration.TotalSeconds / 4).ToString("0.######", CultureInfo.InvariantCulture);
        return ReadFrameAsync(chapter.Chapter.FullPath, seconds, "240:136", token);
    }

    public Task<byte[]> ReadCoverAsync(RecordingChapter chapter, CancellationToken token) =>
        ReadFrameAsync(chapter.FullPath, "0", "160:90", token);

    private Task<byte[]> ReadFrameAsync(string path, string seconds, string size, CancellationToken token) =>
        MediaProcess.ReadBytesAsync(tools.FfmpegPath,
            ["-nostdin", "-v", "error", "-protocol_whitelist", "file", "-ss", seconds, "-threads", "2",
                "-i", path, "-filter_threads", "1", "-map", "0:v:0", "-frames:v", "1",
                "-vf", $"scale={size}:force_original_aspect_ratio=decrease:force_divisible_by=2",
                "-c:v", "mjpeg", "-threads", "1", "-f", "image2pipe", "pipe:1"], token);
}

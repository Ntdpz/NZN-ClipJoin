using System.Diagnostics;
using System.Globalization;
using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.Infrastructure;

public sealed class VideoMerger(
    FfmpegTools tools, bool allowDroppingUnsupportedTracks = false, Func<string, DestinationCapacity>? inspectCapacity = null,
    Func<string, CancellationToken, Task<bool>>? approveTrackRemoval = null)
    : IMergeProcessor
{
    private readonly FfprobeInspector _probe = new(tools);
    private static readonly HashSet<string> MuxerTags = new(StringComparer.OrdinalIgnoreCase)
        { "major_brand", "minor_version", "compatible_brands", "encoder" };

    public async Task<MergeResult> ProcessAsync(
        MergeJob job, Action<MergeProgress> report, CancellationToken cancellationToken)
    {
        string? workDirectory = null;
        string? cleanupWarning = null;
        MergeResult result;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            string destination = Path.GetFullPath(job.OutputPath);
            string folder = Path.GetDirectoryName(destination)!;
            var chapters = job.Recording.Chapters;
            if (job.Recording.HasChapterIssues || chapters.Count == 0)
            {
                return new MergeResult(job, MergeStage.Skipped, "Resolve missing or duplicate chapters before merging.", MergeIssue.Chapters);
            }

            if (StringComparer.OrdinalIgnoreCase.Equals(
                Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(job.Recording.Key.SourceDirectory)))
            {
                return new MergeResult(job, MergeStage.Skipped, "Choose an output folder separate from the source.", MergeIssue.SameFolder);
            }

            if (File.Exists(destination) || Directory.Exists(destination))
            {
                return new MergeResult(job, MergeStage.Skipped, $"Output already exists: {Path.GetFileName(destination)}", MergeIssue.ExistingOutput);
            }

            report(new MergeProgress(MergeStage.Inspecting, 0, 0));
            long sourceBytes = chapters.Sum(chapter => new FileInfo(chapter.FullPath).Length);
            bool single = chapters.Count == 1;
            long requiredBytes = single ? sourceBytes : checked(sourceBytes + Math.Max(4L * 1024 * 1024, sourceBytes / 100));
            var capacity = (inspectCapacity ?? OutputStorage.Inspect)(folder);
            if (capacity.AvailableBytes < requiredBytes)
            {
                return new MergeResult(job, MergeStage.Skipped,
                    $"Insufficient free space. Need {requiredBytes / 1e9:N2} GB, available {capacity.AvailableBytes / 1e9:N2} GB.", MergeIssue.InsufficientSpace);
            }

            // FAT32's file limit applies to the output, independently of free space.
            if (capacity.FileSystem.Equals("FAT32", StringComparison.OrdinalIgnoreCase) && requiredBytes > uint.MaxValue)
            {
                return new MergeResult(job, MergeStage.Skipped, "The estimated output exceeds FAT32's 4 GiB file limit. Choose NTFS or exFAT.", MergeIssue.FileSizeLimit);
            }

            var inputs = new List<MediaInfo>(chapters.Count);
            foreach (RecordingChapter chapter in chapters)
            {
                MediaInfo input = await _probe.InspectAsync(chapter.FullPath, cancellationToken).ConfigureAwait(false);
                if (inputs.Count > 0 && !inputs[0].Streams.Select(stream => stream.InputConfiguration)
                    .SequenceEqual(input.Streams.Select(stream => stream.InputConfiguration)))
                {
                    return new MergeResult(job, MergeStage.Skipped,
                        $"Incompatible stream configuration in chapter {chapter.Number:D2} ({Path.GetFileName(chapter.FullPath)}).", MergeIssue.IncompatibleStreams);
                }

                inputs.Add(input);
            }

            MediaInfo first = inputs[0];
            MediaStream[] unsupported = single ? [] : first.Streams.Where(stream =>
                stream.CodecType == "data" && stream.CodecTagString is "fdsc" or "tmcd").ToArray();
            string? unsupportedNames = unsupported.Length == 0 ? null : string.Join(", ", unsupported.Select(stream =>
                    stream.CodecTagString == "tmcd" ? "GoPro timecode (tmcd)" : "GoPro SOS (fdsc)")) + ".";

            if (unsupportedNames is not null && !allowDroppingUnsupportedTracks &&
                (approveTrackRemoval is null || !await approveTrackRemoval(unsupportedNames, cancellationToken).ConfigureAwait(false)))
            {
                return new MergeResult(job, MergeStage.Skipped,
                    $"These tracks cannot be copied to MP4: {unsupportedNames} Approval to omit these tracks was not given.", MergeIssue.TrackConsent);
            }

            cancellationToken.ThrowIfCancellationRequested();
            MediaStream[] streams = first.Streams.Except(unsupported).ToArray();
            double seconds = inputs.Sum(input => input.DurationSeconds);
            workDirectory = Path.Combine(folder, $".nzn-clipjoin-{Guid.NewGuid():N}");
            Directory.CreateDirectory(workDirectory);
            string partial = Path.Combine(workDirectory, "video.partial.mp4");
            var notes = new List<string>();
            if (!single)
            {
                if (unsupportedNames is not null)
                {
                    notes.Add($"Omitted with your permission: {unsupportedNames}");
                }

                notes.Add("The merged container uses tags from the first chapter. Private GoPro container metadata may be lost.");
            }

            report(new MergeProgress(MergeStage.Writing, 0, 0));
            if (single)
            {
                await CopyAsync(chapters[0].FullPath, partial, first.SizeBytes, report, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await ConcatAsync(chapters, first, streams, seconds, workDirectory, partial, report, cancellationToken)
                    .ConfigureAwait(false);
            }

            long written = new FileInfo(partial).Length;
            report(new MergeProgress(MergeStage.Validating, 0, written));
            MediaInfo output = await _probe.InspectAsync(partial, cancellationToken).ConfigureAwait(false);
            ValidateOutput(inputs, streams, output, single, notes);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(partial, destination, overwrite: false);
            report(new MergeProgress(MergeStage.Completed, 1, written));
            result = new MergeResult(job, MergeStage.Completed,
                notes.Count == 0 ? null : string.Join(Environment.NewLine, notes));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            result = new MergeResult(job, MergeStage.Cancelled);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            result = new MergeResult(job, MergeStage.Failed, e.Message);
        }
        finally
        {
            if (workDirectory is not null)
            {
                try
                {
                    File.Delete(Path.Combine(workDirectory, "video.partial.mp4"));
                    File.Delete(Path.Combine(workDirectory, "chapters.ffconcat"));
                    if (Directory.Exists(workDirectory))
                    {
                        Directory.Delete(workDirectory);
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    cleanupWarning = $"Could not remove temporary files in {workDirectory}. {e.Message}";
                }
            }
        }

        return cleanupWarning is null ? result : result with { Detail = $"{result.Detail}\n{cleanupWarning}".Trim() };
    }

    private async Task ConcatAsync(IReadOnlyList<RecordingChapter> chapters, MediaInfo first, MediaStream[] streams,
        double seconds, string workDirectory, string partial, Action<MergeProgress> report, CancellationToken token)
    {
        string list = Path.Combine(workDirectory, "chapters.ffconcat");
        string[] lines = ["ffconcat version 1.0", .. chapters.Select(chapter => ConcatFile(chapter.FullPath))];
        await File.WriteAllLinesAsync(list, lines, token).ConfigureAwait(false);

        List<string> args = ["-nostdin", "-n", "-v", "error", "-nostats", "-stats_period", "0.25",
            "-progress", "pipe:1", "-f", "concat", "-safe", "0", "-auto_convert", "0",
            "-protocol_whitelist", "file", "-i", list];
        foreach (MediaStream stream in streams)
        {
            args.AddRange(["-map", $"0:{stream.Index}"]);
        }

        args.AddRange(["-copy_unknown", "-c", "copy", "-write_tmcd", "0", "-map_metadata", "-1", "-movflags", "use_metadata_tags"]);
        foreach (var tag in first.Tags.Where(tag => !MuxerTags.Contains(tag.Key) && !tag.Key.Contains('=')))
        {
            args.AddRange(["-metadata", $"{tag.Key}={tag.Value}"]);
        }

        args.AddRange(["-f", "mp4", partial]);
        long bytes = 0;
        long microseconds = 0;
        await MediaProcess.RunAsync(tools.FfmpegPath, args, token, line =>
        {
            if (line.StartsWith("total_size=", StringComparison.Ordinal) &&
                long.TryParse(line.AsSpan(11), NumberStyles.Integer, CultureInfo.InvariantCulture, out long size))
            {
                bytes = size;
            }
            else if (line.StartsWith("out_time_us=", StringComparison.Ordinal) &&
                long.TryParse(line.AsSpan(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out long timestamp))
            {
                microseconds = timestamp;
            }
            else if (line.StartsWith("progress=", StringComparison.Ordinal))
            {
                report(new MergeProgress(MergeStage.Writing, Math.Clamp(microseconds / (seconds * 1_000_000), 0, 0.999), bytes));
            }
        }, strictErrors: true).ConfigureAwait(false);
    }

    private static string ConcatFile(string path)
    {
        if (path.AsSpan().ContainsAny('\r', '\n'))
        {
            throw new IOException("FFmpeg concat cannot represent paths containing line breaks.");
        }

        return "file 'file:" + path.Replace('\\', '/').Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }

    private static async Task CopyAsync(string path, string partial, long total, Action<MergeProgress> report,
        CancellationToken token)
    {
        const int bufferSize = 1024 * 1024;
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize, FileOptions.Asynchronous);
        var buffer = new byte[bufferSize];
        long written = 0;
        var interval = Stopwatch.StartNew();
        int read;
        while ((read = await input.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) != 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
            written += read;
            if (interval.ElapsedMilliseconds >= 250)
            {
                report(new MergeProgress(MergeStage.Writing, Math.Min((double)written / total, 0.999), written));
                interval.Restart();
            }
        }

        await output.FlushAsync(token).ConfigureAwait(false);
        if (written != total)
        {
            throw new IOException("The source changed during the copy.");
        }

        report(new MergeProgress(MergeStage.Writing, 0.999, written));
    }

    private static void ValidateOutput(
        IReadOnlyList<MediaInfo> inputs, MediaStream[] streams, MediaInfo output, bool single, List<string> notes)
    {
        if (output.Streams.Count != streams.Length ||
            streams.Where((stream, i) => !stream.MatchesOutput(output.Streams[i])).Any())
        {
            throw new IOException("Output validation failed. Stream configuration differs from the expected tracks.");
        }

        double seconds = inputs.Sum(input => input.DurationSeconds);
        if (Math.Abs(seconds - output.DurationSeconds) > 0.15 + inputs.Count * 0.06 ||
            (single && output.SizeBytes != inputs[0].SizeBytes))
        {
            throw new IOException("Output validation failed. The output duration or size does not match the source.");
        }

        if (single)
        {
            return;
        }

        foreach (var (stream, index) in streams.Select((stream, index) => (stream, index)))
        {
            // MP4 sample counts are available from the container index, so no packet scan is needed.
            string?[] counts = inputs.Select(input => input.Streams.Single(item => item.Index == stream.Index).NbFrames).ToArray();
            if (counts.All(count => long.TryParse(count, CultureInfo.InvariantCulture, out _)) &&
                long.TryParse(output.Streams[index].NbFrames, CultureInfo.InvariantCulture, out long actual))
            {
                long expected = counts.Sum(count => long.Parse(count!, CultureInfo.InvariantCulture));
                if (actual != expected)
                {
                    throw new IOException($"Output validation failed. Expected {expected} samples in {stream.CodecTagString}, found {actual}.");
                }
            }
            else if (stream.CodecTagString == "gpmd")
            {
                notes.Add("GPMD is present. FFprobe could not verify the telemetry sample count.");
            }

            string[] changed = (stream.Tags ?? []).Where(tag => tag.Key is "handler_name" or "language" or "timecode" &&
                (output.Streams[index].Tags?.GetValueOrDefault(tag.Key) ?? "") != tag.Value)
                .Select(tag => tag.Key).ToArray();
            if (changed.Length > 0)
            {
                notes.Add($"Track {stream.Index} tags missing or changed: {string.Join(", ", changed)}.");
            }
        }

        string[] omittedTags = inputs[0].Tags.Where(tag => !MuxerTags.Contains(tag.Key) &&
            (!output.Tags.TryGetValue(tag.Key, out string? value) || value != tag.Value)).Select(tag => tag.Key).ToArray();
        if (omittedTags.Length > 0)
        {
            notes.Add("Container tags missing or changed: " + string.Join(", ", omittedTags) + ".");
        }
    }
}

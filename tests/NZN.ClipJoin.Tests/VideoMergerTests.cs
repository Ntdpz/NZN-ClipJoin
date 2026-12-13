using System.Diagnostics;
using NZN.ClipJoin.Core;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.Tests;

public sealed class FfmpegFactAttribute : FactAttribute
{
    internal static FfmpegTools? Tools =>
        FfmpegTools.Find(Environment.GetEnvironmentVariable("NZN_CLIPJOIN_FFMPEG_DIR"));

    public FfmpegFactAttribute()
    {
        if (Tools is null)
        {
            Skip = "Install FFmpeg and FFprobe or point NZN_CLIPJOIN_FFMPEG_DIR at their folder.";
        }
    }
}

public sealed class VideoMergerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("NZN-ClipJoin.").FullName;
    private static FfmpegTools Tools => FfmpegFactAttribute.Tools!;
    private string Source => Path.Combine(_root, "Source แหล่ง ' + # &");
    private string Output => Path.Combine(_root, "Output ผล ' + # &");

    [FfmpegFact]
    public async Task SingleFileIsCopiedByteForByte()
    {
        string source = await GenerateAsync("GH012833.MP4");
        MergeJob job = Plan(source).Single();

        MergeResult result = await new VideoMerger(Tools).ProcessAsync(job, _ => { }, default);

        Assert.Equal(MergeStage.Completed, result.Stage);
        Assert.Equal(await File.ReadAllBytesAsync(source), await File.ReadAllBytesAsync(job.OutputPath));
        AssertOnlyOutputs(job);
    }

    [FfmpegFact]
    public async Task PreviewReadsChapterDurationsAndThumbnailWithoutCreatingAnOutputVideo()
    {
        string second = await GenerateAsync("GH022833.MP4");
        string first = await GenerateAsync("GH012833.MP4");
        MergeJob job = Plan(second, first).Single();
        var preview = new PreviewMedia(Tools);

        PreviewTimeline timeline = await preview.InspectAsync(job.Recording, default);
        byte[] thumbnail = await preview.ReadThumbnailAsync(timeline.Chapters[0], default);

        Assert.Equal(first, timeline.Chapters[0].Chapter.FullPath);
        Assert.Equal(second, timeline.Chapters[1].Chapter.FullPath);
        Assert.InRange(timeline.Duration.TotalSeconds, 1.18, 1.24);
        Assert.True(thumbnail.AsSpan().StartsWith(new byte[] { 0xff, 0xd8, 0xff }));
        Assert.Equal(1, timeline.Locate(timeline.Chapters[1].Start).ChapterIndex);
        AssertOnlyOutputs();
    }

    [FfmpegFact]
    public async Task BatchMergesChaptersFromSpecialPathsAndCopiesTheNextRecording()
    {
        string second = await GenerateAsync("GH022833.MP4");
        string first = await GenerateAsync("GH012833.Mp4");
        string other = await GenerateAsync("GX012834.MP4");
        IReadOnlyList<MergeJob> jobs = Plan(second, first, other);
        var events = new BatchRecorder();

        IReadOnlyList<MergeResult> results = await new MergeQueue(new VideoMerger(Tools)).RunAsync(jobs, events, default);

        Assert.All(results, result => Assert.True(result.Stage == MergeStage.Completed, result.Detail));
        Assert.Equal(2, results.Count);
        MediaInfo merged = await new FfprobeInspector(Tools).InspectAsync(jobs[0].OutputPath, default);
        Assert.InRange(merged.DurationSeconds, 1.18, 1.34);
        Assert.Equal(new[] { "mpeg4", "aac" }, merged.Streams.Select(stream => stream.CodecName));
        Assert.Equal(await File.ReadAllBytesAsync(other), await File.ReadAllBytesAsync(jobs[1].OutputPath));
        Assert.Contains(events.Updates, update => update.Current.Stage == MergeStage.Writing && update.Current.BytesWritten > 0);
        Assert.Equal(1, events.Updates[^1].OverallFraction);
        AssertOnlyOutputs(jobs.ToArray());
    }

    [FfmpegFact]
    public async Task InsufficientSpaceSkipsWithoutWriting()
    {
        MergeJob job = Plan(await GenerateAsync("GH012833.MP4")).Single();

        MergeResult result = await new VideoMerger(Tools, inspectCapacity: _ => new DestinationCapacity(1, "NTFS"))
            .ProcessAsync(job, _ => { }, default);

        Assert.Equal(MergeStage.Skipped, result.Stage);
        Assert.Contains("Insufficient free space", result.Detail);
        AssertOnlyOutputs();
    }

    [FfmpegFact]
    public async Task ExistingOutputIsPreserved()
    {
        MergeJob job = Plan(await GenerateAsync("GH012833.MP4")).Single();
        await File.WriteAllTextAsync(job.OutputPath, "keep");

        MergeResult result = await new VideoMerger(Tools).ProcessAsync(job, _ => { }, default);

        Assert.Equal(MergeStage.Skipped, result.Stage);
        Assert.Equal(MergeIssue.ExistingOutput, result.Issue);
        Assert.Equal("keep", await File.ReadAllTextAsync(job.OutputPath));
        AssertOnlyOutputs(job);
    }

    [FfmpegFact]
    public async Task CancellationAfterFfmpegWritesDoesNotPublishOrLeavePartials()
    {
        MergeJob job = Plan(await GenerateAsync("GH012833.MP4"), await GenerateAsync("GH022833.MP4")).Single();
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        MergeResult result = await new VideoMerger(Tools).ProcessAsync(job, update =>
        {
            if (update.BytesWritten > 0)
            {
                stop.Cancel();
            }
        }, stop.Token);

        Assert.Equal(MergeStage.Cancelled, result.Stage);
        AssertOnlyOutputs();
    }

    [FfmpegFact]
    public async Task FfmpegFailureLeavesNoPartialAndQueueContinues()
    {
        var jobs = Plan(await GenerateAsync("GH012833.MP4"), await GenerateAsync("GH022833.MP4"),
            await GenerateAsync("GH012834.MP4"));
        var wrongExecutable = Tools with { FfmpegPath = Tools.FfprobePath };

        var results = await new MergeQueue(new VideoMerger(wrongExecutable)).RunAsync(jobs, new BatchRecorder(), default);

        Assert.Equal(MergeStage.Failed, results[0].Stage);
        Assert.Contains("reported a media error", results[0].Detail);
        Assert.Equal(MergeStage.Completed, results[1].Stage);
        AssertOnlyOutputs(jobs[1]);
    }

    [FfmpegFact]
    public async Task IncompatibleVideoStreamsAreSkipped()
    {
        MergeJob job = Plan(await GenerateAsync("GH012833.MP4"), await GenerateAsync("GH022833.MP4", "128x96")).Single();

        MergeResult result = await new VideoMerger(Tools).ProcessAsync(job, _ => { }, default);

        Assert.Equal(MergeStage.Skipped, result.Stage);
        Assert.Contains("Incompatible stream", result.Detail);
        AssertOnlyOutputs();
    }

    [FfmpegFact]
    public async Task GpmdStreamKeepsBothSamplesInTheOutput()
    {
        string a = await GenerateAsync("GH012833.MP4", telemetry: true);
        string b = await GenerateAsync("GH022833.MP4", telemetry: true);
        MergeJob job = Plan(a, b).Single();

        MergeResult result = await new VideoMerger(Tools).ProcessAsync(job, _ => { }, default);

        Assert.True(result.Stage == MergeStage.Completed, result.Detail);
        MediaInfo merged = await new FfprobeInspector(Tools).InspectAsync(job.OutputPath, default);
        Assert.Equal("2", Assert.Single(merged.Streams, stream => stream.CodecTagString == "gpmd").NbFrames);
        AssertOnlyOutputs(job);
    }

    [FfmpegFact]
    public async Task UnsupportedTimecodeRequiresPermissionAndIsReportedWhenRemoved()
    {
        string a = await GenerateAsync("GH012833.MP4", timecode: true);
        string b = await GenerateAsync("GH022833.MP4", timecode: true);
        MergeJob job = Plan(a, b).Single();
        MediaInfo input = await new FfprobeInspector(Tools).InspectAsync(a, default);
        Assert.Contains(input.Streams, stream => stream.CodecTagString == "tmcd");

        MergeResult withoutConsent = await new VideoMerger(Tools).ProcessAsync(job, _ => { }, default);
        Assert.Equal(MergeStage.Skipped, withoutConsent.Stage);
        Assert.Contains("tmcd", withoutConsent.Detail);
        AssertOnlyOutputs();

        MergeResult withConsent = await new VideoMerger(Tools, allowDroppingUnsupportedTracks: true)
            .ProcessAsync(job, _ => { }, default);
        Assert.True(withConsent.Stage == MergeStage.Completed, withConsent.Detail);
        Assert.Contains("Omitted with your permission", withConsent.Detail);
        MediaInfo result = await new FfprobeInspector(Tools).InspectAsync(job.OutputPath, default);
        Assert.DoesNotContain(result.Streams, stream => stream.CodecTagString == "tmcd");
        AssertOnlyOutputs(job);
    }

    [FfmpegFact]
    public async Task AsksForApprovalBeforeWritingARecordingWithTimecode()
    {
        string a = await GenerateAsync("GH012833.MP4", timecode: true);
        string b = await GenerateAsync("GH022833.MP4", timecode: true);
        MergeJob job = Plan(a, b).Single();
        int requests = 0;
        bool approve = false;
        var merger = new VideoMerger(Tools, approveTrackRemoval: (tracks, _) =>
        {
            Assert.Contains("tmcd", tracks);
            AssertOnlyOutputs();
            requests++;
            return Task.FromResult(approve);
        });

        MergeResult skipped = await merger.ProcessAsync(job, _ => { }, default);
        Assert.Equal(MergeStage.Skipped, skipped.Stage);
        AssertOnlyOutputs();

        approve = true;
        MergeResult saved = await merger.ProcessAsync(job, _ => { }, default);
        Assert.True(saved.Stage == MergeStage.Completed, saved.Detail);
        Assert.Contains("Omitted with your permission", saved.Detail);
        Assert.Equal(2, requests);
        AssertOnlyOutputs(job);
    }

    private IReadOnlyList<MergeJob> Plan(params string[] paths)
    {
        Directory.CreateDirectory(Output);
        return MergeJob.Plan(RecordingGrouper.GroupFiles(paths).Recordings.Select(group =>
            (group, group.Chapters.Sum(chapter => new FileInfo(chapter.FullPath).Length))), Output);
    }

    private async Task<string> GenerateAsync(string name, string size = "96x64", bool telemetry = false, bool timecode = false)
    {
        Directory.CreateDirectory(Source);
        string output = Path.Combine(Source, name);
        List<string> args = ["-loglevel", "error", "-nostdin", "-f", "lavfi", "-i", $"color=size={size}:rate=25:duration=0.6",
            "-f", "lavfi", "-i", "sine=sample_rate=48000:duration=0.6"];
        if (telemetry)
        {
            string payload = Path.Combine(_root, "data.gpmf");
            await File.WriteAllBytesAsync(payload, "DEVC\0\0\0\0"u8.ToArray());
            args.AddRange(["-f", "data", "-i", payload, "-map", "0:v", "-map", "1:a", "-map", "2:d",
                "-codec:d", "copy", "-tag:d", "gpmd", "-bsf:d", "setts=duration=54000", "-f", "mov"]);
        }

        if (timecode)
        {
            args.AddRange(["-timecode", "00:05:00:00", "-write_tmcd", "1", "-f", "mov"]);
        }

        args.AddRange(["-c:v", "mpeg4", "-c:a", "aac", "-metadata", "title=ClipJoin test", output]);
        var start = new ProcessStartInfo(Tools.FfmpegPath)
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (string argument in args)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        string error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, error);
        return output;
    }

    private void AssertOnlyOutputs(params MergeJob[] jobs) =>
        Assert.Equal(jobs.Select(job => job.OutputPath).Order(), Directory.GetFileSystemEntries(Output).Order());

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private sealed class BatchRecorder : IProgress<BatchProgress>
    {
        public List<BatchProgress> Updates { get; } = [];
        public void Report(BatchProgress value) => Updates.Add(value);
    }
}

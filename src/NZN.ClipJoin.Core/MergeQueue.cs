using System.Diagnostics;

namespace NZN.ClipJoin.Core;

public sealed record MergeJob(RecordingGroup Recording, string OutputPath, long InputBytes)
{
    public static IReadOnlyList<MergeJob> Plan(
        IEnumerable<(RecordingGroup Recording, long InputBytes)> selections, string outputDirectory)
    {
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var jobs = new List<MergeJob>();
        foreach (var idGroup in selections.GroupBy(selection => selection.Recording.Key.RecordingId))
        {
            bool sharedId = idGroup.Count() > 1;
            foreach (var (recording, inputBytes) in idGroup)
            {
                string stem = sharedId
                    ? $"GoPro_{recording.Key.Prefix}_{idGroup.Key}"
                    : $"GoPro_{idGroup.Key}";
                string name = stem + ".mp4";
                for (int suffix = 2; !usedNames.Add(name); suffix++)
                {
                    name = $"{stem}_{suffix}.mp4";
                }

                jobs.Add(new MergeJob(recording, Path.Combine(outputDirectory, name), inputBytes));
            }
        }

        return jobs.AsReadOnly();
    }
}

public enum MergeStage
{
    Inspecting, Writing, Validating, Completed, Skipped, Failed, Cancelled
}

public enum MergeIssue
{
    None, Chapters, SameFolder, ExistingOutput, InsufficientSpace, FileSizeLimit, IncompatibleStreams, TrackConsent
}

public sealed record MergeProgress(MergeStage Stage, double Fraction, long BytesWritten, string? Detail = null,
    MergeIssue Issue = MergeIssue.None);

public sealed record BatchProgress(
    MergeJob Job, MergeProgress Current, double OverallFraction, long TotalBytesWritten,
    double BytesPerSecond, TimeSpan Elapsed, TimeSpan? Remaining);

public sealed record MergeResult(MergeJob Job, MergeStage Stage, string? Detail = null, MergeIssue Issue = MergeIssue.None);

public interface IMergeProcessor
{
    Task<MergeResult> ProcessAsync(
        MergeJob job, Action<MergeProgress> report, CancellationToken cancellationToken);
}

public sealed class MergeQueue(IMergeProcessor processor)
{
    public async Task<IReadOnlyList<MergeResult>> RunAsync(
        IReadOnlyList<MergeJob> jobs, IProgress<BatchProgress> progress, CancellationToken cancellationToken)
    {
        var results = new List<MergeResult>(jobs.Count);
        var batchClock = Stopwatch.StartNew();
        long totalWeight = jobs.Sum(job => Math.Max(1, job.InputBytes));
        long finishedWeight = 0;
        long finishedBytes = 0;

        foreach (MergeJob job in jobs)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            long jobWeight = Math.Max(1, job.InputBytes);
            MergeProgress current = new(MergeStage.Inspecting, 0, 0);
            Stopwatch? writeClock = null;
            double speed = 0;

            void Report(MergeProgress update)
            {
                current = update with
                {
                    Fraction = Math.Max(current.Fraction, update.Fraction),
                    BytesWritten = Math.Max(current.BytesWritten, update.BytesWritten)
                };
                if (update.Stage == MergeStage.Writing)
                {
                    writeClock ??= Stopwatch.StartNew();
                    double seconds = writeClock.Elapsed.TotalSeconds;
                    speed = seconds >= 0.25 ? current.BytesWritten / seconds : 0;
                }

                double accounted = finishedWeight + jobWeight *
                    (update.Stage is MergeStage.Skipped or MergeStage.Failed ? 1 : current.Fraction);
                double etaSeconds = speed > 0 ? (totalWeight - accounted) / speed : 0;
                TimeSpan? eta = update.Stage == MergeStage.Writing && etaSeconds > 0
                    && etaSeconds < TimeSpan.MaxValue.TotalSeconds ? TimeSpan.FromSeconds(etaSeconds) : null;
                progress.Report(new BatchProgress(
                    job, current, accounted / totalWeight, finishedBytes + current.BytesWritten,
                    update.Stage == MergeStage.Writing ? speed : 0, batchClock.Elapsed, eta));
            }

            MergeResult result;
            try
            {
                result = await processor.ProcessAsync(job, Report, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result = new MergeResult(job, MergeStage.Cancelled);
            }

            results.Add(result);
            bool cancelled = result.Stage == MergeStage.Cancelled;
            Report(current with { Stage = result.Stage, Fraction = result.Stage == MergeStage.Completed ? 1 : current.Fraction,
                Detail = result.Detail, Issue = result.Issue });
            finishedWeight += jobWeight;
            finishedBytes += current.BytesWritten;
            if (cancelled)
            {
                break;
            }
        }

        return results.AsReadOnly();
    }
}

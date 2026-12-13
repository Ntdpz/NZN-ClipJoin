using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Threading;
using NZN.ClipJoin.Core;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.App;

public sealed record ClipJoinSettings(string? ToolsDirectory = null, bool AllowDroppingUnsupportedTracks = false,
    AppTheme Theme = AppTheme.Light)
{
    private static readonly string SettingsPath = Path.Combine(AppContext.BaseDirectory, "NZN-ClipJoin.settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static ClipJoinSettings Load()
    {
        try
        {
            return File.Exists(SettingsPath)
                ? JsonSerializer.Deserialize<ClipJoinSettings>(File.ReadAllText(SettingsPath)) ?? new()
                : new();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save()
    {
        string temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temporary, SettingsPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public FfmpegTools? FindTools() => FfmpegTools.Find(ToolsDirectory ??
        Environment.GetEnvironmentVariable("NZN_CLIPJOIN_FFMPEG_DIR"));
}

public sealed class MainViewModel : ObservableObject
{
    private const string Queued = "รอรวม";
    private IReadOnlyList<RecordingRow> _recordings = [];
    private RecordingRow? _activeRecording;
    private IReadOnlyList<string> _ignored = [];
    private string _sourceDirectory = "";
    private string _outputDirectory = "";
    private string _statusText = "";
    private string _batchDetails = "";
    private bool _isScanning;
    private bool _isMerging;
    private ClipJoinSettings _settings = ClipJoinSettings.Load();
    private FfmpegTools? _tools;
    private BatchProgress? _progress;
    private CancellationTokenSource? _cancel;
    private Task? _batchTask;
    private readonly Stopwatch _clock = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Func<string, CancellationToken, Task<bool>> _confirmTrackRemoval;

    public MainViewModel(Func<string, CancellationToken, Task<bool>> confirmTrackRemoval)
    {
        _confirmTrackRemoval = confirmTrackRemoval;
        RefreshTools();
        MergeCommand = new RelayCommand(MergeAsync, () => CanMerge);
        CancelCommand = new RelayCommand(CancelAsync, () => IsMerging && _cancel?.IsCancellationRequested == false);
        SelectAllCommand = new RelayCommand(() => SetSelection(true), () => CanEdit && Recordings.Count > 0);
        ClearSelectionCommand = new RelayCommand(() => SetSelection(false), () => CanEdit && SelectedCount > 0);
        OpenOutputCommand = new RelayCommand(OpenOutput, () => OutputDirectory.Length > 0);
        RescanCommand = new RelayCommand(() => ImportAsync(SourceDirectory), () => CanEdit && SourceDirectory.Length > 0);
        _timer.Tick += (_, _) => Notify(nameof(Elapsed));
    }

    public IReadOnlyList<RecordingRow> Recordings
    {
        get => _recordings;
        private set
        {
            foreach (RecordingRow row in _recordings)
            {
                row.PropertyChanged -= SelectionChanged;
            }

            Set(ref _recordings, value);
            foreach (RecordingRow row in _recordings)
            {
                row.PropertyChanged += SelectionChanged;
            }

            ActiveRecording = _recordings.FirstOrDefault();
            Notify(nameof(HasNoRecordings));
            Notify(nameof(HasRecordings));
            Notify(nameof(Stats));
            UpdateActions();
        }
    }

    public RecordingRow? ActiveRecording { get => _activeRecording; set => Set(ref _activeRecording, value); }
    public string SourceDirectory { get => _sourceDirectory; private set => Set(ref _sourceDirectory, value); }
    public string OutputDirectory
    {
        get => _outputDirectory;
        set
        {
            if (Set(ref _outputDirectory, value))
            {
                Notify(nameof(HasOutputFolder));
                UpdateActions();
                if (Recordings.Count > 0)
                {
                    StatusText = "";
                }
            }
        }
    }

    public ClipJoinSettings Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            RefreshTools();
            UpdateActions();
        }
    }

    public bool CanEdit => !_isScanning && !IsMerging;
    public bool IsMerging
    {
        get => _isMerging;
        private set
        {
            if (Set(ref _isMerging, value))
            {
                Notify(nameof(CanEdit));
                UpdateActions();
            }
        }
    }

    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string BatchDetails
    {
        get => _batchDetails;
        private set
        {
            if (Set(ref _batchDetails, value))
            {
                Notify(nameof(HasBatchDetails));
            }
        }
    }
    public bool HasBatchDetails => BatchDetails.Length > 0;
    public bool HasNoRecordings => Recordings.Count == 0;
    public bool HasRecordings => !HasNoRecordings;
    public bool HasIgnored => _ignored.Count > 0;
    public bool HasOutputFolder => OutputDirectory.Length > 0;
    public string IgnoredSummary => $"ไฟล์ที่ไม่รองรับ ({_ignored.Count:N0})";
    public string IgnoredNames => string.Join(Environment.NewLine, _ignored);
    public string Stats =>
        $"{Recordings.Sum(row => row.ChapterCount):N0} คลิป · {Recordings.Count:N0} รายการ · {RecordingRow.FormatBytes(Recordings.Sum(row => row.InputBytes))}";
    public int SelectedCount => Recordings.Count(row => row.IsSelected);
    public string SelectionSummary => $"เลือก {SelectedCount:N0} รายการ · {RecordingRow.FormatBytes(Recordings.Where(row => row.IsSelected).Sum(row => row.InputBytes))}";
    public string MergeLabel => SelectedCount > 0 ? $"รวม {SelectedCount:N0} รายการ" : "รวมวิดีโอ";
    public string ToolsStatus => _tools is not null ? "FFmpeg พร้อมใช้" : "ตั้งค่า FFmpeg ก่อน";
    public bool ToolsReady => _tools is not null;
    public bool CanPreview => CanEdit && ToolsReady;
    public bool HasProgress => _progress is not null;
    public bool ShowMergeBlock => CanEdit && !CanMerge;
    public bool NeedsOutputFolder => CanEdit && ToolsReady && HasRecordings && (OutputDirectory.Length == 0 || FolderConflict);
    public string MergeBlockReason => !ToolsReady ? "ตั้งค่า FFmpeg ก่อนเริ่มรวม"
        : SourceDirectory.Length == 0 ? "เลือกโฟลเดอร์ต้นทางก่อน"
        : HasNoRecordings ? "เลือกโฟลเดอร์ที่มีคลิป GoPro"
        : OutputDirectory.Length == 0 ? "เลือกโฟลเดอร์ปลายทางก่อน"
        : FolderConflict ? "ใช้โฟลเดอร์ปลายทางคนละที่กับต้นทาง"
        : SelectedCount == 0 ? "เลือกรายการที่จะรวม" : "";
    internal FfmpegTools? Tools => _tools;
    public double OverallFraction => _progress?.OverallFraction ?? 0;
    public double CurrentFraction => _progress?.Current.Fraction ?? 0;
    public string CurrentRecording => _progress is { } progress
        ? $"{progress.Job.Recording.Key.Prefix} {progress.Job.Recording.Key.RecordingId} · {StageLabel(progress.Current.Stage, progress.Current.Issue)}"
        : "ยังไม่มีงาน";
    public string Speed => _progress?.BytesPerSecond is > 0 ? $"{_progress.BytesPerSecond / 1e6:N1} MB/s" : "—";
    public string Elapsed => _clock.Elapsed.ToString(@"hh\:mm\:ss");
    public string Remaining => _progress?.Remaining?.ToString(@"hh\:mm\:ss") ?? "—";
    public string BytesWritten => RecordingRow.FormatBytes(_progress?.TotalBytesWritten ?? 0);

    public ICommand MergeCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand SelectAllCommand { get; }
    public ICommand ClearSelectionCommand { get; }
    public ICommand OpenOutputCommand { get; }
    public ICommand RescanCommand { get; }

    private bool FolderConflict => StringComparer.OrdinalIgnoreCase.Equals(
        Path.TrimEndingDirectorySeparator(SourceDirectory), Path.TrimEndingDirectorySeparator(OutputDirectory));
    private bool CanMerge => CanEdit && SelectedCount > 0 && ToolsReady && OutputDirectory.Length > 0 && !FolderConflict;

    public async Task ImportAsync(string directory)
    {
        if (!CanEdit)
        {
            return;
        }

        _isScanning = true;
        Notify(nameof(CanEdit));
        UpdateActions();
        StatusText = "กำลังอ่านคลิปจากโฟลเดอร์ต้นทาง…";
        try
        {
            var snapshot = await Task.Run(() =>
            {
                var sizes = new DirectoryInfo(directory).EnumerateFiles()
                    .ToDictionary(file => file.FullName, file => file.Length, StringComparer.Ordinal);
                GroupingResult groups = RecordingGrouper.GroupFiles(sizes.Keys);
                return (groups, rows: groups.Recordings.Select(recording => new RecordingRow(recording, sizes)).ToArray());
            });

            SourceDirectory = Path.GetFullPath(directory);
            _ignored = snapshot.groups.UnsupportedFiles.Select(path => Path.GetFileName(path)).Order().ToArray();
            Notify(nameof(HasIgnored));
            Notify(nameof(IgnoredSummary));
            Recordings = snapshot.rows;
            BatchDetails = "";
            _clock.Reset();
            UpdateProgress(null);
            StatusText = Recordings.Count == 0 ? "ไม่พบคลิป GoPro ที่รองรับในโฟลเดอร์นี้"
                : "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            StatusText = $"อ่านโฟลเดอร์ต้นทางไม่ได้ ตรวจว่าโฟลเดอร์ยังเปิดได้\n{e.Message}";
        }
        finally
        {
            _isScanning = false;
            Notify(nameof(CanEdit));
            UpdateActions();
        }
    }

    public async Task CancelAndWaitAsync()
    {
        await CancelAsync();
        if (_batchTask is { } active)
        {
            try
            {
                await active;
            }
            catch (Exception)
            {
                // MergeAsync reports the batch failure before the window closes.
            }
        }
    }

    public void ChooseOutput(string path)
    {
        if (!Directory.Exists(path))
        {
            StatusText = "เปิดโฟลเดอร์ปลายทางไม่ได้ ลองเลือกโฟลเดอร์อีกครั้ง";
            return;
        }

        OutputDirectory = Path.GetFullPath(path);
    }

    private async Task MergeAsync()
    {
        if (!CanMerge || _tools is null)
        {
            return;
        }

        var rows = Recordings.Where(row => row.IsSelected).ToDictionary(row => row.Recording.Key);
        IReadOnlyList<MergeJob> jobs = MergeJob.Plan(rows.Values.Select(row => (row.Recording, row.InputBytes)), OutputDirectory);
        bool? batchApproval = null;

        async Task<bool> ApproveForBatchAsync(string names, CancellationToken token)
        {
            batchApproval ??= await _confirmTrackRemoval(names, token).ConfigureAwait(false);
            return batchApproval.Value;
        }

        var queue = new MergeQueue(new VideoMerger(_tools, Settings.AllowDroppingUnsupportedTracks,
            approveTrackRemoval: ApproveForBatchAsync));
        using var cancellation = new CancellationTokenSource();
        _cancel = cancellation;
        IsMerging = true;
        _clock.Restart();
        _timer.Start();
        UpdateProgress(null);
        BatchDetails = "";
        foreach (RecordingRow row in rows.Values)
        {
            row.Status = Queued;
            row.Details = "";
        }

        StatusText = $"กำลังประมวลผล {jobs.Count:N0} รายการ…";
        var progress = new Progress<BatchProgress>(update =>
        {
            UpdateProgress(update);
            RecordingRow row = rows[update.Job.Recording.Key];
            row.Status = StageLabel(update.Current.Stage, update.Current.Issue);
            if (update.Current.Detail is { } detail)
            {
                row.Details = DescribeIssue(update.Current.Issue, detail);
            }
        });

        try
        {
            Task<IReadOnlyList<MergeResult>> task = Task.Run(() => queue.RunAsync(jobs, progress, cancellation.Token));
            _batchTask = task;
            IReadOnlyList<MergeResult> results = await task;
            foreach (MergeResult result in results)
            {
                RecordingRow row = rows[result.Job.Recording.Key];
                row.Details = DescribeIssue(result.Issue, result.Detail);
                row.Status = StageLabel(result.Stage, result.Issue);
            }

            int complete = results.Count(result => result.Stage == MergeStage.Completed);
            int skipped = results.Count(result => result.Stage == MergeStage.Skipped);
            int failed = results.Count(result => result.Stage == MergeStage.Failed);
            BatchDetails = string.Join(Environment.NewLine + Environment.NewLine, results.Select(result =>
                $"{Path.GetFileName(result.Job.OutputPath)} · {StageLabel(result.Stage, result.Issue)}" +
                (result.Detail is null ? "" : Environment.NewLine + DescribeIssue(result.Issue, result.Detail))));
            string summary = cancellation.IsCancellationRequested ? $"หยุดรวมแล้ว · บันทึก {complete} ไฟล์"
                : complete == 0 ? "รอบนี้ไม่มีไฟล์ใหม่" : $"บันทึกแล้ว {complete} ไฟล์";
            StatusText = $"{summary} · ข้าม {skipped} · ไม่สำเร็จ {failed}";
        }
        catch (Exception e)
        {
            StatusText = $"งานรวมวิดีโอหยุดลง\n{e.Message}";
        }
        finally
        {
            foreach (RecordingRow row in rows.Values.Where(row => row.Status == Queued))
            {
                row.Status = "ยังไม่เริ่ม";
            }

            _clock.Stop();
            _timer.Stop();
            _cancel = null;
            _batchTask = null;
            IsMerging = false;
            Notify(nameof(Elapsed));
        }
    }

    private async Task CancelAsync()
    {
        if (_cancel is { IsCancellationRequested: false } cancellation)
        {
            StatusText = "กำลังยกเลิก…";
            await cancellation.CancelAsync();
            UpdateActions();
        }
    }

    private Task SetSelection(bool value)
    {
        foreach (RecordingRow row in Recordings)
        {
            row.IsSelected = value;
        }

        return Task.CompletedTask;
    }

    private Task OpenOutput()
    {
        try
        {
            if (Directory.Exists(OutputDirectory))
            {
                Process.Start(new ProcessStartInfo(OutputDirectory) { UseShellExecute = true });
            }
            else
            {
                StatusText = "เปิดโฟลเดอร์ปลายทางไม่ได้ ลองเลือกโฟลเดอร์อีกครั้ง";
            }
        }
        catch (Exception e) when (e is Win32Exception or IOException or UnauthorizedAccessException)
        {
            StatusText = $"เปิดโฟลเดอร์ปลายทางไม่ได้\n{e.Message}";
        }

        return Task.CompletedTask;
    }

    private void RefreshTools()
    {
        _tools = _settings.FindTools();
        Notify(nameof(ToolsStatus));
        Notify(nameof(ToolsReady));
    }

    private void SelectionChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(RecordingRow.IsSelected))
        {
            UpdateActions();
        }
    }

    private void UpdateActions()
    {
        Notify(nameof(MergeLabel));
        Notify(nameof(SelectedCount));
        Notify(nameof(SelectionSummary));
        Notify(nameof(CanPreview));
        Notify(nameof(MergeBlockReason));
        Notify(nameof(ShowMergeBlock));
        Notify(nameof(NeedsOutputFolder));
        CommandManager.InvalidateRequerySuggested();
    }

    private void UpdateProgress(BatchProgress? value)
    {
        _progress = value;
        Notify(nameof(HasProgress));
        Notify(nameof(OverallFraction));
        Notify(nameof(CurrentFraction));
        Notify(nameof(CurrentRecording));
        Notify(nameof(Speed));
        Notify(nameof(Elapsed));
        Notify(nameof(Remaining));
        Notify(nameof(BytesWritten));
    }

    private static string StageLabel(MergeStage stage, MergeIssue issue = MergeIssue.None) => stage switch
    {
        MergeStage.Inspecting => "กำลังตรวจ",
        MergeStage.Writing => "กำลังรวม",
        MergeStage.Validating => "ตรวจผลลัพธ์",
        MergeStage.Completed => "บันทึกแล้ว",
        MergeStage.Skipped when issue == MergeIssue.ExistingOutput => "มีไฟล์แล้ว",
        MergeStage.Skipped => "ข้าม",
        MergeStage.Failed => "ไม่สำเร็จ",
        MergeStage.Cancelled => "ยกเลิกแล้ว",
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };

    private static string DescribeIssue(MergeIssue issue, string? details)
    {
        string summary = issue switch
        {
            MergeIssue.Chapters => "มีคลิปย่อยขาดหรือซ้ำ ตรวจรายการคลิปก่อนรวม",
            MergeIssue.SameFolder => "เลือกปลายทางคนละโฟลเดอร์กับต้นทาง",
            MergeIssue.ExistingOutput => "ไฟล์ชื่อเดียวกันมีอยู่แล้ว เลือกโฟลเดอร์อื่นถ้าต้องการไฟล์ชุดใหม่",
            MergeIssue.InsufficientSpace => "พื้นที่ปลายทางไม่พอ เพิ่มพื้นที่หรือเลือกโฟลเดอร์อื่น",
            MergeIssue.FileSizeLimit => "ไฟล์เกินขนาดที่ FAT32 รองรับ เลือกไดรฟ์แบบ NTFS หรือ exFAT",
            MergeIssue.IncompatibleStreams => "รูปแบบวิดีโอหรือเสียงของคลิปต่างกัน จึงรวมรายการนี้ไม่ได้",
            MergeIssue.TrackConsent => "ข้ามรายการนี้ตามการเลือกเก็บแทร็ก Timecode และ SOS",
            _ => ""
        };
        return summary.Length == 0 ? details ?? "" : summary + Environment.NewLine + details;
    }

    private sealed class RelayCommand(Func<Task> action, Func<bool> canExecute) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => canExecute();
        public async void Execute(object? parameter) => await action();
    }
}

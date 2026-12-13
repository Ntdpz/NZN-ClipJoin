using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using NZN.ClipJoin.Core;

namespace NZN.ClipJoin.App;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? member = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        Notify(member);
        return true;
    }

    protected void Notify([CallerMemberName] string? member = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(member));
}

public sealed class RecordingRow : ObservableObject
{
    private bool _isSelected;
    private ImageSource? _cover;
    private string _status;
    private string _details;

    public RecordingRow(RecordingGroup recording, IReadOnlyDictionary<string, long> sizes)
    {
        Recording = recording;
        ChapterSizes = recording.Chapters.Select(chapter => FormatBytes(sizes[chapter.FullPath])).ToArray();
        InputBytes = recording.Chapters.Sum(chapter => sizes[chapter.FullPath]);
        _isSelected = !recording.HasChapterIssues;
        _status = recording.HasChapterIssues ? "ตรวจคลิปย่อย" : "พร้อมรวม";
        var missing = recording.MissingChapters.Select(number => number.ToString("D2")).ToArray();
        var duplicates = recording.DuplicateChapters.Select(number => number.ToString("D2")).ToArray();
        _details = string.Join("  ", new[]
        {
            missing.Length == 0 ? "" : $"คลิปย่อยที่ขาด {string.Join(", ", missing)}",
            duplicates.Length == 0 ? "" : $"คลิปย่อยที่ซ้ำ {string.Join(", ", duplicates)}"
        }.Where(message => message.Length > 0));
    }

    public RecordingGroup Recording { get; }
    public IReadOnlyList<string> ChapterSizes { get; }
    public string Name => $"{Recording.Key.Prefix} {Recording.Key.RecordingId}";
    public int ChapterCount => Recording.Chapters.Count;
    public long InputBytes { get; }
    public string Size => FormatBytes(InputBytes);
    public bool CanSelect => !Recording.HasChapterIssues;
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value && CanSelect); }
    public ImageSource? Cover { get => _cover; set => Set(ref _cover, value); }
    public string Status { get => _status; set => Set(ref _status, value); }
    public string Details
    {
        get => _details;
        set
        {
            if (Set(ref _details, value))
            {
                Notify(nameof(HasDetails));
            }
        }
    }
    public bool HasDetails => Details.Length > 0;

    internal static string FormatBytes(long bytes) => bytes switch
    {
        >= 1_000_000_000 => $"{bytes / 1e9:N2} GB",
        >= 1_000_000 => $"{bytes / 1e6:N1} MB",
        >= 1_000 => $"{bytes / 1e3:N1} kB",
        _ => $"{bytes:N0} B"
    };
}

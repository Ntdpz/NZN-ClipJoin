using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NZN.ClipJoin.Core;
using NZN.ClipJoin.Infrastructure;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace NZN.ClipJoin.App;

public partial class RecordingPreview : UserControl
{
    private readonly RecordingGroup _recording;
    private readonly PreviewMedia? _media;
    private readonly ChapterPreview[] _items;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private CancellationTokenSource? _viewSession;
    private PreviewTimeline? _timeline;
    private Task? _loading;
    private MediaElement? _player;
    private int _playerChapter = -1;
    private TimeSpan _position;
    private bool _ready;
    private bool _playing;
    private bool _scrubbing;
    private bool _syncing;

    public RecordingPreview(RecordingRow row, FfmpegTools? tools, string? unavailableMessage = null)
    {
        _recording = row.Recording;
        _media = tools is null ? null : new PreviewMedia(tools);
        _items = _recording.Chapters.Select((chapter, i) => new ChapterPreview(chapter, row.ChapterSizes[i])).ToArray();
        InitializeComponent();
        Heading.Text = $"พรีวิว {row.Name}";
        ChapterList.ItemsSource = _items;
        ChapterList.SelectedIndex = 0;
        if (unavailableMessage is not null)
        {
            ShowPlayerMessage(unavailableMessage);
        }
        _clock.Tick += OnClockTick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_media is { } media && _viewSession is null)
        {
            _viewSession = new CancellationTokenSource();
            _loading = LoadAsync(media, _viewSession.Token);
        }
    }

    private async Task LoadAsync(PreviewMedia media, CancellationToken token)
    {
        try
        {
            PreviewTimeline timeline = await media.InspectAsync(_recording, token);
            token.ThrowIfCancellationRequested();
            _timeline = timeline;
            SeekBar.Maximum = timeline.Duration.TotalSeconds;
            SeekBar.IsEnabled = true;
            PlayButton.IsEnabled = true;
            SeekTo(timeline.Chapters[Math.Max(0, ChapterList.SelectedIndex)].Start);
            DrawCutMarks();

            for (int i = 0; i < _items.Length; i++)
            {
                PreviewChapter chapter = timeline.Chapters[i];
                _items[i].StartLabel = FormatTime(chapter.Start);
                _items[i].Thumbnail = await DecodeFrameAsync(media.ReadThumbnailAsync(chapter, token), token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
        {
            if (!token.IsCancellationRequested)
            {
                ShowPlayerMessage("อ่านคลิปสำหรับพรีวิวไม่ได้ ตรวจว่าโฟลเดอร์ต้นทางยังเปิดได้");
                PlayerMessage.ToolTip = e.Message;
            }
        }
    }

    internal static async Task<ImageSource?> DecodeFrameAsync(Task<byte[]> frame, CancellationToken token)
    {
        try
        {
            byte[] bytes = await frame.ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (bytes.Length == 0)
            {
                return null;
            }

            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is IOException or FileFormatException or NotSupportedException)
        {
            return null;
        }
    }

    private void SeekTo(TimeSpan at)
    {
        if (_timeline is not { } timeline)
        {
            return;
        }

        _position = at < TimeSpan.Zero ? TimeSpan.Zero : at > timeline.Duration ? timeline.Duration : at;
        var target = timeline.Locate(_position);
        if (_position == timeline.Duration)
        {
            SetPlaying(false);
        }
        else if (_playing)
        {
            _clock.Start();
        }

        SyncControls(target.ChapterIndex);
        if (_playerChapter != target.ChapterIndex || _player is null)
        {
            OpenChapter(target.ChapterIndex);
        }
        else if (_ready)
        {
            SetPlayerPosition(target.Offset);
        }
    }

    private void OpenChapter(int index)
    {
        ReleasePlayer();
        PreviewChapter chapter = _timeline!.Chapters[index];
        ShowPlayerMessage($"กำลังเปิด {Path.GetFileName(chapter.Chapter.FullPath)}…");
        _playerChapter = index;
        var player = new MediaElement
        {
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Close,
            ScrubbingEnabled = true,
            Stretch = Stretch.Uniform,
            Volume = 0,
            IsHitTestVisible = false
        };
        player.MediaOpened += OnMediaOpened;
        player.MediaEnded += OnMediaEnded;
        player.MediaFailed += OnMediaFailed;
        _player = player;
        PlayerSurface.Children.Insert(0, player);
        player.Source = new Uri(chapter.Chapter.FullPath, UriKind.Absolute);
        player.Play();
    }

    private void OnMediaOpened(object sender, RoutedEventArgs e)
    {
        if (sender is not MediaElement player || !ReferenceEquals(player, _player) || _timeline is null)
        {
            return;
        }

        if (!player.HasVideo)
        {
            ShowMediaFailure("Windows เปิดไฟล์ได้ แต่ไม่พบภาพวิดีโอ");
            return;
        }

        _ready = true;
        PlayerOverlay.Visibility = Visibility.Collapsed;
        SetPlayerPosition(_timeline.Locate(_position).Offset);
        SetPlaying(_playing);
    }

    private void OnMediaEnded(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(sender, _player) || _timeline is not { } timeline || !_playing)
        {
            return;
        }

        int next = _playerChapter + 1;
        if (next < timeline.Chapters.Count)
        {
            SeekTo(timeline.Chapters[next].Start);
        }
        else
        {
            SetPlaying(false);
            _position = timeline.Duration;
            SyncControls(_playerChapter);
        }
    }

    private void OnMediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        if (ReferenceEquals(sender, _player))
        {
            ShowMediaFailure(e.ErrorException.Message);
        }
    }

    private void ShowMediaFailure(string detail)
    {
        string fileName = Path.GetFileName(_timeline!.Chapters[_playerChapter].Chapter.FullPath);
        ReleasePlayer();
        SetPlaying(false);
        ShowPlayerMessage($"Windows เล่น {fileName} ไม่ได้ ตรวจว่าเปิดไฟล์ได้และติดตั้งตัวถอดรหัสวิดีโอแล้ว");
        PlayerMessage.ToolTip = detail;
    }

    private void OnPlayPause(object sender, RoutedEventArgs e)
    {
        if (_timeline is not { } timeline)
        {
            return;
        }

        bool play = !_playing;
        SetPlaying(play);
        if (play && (_position >= timeline.Duration || _player is null))
        {
            SeekTo(_position >= timeline.Duration ? TimeSpan.Zero : _position);
        }
    }

    private void OnChapterSelected(object sender, SelectionChangedEventArgs e)
    {
        int index = ChapterList.SelectedIndex;
        if (!_syncing && _timeline is { } timeline && index >= 0)
        {
            SeekTo(timeline.Chapters[index].Start);
            DrawCutMarks();
        }
        else if (index >= 0)
        {
            ChapterDisplay.Text = _items[index].Details;
        }
    }

    private void OnPlayTransition(object sender, RoutedEventArgs e)
    {
        if (_timeline is { } timeline && ChapterList.SelectedIndex > 0)
        {
            SeekTo(timeline.TransitionStart(ChapterList.SelectedIndex));
            SetPlaying(true);
        }
    }

    private void OnSeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || _timeline is null)
        {
            return;
        }

        TimeSpan seek = TimeSpan.FromSeconds(e.NewValue);
        if (_scrubbing)
        {
            UpdateTimeDisplay(seek);
        }
        else
        {
            SeekTo(seek);
        }
    }

    private void OnScrubStarted(object sender, MouseButtonEventArgs e)
    {
        _scrubbing = true;
        if (_ready)
        {
            _player?.Pause();
            _clock.Stop();
        }
    }

    private void OnScrubFinished(object sender, MouseEventArgs e)
    {
        if (_scrubbing)
        {
            _scrubbing = false;
            SeekTo(TimeSpan.FromSeconds(SeekBar.Value));
            SetPlaying(_playing);
        }
    }

    private void OnClockTick(object? sender, EventArgs e)
    {
        if (!_scrubbing && _playing && _ready && _player is { } player && _timeline is { } timeline)
        {
            PreviewChapter chapter = timeline.Chapters[_playerChapter];
            TimeSpan offset = player.Position > chapter.Duration ? chapter.Duration : player.Position;
            _position = chapter.Start + offset;
            SyncControls(_playerChapter);
        }
    }

    private void SetPlaying(bool value)
    {
        _playing = value;
        PlayButton.ToolTip = value ? "หยุดชั่วคราว" : "เล่น";
        ButtonIcon.SetGlyph(PlayButton, (Geometry)FindResource(value ? "GlyphPause" : "GlyphPlay"));
        if (_ready && _player is { } player)
        {
            player.Volume = value ? 0.75 : 0;
            if (value)
            {
                player.Play();
                _clock.Start();
            }
            else
            {
                player.Pause();
                _clock.Stop();
            }
        }
        else
        {
            _clock.Stop();
        }
    }

    private void SetPlayerPosition(TimeSpan offset)
    {
        if (_player is not { } player)
        {
            return;
        }

        if (player.NaturalDuration.HasTimeSpan && offset >= player.NaturalDuration.TimeSpan)
        {
            TimeSpan last = player.NaturalDuration.TimeSpan - TimeSpan.FromMilliseconds(50);
            offset = last > TimeSpan.Zero ? last : TimeSpan.Zero;
        }

        player.Position = offset;
    }

    private void SyncControls(int index)
    {
        _syncing = true;
        SeekBar.Value = _position.TotalSeconds;
        if (ChapterList.SelectedIndex != index)
        {
            ChapterList.SelectedIndex = index;
            ChapterList.ScrollIntoView(ChapterList.SelectedItem);
            DrawCutMarks();
        }
        _syncing = false;

        ChapterDisplay.Text = _items[index].Details;
        TransitionButton.IsEnabled = index > 0;
        UpdateTimeDisplay(_position);
    }

    private void OnCutMarksSized(object sender, SizeChangedEventArgs e) => DrawCutMarks();

    private void DrawCutMarks()
    {
        CutMarks.Children.Clear();
        if (_timeline is not { } timeline || CutMarks.ActualWidth <= 0)
        {
            return;
        }

        for (int i = 1; i < timeline.Chapters.Count; i++)
        {
            double fraction = timeline.Chapters[i].Start.TotalSeconds / timeline.Duration.TotalSeconds;
            bool selected = i == ChapterList.SelectedIndex;
            var mark = new Rectangle { Width = selected ? 3 : 2, Height = 7, RadiusX = 1, RadiusY = 1 };
            mark.SetResourceReference(Rectangle.FillProperty, selected ? "AccentBrush" : "QuietBrush");
            Canvas.SetLeft(mark, CutMarks.ActualWidth * fraction - mark.Width / 2);
            CutMarks.Children.Add(mark);
        }
    }

    private void UpdateTimeDisplay(TimeSpan position) =>
        TimeDisplay.Text = $"{FormatTime(position)} / {FormatTime(_timeline!.Duration)}";

    private static string FormatTime(TimeSpan value) =>
        value.TotalHours >= 1 ? $"{(int)value.TotalHours}:{value:mm\\:ss}" : $"{value.Minutes}:{value.Seconds:D2}";

    private void ShowPlayerMessage(string message)
    {
        PlayerMessage.Text = message;
        PlayerMessage.ToolTip = null;
        PlayerOverlay.Visibility = Visibility.Visible;
    }

    private void ReleasePlayer()
    {
        if (_player is { } player)
        {
            _player = null;
            player.MediaOpened -= OnMediaOpened;
            player.MediaEnded -= OnMediaEnded;
            player.MediaFailed -= OnMediaFailed;
            player.Close();
            PlayerSurface.Children.Remove(player);
        }

        _ready = false;
    }

    private async void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_viewSession is not { } session)
        {
            return;
        }

        Task? loading = _loading;
        _viewSession = null;
        _loading = null;
        using (session)
        {
            session.Cancel();
            ReleasePlayer();
            SetPlaying(false);
            _timeline = null;
            _scrubbing = false;
            SeekBar.IsEnabled = PlayButton.IsEnabled = TransitionButton.IsEnabled = false;
            DrawCutMarks();
            ShowPlayerMessage("กำลังเปิดพรีวิว…");
            if (loading is not null)
            {
                await loading;
            }
        }
    }

    public sealed class ChapterPreview(RecordingChapter chapter, string size) : ObservableObject
    {
        private ImageSource? _thumbnail;
        private string _startLabel = "";
        public string FileName => Path.GetFileName(chapter.FullPath);
        public string Details => $"{FileName} · {size}";
        public string StartLabel { get => _startLabel; set => Set(ref _startLabel, value); }
        public string NumberLabel => $"ตอน {chapter.Number:D2}";
        public ImageSource? Thumbnail { get => _thumbnail; set => Set(ref _thumbnail, value); }
    }
}

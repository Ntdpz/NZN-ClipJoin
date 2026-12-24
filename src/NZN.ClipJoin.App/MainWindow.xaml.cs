using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.App;

public partial class MainWindow : Window
{
    private static readonly HttpClient UpdateHttp = new();
    private bool _checkingUpdates;
    private readonly MainViewModel _model;
    private bool _closingAfterCancel;
    private CancellationTokenSource? _coverLoad;
    private RecordingRow? _viewedRecording;
    private FfmpegTools? _viewerTools;
    private string? _viewerMessage;

    public MainWindow()
    {
        InitializeComponent();
        AppVersion.Text = $"v{UpdateRunner.CurrentVersion}";
        _model = new MainViewModel(ConfirmTrackRemovalAsync);
        DataContext = _model;
        _model.PropertyChanged += OnModelChanged;
        string[] args = Environment.GetCommandLineArgs();
        if (args is [_, "--update-ready", var signal])
            ContentRendered += (_, _) => UpdateRunner.SignalReady(signal);
        if (args is [_, "--folders", var source, var output])
        {
            Loaded += async (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(source))
                {
                    await _model.ImportAsync(source);
                }
                if (!string.IsNullOrWhiteSpace(output))
                {
                    _model.ChooseOutput(output);
                }
            };
        }
    }

    static MainWindow()
    {
        UpdateHttp.DefaultRequestHeaders.UserAgent.ParseAdd($"NZN-ClipJoin/{UpdateRunner.CurrentVersion}");
        UpdateHttp.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        if (_checkingUpdates || !_model.CanEdit)
            return;

        _checkingUpdates = true;
        CheckUpdates.Content = "Checking…";
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var updates = new GitHubUpdates(UpdateHttp);
            bool installed = UpdateRunner.IsInstalled;
            ReleaseUpdate? release = await updates.CheckAsync(UpdateRunner.CurrentVersion, installed, timeout.Token);
            if (!IsLoaded)
                return;
            if (release is null)
                MessageBox.Show(this, $"ยังไม่พบรุ่นใหม่สำหรับ v{UpdateRunner.CurrentVersion}", Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            else if (_model.CanEdit && new UpdateWindow(updates, release, installed) { Owner = this }.ShowDialog() == true)
                Close();
            else if (!_model.CanEdit)
                MessageBox.Show(this, "รอให้งานปัจจุบันเสร็จแล้วตรวจอัปเดตอีกครั้ง", Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception error)
        {
            if (IsLoaded)
                MessageBox.Show(this, $"ตรวจอัปเดตไม่สำเร็จ\n\n{error.Message}", Title,
                    MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            CheckUpdates.Content = "Check for updates";
            _checkingUpdates = false;
        }
    }

    private async void OnBrowseSource(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "เลือกโฟลเดอร์ต้นทาง", InitialDirectory = _model.SourceDirectory };
        if (dialog.ShowDialog(this) == true)
        {
            await _model.ImportAsync(dialog.FolderName);
        }
    }

    private void OnBrowseOutput(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "เลือกโฟลเดอร์ปลายทาง", InitialDirectory = _model.OutputDirectory };
        if (dialog.ShowDialog(this) == true)
        {
            _model.ChooseOutput(dialog.FolderName);
        }
    }

    private async void OnFolderPathKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox field)
        {
            return;
        }

        e.Handled = true;
        string path = field.Text.Trim().Trim('"');
        if (ReferenceEquals(field, SourcePath))
        {
            await _model.ImportAsync(path);
        }
        else
        {
            _model.ChooseOutput(path);
        }
    }

    private void OnSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_model.Settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _model.Settings = dialog.Result;
            ((App)Application.Current).ApplyTheme(dialog.Result.Theme);
        }
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.ActiveRecording) or nameof(MainViewModel.CanEdit) or nameof(MainViewModel.ToolsReady))
        {
            RefreshViewer();
        }
        if (e.PropertyName is nameof(MainViewModel.Recordings) or nameof(MainViewModel.CanEdit) or nameof(MainViewModel.ToolsReady))
        {
            RefreshCovers();
        }
    }

    private void RefreshViewer()
    {
        RecordingRow? row = _model.ActiveRecording;
        FfmpegTools? tools = _model.CanPreview ? _model.Tools : null;
        string? message = _model.IsMerging ? "พรีวิวจะกลับมาเมื่อรวมเสร็จ" : !_model.ToolsReady ? "ตั้งค่า FFmpeg เพื่อพรีวิวคลิป" :
            _model.CanEdit ? null : "กำลังอ่านโฟลเดอร์ต้นทาง…";
        if (ReferenceEquals(row, _viewedRecording) && tools == _viewerTools && message == _viewerMessage)
        {
            return;
        }

        _viewedRecording = row;
        _viewerTools = tools;
        _viewerMessage = message;
        Viewer.Content = row is not null ? new RecordingPreview(row, tools, message) : null;
    }

    private async void RefreshCovers()
    {
        _coverLoad?.Cancel();
        if (!_model.CanPreview || _model.Tools is not { } tools || _model.HasNoRecordings)
        {
            return;
        }

        using var load = new CancellationTokenSource();
        _coverLoad = load;
        var media = new PreviewMedia(tools);
        try
        {
            foreach (RecordingRow row in _model.Recordings.Where(row => row.Cover is null))
            {
                row.Cover = await RecordingPreview.DecodeFrameAsync(media.ReadCoverAsync(row.Recording.Chapters[0], load.Token), load.Token);
                load.Token.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(load, _coverLoad))
            {
                _coverLoad = null;
            }
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = _model.CanEdit && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 }
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (_model.CanEdit && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths)
        {
            if (Directory.Exists(paths[0]))
            {
                await _model.ImportAsync(paths[0]);
            }
            else
            {
                MessageBox.Show(this, "ลากโฟลเดอร์ที่มีคลิป GoPro มาวาง", Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }

    private async Task<bool> ConfirmTrackRemovalAsync(string names, CancellationToken token) =>
        await Dispatcher.InvokeAsync(() =>
            new TrackApprovalWindow(names) { Owner = this }.ShowDialog() == true, DispatcherPriority.Normal, token);

    private void OnShowIgnored(object sender, RoutedEventArgs e) =>
        ShowDetails(_model.IgnoredSummary, _model.IgnoredNames);

    private void OnShowResults(object sender, RoutedEventArgs e) =>
        ShowDetails("ผลการรวม", _model.BatchDetails);

    private void ShowDetails(string heading, string details)
    {
        var panel = new DockPanel { Margin = new Thickness(24) };
        var close = new Button { ToolTip = "ปิด", Style = (Style)FindResource("IconButton"), IsCancel = true,
            Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        ButtonIcon.SetGlyph(close, (Geometry)FindResource("GlyphClose"));
        DockPanel.SetDock(close, Dock.Bottom);
        var title = new TextBlock { Text = heading, FontSize = 24, FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(title, Dock.Top);
        panel.Children.Add(title);
        panel.Children.Add(close);
        panel.Children.Add(new TextBox
        {
            Text = details, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Style = (Style)FindResource("PathField"), VerticalContentAlignment = VerticalAlignment.Top,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        });
        var window = new Window
        {
            Owner = this, Title = heading, Width = 620, Height = 405,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Style = (Style)FindResource("AppWindow"),
            Content = panel
        };
        window.ShowDialog();
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closingAfterCancel || !_model.IsMerging)
        {
            return;
        }

        e.Cancel = true;
        await _model.CancelAndWaitAsync();
        if (!_closingAfterCancel)
        {
            _closingAfterCancel = true;
            Close();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _model.PropertyChanged -= OnModelChanged;
        _coverLoad?.Cancel();
        Viewer.Content = null;
        base.OnClosed(e);
    }
}

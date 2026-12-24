using System.ComponentModel;
using System.IO;
using System.Windows;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.App;

public partial class UpdateWindow : Window
{
    private readonly GitHubUpdates _updates;
    private readonly ReleaseUpdate _release;
    private readonly bool _installed;
    private CancellationTokenSource? _download;

    internal UpdateWindow(GitHubUpdates updates, ReleaseUpdate release, bool installed)
    {
        InitializeComponent();
        _updates = updates;
        _release = release;
        _installed = installed;
        PreviousVersion.Text = $"v{UpdateRunner.CurrentVersion}";
        NewVersion.Text = $"v{release.Version}";
        Package.Text = release.AssetName;
    }

    private async void OnApply(object sender, RoutedEventArgs e)
    {
        using var download = new CancellationTokenSource(TimeSpan.FromMinutes(20));
        _download = download;
        ApplyUpdate.IsEnabled = false;
        CancelUpdate.Content = "ยกเลิก";
        Status.Text = "กำลังดาวน์โหลดและตรวจ SHA-256…";
        Status.Visibility = Visibility.Visible;
        Progress.Visibility = Visibility.Visible;
        string? work = null;
        bool started = false;
        try
        {
            if (!UpdateRunner.CanApply)
                throw new InvalidOperationException("เปิดแอปจากแพ็กเกจ Windows x64 เพื่ออัปเดต");
            work = UpdateRunner.CreateWorkDirectory();
            string package = Path.Combine(work, _release.AssetName);
            await _updates.DownloadAsync(_release, package, download.Token);
            download.Token.ThrowIfCancellationRequested();
            await UpdateRunner.StartHelperAsync(work, package, _installed, _release.Version, _release.Sha256, download.Token);
            started = true;
        }
        catch (OperationCanceledException)
        {
            Status.Text = "ยกเลิกการดาวน์โหลดหรือใช้เวลาเกินกำหนด";
        }
        catch (Exception error)
        {
            Status.Text = $"เตรียมอัปเดตไม่สำเร็จ\n{error.Message}";
        }
        finally
        {
            if (!started && work is not null)
            {
                try { Directory.Delete(work, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            _download = null;
            ApplyUpdate.IsEnabled = true;
            CancelUpdate.Content = "ปิด";
            Progress.Visibility = Visibility.Collapsed;
        }
        if (started)
            DialogResult = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_download is not null)
        {
            e.Cancel = true;
            _download.Cancel();
        }
        base.OnClosing(e);
    }
}

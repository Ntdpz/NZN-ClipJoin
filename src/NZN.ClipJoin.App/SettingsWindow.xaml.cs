using System.IO;
using System.Windows;
using Microsoft.Win32;
using NZN.ClipJoin.Infrastructure;

namespace NZN.ClipJoin.App;

public partial class SettingsWindow : Window
{
    public SettingsWindow(ClipJoinSettings settings)
    {
        InitializeComponent();
        Result = settings;
        ToolsPath.Text = settings.ToolsDirectory ?? "";
        AllowTrackRemoval.IsChecked = settings.AllowDroppingUnsupportedTracks;
        DarkTheme.IsChecked = settings.Theme == AppTheme.Dark;
        LightTheme.IsChecked = settings.Theme != AppTheme.Dark;
    }

    public ClipJoinSettings Result { get; private set; }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "เลือกโฟลเดอร์ FFmpeg และ FFprobe", InitialDirectory = ToolsPath.Text };
        if (dialog.ShowDialog(this) == true)
        {
            ToolsPath.Text = dialog.FolderName;
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        try
        {
            string directory = ToolsPath.Text.Trim();
            if (directory.Length > 0 && FfmpegTools.InDirectory(directory) is null)
            {
                ErrorText.Text = "โฟลเดอร์นี้ต้องมีทั้ง ffmpeg.exe และ ffprobe.exe";
                return;
            }

            var settings = new ClipJoinSettings(directory.Length == 0 ? null : Path.GetFullPath(directory),
                AllowTrackRemoval.IsChecked == true, DarkTheme.IsChecked == true ? AppTheme.Dark : AppTheme.Light);
            settings.Save();
            Result = settings;
            DialogResult = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ErrorText.Text = $"บันทึกการตั้งค่าไม่ได้\n{error.Message}";
        }
    }
}

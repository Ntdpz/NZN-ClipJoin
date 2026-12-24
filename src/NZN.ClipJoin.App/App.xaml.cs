using System.Windows;

namespace NZN.ClipJoin.App;

public enum AppTheme { Light, Dark }

public partial class App : Application
{
    private ResourceDictionary? _palette;

    protected override void OnStartup(StartupEventArgs e)
    {
        if (UpdateRunner.TryRun(e.Args))
        {
            Shutdown();
            return;
        }

        ApplyTheme(ClipJoinSettings.Load().Theme);
        base.OnStartup(e);
        MainWindow = new MainWindow();
        MainWindow.Show();
        _ = UpdateRunner.CleanHelperAsync();
    }

    public void ApplyTheme(AppTheme theme)
    {
        bool dark = theme == AppTheme.Dark;
        _palette ??= Resources.MergedDictionaries.Single(dictionary =>
            dictionary.Source?.OriginalString.EndsWith("Themes/Light.xaml", StringComparison.Ordinal) == true);
        _palette.Source = new Uri(
            $"/NZN-ClipJoin;component/Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative);
#pragma warning disable WPF0001 // Match the native Fluent controls and window chrome to the app palette.
        ThemeMode = dark ? System.Windows.ThemeMode.Dark : System.Windows.ThemeMode.Light;
#pragma warning restore WPF0001
    }
}

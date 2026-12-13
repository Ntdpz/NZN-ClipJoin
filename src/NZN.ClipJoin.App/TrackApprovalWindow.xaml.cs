using System.Windows;

namespace NZN.ClipJoin.App;

public partial class TrackApprovalWindow : Window
{
    public TrackApprovalWindow(string names)
    {
        InitializeComponent();
        DetectedTracks.Text = names.TrimEnd('.');
    }

    private void OnApprove(object sender, RoutedEventArgs e) => DialogResult = true;
}

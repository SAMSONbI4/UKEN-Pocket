using UkenSearch.Core;

namespace UkenSearch.App;

public partial class AboutPage : ContentPage
{
    public AboutPage()
    {
        InitializeComponent();
        VersionLabel.Text = $"Wersja {AppInfo.Current.VersionString}";
        SnapshotLabel.Text = $"Stan materiałów: {Corpus.SnapshotDate}. Prototyp; informacje mogą się zdezaktualizować.";
    }
}

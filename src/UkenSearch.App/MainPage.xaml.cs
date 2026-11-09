using UkenSearch.App.ViewModels;
using UkenSearch.App.Models;

namespace UkenSearch.App;

public partial class MainPage : ContentPage
{
    private SearchViewModel ViewModel => (SearchViewModel)BindingContext;
    public MainPage()
    {
        InitializeComponent();
        BindingContext = new SearchViewModel();
    }

    private async void OnMaterialSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Material material) return;
        try { await ((AppShell)Shell.Current).OpenMaterialAsync(material); }
        catch (Exception ex) { ViewModel.ReportNavigationError($"Nie udało się otworzyć szczegółów: {ex.Message}"); }
        finally { MaterialsView.SelectedItem = null; }
    }

    private void OnShowAllClicked(object? sender, EventArgs e)
    {
        ViewModel.ShowAllMaterials();
        if (ViewModel.Results.Count > 0)
            MaterialsView.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
    }

    private void OnAddClicked(object? sender, EventArgs e)
    {
        var material = ViewModel.AddExample();
        if (material is not null)
            MaterialsView.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
    }
}

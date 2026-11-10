using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UkenSearch.App.Models;

namespace UkenSearch.App.ViewModels;

public sealed partial class MaterialDetailsViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSourceCommand))]
    private Material? _material;

    [ObservableProperty]
    private string _error = "";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Material = query.TryGetValue("Material", out var value) ? value as Material : null;
        Error = Material is null ? "Nie przekazano materiału. Wróć do listy i spróbuj ponownie." : "";
    }

    [RelayCommand]
    private async Task BackAsync()
    {
        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception ex) { Error = $"Nie można wrócić do listy: {ex.Message}"; }
    }

    private bool CanOpenSource => Material?.HasSource == true;

    [RelayCommand(CanExecute = nameof(CanOpenSource))]
    private async Task OpenSourceAsync()
    {
        if (Material?.HasSource != true) return;
        Error = "";
        try
        {
            if (!await Browser.Default.OpenAsync(Material.SourceUrl, BrowserLaunchMode.External))
                Error = "Nie można otworzyć źródła w przeglądarce.";
        }
        catch (Exception ex) { Error = $"Nie można otworzyć źródła: {ex.Message}"; }
    }
}

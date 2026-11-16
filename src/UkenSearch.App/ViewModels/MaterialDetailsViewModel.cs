using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UkenSearch.App.Models;
using UkenSearch.App.Services;

namespace UkenSearch.App.ViewModels;

public sealed partial class MaterialDetailsViewModel : ObservableObject, IQueryAttributable
{
    private readonly MaterialDatabase _database;

    public MaterialDetailsViewModel(MaterialDatabase database) => _database = database;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSourceCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private Material? _material;

    [ObservableProperty]
    private string _error = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSourceCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    private bool _isBusy;

    private bool CanBack => !IsBusy;
    private bool CanDelete => !IsBusy && Material?.DatabaseId > 0;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Material = query.TryGetValue("Material", out var value) ? value as Material : null;
        Error = Material is null ? "Nie przekazano materiału. Wróć do listy i spróbuj ponownie." : "";
    }

    [RelayCommand(CanExecute = nameof(CanBack))]
    private async Task BackAsync()
    {
        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception ex) { Error = $"Nie można wrócić do listy: {ex.Message}"; }
    }

    private bool CanOpenSource => !IsBusy && Material?.HasSource == true;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (Material is not { DatabaseId: > 0 } material || IsBusy) return;
        IsBusy = true;
        Error = "";
        try
        {
            var confirmed = await Shell.Current.DisplayAlertAsync("Usunąć materiał?",
                $"„{material.Title}” zostanie usunięty z lokalnej listy i wyników wyszukiwania.",
                "Usuń", "Anuluj");
            if (!confirmed) return;
            await _database.DeleteAsync(material);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex) { Error = $"Nie można usunąć materiału: {ex.Message}"; }
        finally { IsBusy = false; }
    }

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

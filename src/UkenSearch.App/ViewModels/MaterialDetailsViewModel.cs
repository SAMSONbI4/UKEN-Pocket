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
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    private Material? _material;

    [ObservableProperty]
    private string _error = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSourceCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    private bool _isBusy;

    private bool CanBack => !IsBusy;
    private bool CanDelete => !IsBusy && Material?.DatabaseId > 0;
    public bool CanEdit => !IsBusy && Material is { DatabaseId: > 0 } material && !MaterialCatalog.IsIndexed(material.Id);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Material", out var value)) Material = value as Material;
        Error = Material is null ? "Nie przekazano materiału. Wróć do listy i spróbuj ponownie." : "";
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task EditAsync()
    {
        if (!CanEdit) return;
        IsBusy = true; Error = "";
        try
        {
            await Shell.Current.GoToAsync(nameof(MaterialFormPage),
                new ShellNavigationQueryParameters { ["Material"] = Material! });
        }
        catch (Exception ex) { Error = $"Nie można otworzyć formularza: {ex.Message}"; }
        finally { IsBusy = false; }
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

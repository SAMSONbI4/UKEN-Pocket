using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UkenSearch.App.Models;
using UkenSearch.Core;

namespace UkenSearch.App.ViewModels;

public sealed partial class SearchViewModel : ObservableObject
{
    private readonly SemanticSearch _search = new();
    private CancellationTokenSource? _operation;
    private readonly string _modelPath = Path.Combine(FileSystem.AppDataDirectory, "models", ModelFile.Name);
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    private string _query = "Gdzie jest biuro Instytutu Nauk Technicznych i jaki ma telefon?";
    [ObservableProperty]
    private string _status = "Baza z gotowymi wektorami jest w aplikacji. Uruchom model do obliczania wektorów pytań.";
    [ObservableProperty]
    private string _searchSummary = "";
    [ObservableProperty]
    private bool _isBusy;
    [ObservableProperty]
    private int _materialCount;
    [ObservableProperty]
    private int _scrollToStartRequest;
    private int _example;
    private readonly List<Material> _library = MaterialCatalog.CreateLibrary();
    public ObservableCollection<Material> Results { get; } = [];
    public bool CanChangeList => !IsBusy;
    private bool CanInitialize => !IsBusy && !_search.IsReady;
    private bool CanSearch => !IsBusy && _search.IsReady && !string.IsNullOrWhiteSpace(Query);
    public string KnowledgeSummary => _search.IsReady
        ? $"{_search.Documents.Count} fragmentów UKEN • materiały z {_search.SnapshotDate} • wektory przygotowane na PC. Wyniki to zapisane materiały."
        : "Gotowa baza UKEN jest dołączona do aplikacji. Urządzenie nie indeksuje materiałów; model oblicza tylko wektory pytań.";

    public SearchViewModel()
    {
        Results.CollectionChanged += (_, _) => MaterialCount = Results.Count;
        RestoreCatalog();
    }

    [RelayCommand(CanExecute = nameof(CanInitialize))]
    private Task Initialize() => RunAsync(InitializeAsync);

    [RelayCommand(CanExecute = nameof(CanInitialize))]
    private Task Import() => RunAsync(ImportAsync);

    [RelayCommand(CanExecute = nameof(CanSearch))]
    private Task Search() => RunAsync(SearchAsync);

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void Cancel() => _operation?.Cancel();

    [RelayCommand(CanExecute = nameof(CanChangeList))]
    private void Example() => Query = Examples[_example++ % Examples.Length];

    [RelayCommand(CanExecute = nameof(CanChangeList))]
    private void ShowAllMaterials()
    {
        if (IsBusy) return;
        RestoreCatalog();
        ScrollToStartRequest++;
    }

    private void RestoreCatalog()
    {
        Results.Clear();
        foreach (var material in _library) Results.Add(material);
        SearchSummary = "Wszystkie materiały. Przeglądanie nie wymaga uruchomienia modelu.";
    }

    [RelayCommand(CanExecute = nameof(CanChangeList))]
    private void AddExample()
    {
        if (IsBusy) return;
        var material = MaterialCatalog.CreateExample(_library.Count + 1);
        // Restore the complete list before Add so the new row is one collection notification.
        RestoreCatalog();
        _library.Add(material);
        Results.Insert(0, material);
        Status = "Dodano przykład lokalny. Zniknie po zamknięciu aplikacji; Gemma go nie przeszukuje.";
        ScrollToStartRequest++;
    }

    [RelayCommand]
    private async Task OpenMaterialAsync(Material? material)
    {
        if (material is null) return;
        try { await ((AppShell)Shell.Current).OpenMaterialAsync(material); }
        catch (Exception ex) { Status = $"Nie można otworzyć szczegółów: {ex.Message}"; }
    }

    private static readonly string[] Examples =
    [
        "Potrzebuję dokumentu studenckiego na smartfonie",
        "Skąd pobrać wzór pracy licencjackiej?",
        "Na jaki adres napisać w sprawie faktury?",
        "Nie mogę zapłacić całego czesnego od razu. Czy mogę podzielić płatność?",
        "Gdzie jest biuro Instytutu Nauk Technicznych i jaki ma telefon?"
    ];

    private async Task InitializeAsync(CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        await _search.InitializeAsync(_modelPath, new Progress<string>(x => Status = x), ct);
        OnPropertyChanged(nameof(KnowledgeSummary));
        Status = $"Gotowe: {_search.Documents.Count} zapisanych wektorów. Uruchomienie: {watch.Elapsed.TotalSeconds:F1} s. Bez indeksowania na urządzeniu. Możesz odłączyć internet.";
    }

    private async Task ImportAsync(CancellationToken ct)
    {
        var picked = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Wybierz embeddinggemma-2-text-270m.litertlm" });
        if (picked is null) { Status = "Nie wybrano pliku."; return; }
        ct.ThrowIfCancellationRequested();
        await using var source = await picked.OpenReadAsync();
        await ModelFile.InstallAsync(source, _modelPath, new Progress<string>(x => Status = x), ct);
        await InitializeAsync(ct);
    }

    private async Task SearchAsync(CancellationToken ct)
    {
        Results.Clear(); SearchSummary = "";
        Status = "Obliczanie embeddingu pytania i porównywanie fragmentów…";
        var result = await _search.SearchAsync(Query, ct);
        foreach (var hit in result.Hits) Results.Add(MaterialCatalog.FromFragment(hit.Fragment, hit.Similarity));
        SearchSummary = $"3 najbliższe fragmenty • {result.Elapsed.TotalMilliseconds:F0} ms • lokalnie na CPU";
        Status = "Wyszukiwanie zakończone.";
        ScrollToStartRequest++;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy) return;
        using var operation = new CancellationTokenSource();
        _operation = operation; IsBusy = true;
        try { await action(operation.Token); }
        catch (OperationCanceledException) { Status = "Anulowano. Możesz spróbować ponownie."; }
        catch (Exception ex)
        {
            Status = $"Błąd: {ex.Message}";
            try { await File.WriteAllTextAsync(Path.Combine(FileSystem.AppDataDirectory, "last-error.txt"), ex.ToString()); }
            catch { /* diagnostics must not hide the original error */ }
        }
        finally { _operation = null; IsBusy = false; }
    }
    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanChangeList));
        InitializeCommand.NotifyCanExecuteChanged(); ImportCommand.NotifyCanExecuteChanged();
        SearchCommand.NotifyCanExecuteChanged(); CancelCommand.NotifyCanExecuteChanged();
        ExampleCommand.NotifyCanExecuteChanged(); ShowAllMaterialsCommand.NotifyCanExecuteChanged();
        AddExampleCommand.NotifyCanExecuteChanged();
    }
}

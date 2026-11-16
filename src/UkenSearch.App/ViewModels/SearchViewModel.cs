using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UkenSearch.App.Models;
using UkenSearch.App.Services;
using UkenSearch.Core;

namespace UkenSearch.App.ViewModels;

public sealed partial class SearchViewModel : ObservableObject
{
    private readonly SemanticSearch _search = new();
    private readonly MaterialDatabase _database;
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
    private SearchResponse? _lastSearch;
    private bool _showingSearchResults;
    public ObservableCollection<Material> Results { get; } = [];
    public bool CanChangeList => !IsBusy;
    private bool CanInitialize => !IsBusy && !_search.IsReady;
    private bool CanSearch => !IsBusy && _search.IsReady && !string.IsNullOrWhiteSpace(Query);
    public string KnowledgeSummary => _search.IsReady
        ? $"{_search.Documents.Count} fragmentów UKEN • materiały z {_search.SnapshotDate} • wektory przygotowane na PC. Wyniki to zapisane materiały."
        : "Gotowa baza UKEN jest dołączona do aplikacji. Urządzenie nie indeksuje materiałów; model oblicza tylko wektory pytań.";

    public SearchViewModel(MaterialDatabase database)
    {
        _database = database;
        Results.CollectionChanged += (_, _) => MaterialCount = Results.Count;
    }

    [RelayCommand]
    private Task Load() => RunAsync(_ => RefreshVisibleAsync());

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
    private Task ShowAllMaterials() => RunAsync(async _ =>
    {
        await RefreshVisibleAsync(showAll: true);
        ScrollToStartRequest++;
    });

    private async Task RefreshVisibleAsync(bool showAll = false)
    {
        var materials = await _database.GetAllAsync();
        if (showAll) _showingSearchResults = false;
        var visible = _showingSearchResults && _lastSearch is not null
            ? MaterialCatalog.ActiveResults(_lastSearch.Hits, materials)
            : materials.OrderBy(x => x.HasSource).ThenByDescending(x => x.HasSource ? 0 : x.Number)
                .ThenBy(x => x.Number).ToList();
        Results.Clear();
        foreach (var material in visible) Results.Add(material);
        SearchSummary = _showingSearchResults && _lastSearch is not null
            ? $"{Results.Count} najbliższe fragmenty • {_lastSearch.Elapsed.TotalMilliseconds:F0} ms • lokalnie na CPU"
            : "Wszystkie zapisane materiały • SQLite. Przeglądanie nie wymaga modelu.";
    }

    [RelayCommand(CanExecute = nameof(CanChangeList))]
    private Task AddExample() => RunAsync(async _ =>
    {
        var material = MaterialCatalog.CreateExample(await _database.GetNextNumberAsync());
        await _database.SaveAsync(material);
        await RefreshVisibleAsync(showAll: true);
        Status = "Zapisano przykład w SQLite. Pozostanie po ponownym uruchomieniu; Gemma go nie przeszukuje.";
        ScrollToStartRequest++;
    });

    [RelayCommand(CanExecute = nameof(CanChangeList))]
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
        Status = "Obliczanie embeddingu pytania i porównywanie fragmentów…";
        // Rank the full small snapshot, then select the top three still present in SQLite.
        _lastSearch = await _search.SearchAsync(Query, ct, _search.Documents.Count);
        _showingSearchResults = true;
        await RefreshVisibleAsync();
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
        OpenMaterialCommand.NotifyCanExecuteChanged();
    }
}

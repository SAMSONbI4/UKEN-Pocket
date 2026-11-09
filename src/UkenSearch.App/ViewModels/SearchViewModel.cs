using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UkenSearch.App.Models;
using UkenSearch.Core;

namespace UkenSearch.App.ViewModels;

public sealed class SearchViewModel : INotifyPropertyChanged
{
    private readonly SemanticSearch _search = new();
    private CancellationTokenSource? _operation;
    private readonly string _modelPath = Path.Combine(FileSystem.AppDataDirectory, "models", ModelFile.Name);
    private string _query = "Gdzie jest biuro Instytutu Nauk Technicznych i jaki ma telefon?";
    private string _status = "Baza z gotowymi wektorami jest w aplikacji. Uruchom model do obliczania wektorów pytań.";
    private string _summary = "";
    private bool _busy;
    private int _example;
    private readonly List<Material> _library = MaterialCatalog.CreateLibrary();
    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<Material> Results { get; } = [];
    public string ListSummary => $"Na liście: {Results.Count} • dotknij materiału, aby otworzyć szczegóły";
    public bool CanChangeList => !IsBusy;
    public string Query { get => _query; set { _query = value; Changed(); SearchCommand.ChangeCanExecute(); } }
    public string Status { get => _status; private set { _status = value; Changed(); } }
    public string SearchSummary { get => _summary; private set { _summary = value; Changed(); } }
    public string KnowledgeSummary => _search.IsReady
        ? $"{_search.Documents.Count} fragmentów UKEN • materiały z {_search.SnapshotDate} • wektory przygotowane na PC. Wyniki to zapisane materiały."
        : "Gotowa baza UKEN jest dołączona do aplikacji. Urządzenie nie indeksuje materiałów; model oblicza tylko wektory pytań.";
    public bool IsBusy { get => _busy; private set { _busy = value; Changed(); Changed(nameof(CanChangeList)); RefreshCommands(); } }
    public Command InitializeCommand { get; }
    public Command ImportCommand { get; }
    public Command SearchCommand { get; }
    public Command CancelCommand { get; }
    public Command ExampleCommand { get; }

    public SearchViewModel()
    {
        InitializeCommand = new Command(async () => await RunAsync(InitializeAsync), () => !IsBusy && !_search.IsReady);
        ImportCommand = new Command(async () => await RunAsync(ImportAsync), () => !IsBusy && !_search.IsReady);
        SearchCommand = new Command(async () => await RunAsync(SearchAsync), () => !IsBusy && _search.IsReady && !string.IsNullOrWhiteSpace(Query));
        CancelCommand = new Command(() => _operation?.Cancel(), () => IsBusy);
        ExampleCommand = new Command(() => Query = Examples[_example++ % Examples.Length], () => !IsBusy);
        Results.CollectionChanged += (_, _) => Changed(nameof(ListSummary));
        ShowAllMaterials();
    }

    public void ShowAllMaterials()
    {
        if (IsBusy) return;
        Results.Clear();
        foreach (var material in _library) Results.Add(material);
        SearchSummary = "Wszystkie materiały. Przeglądanie nie wymaga uruchomienia modelu.";
    }

    public Material? AddExample()
    {
        if (IsBusy) return null;
        var material = MaterialCatalog.CreateExample(_library.Count + 1);
        // Restore the complete list before Add so the new row is one collection notification.
        ShowAllMaterials();
        _library.Add(material);
        Results.Insert(0, material);
        Status = "Dodano przykład lokalny. Zniknie po zamknięciu aplikacji; Gemma go nie przeszukuje.";
        return material;
    }

    public void ReportNavigationError(string message) => Status = message;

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
        Changed(nameof(KnowledgeSummary));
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
    private void RefreshCommands()
    {
        InitializeCommand.ChangeCanExecute(); ImportCommand.ChangeCanExecute();
        SearchCommand.ChangeCanExecute(); CancelCommand.ChangeCanExecute(); ExampleCommand.ChangeCanExecute();
    }
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

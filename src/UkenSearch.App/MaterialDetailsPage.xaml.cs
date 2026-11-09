using UkenSearch.Core;

namespace UkenSearch.App;

[QueryProperty(nameof(MaterialNumber), "id")]
public partial class MaterialDetailsPage : ContentPage
{
    private SourceFragment? _material;
    // Shell supplies the parameter after construction. Element already defines Id.
    public string MaterialNumber
    {
        set
        {
            _material = MaterialCatalog.Find(value);
            NumberLabel.Text = _material is null ? "Nieprawidłowy numer materiału"
                : $"Numer materiału: {MaterialCatalog.NumberFor(_material.Id)}";
            MaterialTitle.Text = _material?.Title ?? "Nie znaleziono materiału";
            MaterialText.Text = _material?.Text ?? "Wróć do wyników i wybierz materiał z bieżącej bazy.";
            SourceLabel.Text = _material?.SourceUrl ?? "";
            SourceButton.IsVisible = _material is not null;
            SnapshotLabel.Text = _material is null ? "" : $"Materiały z {Corpus.SnapshotDate}. Sprawdź aktualność u źródła.";
            ErrorLabel.Text = "";
        }
    }

    public MaterialDetailsPage() => InitializeComponent();

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (!BackButton.IsEnabled) return;
        BackButton.IsEnabled = false;
        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception ex) { ErrorLabel.Text = $"Nie udało się wrócić: {ex.Message}"; }
        finally { BackButton.IsEnabled = true; }
    }

    private async void OnSourceClicked(object? sender, EventArgs e)
    {
        if (_material is null) return;
        try { await Browser.Default.OpenAsync(_material.SourceUrl, BrowserLaunchMode.External); }
        catch (Exception ex) { ErrorLabel.Text = $"Nie udało się otworzyć źródła: {ex.Message}"; }
    }
}

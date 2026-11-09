using UkenSearch.App.Models;

namespace UkenSearch.App;

[QueryProperty(nameof(Material), "Material")]
public partial class MaterialDetailsPage : ContentPage
{
    // Shell supplies the whole selected object, including local examples.
    public Material Material
    {
        set => BindingContext = value;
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
        if (BindingContext is not Material material || !material.HasSource) return;
        try { await Browser.Default.OpenAsync(material.SourceUrl, BrowserLaunchMode.External); }
        catch (Exception ex) { ErrorLabel.Text = $"Nie udało się otworzyć źródła: {ex.Message}"; }
    }
}

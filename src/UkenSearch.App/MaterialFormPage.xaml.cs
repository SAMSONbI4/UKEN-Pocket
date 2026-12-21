using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public partial class MaterialFormPage : ContentPage
{
    public MaterialFormPage(MaterialFormViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnDisappearing()
    {
        if (BindingContext is MaterialFormViewModel form) form.LocateCommand.Cancel();
        base.OnDisappearing();
    }
}

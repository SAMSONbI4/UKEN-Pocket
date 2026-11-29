using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public partial class MaterialFormPage : ContentPage
{
    public MaterialFormPage(MaterialFormViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

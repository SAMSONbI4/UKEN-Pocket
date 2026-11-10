using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public partial class MaterialDetailsPage : ContentPage
{
    public MaterialDetailsPage(MaterialDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

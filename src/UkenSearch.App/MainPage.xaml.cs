using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public partial class MainPage : ContentPage
{
    public MainPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

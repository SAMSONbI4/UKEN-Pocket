using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public partial class MainPage : ContentPage
{
    private readonly SearchViewModel _viewModel;
    public MainPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}

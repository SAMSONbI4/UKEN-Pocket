namespace UkenSearch.App;

public partial class AppShell : Shell
{
	private bool _openingDetails;
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(MaterialDetailsPage), typeof(MaterialDetailsPage));
	}

	public async Task OpenMaterialAsync(int number)
	{
		// One guard for every result: two quick taps must not push two detail pages.
		if (_openingDetails || CurrentPage is MaterialDetailsPage) return;
		_openingDetails = true;
		try { await GoToAsync($"{nameof(MaterialDetailsPage)}?id={number}"); }
		finally { _openingDetails = false; }
	}
}

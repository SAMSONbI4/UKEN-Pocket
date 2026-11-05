using Microsoft.Extensions.DependencyInjection;

namespace UkenSearch.App;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new MainPage()) { Title = "UKEN Search — prototyp", Width = 850, Height = 850 };
	}
}

using Microsoft.Extensions.Logging;
using UkenSearch.App.ViewModels;

namespace UkenSearch.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

        builder.Services.AddSingleton(_ => new Services.MaterialDatabase(
            Path.Combine(FileSystem.AppDataDirectory, "materials.db3")));
        builder.Services.AddSingleton<SearchViewModel>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddTransient<MaterialDetailsViewModel>();
        builder.Services.AddTransient<MaterialDetailsPage>();
        builder.Services.AddTransient<MaterialFormViewModel>();
        builder.Services.AddTransient<MaterialFormPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}

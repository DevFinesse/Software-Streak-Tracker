using Microsoft.Extensions.Logging;

namespace SoftwareStreakTracker
{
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

            // Register services for dependency injection
            builder.Services.AddSingleton<DataService>();
            builder.Services.AddSingleton<SoftwareMonitoringService>();

            // Register pages
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<AddSoftwarePage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}

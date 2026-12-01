using Microsoft.Extensions.Logging;
using WeatherStation.Services;
using WeatherStation.Views;
using WeatherStation.ViewModels;
using System.Diagnostics;

namespace WeatherStation
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) => Debug.WriteLine($"Unhandled exception: {e.ExceptionObject}");

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Debug.WriteLine($"Unobserved task exception: {e.Exception}");
                e.SetObserved();
            };

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
            // Services
            builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
            builder.Services.AddSingleton<IWeatherService, WeatherService>();
            builder.Services.AddSingleton<IJsonStorageService>(_ => new JsonStorageService(FileSystem.AppDataDirectory));
            builder.Services.AddSingleton<ISettingsService, SettingsService>();
            builder.Services.AddSingleton<IUserDataService, UserDataService>();
            builder.Services.AddSingleton<IForecastCache, ForecastCache>();
            builder.Services.AddSingleton<IForecastRepository, ForecastRepository>();
            builder.Services.AddSingleton<IActivityService, ActivityService>();
            builder.Services.AddSingleton<IProfileImageService, ProfileImageService>();

            // Pages (registered so they can receive services in their constructors)
            builder.Services.AddTransient<ForecastPage>();
            builder.Services.AddTransient<ForecastViewModel>();
            builder.Services.AddTransient<LocationsPage>();
            builder.Services.AddTransient<LocationsViewModel>();
            builder.Services.AddTransient<ComparePage>();
            builder.Services.AddTransient<CompareViewModel>();
            builder.Services.AddTransient<PlannerPage>();
            builder.Services.AddTransient<PlannerViewModel>();
            builder.Services.AddTransient<ActivityEditPage>();
            builder.Services.AddTransient<ActivityEditViewModel>();
            builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<ProfileViewModel>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}

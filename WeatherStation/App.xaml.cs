using System.Diagnostics;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation
{
    public partial class App : Application
    {
        private readonly ISettingsService _settingsService;

        public App(ISettingsService settingsService)
        {
            InitializeComponent();

            _settingsService = settingsService;

            // Apply the saved theme now, and again whenever settings change.
            _settingsService.SettingsChanged += (_, _) => { _ = ApplyThemeAsync(); };
            _ = ApplyThemeAsync();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }

        private async Task ApplyThemeAsync()
        {
            try
            {
                var settings = await _settingsService.GetAsync();

                var theme = settings.Theme switch
                {
                    ThemeChoice.Light => AppTheme.Light,
                    ThemeChoice.Dark => AppTheme.Dark,
                    _ => AppTheme.Unspecified // follow the device
                };

                await MainThread.InvokeOnMainThreadAsync(() => UserAppTheme = theme);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Could not apply the theme: {ex}");
            }
        }
    }
}
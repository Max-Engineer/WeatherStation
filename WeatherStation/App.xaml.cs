using System.Diagnostics;
using WeatherStation.Helpers;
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

            // Apply the saved settings now, and again whenever they change.
            _settingsService.SettingsChanged += (_, _) => { _ = ApplySettingsAsync(); };
            _ = ApplySettingsAsync();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }

        private async Task ApplySettingsAsync()
        {
            try
            {
                var settings = await _settingsService.GetAsync();

                AnimationSettings.Enabled = settings.AnimationsEnabled;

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
                Debug.WriteLine($"Could not apply settings: {ex}");
            }
        }
    }
}
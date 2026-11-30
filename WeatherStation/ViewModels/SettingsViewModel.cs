using System.Diagnostics;
using System.Windows.Input;
using WeatherStation.Helpers;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    // Order matches the enum declarations in AppSettings.cs, so an index converts straight to its value.
    private static readonly int[] RefreshMinutes = [15, 30, 60, 120];

    private readonly ISettingsService _settingsService;

    // The shared settings object. The rest of the app reads the same instance.
    private AppSettings _settings = new();
    private bool _initialized;
    private string? _statusMessage;

    public SettingsViewModel(ISettingsService settingsService, ProfileViewModel profile)
    {
        _settingsService = settingsService;
        Profile = profile;

        DefaultLocationOptions = new List<string> { "Last viewed location" }
            .Concat(LocationCatalog.All.Select(l => l.DisplayName))
            .ToList();

        ResetCommand = new Command(async () => await ResetAsync());
    }

    // ---- Picker contents ----

    public IReadOnlyList<string> TemperatureOptions { get; } =
        ["Celsius (°C)", "Fahrenheit (°F)"];

    public IReadOnlyList<string> WindOptions { get; } =
        ["Kilometres per hour (km/h)", "Miles per hour (mph)", "Metres per second (m/s)"];

    public IReadOnlyList<string> ThemeOptions { get; } =
        ["Use system setting", "Light", "Dark"];

    public IReadOnlyList<string> DefaultLocationOptions { get; }

    public IReadOnlyList<string> RefreshOptions { get; } =
        ["Every 15 minutes", "Every 30 minutes", "Every hour", "Every 2 hours"];

    public ICommand ResetCommand { get; }

    public ProfileViewModel Profile { get; }

    // ---- Selected values ----

    public int TemperatureIndex
    {
        get => (int)_settings.TemperatureUnit;
        set
        {
            if (!CanChange(value, TemperatureOptions.Count) || value == TemperatureIndex)
            {
                return;
            }

            _settings.TemperatureUnit = (TemperatureUnit)value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TemperatureExample));
            _ = SaveAsync();
        }
    }

    public int WindIndex
    {
        get => (int)_settings.WindSpeedUnit;
        set
        {
            if (!CanChange(value, WindOptions.Count) || value == WindIndex)
            {
                return;
            }

            _settings.WindSpeedUnit = (WindSpeedUnit)value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WindExample));
            _ = SaveAsync();
        }
    }

    public int ThemeIndex
    {
        get => (int)_settings.Theme;
        set
        {
            if (!CanChange(value, ThemeOptions.Count) || value == ThemeIndex)
            {
                return;
            }

            _settings.Theme = (ThemeChoice)value;
            OnPropertyChanged();
            _ = SaveAsync();
        }
    }

    // Index 0 means "no default" (open the last viewed location); the rest follow the catalogue.
    public int DefaultLocationIndex
    {
        get
        {
            if (_settings.DefaultLocationId is null)
            {
                return 0;
            }

            var position = LocationCatalog.All
                .Select((l, i) => (l, i))
                .FirstOrDefault(x => x.l.Id == _settings.DefaultLocationId);

            return position.l is null ? 0 : position.i + 1;
        }
        set
        {
            if (!CanChange(value, DefaultLocationOptions.Count) || value == DefaultLocationIndex)
            {
                return;
            }

            _settings.DefaultLocationId = value == 0 ? null : LocationCatalog.All[value - 1].Id;
            OnPropertyChanged();
            _ = SaveAsync();
        }
    }

    public int RefreshIndex
    {
        get
        {
            // A hand-edited value (say 45) shows as the nearest option.
            var current = _settings.RefreshIntervalMinutes;
            var best = 0;
            for (var i = 1; i < RefreshMinutes.Length; i++)
            {
                if (Math.Abs(RefreshMinutes[i] - current) < Math.Abs(RefreshMinutes[best] - current))
                {
                    best = i;
                }
            }

            return best;
        }
        set
        {
            if (!CanChange(value, RefreshOptions.Count) || RefreshMinutes[value] == _settings.RefreshIntervalMinutes)
            {
                return;
            }

            _settings.RefreshIntervalMinutes = RefreshMinutes[value];
            OnPropertyChanged();
            _ = SaveAsync();
        }
    }

    public bool AnimationsEnabled
    {
        get => _settings.AnimationsEnabled;
        set
        {
            if (!_initialized || value == _settings.AnimationsEnabled)
            {
                return;
            }

            _settings.AnimationsEnabled = value;
            OnPropertyChanged();
            _ = SaveAsync();
        }
    }

    // ---- Live examples, formatted by the same code the other tabs use ----

    public string TemperatureExample =>
        $"Example: 20 °C is shown as {WeatherFormatter.Temperature(20, _settings.TemperatureUnit)}";

    public string WindExample =>
        $"Example: 36 km/h is shown as {WeatherFormatter.Wind(36, _settings.WindSpeedUnit)}";

    public string? StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    // ---- Actions ----

    // Called each time the page appears, so the pickers always show the current saved values.
    public async Task InitializeAsync()
    {
        try
        {
            _settings = await _settingsService.GetAsync();
            _initialized = true;
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not load settings: {ex}");
            StatusMessage = "Your settings could not be loaded.";
        }

        await Profile.InitializeAsync();

        OnPropertyChanged(string.Empty);
    }

    private async Task ResetAsync()
    {
        if (!_initialized || Shell.Current is null)
        {
            return;
        }

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Reset settings",
            "Return all settings to their defaults?",
            "Reset",
            "Cancel");

        if (!confirmed)
        {
            return;
        }

        _settings.TemperatureUnit = TemperatureUnit.Celsius;
        _settings.WindSpeedUnit = WindSpeedUnit.KilometresPerHour;
        _settings.Theme = ThemeChoice.System;
        _settings.DefaultLocationId = null;
        _settings.RefreshIntervalMinutes = 30;
        _settings.AnimationsEnabled = true;

        OnPropertyChanged(string.Empty);
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        try
        {
            await _settingsService.SaveAsync(); // writes settings.json and raises SettingsChanged
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not save settings: {ex}");
            StatusMessage = "Your settings could not be saved.";
        }
    }

    // Ignores the -1 a Picker can report while it is being set up, and anything before settings have loaded.
    private bool CanChange(int index, int optionCount) =>
        _initialized && index >= 0 && index < optionCount;
}
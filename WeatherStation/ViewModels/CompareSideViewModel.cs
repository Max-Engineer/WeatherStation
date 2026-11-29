using WeatherStation.Helpers;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation.ViewModels;

// Everything one side (A or B) of the compare page shows.
public class CompareSideViewModel : BaseViewModel
{
    private WeatherLocation? _location;
    private ForecastData? _forecast;
    private bool _isFromCache;
    private string? _message;
    private AppSettings _settings = new();

    // The parent view model reads this to build the summary and the day table.
    public ForecastData? Forecast => _forecast;

    public void Show(WeatherLocation location, ForecastResult result, AppSettings settings)
    {
        _location = location;
        _settings = settings;

        if (result.HasData)
        {
            _forecast = result.Data;
            _isFromCache = result.IsFromCache;
            _message = result.Message; // a warning if this is a saved copy after a failed refresh
        }
        else
        {
            _forecast = null; // never leave another city's weather on screen
            _message = result.Message ?? "No weather data is available for this location.";
        }

        OnPropertyChanged(string.Empty);
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        OnPropertyChanged(string.Empty);
    }

    public void Clear()
    {
        _location = null;
        _forecast = null;
        _message = null;
        OnPropertyChanged(string.Empty);
    }

    public bool HasData => _forecast is not null;
    public string? Message => _message;
    public bool HasMessage => !string.IsNullOrEmpty(_message);

    public string LocationName =>
        _forecast?.Location.DisplayName ?? _location?.DisplayName ?? string.Empty;

    public string TemperatureText =>
        WeatherFormatter.Temperature(_forecast?.Current?.Temperature, _settings.TemperatureUnit);

    public string FeelsLikeText =>
        $"Feels like {WeatherFormatter.Temperature(_forecast?.Current?.ApparentTemperature, _settings.TemperatureUnit)}";

    public string ConditionText =>
        WeatherCodes.Describe(_forecast?.Current?.WeatherCode ?? -1).Description;

    public string ConditionIcon =>
        WeatherCodes.Describe(_forecast?.Current?.WeatherCode ?? -1).Icon;

    public string WindText =>
        WeatherFormatter.Wind(_forecast?.Current?.WindSpeed, _settings.WindSpeedUnit);

    public string HumidityText =>
        WeatherFormatter.Percent(_forecast?.Current?.Humidity);

    public string RainNowText =>
        WeatherFormatter.Millimetres(_forecast?.Current?.Precipitation);

    public string UpdatedText
    {
        get
        {
            if (_forecast is null)
            {
                return string.Empty;
            }

            var time = _forecast.RetrievedAt.ToLocalTime();
            return _isFromCache
                ? $"Saved copy from {time:dd MMM HH:mm}"
                : $"Updated {time:HH:mm}";
        }
    }
}
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using WeatherStation.Helpers;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation.ViewModels;

public class CompareViewModel : BaseViewModel
{
    private readonly IForecastRepository _repository;
    private readonly IUserDataService _userData;
    private readonly ISettingsService _settingsService;

    private AppSettings _settings = new();
    private WeatherLocation? _locationA;
    private WeatherLocation? _locationB;
    private bool _initialized;
    private bool _suppressLoad;
    private bool _isBusy;
    private string? _statusMessage;
    private string _summaryText = string.Empty;
    private CancellationTokenSource? _loadCts;

    public CompareViewModel(
        IForecastRepository repository,
        IUserDataService userData,
        ISettingsService settingsService)
    {
        _repository = repository;
        _userData = userData;
        _settingsService = settingsService;

        RefreshCommand = new Command(async () => await LoadAsync(forceRefresh: true));
        SwapCommand = new Command(async () => await SwapAsync());

        // When settings change (Part 9), reload them and redraw with the new units.
        _settingsService.SettingsChanged += (_, _) => { _ = OnSettingsChangedAsync(); };
    }

    // ---- State the page binds to ----

    public IReadOnlyList<WeatherLocation> Locations => LocationCatalog.All;

    public CompareSideViewModel SideA { get; } = new();
    public CompareSideViewModel SideB { get; } = new();

    public ObservableCollection<CompareDayRow> DayRows { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand SwapCommand { get; }

    public WeatherLocation? LocationA
    {
        get => _locationA;
        set
        {
            if (!SetProperty(ref _locationA, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HeaderA));
            if (CanAutoLoad)
            {
                _ = LoadAsync(forceRefresh: false);
            }
        }
    }

    public WeatherLocation? LocationB
    {
        get => _locationB;
        set
        {
            if (!SetProperty(ref _locationB, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HeaderB));
            if (CanAutoLoad)
            {
                _ = LoadAsync(forceRefresh: false);
            }
        }
    }

    public string HeaderA => LocationA?.Name ?? string.Empty;
    public string HeaderB => LocationB?.Name ?? string.Empty;

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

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

    public string SummaryText
    {
        get => _summaryText;
        private set
        {
            if (SetProperty(ref _summaryText, value))
            {
                OnPropertyChanged(nameof(HasSummary));
            }
        }
    }

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);
    public bool HasSummary => !string.IsNullOrEmpty(SummaryText);
    public bool HasComparison => SideA.HasData && SideB.HasData;

    private bool CanAutoLoad =>
        _initialized && !_suppressLoad && _locationA is not null && _locationB is not null;

    // ---- Actions ----

    // Called by the page each time it appears; only the first call does any work.
    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _settings = await _settingsService.GetAsync();

        // A: the default location, else the last one viewed, else the first in the list.
        var last = await _userData.GetLastSelectedAsync();
        var a = FindInCatalog(_settings.DefaultLocationId)
                ?? FindInCatalog(last?.Id)
                ?? LocationCatalog.All[0];

        // B: the first favourite that isn't A, else the first catalogue entry that isn't A.
        var favourites = await _userData.GetFavouritesAsync();
        var b = favourites
                    .Select(f => FindInCatalog(f.Id))
                    .FirstOrDefault(l => l is not null && l.Id != a.Id)
                ?? LocationCatalog.All.First(l => l.Id != a.Id);

        // Set both without triggering two loads, then load once.
        _suppressLoad = true;
        LocationA = a;
        LocationB = b;
        _suppressLoad = false;

        await LoadAsync(forceRefresh: false);
    }

    private async Task SwapAsync()
    {
        if (_locationA is null || _locationB is null)
        {
            return;
        }

        var a = _locationA;
        var b = _locationB;

        _suppressLoad = true;
        LocationA = b;
        LocationB = a;
        _suppressLoad = false;

        await LoadAsync(forceRefresh: false);
    }

    private async Task LoadAsync(bool forceRefresh)
    {
        var a = LocationA;
        var b = LocationB;
        if (a is null || b is null)
        {
            return;
        }

        // A newer request replaces any request still running.
        _loadCts?.Cancel();

        if (a.Id == b.Id)
        {
            ClearAll();
            IsBusy = false;
            StatusMessage = "Choose two different locations to compare.";
            return;
        }

        var cts = new CancellationTokenSource();
        _loadCts = cts;

        IsBusy = true;
        StatusMessage = null;

        // Both requests run at the same time; each handles its own failure.
        var results = await Task.WhenAll(
            GetResultAsync(a, forceRefresh, cts.Token),
            GetResultAsync(b, forceRefresh, cts.Token));

        if (cts.IsCancellationRequested)
        {
            return; // the newer request owns the screen now
        }

        IsBusy = false;

        SideA.Show(a, results[0], _settings);
        SideB.Show(b, results[1], _settings);
        RebuildComparison();
    }

    private async Task<ForecastResult> GetResultAsync(
        WeatherLocation location, bool forceRefresh, CancellationToken token)
    {
        try
        {
            return await _repository.GetForecastAsync(location, forceRefresh, token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unexpected error loading forecast for compare: {ex}");
            return ForecastResult.Failed("Something went wrong while loading the weather.");
        }
    }

    private async Task OnSettingsChangedAsync()
    {
        try
        {
            _settings = await _settingsService.GetAsync();
            SideA.UpdateSettings(_settings);
            SideB.UpdateSettings(_settings);
            RebuildComparison();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not apply changed settings: {ex}");
        }
    }

    private void ClearAll()
    {
        SideA.Clear();
        SideB.Clear();
        RebuildComparison();
    }

    // ---- Building the comparison ----

    private void RebuildComparison()
    {
        DayRows.Clear();
        SummaryText = string.Empty;

        if (SideA.Forecast is { } a && SideB.Forecast is { } b)
        {
            SummaryText = BuildSummary(a, b);

            var daysA = a.Days.ToList();
            var daysB = b.Days.ToList();
            var count = Math.Min(daysA.Count, daysB.Count);

            for (var i = 0; i < count; i++)
            {
                DayRows.Add(BuildDayRow(i, daysA[i], daysB[i]));
            }
        }

        OnPropertyChanged(nameof(HasComparison));
    }

    // Rows are matched by forecast day number, so "Today" means today in each location.
    private CompareDayRow BuildDayRow(int index, DailyForecast a, DailyForecast b)
    {
        var infoA = WeatherCodes.Describe(a.WeatherCode);
        var infoB = WeatherCodes.Describe(b.WeatherCode);

        return new CompareDayRow
        {
            DayLabel = index == 0 ? "Today" : index == 1 ? "Tomorrow" : a.Date.ToString("ddd"),
            DateLabel = a.Date.ToString("dd MMM"),

            IconA = infoA.Icon,
            DescriptionA = infoA.Description,
            TempsA = FormatTemps(a),
            RainA = $"Rain {WeatherFormatter.Percent(a.PrecipitationChance)}",

            IconB = infoB.Icon,
            DescriptionB = infoB.Description,
            TempsB = FormatTemps(b),
            RainB = $"Rain {WeatherFormatter.Percent(b.PrecipitationChance)}"
        };
    }

    private string FormatTemps(DailyForecast day) =>
        $"{WeatherFormatter.Temperature(day.TempMax, _settings.TemperatureUnit)} / " +
        $"{WeatherFormatter.Temperature(day.TempMin, _settings.TemperatureUnit)}";

    // Compares the raw values, so the result is the same whatever units the user has chosen.
    private static string BuildSummary(ForecastData a, ForecastData b)
    {
        var na = a.Location.Name;
        var nb = b.Location.Name;
        var ca = a.Current;
        var cb = b.Current;

        if (ca is null || cb is null)
        {
            return string.Empty;
        }

        var lines = new List<string>();

        if (ca.Temperature is { } ta && cb.Temperature is { } tb)
        {
            lines.Add(Math.Abs(ta - tb) < 0.5
                ? $"{na} and {nb} have about the same temperature right now."
                : ta > tb
                    ? $"{na} is warmer than {nb} right now."
                    : $"{nb} is warmer than {na} right now.");
        }

        if (ca.WindSpeed is { } wa && cb.WindSpeed is { } wb)
        {
            lines.Add(Math.Abs(wa - wb) < 1
                ? "The wind is similar in both places."
                : wa > wb
                    ? $"{na} is windier."
                    : $"{nb} is windier.");
        }

        if (ca.Precipitation is { } pa && cb.Precipitation is { } pb)
        {
            if (pa <= 0 && pb <= 0)
            {
                lines.Add("No rain in either place right now.");
            }
            else if (Math.Abs(pa - pb) < 0.05)
            {
                lines.Add("Both places have similar rain right now.");
            }
            else
            {
                lines.Add(pa > pb
                    ? $"{na} has more rain right now."
                    : $"{nb} has more rain right now.");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static WeatherLocation? FindInCatalog(string? id) =>
        id is null ? null : LocationCatalog.All.FirstOrDefault(l => l.Id == id);
}
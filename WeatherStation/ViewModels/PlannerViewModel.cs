using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using WeatherStation.Helpers;
using WeatherStation.Models;
using WeatherStation.Services;
using WeatherStation.Views;

namespace WeatherStation.ViewModels;

public class PlannerViewModel : BaseViewModel
{
    private readonly IActivityService _activityService;
    private readonly IForecastRepository _repository;
    private readonly ISettingsService _settingsService;

    private AppSettings _settings = new();
    private List<PlannedActivity> _activities = new();

    // Forecast per location Id. A missing key means "still loading";
    // a null value means the forecast could not be loaded.
    private readonly Dictionary<string, ForecastData?> _forecasts = new();

    private int _pendingLoads;
    private string? _statusMessage;

    public PlannerViewModel(
        IActivityService activityService,
        IForecastRepository repository,
        ISettingsService settingsService)
    {
        _activityService = activityService;
        _repository = repository;
        _settingsService = settingsService;

        AddCommand = new Command(async () => await OpenEditorAsync(null));
        RefreshCommand = new Command(async () => await LoadAsync(forceRefresh: true));

        ToggleCompleteCommand = new Command<PlannedActivity>(async a => await ToggleCompleteAsync(a));
        EditCommand = new Command<PlannedActivity>(async a => await OpenEditorAsync(a));
        DeleteCommand = new Command<PlannedActivity>(async a => await DeleteAsync(a));

        // When settings change (Part 9), reload them and redraw with the new units.
        _settingsService.SettingsChanged += (_, _) => { _ = OnSettingsChangedAsync(); };
    }

    // ---- State the page binds to ----

    public ObservableCollection<ActivityItem> UpcomingItems { get; } = new();
    public ObservableCollection<ActivityItem> CompletedItems { get; } = new();

    public ICommand AddCommand { get; }
    public ICommand RefreshCommand { get; }

    private ICommand ToggleCompleteCommand { get; }
    private ICommand EditCommand { get; }
    private ICommand DeleteCommand { get; }

    public bool IsBusy => _pendingLoads > 0;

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
    public bool HasUpcoming => UpcomingItems.Count > 0;
    public bool HasCompleted => CompletedItems.Count > 0;
    public bool ShowEmptyState => _activities.Count == 0;

    // ---- Loading ----

    // Called each time the page appears, so changes made on the edit page show up straight away.
    public async Task LoadAsync(bool forceRefresh = false)
    {
        try
        {
            _settings = await _settingsService.GetAsync();
            _activities = (await _activityService.GetAllAsync()).ToList();
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not load activities: {ex}");
            StatusMessage = "Your activities could not be loaded.";
        }

        Rebuild();
        await LoadForecastsAsync(forceRefresh);
    }

    private async Task LoadForecastsAsync(bool forceAll)
    {
        // Only upcoming activities need a forecast, and each location is fetched once.
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var needed = _activities
            .Where(a => !a.IsCompleted && a.Date >= yesterday)
            .Select(a => a.Location)
            .DistinctBy(l => l.Id)
            .ToList();

        var toFetch = forceAll
            ? needed
            : needed.Where(l => !_forecasts.ContainsKey(l.Id)).ToList();

        if (toFetch.Count == 0)
        {
            return;
        }

        _pendingLoads++;
        OnPropertyChanged(nameof(IsBusy));

        try
        {
            var results = await Task.WhenAll(toFetch.Select(FetchAsync));
            foreach (var (id, data) in results)
            {
                _forecasts[id] = data;
            }
        }
        finally
        {
            _pendingLoads--;
            OnPropertyChanged(nameof(IsBusy));
        }

        Rebuild();
    }

    private async Task<(string Id, ForecastData? Data)> FetchAsync(WeatherLocation location)
    {
        try
        {
            var result = await _repository.GetForecastAsync(location, false, CancellationToken.None);
            return (location.Id, result.HasData ? result.Data : null);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not load forecast for planner: {ex}");
            return (location.Id, null);
        }
    }

    private async Task OnSettingsChangedAsync()
    {
        try
        {
            _settings = await _settingsService.GetAsync();
            Rebuild();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not apply changed settings: {ex}");
        }
    }

    // ---- Actions ----

    private static async Task OpenEditorAsync(PlannedActivity? activity)
    {
        if (Shell.Current is null)
        {
            return;
        }

        try
        {
            if (activity is null)
            {
                await Shell.Current.GoToAsync(nameof(ActivityEditPage));
            }
            else
            {
                var parameters = new ShellNavigationQueryParameters { { "activity", activity } };
                await Shell.Current.GoToAsync(nameof(ActivityEditPage), parameters);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not open the activity editor: {ex}");
        }
    }

    private async Task ToggleCompleteAsync(PlannedActivity? activity)
    {
        if (activity is null)
        {
            return;
        }

        activity.IsCompleted = !activity.IsCompleted;

        try
        {
            await _activityService.SaveAsync(activity);
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not save activity: {ex}");
            activity.IsCompleted = !activity.IsCompleted; // undo, so the screen matches the file
            StatusMessage = "Your change could not be saved.";
        }

        Rebuild();
        await LoadForecastsAsync(forceAll: false); // an activity moved back to upcoming may need its forecast
    }

    private async Task DeleteAsync(PlannedActivity? activity)
    {
        if (activity is null || Shell.Current is null)
        {
            return;
        }

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Delete activity",
            $"Delete \"{activity.Title}\"?",
            "Delete",
            "Cancel");

        if (!confirmed)
        {
            return;
        }

        try
        {
            await _activityService.DeleteAsync(activity.Id);
            _activities.RemoveAll(a => a.Id == activity.Id);
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not delete activity: {ex}");
            StatusMessage = "The activity could not be deleted.";
        }

        Rebuild();
    }

    // ---- Building the cards ----

    private void Rebuild()
    {
        UpcomingItems.Clear();
        foreach (var activity in _activities
                     .Where(a => !a.IsCompleted)
                     .OrderBy(a => a.Date)
                     .ThenBy(a => a.Title))
        {
            UpcomingItems.Add(BuildItem(activity));
        }

        CompletedItems.Clear();
        foreach (var activity in _activities
                     .Where(a => a.IsCompleted)
                     .OrderByDescending(a => a.Date)
                     .ThenBy(a => a.Title))
        {
            CompletedItems.Add(BuildItem(activity));
        }

        OnPropertyChanged(nameof(HasUpcoming));
        OnPropertyChanged(nameof(HasCompleted));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private ActivityItem BuildItem(PlannedActivity activity)
    {
        var kind = activity.IsOutdoor ? "Outdoor" : "Indoor";
        var whenWhere = $"{activity.Date:ddd dd MMM yyyy} · {activity.Location.DisplayName} · {kind}";

        // Completed activities don't need a forecast.
        if (activity.IsCompleted)
        {
            return CreateItem(activity, whenWhere);
        }

        var deviceToday = DateOnly.FromDateTime(DateTime.Today);

        if (!_forecasts.TryGetValue(activity.Location.Id, out var forecast))
        {
            return activity.Date < deviceToday
                ? CreateItem(activity, whenWhere, Info("This date has passed. Mark it as done, or edit the date."))
                : CreateItem(activity, whenWhere, Info("Loading forecast…"));
        }

        if (forecast is null)
        {
            return CreateItem(activity, whenWhere,
                Info("Forecast unavailable. Check your connection, then refresh."));
        }

        // "Today" means today in the activity's location, not on this device.
        var locationToday = forecast.Current is null
            ? deviceToday
            : DateOnly.FromDateTime(forecast.Current.Time);

        if (activity.Date < locationToday)
        {
            return CreateItem(activity, whenWhere,
                Info("This date has passed. Mark it as done, or edit the date."));
        }

        var days = forecast.Days.ToList();
        var day = days.FirstOrDefault(d => d.Date == activity.Date);

        if (day is null)
        {
            var message = days.Count == 0
                ? "No forecast is available for this date."
                : $"No forecast yet for this date. Forecasts cover up to {days.Max(d => d.Date):dd MMM}.";
            return CreateItem(activity, whenWhere, Info(message));
        }

        var weather = WeatherCodes.Describe(day.WeatherCode);
        var high = WeatherFormatter.Temperature(day.TempMax, _settings.TemperatureUnit);
        var low = WeatherFormatter.Temperature(day.TempMin, _settings.TemperatureUnit);
        var rain = WeatherFormatter.Percent(day.PrecipitationChance);
        var wind = WeatherFormatter.Wind(day.WindSpeedMax, _settings.WindSpeedUnit);

        var advice = activity.IsOutdoor
            ? ActivityAdvisor.Evaluate(day, _settings)
            : Info("Indoor activity, so the forecast is just for reference.");

        return CreateItem(
            activity,
            whenWhere,
            advice,
            forecastIcon: weather.Icon,
            forecastDescription: weather.Description,
            forecastText: $"{weather.Description} · {high} / {low} · Rain {rain} · Wind {wind}");
    }

    private ActivityItem CreateItem(
        PlannedActivity activity,
        string whenWhere,
        ActivityAdvice? advice = null,
        string? forecastIcon = null,
        string forecastDescription = "",
        string forecastText = "")
    {
        var (background, foreground) = advice is null
            ? (Colors.Transparent, Colors.Black)
            : AdviceColours(advice.Level);

        return new ActivityItem
        {
            Activity = activity,
            WhenWhereText = whenWhere,

            HasForecast = forecastIcon is not null,
            ForecastIcon = forecastIcon ?? string.Empty,
            ForecastDescription = forecastDescription,
            ForecastText = forecastText,

            HasAdvice = advice is not null,
            AdviceText = advice?.Message ?? string.Empty,
            AdviceBackground = background,
            AdviceForeground = foreground,

            ToggleCompleteCommand = ToggleCompleteCommand,
            EditCommand = EditCommand,
            DeleteCommand = DeleteCommand
        };
    }

    private static ActivityAdvice Info(string message) => new(AdviceLevel.Info, message);

    private static (Color Background, Color Foreground) AdviceColours(AdviceLevel level) => level switch
    {
        AdviceLevel.Good => (Color.FromArgb("#DCFCE7"), Color.FromArgb("#166534")),
        AdviceLevel.Caution => (Color.FromArgb("#FEF3C7"), Color.FromArgb("#92400E")),
        AdviceLevel.Poor => (Color.FromArgb("#FEE2E2"), Color.FromArgb("#991B1B")),
        _ => (Color.FromArgb("#E2E8F0"), Color.FromArgb("#334155"))
    };
}
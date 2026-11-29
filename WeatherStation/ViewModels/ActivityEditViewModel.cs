using System.Diagnostics;
using System.Windows.Input;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation.ViewModels;

public class ActivityEditViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IActivityService _activityService;
    private readonly IUserDataService _userData;

    private PlannedActivity? _editing;
    private bool _initialized;
    private bool _isSaving;

    private string _title = string.Empty;
    private string _notes = string.Empty;
    private DateTime _date = DateTime.Today;
    private WeatherLocation? _selectedLocation;
    private bool _isOutdoor = true;
    private string? _statusMessage;

    public ActivityEditViewModel(IActivityService activityService, IUserDataService userData)
    {
        _activityService = activityService;
        _userData = userData;

        SaveCommand = new Command(async () => await SaveAsync());
        CancelCommand = new Command(async () => await CloseAsync());
    }

    // ---- State the page binds to ----

    public IReadOnlyList<WeatherLocation> Locations => LocationCatalog.All;

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    public string PageTitle => _editing is null ? "New activity" : "Edit activity";

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value ?? string.Empty);
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value ?? string.Empty);
    }

    public DateTime Date
    {
        get => _date;
        set => SetProperty(ref _date, value);
    }

    public WeatherLocation? SelectedLocation
    {
        get => _selectedLocation;
        set => SetProperty(ref _selectedLocation, value);
    }

    public bool IsOutdoor
    {
        get => _isOutdoor;
        set => SetProperty(ref _isOutdoor, value);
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

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    // ---- Setup ----

    // Shell calls this when the planner navigates here with an "activity" parameter (edit mode).
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("activity", out var value) || value is not PlannedActivity activity)
        {
            return;
        }

        _editing = activity;
        _initialized = true;

        Title = activity.Title;
        Notes = activity.Notes;
        Date = activity.Date.ToDateTime(TimeOnly.MinValue);
        IsOutdoor = activity.IsOutdoor;

        // Use the catalogue instance so the Picker can match it.
        SelectedLocation = LocationCatalog.All.FirstOrDefault(l => l.Id == activity.Location.Id)
                           ?? activity.Location;

        OnPropertyChanged(nameof(PageTitle));
    }

    // Called by the page each time it appears; only a new activity needs defaults.
    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        try
        {
            var last = await _userData.GetLastSelectedAsync();
            SelectedLocation = LocationCatalog.All.FirstOrDefault(l => l.Id == last?.Id)
                               ?? LocationCatalog.All[0];
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not read the last location: {ex}");
            SelectedLocation = LocationCatalog.All[0];
        }
    }

    // ---- Actions ----

    private async Task SaveAsync()
    {
        if (_isSaving)
        {
            return;
        }

        var title = Title.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Please give the activity a name.";
            return;
        }

        if (SelectedLocation is null)
        {
            StatusMessage = "Please choose a location.";
            return;
        }

        _isSaving = true;
        try
        {
            var activity = new PlannedActivity
            {
                Id = _editing?.Id ?? Guid.NewGuid(),
                Title = title,
                Notes = Notes.Trim(),
                Date = DateOnly.FromDateTime(Date),
                Location = SelectedLocation,
                IsOutdoor = IsOutdoor,
                IsCompleted = _editing?.IsCompleted ?? false
            };

            await _activityService.SaveAsync(activity);
            await CloseAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not save activity: {ex}");
            StatusMessage = "The activity could not be saved. Please try again.";
        }
        finally
        {
            _isSaving = false;
        }
    }

    private static async Task CloseAsync()
    {
        if (Shell.Current is not null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
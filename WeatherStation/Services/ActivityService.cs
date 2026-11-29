using WeatherStation.Models;

namespace WeatherStation.Services;

public interface IActivityService
{
    Task<IReadOnlyList<PlannedActivity>> GetAllAsync();

    // Adds a new activity, or replaces the one with the same Id.
    Task SaveAsync(PlannedActivity activity);

    Task DeleteAsync(Guid id);
}

public class ActivityService : IActivityService
{
    private const string FileName = "planner.json";

    private readonly IJsonStorageService _storage;
    private Task<PlannerData>? _loadTask;

    public ActivityService(IJsonStorageService storage)
    {
        _storage = storage;
    }

    public async Task<IReadOnlyList<PlannedActivity>> GetAllAsync()
    {
        var data = await GetDataAsync();
        return data.Activities.ToList();
    }

    public async Task SaveAsync(PlannedActivity activity)
    {
        var data = await GetDataAsync();
        var index = data.Activities.FindIndex(a => a.Id == activity.Id);

        if (index >= 0)
        {
            data.Activities[index] = activity;
        }
        else
        {
            data.Activities.Add(activity);
        }

        await _storage.SaveAsync(FileName, data);
    }

    public async Task DeleteAsync(Guid id)
    {
        var data = await GetDataAsync();
        data.Activities.RemoveAll(a => a.Id == id);
        await _storage.SaveAsync(FileName, data);
    }

    private Task<PlannerData> GetDataAsync() => _loadTask ??= LoadAsync();

    private async Task<PlannerData> LoadAsync()
    {
        var data = await _storage.LoadAsync<PlannerData>(FileName);

        // Repair anything a damaged or hand-edited file might have left behind.
        data.Activities ??= new();
        data.Activities.RemoveAll(a =>
            a is null || a.Location is null || string.IsNullOrWhiteSpace(a.Title));

        return data;
    }
}
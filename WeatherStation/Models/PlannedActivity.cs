namespace WeatherStation.Models;

public class PlannedActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public WeatherLocation Location { get; set; } = new();

    // Indoor activities are not flagged for bad weather.
    public bool IsOutdoor { get; set; } = true;
    public bool IsCompleted { get; set; }
}
namespace WeatherStation.ViewModels;

// One row of the 7-day comparison table: the same forecast day for both locations.
public class CompareDayRow
{
    public string DayLabel { get; init; } = string.Empty;
    public string DateLabel { get; init; } = string.Empty;

    public string IconA { get; init; } = string.Empty;
    public string DescriptionA { get; init; } = string.Empty;
    public string TempsA { get; init; } = string.Empty;
    public string RainA { get; init; } = string.Empty;

    public string IconB { get; init; } = string.Empty;
    public string DescriptionB { get; init; } = string.Empty;
    public string TempsB { get; init; } = string.Empty;
    public string RainB { get; init; } = string.Empty;
}
using System.Windows.Input;
using WeatherStation.Models;

namespace WeatherStation.ViewModels;

public class ActivityItem
{
    public required PlannedActivity Activity { get; init; }

    public string Title => Activity.Title;
    public string WhenWhereText { get; init; } = string.Empty;

    public bool HasNotes => !string.IsNullOrWhiteSpace(Activity.Notes);
    public string NotesText => Activity.Notes;

    public string CompleteText => Activity.IsCompleted ? "Undo" : "Done";
    public TextDecorations TitleDecorations =>
        Activity.IsCompleted ? TextDecorations.Strikethrough : TextDecorations.None;
    public double CardOpacity => Activity.IsCompleted ? 0.65 : 1.0;

    public bool HasForecast { get; init; }
    public string ForecastIcon { get; init; } = string.Empty;
    public string ForecastDescription { get; init; } = string.Empty;
    public string ForecastText { get; init; } = string.Empty;

    public bool HasAdvice { get; init; }
    public string AdviceText { get; init; } = string.Empty;
    public Color AdviceBackground { get; init; } = Colors.Transparent;
    public Color AdviceForeground { get; init; } = Colors.Black;

    public ICommand ToggleCompleteCommand { get; init; } = default!;
    public ICommand EditCommand { get; init; } = default!;
    public ICommand DeleteCommand { get; init; } = default!;
}
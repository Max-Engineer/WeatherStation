namespace WeatherStation.Models;

// The shape of planner.json.
public class PlannerData
{
    public List<PlannedActivity> Activities { get; set; } = new();
}
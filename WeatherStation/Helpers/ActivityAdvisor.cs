using WeatherStation.Models;

namespace WeatherStation.Helpers;

public enum AdviceLevel
{
    Info,
    Good,
    Caution,
    Poor
}

public record ActivityAdvice(AdviceLevel Level, string Message);

public static class ActivityAdvisor
{
    // Thresholds, using the raw API values (wind in km/h, rain as a percentage chance).
    private const double RainLikely = 60;
    private const double RainPossible = 30;
    private const double WindStrong = 45;
    private const double WindBreezy = 30;
    private const int ThunderstormCode = 95;

    public static ActivityAdvice Evaluate(DailyForecast day, AppSettings settings)
    {
        var issues = new List<string>();
        var severe = false;
        var mild = false;

        if (day.WeatherCode >= ThunderstormCode)
        {
            issues.Add("thunderstorms forecast");
            severe = true;
        }

        if (day.PrecipitationChance is { } rain)
        {
            var text = WeatherFormatter.Percent(day.PrecipitationChance);
            if (rain >= RainLikely)
            {
                issues.Add($"rain likely ({text})");
                severe = true;
            }
            else if (rain >= RainPossible)
            {
                issues.Add($"chance of showers ({text})");
                mild = true;
            }
        }

        if (day.WindSpeedMax is { } wind)
        {
            var text = WeatherFormatter.Wind(day.WindSpeedMax, settings.WindSpeedUnit);
            if (wind >= WindStrong)
            {
                issues.Add($"strong wind ({text})");
                severe = true;
            }
            else if (wind >= WindBreezy)
            {
                issues.Add($"breezy ({text})");
                mild = true;
            }
        }

        if (severe)
        {
            return new ActivityAdvice(AdviceLevel.Poor, $"Not ideal: {string.Join(", ", issues)}.");
        }

        if (mild)
        {
            return new ActivityAdvice(AdviceLevel.Caution, $"Keep an eye on it: {string.Join(", ", issues)}.");
        }

        return new ActivityAdvice(AdviceLevel.Good, "Looks like good weather for this.");
    }
}
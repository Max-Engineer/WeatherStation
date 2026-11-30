namespace WeatherStation.Helpers;

// Holds the "animations on/off" choice so the FadeInBehavior can check it.
// App.xaml.cs keeps it in step with the saved settings.
public static class AnimationSettings
{
    public static bool Enabled { get; set; } = true;
}
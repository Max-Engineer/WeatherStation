using System.Diagnostics;

namespace WeatherStation.Helpers;

public static class SafeExecute
{
    // Runs page start-up work from an async void method like OnAppearing,
    // where an uncaught exception would close the app.
    public static async Task RunAsync(Func<Task> action, string context)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            // Navigating away mid-load is normal.
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"{context} failed: {ex}");
        }
    }
}
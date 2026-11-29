using WeatherStation.Views;

namespace WeatherStation
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Pages that are opened by name rather than shown as a tab.
            Routing.RegisterRoute(nameof(ActivityEditPage), typeof(ActivityEditPage));
        }
    }
}

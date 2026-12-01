using System.Diagnostics;
using WeatherStation.Helpers;
using WeatherStation.ViewModels;

namespace WeatherStation.Views;

public partial class PlannerPage : ContentPage
{
    private readonly PlannerViewModel _viewModel;

    public PlannerPage(PlannerViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeExecute.RunAsync(() => _viewModel.LoadAsync(), nameof(PlannerPage));
    }

    private async void OnCreditTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            await Launcher.Default.OpenAsync(new Uri("https://open-meteo.com/"));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not open link: {ex.Message}");
        }
    }
}
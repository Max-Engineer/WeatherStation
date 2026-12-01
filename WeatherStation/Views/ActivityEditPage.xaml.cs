using WeatherStation.Helpers;
using WeatherStation.ViewModels;

namespace WeatherStation.Views;

public partial class ActivityEditPage : ContentPage
{
    private readonly ActivityEditViewModel _viewModel;

    public ActivityEditPage(ActivityEditViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SafeExecute.RunAsync(() => _viewModel.InitializeAsync(), nameof(ActivityEditPage));
    }
}
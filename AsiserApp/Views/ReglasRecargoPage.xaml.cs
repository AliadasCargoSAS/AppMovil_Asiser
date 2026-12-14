using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class ReglasRecargoPage : ContentPage
{
    private readonly ReglasRecargoViewModel _viewModel;

    public ReglasRecargoPage(ReglasRecargoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarCommand.ExecuteAsync(null);
    }
}

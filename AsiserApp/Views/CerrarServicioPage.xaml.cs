using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class CerrarServicioPage : ContentPage
{
    private readonly CerrarServicioViewModel _viewModel;

    public CerrarServicioPage(CerrarServicioViewModel viewModel)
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

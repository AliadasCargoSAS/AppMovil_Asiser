using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class ServicioDetallePage : ContentPage
{
    private readonly ServicioDetalleViewModel _viewModel;

    public ServicioDetallePage(ServicioDetalleViewModel viewModel)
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

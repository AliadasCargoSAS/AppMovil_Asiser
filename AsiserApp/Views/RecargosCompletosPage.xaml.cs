using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class RecargosCompletosPage : ContentPage
{
    private readonly RecargosCompletosViewModel _viewModel;
    private bool _cargado;

    public RecargosCompletosPage(RecargosCompletosViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Carga una vez al entrar; al volver de un servicio se conserva el periodo y los filtros.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_cargado) return;
        _cargado = true;
        await _viewModel.CargarCommand.ExecuteAsync(null);
    }
}

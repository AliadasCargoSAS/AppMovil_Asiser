using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class UsuarioEditarPage : ContentPage
{
    private readonly UsuarioEditarViewModel _viewModel;

    public UsuarioEditarPage(UsuarioEditarViewModel viewModel)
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

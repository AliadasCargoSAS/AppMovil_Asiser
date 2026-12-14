using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class AvisosPage : ContentPage
{
    private readonly AvisosViewModel _viewModel;

    public AvisosPage(AvisosViewModel viewModel)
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

using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class PrincipalPage : ContentPage
{
    private readonly PrincipalViewModel _viewModel;

    public PrincipalPage(PrincipalViewModel viewModel)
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

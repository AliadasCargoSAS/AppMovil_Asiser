using AsiserApp.ViewModels;

namespace AsiserApp.Views;

public partial class InformesPage : ContentPage
{
    public InformesPage(InformesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

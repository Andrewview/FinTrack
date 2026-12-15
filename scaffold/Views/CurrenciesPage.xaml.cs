using FinTrack.ViewModels;

namespace FinTrack.Views;

public partial class CurrenciesPage : ContentPage
{
    private readonly CurrenciesViewModel _viewModel;

    public CurrenciesPage(CurrenciesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}

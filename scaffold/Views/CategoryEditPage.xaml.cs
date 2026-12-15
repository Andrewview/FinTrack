using FinTrack.ViewModels;

namespace FinTrack.Views;

public partial class CategoryEditPage : ContentPage
{
    private readonly CategoryEditViewModel _viewModel;

    public CategoryEditPage(CategoryEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitCommand.ExecuteAsync(null);
    }
}

using FinTrack.ViewModels;

namespace FinTrack.Views;

public partial class PinPage : ContentPage
{
    private readonly PinViewModel _viewModel;

    public PinPage(PinViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Кнопка «Назад» на Android не має закривати екран блокування (окрім режимів, де можна скасувати).</summary>
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.CanCancel)
            _viewModel.CancelCommand.Execute(null);

        return true;
    }
}

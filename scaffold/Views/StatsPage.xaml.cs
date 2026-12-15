using FinTrack.Drawables;
using FinTrack.ViewModels;

namespace FinTrack.Views;

public partial class StatsPage : ContentPage
{
    private readonly StatsViewModel _viewModel;
    private readonly DonutDrawable _donut = new();
    private readonly TrendDrawable _trend = new();
    private readonly DailyBarsDrawable _daily = new();

    public StatsPage(StatsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        DonutView.Drawable = _donut;
        TrendView.Drawable = _trend;
        DailyView.Drawable = _daily;

        // Дані змінилися — передаємо їх діаграмам і перемальовуємо.
        _viewModel.DataLoaded += (_, _) =>
        {
            _donut.Data = _viewModel.Categories.ToList();
            _trend.Data = _viewModel.Trend;
            _daily.Data = _viewModel.Daily;
            DonutView.Invalidate();
            TrendView.Invalidate();
            DailyView.Invalidate();
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}

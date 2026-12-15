using System.Windows.Input;
using FinTrack.Behaviors;

namespace FinTrack.Views.Controls;

/// <summary>
/// Порожній стан: велика іконка, заголовок, підказка й необовʼязкова кнопка дії.
/// Плавно зʼявляється щоразу, коли стає видимим.
/// </summary>
public partial class EmptyStateView : ContentView
{
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(EmptyStateView), string.Empty,
        propertyChanged: (b, _, n) => ((EmptyStateView)b).IconLabel.Text = n as string);

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(EmptyStateView), string.Empty,
        propertyChanged: (b, _, n) => ((EmptyStateView)b).TitleLabel.Text = n as string);

    public static readonly BindableProperty MessageProperty = BindableProperty.Create(
        nameof(Message), typeof(string), typeof(EmptyStateView), string.Empty,
        propertyChanged: (b, _, n) => ((EmptyStateView)b).MessageLabel.Text = n as string);

    public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
        nameof(ActionText), typeof(string), typeof(EmptyStateView), string.Empty,
        propertyChanged: (b, _, n) =>
        {
            var view = (EmptyStateView)b;
            view.ActionButton.Text = n as string;
            view.UpdateActionVisibility();
        });

    public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(
        nameof(ActionCommand), typeof(ICommand), typeof(EmptyStateView), null,
        propertyChanged: (b, _, n) =>
        {
            var view = (EmptyStateView)b;
            view.ActionButton.Command = n as ICommand;
            view.UpdateActionVisibility();
        });

    public EmptyStateView()
    {
        InitializeComponent();
        Loaded += (_, _) => Play();
    }

    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string ActionText { get => (string)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        // Видимість перемикається, а сам елемент уже «завантажений», тож Loaded вдруге не спрацює.
        if (propertyName == IsVisibleProperty.PropertyName && IsVisible)
            Play();
    }

    private void UpdateActionVisibility() =>
        ActionButton.IsVisible = ActionCommand is not null && !string.IsNullOrEmpty(ActionText);

    private void Play()
    {
        UiAnimations.FadeIn(Panel, 400, 18);
        UiAnimations.PopIn(IconTile, 0.6, 550);
    }
}

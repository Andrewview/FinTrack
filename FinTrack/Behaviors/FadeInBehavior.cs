namespace FinTrack.Behaviors;

/// <summary>Елемент плавно з'являється, коли вперше потрапляє на екран (рядки списків, картки).</summary>
public class FadeInBehavior : Behavior<VisualElement>
{
    public uint Duration { get; set; } = 300;
    public double OffsetY { get; set; } = 14;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.Opacity = 0; // ховаємо до початку анімації, щоб не було блимання
        bindable.Loaded += OnLoaded;
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        bindable.Loaded -= OnLoaded;
        base.OnDetachingFrom(bindable);
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (sender is not VisualElement view)
            return;

        view.Loaded -= OnLoaded; // лише при першій появі: перевикористані рядки списку не мигтять
        UiAnimations.FadeIn(view, Duration, OffsetY);
    }
}

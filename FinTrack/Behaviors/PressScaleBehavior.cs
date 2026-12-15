namespace FinTrack.Behaviors;

/// <summary>Кнопка трохи «втискається» при натисканні та пружинить назад.</summary>
public class PressScaleBehavior : Behavior<Button>
{
    protected override void OnAttachedTo(Button bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.Pressed += OnPressed;
        bindable.Released += OnReleased;
    }

    protected override void OnDetachingFrom(Button bindable)
    {
        bindable.Pressed -= OnPressed;
        bindable.Released -= OnReleased;
        base.OnDetachingFrom(bindable);
    }

    private static void OnPressed(object? sender, EventArgs e)
    {
        if (sender is Button button)
            UiAnimations.ScaleTo(button, 0.9, 90, Easing.CubicOut);
    }

    private static void OnReleased(object? sender, EventArgs e)
    {
        if (sender is Button button)
            UiAnimations.ScaleTo(button, 1, 220, Easing.SpringOut);
    }
}

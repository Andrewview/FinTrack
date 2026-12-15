namespace FinTrack.Behaviors;

/// <summary>Смуга прогресу плавно заповнюється до значення, привʼязаного до неї, коли зʼявляється на екрані.</summary>
public class AnimateProgressBehavior : Behavior<ProgressBar>
{
    protected override void OnAttachedTo(ProgressBar bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.Loaded += OnLoaded;
    }

    protected override void OnDetachingFrom(ProgressBar bindable)
    {
        bindable.Loaded -= OnLoaded;
        base.OnDetachingFrom(bindable);
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (sender is not ProgressBar bar)
            return;

        bar.Loaded -= OnLoaded;
        UiAnimations.FillProgress(bar, bar.Progress); // значення вже підставила привʼязка
    }
}

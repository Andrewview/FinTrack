namespace FinTrack.Behaviors;

/// <summary>
/// Невеликі анімації інтерфейсу. Побудовані на класі <see cref="Animation"/>, а не на FadeTo/ScaleTo,
/// щоб код однаково збирався в різних версіях .NET MAUI (де ці методи перейменовували).
/// </summary>
public static class UiAnimations
{
    /// <summary>Плавна поява: прозорість 0→1 і зсув знизу вгору.</summary>
    public static void FadeIn(VisualElement view, uint duration = 300, double offsetY = 14)
    {
        view.AbortAnimation("FadeIn");
        view.Opacity = 0;
        view.TranslationY = offsetY;

        var animation = new Animation();
        animation.Add(0, 1, new Animation(v => view.Opacity = v, 0, 1, Easing.CubicOut));
        animation.Add(0, 1, new Animation(v => view.TranslationY = v, offsetY, 0, Easing.CubicOut));
        animation.Commit(view, "FadeIn", 16, duration, finished: (_, _) =>
        {
            view.Opacity = 1;
            view.TranslationY = 0;
        });
    }

    /// <summary>«Пружинна» поява: масштаб from→1.</summary>
    public static void PopIn(VisualElement view, double from = 0.6, uint duration = 500)
    {
        view.AbortAnimation("PopIn");
        view.Scale = from;
        new Animation(v => view.Scale = v, from, 1, Easing.SpringOut)
            .Commit(view, "PopIn", 16, duration, finished: (_, _) => view.Scale = 1);
    }

    /// <summary>Плавна зміна масштабу (для ефекту натискання).</summary>
    public static void ScaleTo(VisualElement view, double to, uint duration, Easing easing)
    {
        view.AbortAnimation("Scale");
        new Animation(v => view.Scale = v, view.Scale, to, easing)
            .Commit(view, "Scale", 16, duration, finished: (_, _) => view.Scale = to);
    }

    /// <summary>Плавне заповнення смуги прогресу від 0 до заданого значення.</summary>
    public static void FillProgress(ProgressBar bar, double target, uint duration = 700)
    {
        bar.AbortAnimation("Progress");
        bar.Progress = 0;
        new Animation(v => bar.Progress = v, 0, target, Easing.CubicOut)
            .Commit(bar, "Progress", 16, duration, finished: (_, _) => bar.Progress = target);
    }
}

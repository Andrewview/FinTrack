using Microsoft.Maui.Controls.Xaml;

namespace FinTrack.Localization;

/// <summary>
/// XAML-розширення розмітки: <c>Text="{loc:Translate TotalBalance}"</c>.
/// Створює прив'язку до індексатора <see cref="Loc"/>, тому текст змінюється при перемиканні мови.
/// </summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        new Binding
        {
            Mode = BindingMode.OneWay,
            Path = $"[{Key}]",
            Source = Loc.Instance,
        };

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
        ProvideValue(serviceProvider);
}

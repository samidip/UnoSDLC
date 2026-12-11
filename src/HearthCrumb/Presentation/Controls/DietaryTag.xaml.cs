using HearthCrumb.Presentation.Menu;
using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared Dietary Tag label (US-MENU-02 S1). AutomationId <c>&lt;IdPrefix&gt;.DietaryTag.&lt;tag&gt;</c>
/// (e.g. <c>ItemDetail.DietaryTag.gluten-free</c>). MENU-FR-004.
/// </summary>
public sealed partial class DietaryTag : UserControl
{
    public static readonly DependencyProperty TagValueProperty =
        DependencyProperty.Register(nameof(TagValue), typeof(object), typeof(DietaryTag), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty IdPrefixProperty =
        DependencyProperty.Register(nameof(IdPrefix), typeof(string), typeof(DietaryTag), new PropertyMetadata("ItemDetail", Changed));

    public DietaryTag() => InitializeComponent();

    /// <summary>A <see cref="Models.DietaryTag"/>.</summary>
    public object? TagValue { get => GetValue(TagValueProperty); set => SetValue(TagValueProperty, value); }

    public string IdPrefix { get => (string)GetValue(IdPrefixProperty); set => SetValue(IdPrefixProperty, value); }

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (DietaryTag)d;
        if (c.TagValue is not Models.DietaryTag tag) return;
        c.Label.Text = MenuKeys.Name(tag);
        AutomationProperties.SetAutomationId(c.Root, $"{c.IdPrefix}.DietaryTag.{MenuKeys.Key(tag)}");
        AutomationProperties.SetName(c.Root, c.Label.Text);
    }
}

using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared price text (US-MENU-01 S2, US-MENU-02 S1): <see cref="Price"/> formatted as currency, prefixed "from" when
/// <see cref="IsFrom"/> (resw <c>PriceText.From</c>). <see cref="TextAutomationId"/> goes on the text itself so UI tests
/// read it. Reused by Home, Cart and Order. MENU-FR-002.
/// </summary>
public sealed partial class PriceText : UserControl
{
    public static readonly DependencyProperty PriceProperty =
        DependencyProperty.Register(nameof(Price), typeof(object), typeof(PriceText), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty IsFromProperty =
        DependencyProperty.Register(nameof(IsFrom), typeof(bool), typeof(PriceText), new PropertyMetadata(false, Changed));

    public static readonly DependencyProperty TextStyleProperty =
        DependencyProperty.Register(nameof(TextStyle), typeof(Style), typeof(PriceText),
            new PropertyMetadata(null, (d, e) => { if (e.NewValue is Style s) ((PriceText)d).Value.Style = s; }));

    public static readonly DependencyProperty TextAutomationIdProperty =
        DependencyProperty.Register(nameof(TextAutomationId), typeof(string), typeof(PriceText),
            new PropertyMetadata(null, (d, e) => AutomationProperties.SetAutomationId(((PriceText)d).Value, e.NewValue as string ?? string.Empty)));

    public PriceText() => InitializeComponent();

    /// <summary>A <see cref="Money"/> (object so a null binding clears it).</summary>
    public object? Price { get => GetValue(PriceProperty); set => SetValue(PriceProperty, value); }

    public bool IsFrom { get => (bool)GetValue(IsFromProperty); set => SetValue(IsFromProperty, value); }

    public Style? TextStyle { get => (Style?)GetValue(TextStyleProperty); set => SetValue(TextStyleProperty, value); }

    public string? TextAutomationId { get => (string?)GetValue(TextAutomationIdProperty); set => SetValue(TextAutomationIdProperty, value); }

    /// <summary>"$4.25" or "from $4.25".</summary>
    public static string Format(Money price, bool isFrom) =>
        isFrom ? Strings.Format("PriceText.From", price.Format()) : price.Format();

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (PriceText)d;
        c.Value.Text = c.Price is Money m ? Format(m, c.IsFrom) : string.Empty;
    }
}

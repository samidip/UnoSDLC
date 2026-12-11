using System.Globalization;
using Microsoft.UI.Xaml.Automation;
using PriceTotals = HearthCrumb.Models.PriceSummary;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared Subtotal / Discount / Estimated tax / Estimated total rows (design-system "PriceSummary"). US-CART-01; reused by
/// 005 Checkout and Receipt. Shows a <see cref="HearthCrumb.Models.PriceSummary"/> computed by <c>CartRules.Summarize</c>;
/// the discount row only appears when there is one.
/// </summary>
public sealed partial class PriceSummary : UserControl
{
    public static readonly DependencyProperty SummaryProperty =
        DependencyProperty.Register(nameof(Summary), typeof(PriceTotals), typeof(PriceSummary),
            new PropertyMetadata(null, (d, _) => ((PriceSummary)d).Render()));

    /// <summary>Tax rate shown in the label ("Estimated tax (10.25%)"); null hides the rate.</summary>
    public static readonly DependencyProperty TaxRateProperty =
        DependencyProperty.Register(nameof(TaxRate), typeof(object), typeof(PriceSummary),
            new PropertyMetadata(null, (d, _) => ((PriceSummary)d).Render()));

    public static readonly DependencyProperty AutomationIdPrefixProperty =
        DependencyProperty.Register(nameof(AutomationIdPrefix), typeof(string), typeof(PriceSummary),
            new PropertyMetadata("PriceSummary", (d, _) => ((PriceSummary)d).Render()));

    public PriceSummary()
    {
        InitializeComponent();
        Render();
    }

    public PriceTotals? Summary { get => (PriceTotals?)GetValue(SummaryProperty); set => SetValue(SummaryProperty, value); }

    public object? TaxRate { get => GetValue(TaxRateProperty); set => SetValue(TaxRateProperty, value); }

    /// <summary>Prefix of the value AutomationIds, e.g. <c>Cart</c> → <c>Cart.Subtotal</c>.</summary>
    public string AutomationIdPrefix { get => (string)GetValue(AutomationIdPrefixProperty); set => SetValue(AutomationIdPrefixProperty, value); }

    private void Render()
    {
        if (TotalValue is null) return;
        var s = Summary;
        var rate = TaxRate switch
        {
            decimal d => d,
            double d => (decimal)d,
            _ => (decimal?)null,
        };
        TaxLabel.Text = rate is { } r
            ? Strings.Format("PriceSummary.EstimatedTaxRate.Format", r.ToString("0.##%", CultureInfo.CurrentCulture))
            : Strings.Get("PriceSummary.EstimatedTax");

        var hasDiscount = s is not null && s.Discount.Amount > 0;
        DiscountLabel.Visibility = DiscountValue.Visibility = hasDiscount ? Visibility.Visible : Visibility.Collapsed;

        Set(SubtotalValue, "Subtotal", Strings.Get("PriceSummary.Subtotal.Text"), s?.Subtotal.Format());
        Set(DiscountValue, "Discount", Strings.Get("PriceSummary.Discount.Text"), s is null ? null : "−" + s.Discount.Format());
        Set(TaxValue, "EstimatedTax", TaxLabel.Text, s?.EstimatedTax.Format());
        Set(TotalValue, "EstimatedTotal", Strings.Get("PriceSummary.EstimatedTotal.Text"), s?.EstimatedTotal.Format());
    }

    private void Set(TextBlock value, string element, string label, string? text)
    {
        value.Text = text ?? string.Empty;
        AutomationProperties.SetAutomationId(value, $"{AutomationIdPrefix}.{element}");
        AutomationProperties.SetName(value, Strings.Format("PriceSummary.Row.Format", label, value.Text));
    }
}

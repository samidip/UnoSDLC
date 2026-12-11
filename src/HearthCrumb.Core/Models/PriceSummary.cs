namespace HearthCrumb.Models;

/// <summary>
/// Cart totals, computed only by <c>CartRules.Summarize</c>. Tax at <see cref="Store.TaxRate"/> (research R7).
/// Flagged lines are excluded and counted in <see cref="ExcludedLineCount"/>. CART-FR-005.
/// </summary>
public sealed record PriceSummary(
    Money Subtotal,
    Money Discount,
    Money EstimatedTax,
    Money EstimatedTotal,
    int ItemCount,
    int ExcludedLineCount);

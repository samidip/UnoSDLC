using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Pure pricing logic. Partial per area (PricingRules.&lt;Area&gt;.cs); the foundation owns only the
/// shared Money helpers (F041).
/// </summary>
public static partial class PricingRules
{
    /// <summary>Sum of amounts, rounded to the cent only at the end.</summary>
    public static Money Sum(IEnumerable<Money> amounts) =>
        amounts.Aggregate(Money.Zero, (acc, m) => acc + m).Round();

    /// <summary>Tax on a subtotal at a rate such as 0.1025, rounded half away from zero.</summary>
    public static Money Tax(Money subtotal, decimal rate) => (subtotal * rate).Round();
}

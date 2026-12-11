using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Promo Code eligibility and discount (R3). CART-FR-014. Implemented by 004. <c>Discount(...)</c> is listed in the
/// data model without a signature; 004 adds it.
/// </summary>
public static partial class PromoRules
{
    /// <summary>Also re-run on revalidation (US-CART-06 S3). CART-FR-014.</summary>
    public static PromoValidationResult Evaluate(PromoCode promo, Cart cart, PriceSummary summary, DateTimeOffset now) => throw new NotImplementedException();
}

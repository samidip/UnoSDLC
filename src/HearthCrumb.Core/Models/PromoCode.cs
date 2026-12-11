using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>A code that applies a discount to an eligible Cart (glossary: Promo Code, R3). CART-FR-014.</summary>
/// <param name="Code">Uppercase, 3–20 <c>[A-Z0-9]</c>.</param>
/// <param name="Value">Percent 1–100, or a USD amount.</param>
/// <param name="MinimumSubtotal">Eligibility (US-CART-06 S2 "Minimum order $20").</param>
/// <param name="EligibleMenuItemIds">Empty = all items.</param>
/// <param name="DiscountApplied">Computed on apply/revalidate.</param>
public sealed record PromoCode(
    string Code,
    PromoDiscountKind Kind,
    decimal Value,
    Money? MinimumSubtotal,
    IImmutableList<string> EligibleMenuItemIds,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool SingleUsePerMember,
    Money DiscountApplied);

/// <summary>How a promo discounts. CART-FR-014.</summary>
public enum PromoDiscountKind
{
    Percent,
    Amount,
}

/// <summary>Why a promo was rejected or removed. CART-FR-014.</summary>
public enum PromoRejection
{
    NotFound,
    Expired,
    NotYetActive,
    BelowMinimum,
    NoEligibleItems,
    AlreadyUsed,
    OneCodePerOrder,
}

/// <summary>Result of promo validation (<c>IPromoService</c>, <c>PromoRules.Evaluate</c>). CART-FR-014.</summary>
public sealed record PromoValidationResult(bool IsValid, PromoCode? Promo, PromoRejection? Reason, Money? MinimumSubtotal);

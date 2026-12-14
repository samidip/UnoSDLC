using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>Result of revalidating the Cart against the Pickup Store's menu and availability. CART-FR-011, CART-FR-012.</summary>
public sealed record CartRevalidationResult(
    Cart Cart,
    RevalidationTrigger Trigger,
    IImmutableList<CartLineChange> Changes,
    IImmutableList<CheckoutBlocker> CheckoutBlockers)
{
    [JsonIgnore]
    public bool CanCheckout => CheckoutBlockers.Count == 0;
}

/// <summary>What triggered a revalidation. CART-FR-011.</summary>
public enum RevalidationTrigger
{
    CartOpened,
    StoreChanged,
    CheckoutStart,
    Resumed,
}

/// <summary>Why checkout is blocked. CART-FR-011, D-09.</summary>
public enum CheckoutBlocker
{
    InvalidLines,
    EmptyCart,
    Offline,
    OverLimit,
}

/// <summary>One change found by revalidation. CART-FR-011, CART-FR-012, CART-FR-014.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PriceChanged), nameof(PriceChanged))]
[JsonDerivedType(typeof(Flagged), nameof(Flagged))]
[JsonDerivedType(typeof(Cleared), nameof(Cleared))]
[JsonDerivedType(typeof(PromoRemoved), nameof(PromoRemoved))]
public abstract record CartLineChange
{
    private CartLineChange() { }

    /// <summary>The unit price changed. CART-FR-012.</summary>
    public sealed record PriceChanged(Guid LineId, Money Old, Money New) : CartLineChange;

    /// <summary>The line is now flagged. CART-FR-011.</summary>
    public sealed record Flagged(Guid LineId, CartLineValidation Reason) : CartLineChange;

    /// <summary>A previous flag was cleared.</summary>
    public sealed record Cleared(Guid LineId) : CartLineChange;

    /// <summary>The applied promo no longer qualifies (US-CART-06 S3). CART-FR-014.</summary>
    public sealed record PromoRemoved(string Code, PromoRejection Reason) : CartLineChange;
}

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// The customer's in-progress, unsubmitted selection for one Pickup Store (glossary: Cart). Key: <see cref="CartId"/>.
/// Persisted under <c>IOfflineCache</c> key <c>cart/current</c>. CART-FR-001, CART-FR-003, CART-FR-004, CART-FR-010,
/// CART-FR-014, CART-FR-015.
/// </summary>
/// <param name="CartId">Device-generated Guid string for Guests, server id for Members.</param>
/// <param name="Owner">Guest(DeviceId) or Member(MemberId). CART-FR-001.</param>
/// <param name="StoreId">Exactly one Pickup Store; all lines priced for it. CART-FR-001, D-05.</param>
/// <param name="Lines">Insertion order; total quantity ≤ <see cref="CartLimits.MaxPerCart"/>. CART-FR-003, D-06.</param>
/// <param name="AppliedPromo">At most one. CART-FR-014.</param>
/// <param name="Notices">Pending customer-facing notices.</param>
/// <param name="RecentRequestIds">Last 50 add request ids. CART-FR-015.</param>
/// <param name="UpdatedAt">Last change; drives 7-day expiry (CART-FR-010) and cart-level LWW.</param>
/// <param name="ETag">Server version (Members only).</param>
public sealed partial record Cart(
    [property: System.ComponentModel.DataAnnotations.Key] string CartId,
    CartOwner Owner,
    string StoreId,
    IImmutableList<CartLine> Lines,
    PromoCode? AppliedPromo,
    IImmutableList<CartNotice> Notices,
    IImmutableList<Guid> RecentRequestIds,
    DateTimeOffset UpdatedAt,
    string? ETag = null)
{
    /// <summary>Σ line quantities. CART-FR-004.</summary>
    [JsonIgnore]
    public int ItemCount => Lines.Sum(l => l.Quantity);

    [JsonIgnore]
    public bool IsEmpty => Lines.Count == 0;
}

/// <summary>Who owns a Cart. CART-FR-001.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(GuestOwner), "Guest")]
[JsonDerivedType(typeof(MemberOwner), "Member")]
public abstract record CartOwner;

/// <summary>A Guest's Cart, identified by device.</summary>
public sealed record GuestOwner(string DeviceId) : CartOwner;

/// <summary>A Member's Cart (006 identity).</summary>
public sealed record MemberOwner(string MemberId) : CartOwner;

/// <summary>Quantity limits (D-06), configurable from <c>/carts/limits</c> (research R10). CART-FR-003.</summary>
public sealed record CartLimits(int MaxPerLine = 24, int MaxPerCart = 100)
{
    public static CartLimits Default { get; } = new();
}

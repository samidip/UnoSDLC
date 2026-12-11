using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// One item + chosen options + quantity (+ optional note) in the Cart (glossary: Cart Line). Key: <see cref="LineId"/>.
/// CART-FR-002, CART-FR-003, CART-FR-006, CART-FR-008, CART-FR-011, CART-FR-012, CART-FR-013.
/// </summary>
/// <param name="LineId">Stable across edits (US-CART-02 S3).</param>
/// <param name="MenuItemId">References <see cref="MenuItem.Id"/> (002).</param>
/// <param name="ItemName">Snapshot for display/offline.</param>
/// <param name="PhotoUrl">Snapshot (US-CART-02 S1).</param>
/// <param name="Options">Chosen options snapshot.</param>
/// <param name="Quantity">1..<see cref="CartLimits.MaxPerLine"/>; 0 is never stored (it means remove). CART-FR-003.</param>
/// <param name="UnitPrice">Price at add time; updated by revalidation. CART-FR-011, CART-FR-012.</param>
/// <param name="PreviousUnitPrice">Set when revalidation changed the price; cleared when the notice is dismissed. CART-FR-012.</param>
/// <param name="Note">≤ 100 chars, trimmed; empty → null. CART-FR-013.</param>
/// <param name="SuggestedSubstituteId">MenuItemId from 002 <c>AvailabilityRules</c> when flagged SoldOut/NotOffered.</param>
/// <param name="AvailableFrom">When <see cref="Validation"/> is <see cref="CartLineValidation.AvailableLater"/>.</param>
/// <param name="UpdatedAt">Per-line LWW. CART-FR-008.</param>
public sealed partial record CartLine(
    [property: System.ComponentModel.DataAnnotations.Key] Guid LineId,
    string MenuItemId,
    string ItemName,
    string? PhotoUrl,
    IImmutableList<CartLineOption> Options,
    int Quantity,
    Money UnitPrice,
    Money? PreviousUnitPrice,
    string? Note,
    CartLineValidation Validation,
    string? SuggestedSubstituteId,
    TimeOnly? AvailableFrom,
    DateTimeOffset UpdatedAt)
{
    /// <summary>
    /// Merge identity: <c>MenuItemId|optionId,optionId</c> with option ids sorted ordinally. The note is not part
    /// of the key. CART-FR-002.
    /// </summary>
    [JsonIgnore]
    public string ConfigurationKey =>
        MenuItemId + "|" + string.Join(",", Options.Select(o => o.OptionId).OrderBy(id => id, StringComparer.Ordinal));

    /// <summary><c>UnitPrice × Quantity</c>.</summary>
    [JsonIgnore]
    public Money LinePrice => UnitPrice * Quantity;
}

/// <summary>A chosen option snapshot on a Cart Line.</summary>
public sealed record CartLineOption(string OptionGroupId, string OptionId, string Name, Money PriceDelta);

/// <summary>Validation state of a Cart Line at the current store. CART-FR-011, D-09.</summary>
public enum CartLineValidation
{
    /// <summary>OK at the current store. In totals; does not block checkout.</summary>
    Valid,
    /// <summary>Sold Out today. Excluded from totals; blocks checkout (US-CART-04 S1).</summary>
    SoldOut,
    /// <summary>Not offered at this store. Excluded; blocks (US-CART-04 S1, S3).</summary>
    NotOffered,
    /// <summary>A chosen option is no longer offered. Excluded; blocks until edited (US-CART-04 S4).</summary>
    OptionUnavailable,
    /// <summary>Available From later than ASAP. In totals; does not block (005 offers scheduled pickup).</summary>
    AvailableLater,
    /// <summary>Not yet revalidated (offline / just restored). In totals; blocks until revalidated online (D-09).</summary>
    Unverified,
}

/// <summary>
/// Produced by 002 ItemDetail "Add to cart" (new <see cref="RequestId"/> per open) and passed to
/// <c>ICartService.AddLineAsync</c>. CART-FR-001, CART-FR-002, CART-FR-015.
/// </summary>
public sealed record AddToCartRequest(
    Guid RequestId,
    string StoreId,
    string MenuItemId,
    string ItemName,
    string? PhotoUrl,
    IImmutableList<CartLineOption> Options,
    int Quantity,
    Money UnitPrice);

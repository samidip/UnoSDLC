using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>
/// The device's Cart: single source of truth (research R1). Every mutation returns a <see cref="CartMutationResult"/>
/// and publishes <c>EntityMessage&lt;Cart&gt;</c> / <c>EntityMessage&lt;CartLine&gt;</c>. Owned by specs/004-cart
/// (tasks T013, T089; data-model.md, F013).
/// </summary>
public partial interface ICartService
{
    /// <summary>The current Cart, or null when none exists yet. CART-FR-001, CART-FR-007, CART-FR-010.</summary>
    ValueTask<Cart?> GetCartAsync(CancellationToken ct);

    /// <summary>Limits from <c>/carts/limits</c>, falling back to configuration. CART-FR-003, D-06.</summary>
    ValueTask<CartLimits> GetLimitsAsync(CancellationToken ct);

    /// <summary>Adds or merges a line; duplicate request ids are ignored. CART-FR-001, CART-FR-002, CART-FR-003, CART-FR-015.</summary>
    ValueTask<CartMutationResult> AddLineAsync(AddToCartRequest request, CancellationToken ct);

    /// <summary>Quantity 0 removes the line. CART-FR-003, CART-FR-006.</summary>
    ValueTask<CartMutationResult> SetQuantityAsync(Guid lineId, int quantity, CancellationToken ct);

    /// <summary>Replaces a line in place after ItemDetail edit; merges with an identical other line. CART-FR-006.</summary>
    ValueTask<CartMutationResult> ReplaceLineAsync(Guid lineId, CartLine edited, CancellationToken ct);

    /// <summary>CART-FR-006.</summary>
    ValueTask<CartMutationResult> RemoveLineAsync(Guid lineId, CancellationToken ct);

    /// <summary>Undo of a removal, at its previous position. CART-FR-006.</summary>
    ValueTask<CartMutationResult> RestoreLineAsync(CartLine line, int index, CancellationToken ct);

    /// <summary>CART-FR-013.</summary>
    ValueTask<CartMutationResult> SetNoteAsync(Guid lineId, string? note, CancellationToken ct);

    /// <summary>Revalidates against the Pickup Store's menu and availability. CART-FR-011, CART-FR-012.</summary>
    ValueTask<CartRevalidationResult> RevalidateAsync(RevalidationTrigger trigger, CancellationToken ct);

    /// <summary>Called by 006 after sign-in. CART-FR-009, US-CART-03 S3.</summary>
    ValueTask<CartMergeResult> MergeOnSignInAsync(CancellationToken ct);

    /// <summary>Called by 006 after sign-out (research R11).</summary>
    ValueTask OnSignedOutAsync(CancellationToken ct);

    /// <summary>Validates via <see cref="IPromoService"/> and applies. CART-FR-014.</summary>
    ValueTask<PromoValidationResult> ApplyPromoAsync(string code, CancellationToken ct);

    /// <summary>CART-FR-014.</summary>
    ValueTask<Cart> RemovePromoAsync(CancellationToken ct);

    ValueTask<Cart> DismissNoticeAsync(Guid noticeId, CancellationToken ct);

    /// <summary>Empties the Cart (e.g. after a successful order, or Reorder Replace).</summary>
    ValueTask ClearAsync(CancellationToken ct);
}

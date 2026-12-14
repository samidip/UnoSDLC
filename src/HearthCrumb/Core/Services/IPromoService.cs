using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Promo validation (R3). Owned by specs/004-cart (task T089, F013).</summary>
public partial interface IPromoService
{
    /// <summary><c>POST /promos/validate</c>. CART-FR-014.</summary>
    ValueTask<PromoValidationResult> ValidateAsync(string code, Cart cart, CancellationToken ct);
}

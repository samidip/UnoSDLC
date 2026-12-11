using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Tokenizes payment via the processor sheet (platform seam). Owned by specs/005-order (data-model.md, F013).</summary>
public partial interface IPaymentService
{
    /// <summary>Methods available on this device (wallets only where supported). ORDER-FR-004.</summary>
    Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct);

    /// <summary>Never returns raw card data (NFR-SEC-01). ORDER-FR-004.</summary>
    Task<PaymentTokenResult> TokenizeAsync(PaymentMethodType method, PaymentRequest request, CancellationToken ct);
}

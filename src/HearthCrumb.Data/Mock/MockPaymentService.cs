using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Deterministic mock processor (research R-01): test tokens only, never card data (NFR-SEC-01). Declines happen at
/// charge time in <see cref="MockOrderBackOffice"/> (<see cref="IMockControl.FailNextPayment"/>). US-ORDER-01. ORDER-FR-004.
/// </summary>
public sealed class MockPaymentService(MockControl control) : IPaymentService
{
    /// <summary>All methods are "available" in the mock; wallets are rendered from WI-ORDER-01b (I3). ORDER-FR-004.</summary>
    public async Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct)
    {
        await control.SimulateRequestAsync("ORDER", ct);
        return ImmutableList.Create(PaymentMethodType.Card, PaymentMethodType.ApplePay, PaymentMethodType.GooglePay);
    }

    /// <summary>ORDER-FR-004, NFR-SEC-01.</summary>
    public async Task<PaymentTokenResult> TokenizeAsync(PaymentMethodType method, PaymentRequest request, CancellationToken ct)
    {
        await control.SimulateRequestAsync("ORDER", ct);
        var token = method switch
        {
            PaymentMethodType.Card => new PaymentToken("tok_mock_visa_4242", method, "Visa", "4242"),
            PaymentMethodType.ApplePay => new PaymentToken("tok_mock_applepay", method, "Visa", "4242"),
            _ => new PaymentToken("tok_mock_googlepay", method, "Mastercard", "4444"),
        };
        return new PaymentTokenResult(token, false, null);
    }
}

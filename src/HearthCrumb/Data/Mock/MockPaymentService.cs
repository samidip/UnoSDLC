using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Deterministic mock processor (research R-01): test tokens only, never card data or wallet cryptograms (NFR-SEC-01).
/// Wallets follow the device's platform (Apple Pay on iOS, Google Pay on Android and WebAssembly, none on Desktop)
/// unless the DevPanel overrides them (<see cref="IMockControl.SetAvailableWallets"/>); a wallet sheet can be dismissed
/// (<see cref="IMockControl.CancelNextWalletPayment"/>). Declines happen at charge time in <see cref="MockOrderBackOffice"/>
/// (<see cref="IMockControl.FailNextPayment"/>) for every method. US-ORDER-01 (WI-ORDER-01a, WI-ORDER-01b). ORDER-FR-004.
/// </summary>
/// <param name="device">The app registers it (Infrastructure/Platform/Payments); absent in unit tests = Desktop.</param>
public sealed class MockPaymentService(MockControl control, PaymentDevice? device = null) : IPaymentService
{
    public const string WalletUnavailable = "wallet_unavailable";
    public const string WalletCancelled = "wallet_cancelled";

    /// <summary>Card always; wallets per platform or the DevPanel override. ORDER-FR-004.</summary>
    public async Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct)
    {
        await control.SimulateRequestAsync("ORDER", ct);
        return Available();
    }

    /// <summary>ORDER-FR-004, NFR-SEC-01.</summary>
    public async Task<PaymentTokenResult> TokenizeAsync(PaymentMethodType method, PaymentRequest request, CancellationToken ct)
    {
        await control.SimulateRequestAsync("ORDER", ct);
        if (PaymentMethodRules.IsWallet(method))
        {
            // A wallet the device doesn't support never opens a sheet (US-ORDER-01 S4)
            if (!Available().Contains(method)) return new PaymentTokenResult(null, false, WalletUnavailable);
            // The customer dismissed the sheet: nothing authorized, nothing charged (US-ORDER-01 S6)
            if (control.TakeWalletCancel()) return new PaymentTokenResult(null, true, WalletCancelled);
        }

        var token = method switch
        {
            PaymentMethodType.Card => new PaymentToken("tok_mock_visa_4242", method, "Visa", "4242"),
            PaymentMethodType.ApplePay => new PaymentToken("tok_mock_applepay", method, "Visa", "4242"),
            _ => new PaymentToken("tok_mock_googlepay", method, "Mastercard", "4444"),
        };
        return new PaymentTokenResult(token, false, null);
    }

    private IImmutableList<PaymentMethodType> Available() =>
        PaymentMethodRules.Offered(control.WalletOverride ?? (IEnumerable<PaymentMethodType>)PaymentMethodRules.WalletsFor(device?.Platform ?? PaymentPlatform.Desktop));
}

using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Which payment methods Checkout offers, and how a payment sheet's result is read. Wallet availability is data from
/// <c>IPaymentService.GetAvailableMethodsAsync</c>, never a platform check in pages (research R-01).
/// US-ORDER-01 (WI-ORDER-01b). ORDER-FR-004, D-03.
/// </summary>
public static class PaymentMethodRules
{
    private static readonly ImmutableArray<PaymentMethodType> DisplayOrder =
        [PaymentMethodType.ApplePay, PaymentMethodType.GooglePay, PaymentMethodType.Card];

    /// <summary>Wallets a platform supports (research R-01 table). ORDER-FR-004.</summary>
    public static IImmutableList<PaymentMethodType> WalletsFor(PaymentPlatform platform) => platform switch
    {
        // ORDER-FR-004: Apple Pay on iOS; Google Pay on Android and in supporting browsers; none on Desktop
        PaymentPlatform.Ios => ImmutableList.Create(PaymentMethodType.ApplePay),
        PaymentPlatform.Android or PaymentPlatform.WebAssembly => ImmutableList.Create(PaymentMethodType.GooglePay),
        _ => ImmutableList<PaymentMethodType>.Empty,
    };

    /// <summary>
    /// The methods to show, in the design's order: Apple Pay, Google Pay, then card. Card is always offered, so a
    /// device without wallets still checks out. ORDER-FR-004, D-03.
    /// </summary>
    public static IImmutableList<PaymentMethodType> Offered(IEnumerable<PaymentMethodType> available)
    {
        // ORDER-FR-004
        var set = available.ToHashSet();
        set.Add(PaymentMethodType.Card);
        return DisplayOrder.Where(set.Contains).ToImmutableList();
    }

    /// <summary>Wallets not offered on this device (telemetry <c>order_wallet_unavailable</c>). US-ORDER-01 S4.</summary>
    public static IImmutableList<PaymentMethodType> Unavailable(IEnumerable<PaymentMethodType> offered)
    {
        var set = offered.ToHashSet();
        return DisplayOrder.Where(m => IsWallet(m) && !set.Contains(m)).ToImmutableList();
    }

    /// <summary>Apple Pay and Google Pay. ORDER-FR-004.</summary>
    public static bool IsWallet(PaymentMethodType method) => method is PaymentMethodType.ApplePay or PaymentMethodType.GooglePay;

    /// <summary>
    /// A token means submit; a dismissed sheet is a cancel (no error, nothing charged); anything else is a failure with
    /// a reason. US-ORDER-01 S5, S6. ORDER-FR-004.
    /// </summary>
    public static PaymentSheetOutcome Classify(PaymentTokenResult result) =>
        result.Token is not null ? PaymentSheetOutcome.Tokenized
        : result.Cancelled ? PaymentSheetOutcome.Cancelled
        : PaymentSheetOutcome.Failed;
}

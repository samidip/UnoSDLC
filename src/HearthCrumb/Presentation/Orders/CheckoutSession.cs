using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// What Checkout shows after start-of-checkout revalidation (CART-FR-011): Pickup Store, ASAP estimate, the quote.
/// <see cref="IsBlocked"/> when the Cart cannot be checked out. <see cref="PaymentMethods"/> are the methods this device
/// offers (card always; Apple Pay / Google Pay only where available, WI-ORDER-01b).
/// US-ORDER-01 S1, S4. ORDER-FR-001, ORDER-FR-002, ORDER-FR-004.
/// </summary>
public sealed record CheckoutSession(
    Cart Cart, Store Store, CheckoutQuote? Quote, AsapAvailability Asap, bool CanCheckout, IImmutableList<PaymentMethodType> PaymentMethods)
{
    public bool IsBlocked => !CanCheckout || Quote is null;

    public bool CanPlaceOrder => !IsBlocked && Asap == AsapAvailability.Available;

    public string StoreName => Store.Name;

    public string StoreAddress => Store.Address.FormatSingleLine();

    public string AsapEstimateText => Quote is null ? "" : Strings.Format("Checkout.AsapEstimate.Format", OrderText.Time(Quote.AsapEstimate, Quote.StoreTimeZoneId));

    public string AsapDetailText => Strings.Format("Checkout.AsapDetail.Format", Store.AsapEstimateMinutes);

    /// <summary>ORDER-FR-001: the store stopped accepting orders or is closed now.</summary>
    public string StoreNotAcceptingText => Asap switch
    {
        AsapAvailability.NotAccepting => Strings.Format("Checkout.StoreNotAccepting.Format", Store.Name,
            string.IsNullOrWhiteSpace(Store.NotAcceptingOrdersReason) ? Strings.Get("Checkout.StoreNotAccepting.NoReason") : Store.NotAcceptingOrdersReason),
        AsapAvailability.Closed => Strings.Format("Checkout.StoreClosed.Format", Store.Name),
        _ => "",
    };

    public string BlockedText => IsBlocked ? Strings.Get("Checkout.Blocked.Message") : "";

    public IImmutableList<OrderLineView> Lines =>
        Quote?.Lines.Select(l => OrderLineView.From("Checkout", l)).ToImmutableList() ?? ImmutableList<OrderLineView>.Empty;

    public string SubtotalText => Quote is null ? "" : OrderText.Money(Quote.Subtotal);

    public bool HasDiscount => Quote is { } q && q.Discount.Amount > 0;

    public string DiscountText => Quote is null ? "" : "−" + OrderText.Money(Quote.Discount);

    public string TaxLabel => Strings.Format("Checkout.TaxLabel.Format", (Store.TaxRate * 100m).ToString("0.##", System.Globalization.CultureInfo.CurrentCulture));

    public string TaxText => Quote is null ? "" : OrderText.Money(Quote.Tax);

    public string TotalText => Quote is null ? "" : OrderText.Money(Quote.Total);

    /// <summary>US-ORDER-01 S4: rendered only when the device offers it (D-03).</summary>
    public bool ShowApplePay => PaymentMethods.Contains(PaymentMethodType.ApplePay);

    /// <summary>US-ORDER-01 S4: rendered only when the device or browser offers it (D-03).</summary>
    public bool ShowGooglePay => PaymentMethods.Contains(PaymentMethodType.GooglePay);

    /// <summary>Shows the wallet buttons and the "or pay by card" divider.</summary>
    public bool HasWallets => ShowApplePay || ShowGooglePay;

    public string PlaceOrderText => Strings.Format("Checkout.PlaceOrder.Format", TotalText);
}

using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;

namespace HearthCrumb.Presentation.Orders;

/// <summary>An Order plus when it was fetched, with display text for OrderConfirmation and OrderStatus. US-ORDER-01 S5, US-ORDER-02.</summary>
public sealed record OrderView(Order Order, DateTimeOffset FetchedAt, string LinePrefix = "OrderConfirmation")
{
    public string OrderNumberText => "#" + Order.OrderNumber;

    public string TitleText => Strings.Format("OrderStatus.Title.Format", Order.OrderNumber);

    public string ThanksText
    {
        get
        {
            var first = Order.Customer.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrEmpty(first) ? Strings.Get("OrderConfirmation.ThanksNoName") : Strings.Format("OrderConfirmation.Thanks.Format", first);
        }
    }

    /// <summary>ORDER-FR-007: text, never color alone (NFR-A11Y-04).</summary>
    public string StatusText => OrderText.Status(Order.Status);

    public bool IsReady => Order.Status == OrderStatus.ReadyForPickup;

    public bool IsCancelled => Order.Status == OrderStatus.Cancelled;

    public string StatusGlyph => Order.Status switch
    {
        OrderStatus.ReadyForPickup or OrderStatus.PickedUp => "",
        OrderStatus.Cancelled => "",
        OrderStatus.Preparing => "",
        _ => "",
    };

    /// <summary>ASAP estimate (scheduled pickup is US-ORDER-03), on the store's clock (PCR-01).</summary>
    public string EstimateText => Order.Status switch
    {
        OrderStatus.ReadyForPickup => Strings.Format("OrderStatus.ReadySince.Format", OrderText.Time(ReachedAt(OrderStatus.ReadyForPickup) ?? Order.UpdatedAt, Order.StoreTimeZoneId)),
        OrderStatus.PickedUp => Strings.Format("OrderStatus.PickedUpAt.Format", OrderText.Time(ReachedAt(OrderStatus.PickedUp) ?? Order.UpdatedAt, Order.StoreTimeZoneId)),
        OrderStatus.Cancelled => "",
        _ => Strings.Format("Order.ReadyAbout.Format", OrderText.Time(Order.EstimatedReadyAt, Order.StoreTimeZoneId)),
    };

    /// <summary>"Ready about 8:00 AM today": time and day on the store's clock (PCR-01, STORE-FR-004).</summary>
    public string PickupTimeText => OrderText.PickupTime(Order.EstimatedReadyAt, FetchedAt, Order.StoreTimeZoneId);

    public string StoreName => Order.StoreName;

    public string StoreAddress => Order.StoreAddress;

    public string StorePhoneText => OrderText.Phone(Order.StorePhone);

    /// <summary>US-ORDER-02 S3.</summary>
    public string PickupInstructions => IsReady ? Order.PickupInstructions ?? Strings.Format("OrderStatus.PickupInstructions.Default", Order.OrderNumber) : "";

    public string ItemSummary => string.Join(", ", Order.Lines.Select(l => l.Quantity > 1 ? $"{l.Quantity}× {l.ItemName}" : l.ItemName));

    public IImmutableList<OrderLineView> Lines => Order.Lines.Select(l => OrderLineView.From(LinePrefix, l)).ToImmutableList();

    public string SubtotalText => OrderText.Money(Order.Subtotal);

    public string TaxText => OrderText.Money(Order.Tax);

    public string TotalText => OrderText.Money(Order.Total);

    public string PaidWithText => Order.Payment.Last4 is { } last4
        ? Strings.Format("Order.PaidWith.Format", Order.Payment.Brand ?? Strings.Get("Order.PaidWith.Card"), last4)
        : "";

    public string Email => Order.Customer.Email;

    public string LastUpdatedText => Strings.Format("OrderStatus.LastUpdated.Format", OrderText.Time(FetchedAt, Order.StoreTimeZoneId));

    /// <summary>Navigation data for OrderStatus.</summary>
    public OrderLink Link => new(null, Order.OrderId);

    private DateTimeOffset? ReachedAt(OrderStatus status) => Order.History.LastOrDefault(h => h.Status == status)?.At;
}

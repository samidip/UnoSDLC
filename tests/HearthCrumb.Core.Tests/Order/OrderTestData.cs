using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Core.Tests.Order;

internal static class OrderTestData
{
    public static readonly DateTimeOffset Morning = new(2026, 12, 7, 7, 30, 0, TimeSpan.FromHours(-8));

    public static CheckoutQuote Quote(decimal subtotal = 10.35m, decimal discount = 0m, decimal tax = 1.06m, decimal? total = null, decimal? deliveryFee = null) =>
        new("q1", "elm-street", "America/Los_Angeles", ImmutableList.Create(Line()), Money.Usd(subtotal), Money.Usd(discount), Money.Usd(tax),
            deliveryFee is null ? null : Money.Usd(deliveryFee.Value),
            Money.Usd(total ?? subtotal - discount + tax + (deliveryFee ?? 0m)), Morning.AddMinutes(15), Morning.AddMinutes(15));

    public static OrderLine Line() =>
        new("l1", "almond-croissant", "Almond croissant", ImmutableList<OrderLineOption>.Empty, 1, null, Money.Usd(4.75m), Money.Usd(4.75m));

    public static CustomerContact Rosa => new("Rosa Alvarez", "rosa.alvarez@example.com", "(206) 555-0187");

    public static CheckoutDraft Draft(CustomerContact? contact = null, PaymentMethodType? method = PaymentMethodType.Card) =>
        new("elm-street", "cart-1", FulfillmentMethod.Pickup, PickupTime.Asap(Morning.AddMinutes(15)), contact ?? Rosa, method, null);

    public static HearthCrumb.Models.Order AnOrder(OrderStatus status = OrderStatus.Received, DateTimeOffset? updatedAt = null) =>
        new("o1", "A142", "elm-street", "Elm Street", "1420 Elm Street, Seattle, WA 98101", "+12065550100", "America/Los_Angeles", Rosa, null,
            FulfillmentMethod.Pickup, PickupTime.Asap(Morning.AddMinutes(15)), null, ImmutableList.Create(Line()),
            Money.Usd(4.75m), Money.Zero, Money.Usd(0.49m), Money.Usd(5.24m),
            new Payment("p1", PaymentMethodType.Card, "Visa", "4242", Money.Usd(5.24m), PaymentOutcome.Captured, "ch_1", ImmutableList<Refund>.Empty),
            status, ImmutableList.Create(new OrderStatusEvent(OrderStatus.Received, Morning, StatusEventSource.System)),
            Morning.AddMinutes(15), null, "tok", Morning, updatedAt ?? Morning);
}

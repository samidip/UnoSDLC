using System.Collections.Immutable;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// The simulated back-office behind the Order mock services: quotes, an idempotency ledger keyed by
/// <c>Idempotency-Key</c>, a charge log, and status progression driven by <see cref="IMockControl.AdvanceOrderStatus"/>.
/// Order of checks on submit (research R-02): replay → quote → store acceptance → charge. Publishes
/// <c>EntityMessage&lt;Order&gt;</c> on create and status change. US-ORDER-01, US-ORDER-02. ORDER-FR-001, ORDER-FR-005,
/// ORDER-FR-007, NFR-REL-03.
/// </summary>
public sealed class MockOrderBackOffice(IServiceProvider services, IClock clock, IMessenger messenger)
{
    public const string ActiveOrderId = "order-a142";
    public const string ActiveOrderNumber = "A142";
    public const string ActiveOrderToken = "gst_a142_Zx9kQ2mN7pL4vR8tW1yB";

    private readonly object _data = new();
    private readonly SemaphoreSlim _submitGate = new(1, 1);
    private readonly Dictionary<string, Order> _orders = new();
    private readonly Dictionary<string, (CheckoutQuote Quote, string StoreId)> _quotes = new();
    private readonly Dictionary<Guid, SubmitResult> _ledger = new();
    private int _nextNumber = 143;
    private int _charges;

    /// <summary>Raised after any order is created or changes status (drives the mock status streams).</summary>
    public event EventHandler<Order>? OrderChanged;

    /// <summary>Number of successful charges (SC-ORDER-002: at most one per attempt).</summary>
    public int ChargeCount { get { lock (_data) return _charges; } }

    public IReadOnlyList<Order> Orders { get { lock (_data) return _orders.Values.OrderByDescending(o => o.CreatedAt).ToList(); } }

    public Order? Find(string orderId) { lock (_data) return _orders.GetValueOrDefault(orderId); }

    public Order? FindByToken(string token) { lock (_data) return _orders.Values.FirstOrDefault(o => o.StatusToken == token); }

    /// <summary>Most recent active order, or null. ORDER-FR-008.</summary>
    public Order? LatestActive() { lock (_data) return _orders.Values.Where(o => o.IsActive).OrderByDescending(o => o.CreatedAt).FirstOrDefault(); }

    public async ValueTask<Store> GetStoreAsync(string storeId, CancellationToken ct)
    {
        if (services.GetService<IStoreService>() is { } storeService)
        {
            try
            {
                if (await storeService.GetStoreAsync(storeId, ct) is { } live) return live;
            }
            catch (NotImplementedException) { }
        }
        return SeedLoader.Load<IImmutableList<Store>>("stores.json").FirstOrDefault(s => s.Id == storeId)
            ?? throw new KeyNotFoundException($"Unknown store '{storeId}'");
    }

    /// <summary>Prices valid Cart Lines for the store: subtotal, tax at <see cref="Store.TaxRate"/>, ASAP estimate. ORDER-FR-002.</summary>
    public CheckoutQuote CreateQuote(Cart cart, Store store)
    {
        var now = clock.Now;
        var lines = cart.Lines
            .Where(l => l.Validation is CartLineValidation.Valid or CartLineValidation.AvailableLater or CartLineValidation.Unverified)
            .Select(ToOrderLine)
            .ToImmutableList();
        var subtotal = lines.Aggregate(Money.Zero, (sum, l) => sum + l.LineTotal).Round();
        var discount = Money.Zero; // promos (004 US-CART-06) are not in WI-ORDER-01a
        var tax = ((subtotal - discount) * store.TaxRate).Round();
        var quote = new CheckoutQuote(
            QuoteId: "q_" + Guid.NewGuid().ToString("N")[..12],
            StoreId: store.Id,
            StoreTimeZoneId: store.TimeZoneId,
            Lines: lines,
            Subtotal: subtotal,
            Discount: discount,
            Tax: tax,
            DeliveryFee: null,
            Total: subtotal - discount + tax,
            AsapEstimate: PickupSlotRules.EarliestAsap(now, store.AsapEstimateMinutes),
            ExpiresAt: now.AddMinutes(15));
        lock (_data) _quotes[quote.QuoteId] = (quote, store.Id);
        return quote;
    }

    /// <summary>Idempotent submit (research R-02). ORDER-FR-001, ORDER-FR-005, NFR-REL-03.</summary>
    public async Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid key, CancellationToken ct)
    {
        var control = services.GetRequiredService<MockControl>();
        SubmitResult result;
        await _submitGate.WaitAsync(ct);
        try
        {
            // ORDER-FR-005: a replay returns the original result, never a second Order or charge
            lock (_data)
            {
                if (_ledger.TryGetValue(key, out var stored) && stored.State is AttemptState.Succeeded or AttemptState.Declined)
                    return stored with { Replayed = true };
            }

            CheckoutQuote? quote;
            lock (_data) quote = _quotes.GetValueOrDefault(submission.QuoteId).Quote;
            if (quote is null || quote.ExpiresAt < clock.Now)
            {
                return Record(key, new SubmitResult(AttemptState.Conflict, null, CheckoutConflict.QuoteChanged, null, false, null));
            }

            // ORDER-FR-001: store acceptance before any charge
            var store = await GetStoreAsync(quote.StoreId, ct);
            if (StoreRefuses(store))
            {
                return Record(key, new SubmitResult(AttemptState.Conflict, null, CheckoutConflict.StoreNotAccepting, store.NotAcceptingOrdersReason, false, null));
            }

            // Charge (mock processor). FailNextPayment declines exactly one charge.
            if (control.TakePaymentDecline() is { } declineCode)
            {
                result = Record(key, new SubmitResult(AttemptState.Declined, null, null, declineCode, false, null));
            }
            else
            {
                var order = CreateOrder(submission, quote, store);
                lock (_data)
                {
                    _charges++;
                    _orders[order.OrderId] = order;
                }
                result = Record(key, new SubmitResult(AttemptState.Succeeded, order, null, null, false, null));
                Publish(EntityChange.Created, order);
            }
        }
        finally
        {
            _submitGate.Release();
        }

        // NFR-REL-03: processed, but the client never sees the response
        if (control.TakeDropSubmit()) throw new TimeoutException("Submit response lost (mock)");
        return result;
    }

    /// <summary><c>GET /checkout/attempts/{key}</c>: NotFound when the submit never reached the back-office. NFR-REL-03.</summary>
    public SubmitResult ResolveAttempt(Guid key)
    {
        lock (_data)
        {
            return _ledger.TryGetValue(key, out var stored)
                ? stored with { Replayed = true }
                : new SubmitResult(AttemptState.NotFound, null, null, null, false, null);
        }
    }

    /// <summary>One valid step forward for the order (or the latest active one). ORDER-FR-007.</summary>
    public bool Advance(string? orderNumber)
    {
        Order? updated = null;
        lock (_data)
        {
            var order = orderNumber is null
                ? _orders.Values.Where(o => o.IsActive).OrderByDescending(o => o.CreatedAt).FirstOrDefault()
                : _orders.Values.FirstOrDefault(o => o.OrderNumber == orderNumber);
            if (order is null) return false;
            if (OrderStatusRules.Next(order.Status, order.Fulfillment) is not { } next) return false;
            var at = clock.Now < order.UpdatedAt ? order.UpdatedAt : clock.Now;
            updated = OrderStatusRules.Apply(order, new OrderStatusEvent(next, at, StatusEventSource.Store));
            if (next == OrderStatus.ReadyForPickup)
            {
                updated = updated with { PickupInstructions = $"Pickup shelf by the door. Show order #{order.OrderNumber}." };
            }
            _orders[order.OrderId] = updated;
        }
        Publish(EntityChange.Updated, updated);
        return true;
    }

    /// <summary>The shared scenario's active order: #A142 at Elm Street for Maya (scenario.json).</summary>
    public void SeedActiveOrder(OrderStatus status)
    {
        var now = clock.Now;
        var store = SeedLoader.Load<IImmutableList<Store>>("stores.json").First(s => s.Id == "elm-street");
        var created = now.AddMinutes(-4);
        var lines = ImmutableList.Create(
            new OrderLine("a142-1", "latte", "Latte",
                ImmutableList.Create(new OrderLineOption("Large", Money.Usd(0.75m)), new OrderLineOption("Oat milk", Money.Usd(0.70m))),
                1, null, Money.Usd(5.60m), Money.Usd(5.60m)),
            new OrderLine("a142-2", "almond-croissant", "Almond croissant", ImmutableList<OrderLineOption>.Empty,
                1, null, Money.Usd(4.75m), Money.Usd(4.75m)));
        var subtotal = Money.Usd(10.35m);
        var tax = (subtotal * store.TaxRate).Round();
        var history = ImmutableList.Create(new OrderStatusEvent(OrderStatus.Received, created, StatusEventSource.System));
        var order = new Order(
            ActiveOrderId, ActiveOrderNumber, store.Id, store.Name, store.Address.FormatSingleLine(), store.Phone, store.TimeZoneId,
            new CustomerContact("Maya Chen", "maya@example.com", "+12065550142"), "maya", FulfillmentMethod.Pickup,
            PickupTime.Asap(created.AddMinutes(store.AsapEstimateMinutes)), null, lines, subtotal, Money.Zero, tax, subtotal + tax,
            new Payment("pay_a142", PaymentMethodType.Card, "Visa", "4242", subtotal + tax, PaymentOutcome.Captured, "ch_mock_a142",
                ImmutableList<Refund>.Empty),
            OrderStatus.Received, history, created.AddMinutes(store.AsapEstimateMinutes), null, ActiveOrderToken, created, created);
        var steps = OrderStatusRules.Steps(FulfillmentMethod.Pickup);
        var minute = 1;
        foreach (var step in steps.Skip(1).TakeWhile(_ => order.Status != status))
        {
            order = OrderStatusRules.Apply(order, new OrderStatusEvent(step, created.AddMinutes(minute++), StatusEventSource.Store));
        }
        if (order.Status == OrderStatus.ReadyForPickup)
            order = order with { PickupInstructions = $"Pickup shelf by the door. Show order #{order.OrderNumber}." };
        lock (_data) _orders[order.OrderId] = order;
        Publish(EntityChange.Created, order);
    }

    public void Reset()
    {
        lock (_data)
        {
            _orders.Clear();
            _quotes.Clear();
            _ledger.Clear();
            _charges = 0;
            _nextNumber = 143;
        }
    }

    private bool StoreRefuses(Store store)
    {
        try
        {
            return PickupSlotRules.CheckAsap(store, clock.Now) != AsapAvailability.Available;
        }
        catch (NotImplementedException)
        {
            return !store.IsActive || !store.IsAcceptingOrders;
        }
    }

    private SubmitResult Record(Guid key, SubmitResult result)
    {
        lock (_data) _ledger[key] = result;
        return result;
    }

    private Order CreateOrder(OrderSubmission submission, CheckoutQuote quote, Store store)
    {
        var now = clock.Now;
        string number;
        lock (_data) number = "A" + _nextNumber++;
        var token = submission.PaymentToken;
        var estimate = PickupSlotRules.EarliestAsap(now, store.AsapEstimateMinutes);
        return new Order(
            OrderId: "order-" + Guid.NewGuid().ToString("N")[..12],
            OrderNumber: number,
            StoreId: store.Id,
            StoreName: store.Name,
            StoreAddress: store.Address.FormatSingleLine(),
            StorePhone: store.Phone,
            // PCR-01: snapshot the zone with the rest of the store, so the order reads on the store's clock without its Store
            StoreTimeZoneId: store.TimeZoneId,
            Customer: submission.CustomerContact,
            MemberId: null,
            Fulfillment: submission.Fulfillment,
            PickupTime: submission.PickupTime.Kind == PickupTimeKind.Asap ? PickupTime.Asap(estimate) : submission.PickupTime,
            Delivery: null,
            Lines: quote.Lines,
            Subtotal: quote.Subtotal,
            Discount: quote.Discount,
            Tax: quote.Tax,
            Total: quote.Total,
            // NFR-SEC-01: only method, brand, last 4 and an opaque reference are kept
            Payment: new Payment("pay_" + Guid.NewGuid().ToString("N")[..10], token.Method, token.Brand, token.Last4, quote.Total,
                PaymentOutcome.Captured, "ch_mock_" + Guid.NewGuid().ToString("N")[..10], ImmutableList<Refund>.Empty),
            Status: OrderStatus.Received,
            History: ImmutableList.Create(new OrderStatusEvent(OrderStatus.Received, now, StatusEventSource.System)),
            EstimatedReadyAt: estimate,
            PickupInstructions: null,
            StatusToken: "gst_" + Convert.ToBase64String(Guid.NewGuid().ToByteArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
            CreatedAt: now,
            UpdatedAt: now);
    }

    private static OrderLine ToOrderLine(CartLine line) => new(
        line.LineId.ToString(),
        line.MenuItemId,
        line.ItemName,
        line.Options.Select(o => new OrderLineOption(o.Name, o.PriceDelta)).ToImmutableList(),
        line.Quantity,
        line.Note,
        line.UnitPrice,
        line.UnitPrice * line.Quantity);

    private void Publish(EntityChange change, Order order)
    {
        messenger.Send(new EntityMessage<Order>(change, order));
        OrderChanged?.Invoke(this, order);
    }
}

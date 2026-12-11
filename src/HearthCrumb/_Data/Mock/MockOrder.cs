using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Mock;

/// <summary>Mock ICheckoutService over MockOrderBackOffice. US-ORDER-01 (WI-ORDER-01a).</summary>
public sealed class MockCheckoutService(MockControl control, MockOrderBackOffice backOffice, IServiceProvider services) : ICheckoutService
{
    private const string Area = "ORDER";

    public async Task<CheckoutQuote> GetQuoteAsync(CheckoutDraft draft, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        var cart = (ICartService?)services.GetService(typeof(ICartService))
            ?? throw new InvalidOperationException("ICartService is not registered (004-cart).");
        var current = await cart.GetCartAsync(ct);
        if (current is null || current.IsEmpty || current.CartId != draft.CartId)
            throw new InvalidOperationException("The Cart changed; return to the Cart.");
        var store = await backOffice.GetStoreAsync(draft.StoreId, ct);
        return backOffice.CreateQuote(current, store);
    }

    public async Task<IImmutableList<PickupSlot>> GetPickupSlotsAsync(string storeId, DateOnly date, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return ImmutableList<PickupSlot>.Empty;
    }

    public async Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid idempotencyKey, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return await backOffice.SubmitAsync(submission, idempotencyKey, ct);
    }

    public async Task<SubmitResult> ResolveAttemptAsync(Guid idempotencyKey, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.ResolveAttempt(idempotencyKey);
    }

    public Task<DeliveryQuote> GetDeliveryQuoteAsync(string storeId, DeliveryDetails address, CancellationToken ct) =>
        throw new NotSupportedException("Delivery is R3 (PD-08).");
}

/// <summary>The simulated back-office behind the Order mock services.</summary>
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

    public event EventHandler<Order>? OrderChanged;

    public int ChargeCount { get { lock (_data) return _charges; } }

    public IReadOnlyList<Order> Orders { get { lock (_data) return _orders.Values.OrderByDescending(o => o.CreatedAt).ToList(); } }

    public Order? Find(string orderId) { lock (_data) return _orders.GetValueOrDefault(orderId); }

    public Order? FindByToken(string token) { lock (_data) return _orders.Values.FirstOrDefault(o => o.StatusToken == token); }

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

    public CheckoutQuote CreateQuote(Cart cart, Store store)
    {
        var now = clock.Now;
        var lines = cart.Lines
            .Where(l => l.Validation is CartLineValidation.Valid or CartLineValidation.AvailableLater or CartLineValidation.Unverified)
            .Select(ToOrderLine)
            .ToImmutableList();
        var subtotal = lines.Aggregate(Money.Zero, (sum, l) => sum + l.LineTotal).Round();
        var discount = Money.Zero;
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

    public async Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid key, CancellationToken ct)
    {
        var control = services.GetRequiredService<MockControl>();
        SubmitResult result;
        await _submitGate.WaitAsync(ct);
        try
        {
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

            var store = await GetStoreAsync(quote.StoreId, ct);
            if (StoreRefuses(store))
            {
                return Record(key, new SubmitResult(AttemptState.Conflict, null, CheckoutConflict.StoreNotAccepting, store.NotAcceptingOrdersReason, false, null));
            }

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

        if (control.TakeDropSubmit()) throw new TimeoutException("Submit response lost (mock)");
        return result;
    }

    public SubmitResult ResolveAttempt(Guid key)
    {
        lock (_data)
        {
            return _ledger.TryGetValue(key, out var stored)
                ? stored with { Replayed = true }
                : new SubmitResult(AttemptState.NotFound, null, null, null, false, null);
        }
    }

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

/// <summary>Mock IOrderService status members over MockOrderBackOffice.</summary>
public sealed class MockOrderService(MockControl control, MockOrderBackOffice backOffice) : IOrderService
{
    private const string Area = "ORDER";

    public static readonly TimeSpan ActivePollInterval = TimeSpan.FromSeconds(60);

    public async IAsyncEnumerable<Order> ObserveOrderAsync(string orderId, TimeSpan interval, [EnumeratorCancellation] CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        var current = backOffice.Find(orderId) ?? throw new KeyNotFoundException($"Unknown order '{orderId}'");
        await using var poller = new Poller(backOffice, interval, ct);
        yield return current;
        while (await poller.WaitAsync())
        {
            Order? next;
            try
            {
                await control.SimulateRequestAsync(Area, ct);
                next = backOffice.Find(orderId);
            }
            catch (MockFailureException)
            {
                continue;
            }
            if (next is not null && (next.Status != current.Status || next.UpdatedAt != current.UpdatedAt))
            {
                current = next;
                yield return current;
            }
        }
    }

    public async Task<Order> GetOrderAsync(string orderId, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.Find(orderId) ?? throw new KeyNotFoundException($"Unknown order '{orderId}'");
    }

    public async Task<Order> GetOrderByLinkAsync(string statusToken, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.FindByToken(statusToken) ?? throw new KeyNotFoundException("This link is no longer valid");
    }

    public async IAsyncEnumerable<Order?> ObserveActiveOrderAsync([EnumeratorCancellation] CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        await using var poller = new Poller(backOffice, ActivePollInterval, ct);
        var current = backOffice.LatestActive();
        yield return current;
        while (await poller.WaitAsync())
        {
            Order? next;
            try
            {
                await control.SimulateRequestAsync(Area, ct);
                next = backOffice.LatestActive();
            }
            catch (MockFailureException)
            {
                continue;
            }
            if (next?.OrderId != current?.OrderId || next?.Status != current?.Status || next?.UpdatedAt != current?.UpdatedAt)
            {
                current = next;
                yield return current;
            }
        }
    }

    public async Task<Order?> GetLatestOrderAsync(CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.Orders.FirstOrDefault();
    }

    public async Task ResendConfirmationAsync(string orderId, string email, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        _ = backOffice.Find(orderId) ?? throw new KeyNotFoundException($"Unknown order '{orderId}'");
    }

    public Task<OrderPage> GetOrdersAsync(string? cursor, int limit, CancellationToken ct) => throw new NotImplementedException("US-ORDER-04 (I5)");

    public Task<CancelResult> CancelAsync(string orderId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-06 (I7)");

    public Task<ReorderPlan> GetReorderPlanAsync(string orderId, string storeId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-05 (I5)");

    public Task<Receipt> GetReceiptAsync(string orderId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-04 (I5)");

    public Task ClaimGuestOrdersAsync(CancellationToken ct) => throw new NotImplementedException("ORDER-FR-014 (I5)");

    public Task RegisterPushDeviceAsync(PushRegistration registration, CancellationToken ct) => throw new NotImplementedException("US-ORDER-07 (I7)");

    private sealed class Poller : IAsyncDisposable
    {
        private readonly MockOrderBackOffice _backOffice;
        private readonly TimeSpan _interval;
        private readonly CancellationToken _ct;
        private readonly SemaphoreSlim _signal = new(0);

        public Poller(MockOrderBackOffice backOffice, TimeSpan interval, CancellationToken ct)
        {
            (_backOffice, _interval, _ct) = (backOffice, interval, ct);
            _backOffice.OrderChanged += OnChanged;
        }

        public async ValueTask<bool> WaitAsync()
        {
            try
            {
                await _signal.WaitAsync(_interval, _ct);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            while (_signal.Wait(0)) { }
            return !_ct.IsCancellationRequested;
        }

        public ValueTask DisposeAsync()
        {
            _backOffice.OrderChanged -= OnChanged;
            _signal.Dispose();
            return ValueTask.CompletedTask;
        }

        private void OnChanged(object? sender, Order order)
        {
            try { _signal.Release(); } catch (ObjectDisposedException) { }
        }
    }
}

using System.Runtime.CompilerServices;
using HearthCrumb.Models;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Mock <see cref="IOrderService"/> status members over <see cref="MockOrderBackOffice"/>: a poll every
/// <c>interval</c> that also wakes immediately when the back-office changes an order. After the first value, failed
/// polls (offline) keep the last known order on screen instead of erroring (D-09). US-ORDER-02. ORDER-FR-007,
/// ORDER-FR-008, ORDER-FR-009. History, cancel, reorder, receipts and push are later work items (I5/I7).
/// </summary>
public sealed class MockOrderService(MockControl control, MockOrderBackOffice backOffice) : IOrderService
{
    private const string Area = "ORDER";

    /// <summary>Banner poll (research R-03).</summary>
    public static readonly TimeSpan ActivePollInterval = TimeSpan.FromSeconds(60);

    /// <summary>ORDER-FR-007, SC-ORDER-004.</summary>
    public async IAsyncEnumerable<Order> ObserveOrderAsync(string orderId, TimeSpan interval, [EnumeratorCancellation] CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        var current = backOffice.Find(orderId) ?? throw new KeyNotFoundException($"Unknown order '{orderId}'");
        await using var poller = new Poller(backOffice, interval, ct); // subscribes now, before the first value is handed out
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
                continue; // D-09: keep the last known status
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

    /// <summary>Sign-in free (ORDER-FR-009).</summary>
    public async Task<Order> GetOrderByLinkAsync(string statusToken, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.FindByToken(statusToken) ?? throw new KeyNotFoundException("This link is no longer valid");
    }

    /// <summary>Latest active order or null; yields on change. ORDER-FR-008.</summary>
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

    // Later work items (I5 history, I5 reorder, I7 cancel/push). Not part of WI-ORDER-01a / WI-ORDER-02.
    public Task<OrderPage> GetOrdersAsync(string? cursor, int limit, CancellationToken ct) => throw new NotImplementedException("US-ORDER-04 (I5)");

    public Task<CancelResult> CancelAsync(string orderId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-06 (I7)");

    public Task<ReorderPlan> GetReorderPlanAsync(string orderId, string storeId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-05 (I5)");

    public Task<Receipt> GetReceiptAsync(string orderId, CancellationToken ct) => throw new NotImplementedException("US-ORDER-04 (I5)");

    public Task ClaimGuestOrdersAsync(CancellationToken ct) => throw new NotImplementedException("ORDER-FR-014 (I5)");

    public Task RegisterPushDeviceAsync(PushRegistration registration, CancellationToken ct) => throw new NotImplementedException("US-ORDER-07 (I7)");

    /// <summary>
    /// Wakes once per interval, or early when the back-office changes an order. Subscribes on construction, so a
    /// change between polls is never missed.
    /// </summary>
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

        /// <summary>False when cancelled.</summary>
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

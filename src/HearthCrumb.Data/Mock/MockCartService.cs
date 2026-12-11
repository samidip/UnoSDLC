using System.Collections.Immutable;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// The device's Cart in Mock mode: local-first, single source of truth (research R1). US-CART-01, US-CART-02, US-CART-03, US-CART-04.
/// <list type="bullet">
/// <item>Persists the Cart durably in <see cref="IOfflineCache"/> under <see cref="CurrentKey"/> after every change (CART-FR-007);
/// a Cart untouched for 7 days is cleared on load with an <see cref="CartNoticeKind.Expired"/> notice (CART-FR-010).</item>
/// <item>All business decisions come from <see cref="CartRules"/> / <see cref="CartSyncRules"/>; mutations are serialized so concurrent
/// duplicate requests add once (CART-FR-015).</item>
/// <item>Publishes <c>EntityMessage&lt;Cart&gt;</c>, <c>EntityMessage&lt;CartLine&gt;</c> and <see cref="CartAddAttemptedMessage"/>.</item>
/// <item>Member Carts sync with <see cref="MockCartServer"/>: every local change becomes an outbox operation (<see cref="OutboxKey"/>),
/// sent at once when online and replayed on reconnect; a poll every <c>Cart:SyncIntervalSeconds</c> (5 s) reconciles per line
/// (CART-FR-008). Signing in merges the Guest Cart (CART-FR-009); signing out leaves an empty Guest Cart (research R11).
/// In Mock mode <see cref="IMockControl.SignInAs"/> stands in for the 006 sign-in/out calls.</item>
/// <item>Revalidates against 002's menu and availability (+ <see cref="MockControl.PriceOverrides"/> /
/// <see cref="MockControl.OptionAvailabilityOverrides"/>) on Cart open, store change and checkout start (CART-FR-011, CART-FR-012).</item>
/// </list>
/// Offline, edits still apply locally (spec edge case "Offline"); other simulated failures surface as errors.
/// Notes (US-CART-05) and promo codes (US-CART-06) arrive in I9.
/// </summary>
public sealed class MockCartService : ICartService, IDisposable
{
    /// <summary>Persistence key of the device Cart (data-model "Persistence keys").</summary>
    public const string CurrentKey = "cart/current";

    /// <summary>Persistence key of the offline outbox (research R4).</summary>
    public const string OutboxKey = "cart/outbox";

    private const string Area = "CART";

    private readonly MockControl _control;
    private readonly IOfflineCache _cache;
    private readonly IClock _clock;
    private readonly IConnectivity _connectivity;
    private readonly IMessenger _messenger;
    private readonly ITelemetry? _telemetry;
    private readonly IConfiguration? _config;
    private readonly IPickupStoreService? _pickupStores;
    private readonly IServiceProvider? _services;
    private readonly MockCartServer? _server;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Timer? _poll;
    private Cart? _cart;
    private ImmutableList<PendingCartOperation>? _outbox;
    private string? _lastSignedIn;
    private bool _disposed;

    public MockCartService(
        MockControl control,
        IOfflineCache cache,
        IClock clock,
        IConnectivity connectivity,
        IMessenger messenger,
        ITelemetry? telemetry = null,
        IConfiguration? config = null,
        IPickupStoreService? pickupStores = null,
        IServiceProvider? services = null,
        MockCartServer? server = null)
    {
        _control = control;
        _cache = cache;
        _clock = clock;
        _connectivity = connectivity;
        _messenger = messenger;
        _telemetry = telemetry;
        _config = config;
        _pickupStores = pickupStores;
        _services = services;
        _server = server;
        _lastSignedIn = control.SignedInMemberId;

        messenger.Register<MockCartService, PickupStoreChangedMessage>(this, static (r, m) => _ = r.OnPickupStoreChangedAsync(m));
        control.Changed += OnControlChanged;
        connectivity.Changed += OnConnectivityChanged;

        if (server is not null)
        {
            // CART-FR-008: poll while signed in (the work is skipped for Guests). Two polls stay under the 10 s target.
            var seconds = int.TryParse(config?["Cart:SyncIntervalSeconds"], out var s) && s > 0 ? s : 5;
            _poll = new Timer(_ => _ = PollAsync(), null, TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(seconds));
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _poll?.Dispose();
        _control.Changed -= OnControlChanged;
        _connectivity.Changed -= OnConnectivityChanged;
        _messenger.UnregisterAll(this);
    }

    public async ValueTask<Cart?> GetCartAsync(CancellationToken ct)
    {
        await SimulateAsync(ct);
        var notify = false;
        Cart cart;
        await _gate.WaitAsync(ct);
        try
        {
            notify = _cart is null;
            cart = await EnsureLoadedAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
        if (notify && cart.Notices.Count > 0) _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
        return cart;
    }

    /// <summary>Mock override, then configuration <c>Cart:MaxPerLine</c>/<c>Cart:MaxPerCart</c>, then 24/100. CART-FR-003, D-06.</summary>
    public ValueTask<CartLimits> GetLimitsAsync(CancellationToken ct) => ValueTask.FromResult(CurrentLimits());

    public async ValueTask<CartMutationResult> AddLineAsync(AddToCartRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await SimulateAsync(ct);
        CartMutationResult result;
        var limits = CurrentLimits();
        await _gate.WaitAsync(ct);
        try
        {
            var cart = await EnsureLoadedAsync(ct);
            result = CartRules.AddLine(cart, request, limits, _clock.Now);
            if (result.Outcome is CartMutationOutcome.Added or CartMutationOutcome.Merged)
            {
                await CommitAsync(result.Cart, ct);
            }
        }
        finally
        {
            _gate.Release();
        }

        switch (result.Outcome)
        {
            case CartMutationOutcome.Added:
            case CartMutationOutcome.Merged:
                _messenger.Send(new EntityMessage<CartLine>(
                    result.Outcome == CartMutationOutcome.Added ? EntityChange.Created : EntityChange.Updated, result.Line!));
                _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, result.Cart));
                Track(TelemetryEvents.CartLineAdded, ("menuItemId", request.MenuItemId), ("quantity", request.Quantity),
                    ("outcome", result.Outcome.ToString()), ("itemCount", result.Cart.ItemCount));
                break;
            case CartMutationOutcome.Duplicate:
                Track(TelemetryEvents.CartAddDuplicateIgnored, ("source", "request"));
                break;
            case CartMutationOutcome.LineLimitReached:
                Track(TelemetryEvents.CartLimitReached, ("limit", "line"));
                break;
            case CartMutationOutcome.CartLimitReached:
                Track(TelemetryEvents.CartLimitReached, ("limit", "cart"));
                break;
        }

        if (result.Outcome != CartMutationOutcome.Duplicate)
        {
            _messenger.Send(new CartAddAttemptedMessage(request, result, limits));
        }
        return result;
    }

    public async ValueTask<CartMutationResult> SetQuantityAsync(Guid lineId, int quantity, CancellationToken ct)
    {
        int? from = null;
        var result = await MutateLineAsync(cart =>
        {
            from = cart.Lines.FirstOrDefault(l => l.LineId == lineId)?.Quantity;
            return CartRules.SetQuantity(cart, lineId, quantity, CurrentLimits(), _clock.Now);
        }, ct);
        if (result.Outcome is CartMutationOutcome.Updated or CartMutationOutcome.Removed)
            Track(TelemetryEvents.CartLineQuantityChanged, ("from", from), ("to", quantity));
        if (result.Outcome == CartMutationOutcome.Removed)
            Track(TelemetryEvents.CartLineRemoved, ("menuItemId", result.Line?.MenuItemId));
        TrackLimit(result);
        return result;
    }

    /// <summary>US-CART-02 S3: in place (same LineId and position); merges into an identical other line. CART-FR-006.</summary>
    public async ValueTask<CartMutationResult> ReplaceLineAsync(Guid lineId, CartLine edited, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(edited);
        Guid? removedId = null;
        var result = await MutateLineAsync(cart =>
        {
            var r = CartRules.ReplaceLine(cart, lineId, edited, CurrentLimits(), _clock.Now);
            if (r.Outcome == CartMutationOutcome.Merged) removedId = lineId;
            return r;
        }, ct);
        if (removedId is { } gone)
        {
            // The edited line merged into another one: tell list observers it is gone.
            _messenger.Send(new EntityMessage<CartLine>(EntityChange.Deleted, edited with { LineId = gone }));
        }
        if (result.Outcome is CartMutationOutcome.Updated or CartMutationOutcome.Merged)
            Track(TelemetryEvents.CartLineEdited, ("menuItemId", edited.MenuItemId), ("merged", result.Outcome == CartMutationOutcome.Merged));
        TrackLimit(result);
        return result;
    }

    public async ValueTask<CartMutationResult> RemoveLineAsync(Guid lineId, CancellationToken ct)
    {
        var result = await MutateLineAsync(cart => CartRules.RemoveLine(cart, lineId, _clock.Now), ct);
        Track(TelemetryEvents.CartLineRemoved, ("menuItemId", result.Line?.MenuItemId));
        return result;
    }

    /// <summary>US-CART-02 S4: undo puts the line back at its previous position. CART-FR-006.</summary>
    public async ValueTask<CartMutationResult> RestoreLineAsync(CartLine line, int index, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(line);
        var result = await MutateLineAsync(cart => CartRules.RestoreLine(cart, line, index, _clock.Now, CurrentLimits()), ct);
        if (result.Outcome is CartMutationOutcome.Restored or CartMutationOutcome.Merged)
            Track(TelemetryEvents.CartLineRestored, ("menuItemId", line.MenuItemId));
        TrackLimit(result);
        return result;
    }

    public ValueTask<CartMutationResult> SetNoteAsync(Guid lineId, string? note, CancellationToken ct) =>
        throw new NotSupportedException("Line notes arrive in I9 (US-CART-05).");

    public ValueTask<PromoValidationResult> ApplyPromoAsync(string code, CancellationToken ct) =>
        throw new NotSupportedException("Promo codes arrive in I9 (US-CART-06).");

    /// <summary>
    /// US-CART-04: re-flags and re-prices every line for the Cart's store (CART-FR-011, CART-FR-012). Offline, or when the menu can't
    /// be read, the lines keep their state and the blockers say why (D-09). A store change adds a <see cref="CartNoticeKind.StoreChanged"/>
    /// summary; a price change on another trigger adds a <see cref="CartNoticeKind.PriceChanged"/> notice.
    /// </summary>
    public async ValueTask<CartRevalidationResult> RevalidateAsync(RevalidationTrigger trigger, CancellationToken ct)
    {
        if (trigger == RevalidationTrigger.CartOpened && _control.ConsumeCartOpenFailure())
            throw new MockFailureException("Cart could not be loaded (mock scenario cart-load-error)");
        var cart = await GetCartAsync(ct) ?? throw new InvalidOperationException("No Cart");
        var online = _connectivity.IsOnline;
        CartRevalidationResult result;
        var input = online && !cart.IsEmpty && !string.IsNullOrEmpty(cart.StoreId) ? await ReadMenuAsync(cart.StoreId, ct) : null;
        if (input is null)
        {
            result = new CartRevalidationResult(cart, trigger, ImmutableList<CartLineChange>.Empty, CartRules.CheckoutBlockers(cart, online));
        }
        else
        {
            Cart? committed = null;
            await _gate.WaitAsync(ct);
            try
            {
                // Re-run on the current Cart: it may have changed while the menu was read.
                var current = await EnsureLoadedAsync(ct);
                if (current.StoreId != input.Value.StoreId)
                {
                    result = new CartRevalidationResult(current, trigger, ImmutableList<CartLineChange>.Empty, CartRules.CheckoutBlockers(current, online));
                }
                else
                {
                    result = CartRules.Revalidate(current, input.Value.Availability, input.Value.Items, trigger, _clock.Now, online);
                    var updated = WithRevalidationNotice(result, await StoreNameAsync(current.StoreId, ct));
                    if (!Equals(updated, current) || !result.Cart.Lines.SequenceEqual(current.Lines))
                    {
                        await CommitAsync(updated, ct);
                        committed = updated;
                    }
                    result = result with { Cart = updated };
                }
            }
            finally
            {
                _gate.Release();
            }
            if (committed is not null) _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, committed));
        }

        Track(TelemetryEvents.CartRevalidationCompleted, ("trigger", trigger.ToString()),
            ("flaggedCount", result.Changes.OfType<CartLineChange.Flagged>().Count()),
            ("priceChangedCount", result.Changes.OfType<CartLineChange.PriceChanged>().Count()));
        if (result.CheckoutBlockers.Count > 0)
        {
            Track(TelemetryEvents.CartCheckoutBlocked, ("reasons", string.Join(",", result.CheckoutBlockers)), ("trigger", trigger.ToString()));
        }
        return result;
    }

    /// <summary>
    /// US-CART-03 S3: merges the device's Guest Cart into the signed-in Member's server Cart (CART-FR-009), adds a
    /// <see cref="CartNoticeKind.Merged"/> notice when the Guest Cart contributed anything, and revalidates the result. The device keeps
    /// its CartId so every open view follows. Mock identity: <see cref="IMockControl.SignedInMemberId"/>.
    /// </summary>
    public async ValueTask<CartMergeResult> MergeOnSignInAsync(CancellationToken ct)
    {
        var memberId = _control.SignedInMemberId ?? throw new InvalidOperationException("No signed-in Member (mock: IMockControl.SignInAs).");
        CartMergeResult result;
        await _gate.WaitAsync(ct);
        try
        {
            var device = await EnsureLoadedAsync(ct);
            if (device.Owner is MemberOwner m && m.MemberId == memberId)
            {
                return new CartMergeResult(device, 0, 0, ImmutableList<string>.Empty, ImmutableList<string>.Empty);
            }
            var now = _clock.Now;
            var member = _server?.Get(memberId) ?? NewCart("server-" + memberId) with { Owner = new MemberOwner(memberId), StoreId = device.StoreId };
            result = CartRules.Merge(device, member, CurrentLimits(), now);
            var merged = result.Cart with { CartId = device.CartId, Owner = new MemberOwner(memberId), Notices = device.Notices };
            if (!device.IsEmpty && result.HasChanges) merged = merged with { Notices = merged.Notices.Add(result.ToNotice(now)) };
            if (_server is not null) merged = merged with { ETag = _server.Put(memberId, merged).ETag };
            _cart = merged;
            await _cache.SetAsync(CurrentKey, merged, ct);
            await SaveOutboxAsync(ImmutableList<PendingCartOperation>.Empty, ct);
            result = result with { Cart = merged };
        }
        finally
        {
            _gate.Release();
        }
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, result.Cart));
        Track(TelemetryEvents.CartMerged, ("combinedLines", result.CombinedLines), ("addedLines", result.AddedLines),
            ("capped", result.CappedItemNames.Count), ("dropped", result.DroppedItemNames.Count));
        try
        {
            await RevalidateAsync(RevalidationTrigger.Resumed, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The merged Cart is kept; it is revalidated again when opened.
        }
        return result;
    }

    /// <summary>Sign-out keeps the Member Cart on the server and leaves the device with an empty Guest Cart (research R11).</summary>
    public async ValueTask OnSignedOutAsync(CancellationToken ct) => await ResetAsync(ct);

    public async ValueTask<Cart> RemovePromoAsync(CancellationToken ct) =>
        await MutateAsync(c => c with { AppliedPromo = null, UpdatedAt = _clock.Now }, ct);

    /// <summary>Dismissing a price or store-change notice also clears the lines' "price changed from" tags (data-model PreviousUnitPrice).</summary>
    public async ValueTask<Cart> DismissNoticeAsync(Guid noticeId, CancellationToken ct) =>
        await MutateAsync(c =>
        {
            var notice = c.Notices.FirstOrDefault(n => n.NoticeId == noticeId);
            if (notice is null) return c;
            var lines = notice.Kind is CartNoticeKind.PriceChanged or CartNoticeKind.StoreChanged
                ? c.Lines.Select(l => l.PreviousUnitPrice is null ? l : l with { PreviousUnitPrice = null }).ToImmutableList()
                : c.Lines;
            return c with { Notices = c.Notices.Remove(notice), Lines = lines };
        }, ct);

    /// <summary>Empties the Cart but keeps its id, store and owner (after a successful order, or Reorder Replace).</summary>
    public async ValueTask ClearAsync(CancellationToken ct)
    {
        IImmutableList<CartLine> removed;
        Cart cart;
        await _gate.WaitAsync(ct);
        try
        {
            var current = await EnsureLoadedAsync(ct);
            removed = current.Lines;
            cart = current with { Lines = ImmutableList<CartLine>.Empty, AppliedPromo = null, UpdatedAt = _clock.Now };
            await CommitAsync(cart, ct);
        }
        finally
        {
            _gate.Release();
        }
        foreach (var line in removed) _messenger.Send(new EntityMessage<CartLine>(EntityChange.Deleted, line));
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
    }

    /// <summary>Replaces the device Cart with the given lines (mock scenarios and tests). Notices are cleared unless given.</summary>
    public async ValueTask SeedAsync(string storeId, IEnumerable<CartLine> lines, CancellationToken ct, DateTimeOffset? updatedAt = null,
        IEnumerable<CartNotice>? notices = null)
    {
        Cart cart;
        await _gate.WaitAsync(ct);
        try
        {
            var current = await EnsureLoadedAsync(ct);
            cart = current with
            {
                StoreId = storeId,
                Lines = lines.ToImmutableList(),
                AppliedPromo = null,
                Notices = notices?.ToImmutableList() ?? ImmutableList<CartNotice>.Empty,
                UpdatedAt = updatedAt ?? _clock.Now,
            };
            await CommitAsync(cart, ct);
        }
        finally
        {
            _gate.Release();
        }
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
    }

    /// <summary>
    /// Drops the in-memory copy and reloads from the durable cache, as an app restart does (US-CART-03 S1, S4 demos and tests).
    /// </summary>
    public async ValueTask ReloadAsync(CancellationToken ct)
    {
        Cart cart;
        await _gate.WaitAsync(ct);
        try
        {
            _cart = null;
            _outbox = null;
            cart = await EnsureLoadedAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
    }

    /// <summary>
    /// One sync round for a Member Cart (CART-FR-008): send the outbox, then read the server Cart and reconcile per line when its ETag
    /// changed. No-op for Guests and offline. Runs on the poll timer; tests and the DevPanel call it directly.
    /// </summary>
    public async ValueTask SyncNowAsync(CancellationToken ct = default)
    {
        if (_server is null || !_connectivity.IsOnline) return;
        Cart? applied = null;
        var conflicted = false;
        DateTimeOffset serverUpdatedAt = default;
        await _gate.WaitAsync(ct);
        try
        {
            var local = await EnsureLoadedAsync(ct);
            if (local.Owner is not MemberOwner member) return;
            var rejected = await FlushOutboxAsync(member.MemberId, local.StoreId, ct);
            var server = _server.Get(member.MemberId);
            if (server is null || (server.ETag == local.ETag && rejected.Count == 0)) return;

            (applied, conflicted) = CartSyncRules.Reconcile(local, server, rejected);
            if (conflicted)
            {
                applied = applied with
                {
                    Notices = applied.Notices.RemoveAll(n => n.Kind == CartNoticeKind.SyncConflict)
                        .Add(new CartNotice(Guid.NewGuid(), CartNoticeKind.SyncConflict, ImmutableList<string>.Empty, _clock.Now)),
                };
            }
            serverUpdatedAt = server.UpdatedAt;
            _cart = applied;
            await _cache.SetAsync(CurrentKey, applied, ct);
        }
        finally
        {
            _gate.Release();
        }

        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, applied));
        Track(TelemetryEvents.CartSyncApplied, ("latencyMs", (long)Math.Max(0, (_clock.Now - serverUpdatedAt).TotalMilliseconds)));
        if (conflicted) Track(TelemetryEvents.CartSyncConflict, ("linesAffected", applied.Lines.Count));
    }

    private async ValueTask<CartMutationResult> MutateLineAsync(Func<Cart, CartMutationResult> change, CancellationToken ct)
    {
        await SimulateAsync(ct);
        CartMutationResult result;
        await _gate.WaitAsync(ct);
        try
        {
            var cart = await EnsureLoadedAsync(ct);
            result = change(cart);
            if (!ReferenceEquals(result.Cart, cart)) await CommitAsync(result.Cart, ct);
        }
        finally
        {
            _gate.Release();
        }
        PublishLineChange(result);
        return result;
    }

    private async ValueTask<Cart> MutateAsync(Func<Cart, Cart> change, CancellationToken ct)
    {
        Cart cart;
        await _gate.WaitAsync(ct);
        try
        {
            cart = change(await EnsureLoadedAsync(ct));
            await CommitAsync(cart, ct);
        }
        finally
        {
            _gate.Release();
        }
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
        return cart;
    }

    private async ValueTask ResetAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        Cart cart;
        try
        {
            // Keep the CartId so every observer keyed by CartId picks the change up.
            var id = _cart?.CartId ?? Guid.NewGuid().ToString("N");
            cart = NewCart(id);
            _cart = cart;
            _outbox = ImmutableList<PendingCartOperation>.Empty;
            await _cache.RemoveAsync(CurrentKey, ct);
            await _cache.RemoveAsync(OutboxKey, ct);
        }
        finally
        {
            _gate.Release();
        }
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
    }

    /// <summary>Call with the gate held. CART-FR-007 restore; CART-FR-010 expiry.</summary>
    private async ValueTask<Cart> EnsureLoadedAsync(CancellationToken ct)
    {
        if (_cart is not null) return _cart;
        var cached = await _cache.GetAsync<Cart>(CurrentKey, ct);
        if (cached is not null)
        {
            _cart = cached.Value;
            Track(TelemetryEvents.CartRestored, ("ownerKind", _cart.Owner is MemberOwner ? "Member" : "Guest"), ("lineCount", _cart.Lines.Count));

            // CART-FR-010: a Cart untouched for 7 days is cleared and the customer is told why (US-CART-03 S4).
            var now = _clock.Now;
            if (!_cart.IsEmpty && CartRules.IsExpired(_cart, now))
            {
                var ageDays = (int)(now - _cart.UpdatedAt).TotalDays;
                var expired = _cart with
                {
                    Lines = ImmutableList<CartLine>.Empty,
                    AppliedPromo = null,
                    Notices = _cart.Notices.RemoveAll(n => n.Kind == CartNoticeKind.Expired)
                        .Add(new CartNotice(Guid.NewGuid(), CartNoticeKind.Expired, ImmutableList.Create(ageDays.ToString(System.Globalization.CultureInfo.InvariantCulture)), now)),
                    UpdatedAt = now,
                };
                await CommitAsync(expired, ct);
                Track(TelemetryEvents.CartExpiredCleared, ("ageDays", ageDays));
            }
        }
        else
        {
            _cart = NewCart(Guid.NewGuid().ToString("N"));
        }
        return _cart;
    }

    private Cart NewCart(string cartId) => new(
        CartId: cartId,
        Owner: new GuestOwner(cartId),
        StoreId: _pickupStores?.Current?.StoreId ?? string.Empty,
        Lines: ImmutableList<CartLine>.Empty,
        AppliedPromo: null,
        Notices: ImmutableList<CartNotice>.Empty,
        RecentRequestIds: ImmutableList<Guid>.Empty,
        UpdatedAt: _clock.Now);

    /// <summary>
    /// Call with the gate held. CART-FR-007: every change is persisted. For a Member Cart, the line changes (new, removed, or with a
    /// newer <see cref="CartLine.UpdatedAt"/>) become outbox operations, sent at once when online (CART-FR-008, research R4).
    /// </summary>
    private async ValueTask CommitAsync(Cart cart, CancellationToken ct)
    {
        var previous = _cart;
        _cart = cart;
        await _cache.SetAsync(CurrentKey, cart, ct);
        if (_server is null || cart.Owner is not MemberOwner member || previous is null) return;

        var ops = Diff(previous, cart);
        if (ops.Count == 0 && previous.StoreId == cart.StoreId) return;
        var outbox = (await LoadOutboxAsync(ct)).AddRange(ops);
        await SaveOutboxAsync(outbox, ct);
        if (previous.StoreId != cart.StoreId && _connectivity.IsOnline) _server.SetStore(member.MemberId, cart.StoreId);
        if (_connectivity.IsOnline) await FlushOutboxAsync(member.MemberId, cart.StoreId, ct);
    }

    private ImmutableList<PendingCartOperation> Diff(Cart before, Cart after)
    {
        var ops = ImmutableList.CreateBuilder<PendingCartOperation>();
        var old = before.Lines.ToDictionary(l => l.LineId);
        var now = after.UpdatedAt;
        foreach (var line in after.Lines)
        {
            if (!old.TryGetValue(line.LineId, out var was))
                ops.Add(new PendingCartOperation(Guid.NewGuid(), CartOperationKind.AddLine, line.LineId, line, now));
            else if (line.UpdatedAt != was.UpdatedAt || !CartSyncRules.SameContent(line, was))
                ops.Add(new PendingCartOperation(Guid.NewGuid(), CartOperationKind.UpdateLine, line.LineId, line, was.UpdatedAt));
        }
        var kept = after.Lines.Select(l => l.LineId).ToHashSet();
        foreach (var gone in before.Lines.Where(l => !kept.Contains(l.LineId)))
            ops.Add(new PendingCartOperation(Guid.NewGuid(), CartOperationKind.RemoveLine, gone.LineId, null, gone.UpdatedAt));
        return ops.ToImmutable();
    }

    /// <summary>Call with the gate held. Sends the outbox in order; returns the operations the server rejected (newer remote change).</summary>
    private async ValueTask<IReadOnlyList<PendingCartOperation>> FlushOutboxAsync(string memberId, string storeId, CancellationToken ct)
    {
        var outbox = await LoadOutboxAsync(ct);
        if (_server is null || outbox.IsEmpty) return [];
        var rejected = new List<PendingCartOperation>();
        foreach (var op in outbox)
        {
            if (!_server.Apply(memberId, storeId, op)) rejected.Add(op);
        }
        await SaveOutboxAsync(ImmutableList<PendingCartOperation>.Empty, ct);
        return rejected;
    }

    private async ValueTask<ImmutableList<PendingCartOperation>> LoadOutboxAsync(CancellationToken ct)
    {
        if (_outbox is not null) return _outbox;
        var cached = await _cache.GetAsync<ImmutableList<PendingCartOperation>>(OutboxKey, ct);
        _outbox = cached?.Value ?? ImmutableList<PendingCartOperation>.Empty;
        return _outbox;
    }

    private async ValueTask SaveOutboxAsync(ImmutableList<PendingCartOperation> outbox, CancellationToken ct)
    {
        _outbox = outbox;
        if (outbox.IsEmpty) await _cache.RemoveAsync(OutboxKey, ct);
        else await _cache.SetAsync(OutboxKey, outbox, ct);
    }

    private void PublishLineChange(CartMutationResult result)
    {
        if (result.Line is null) return;
        var change = result.Outcome switch
        {
            CartMutationOutcome.Removed => EntityChange.Deleted,
            CartMutationOutcome.Updated or CartMutationOutcome.Merged => EntityChange.Updated,
            CartMutationOutcome.Restored => EntityChange.Created,
            _ => (EntityChange?)null,
        };
        if (change is null) return;
        _messenger.Send(new EntityMessage<CartLine>(change.Value, result.Line));
        _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, result.Cart));
    }

    /// <summary>The store's menu items and availability, with the Cart mock overrides applied; null when they can't be read.</summary>
    private async ValueTask<(string StoreId, IReadOnlyDictionary<string, MenuItem> Items, IReadOnlyDictionary<string, StoreAvailability> Availability)?>
        ReadMenuAsync(string storeId, CancellationToken ct)
    {
        var menuService = _services?.GetService<IMenuService>();
        var availabilityService = _services?.GetService<IAvailabilityService>();
        if (menuService is null) return null;
        try
        {
            var menu = await menuService.GetMenuAsync(storeId, ct);
            var rows = availabilityService is null ? [] : await availabilityService.GetAvailabilityAsync(storeId, ct);
            var prices = _control.PriceOverrides;
            var options = _control.OptionAvailabilityOverrides;
            var items = menu.MenuItems.Select(i => ApplyOverrides(i, storeId, prices, options))
                .ToDictionary(i => i.Id, StringComparer.Ordinal);
            var availability = rows.Where(r => r.StoreId == storeId).ToDictionary(r => r.MenuItemId, StringComparer.Ordinal);
            return (storeId, items, availability);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null; // Lines keep their state; the next open revalidates again.
        }
    }

    private static MenuItem ApplyOverrides(MenuItem item, string storeId,
        IReadOnlyDictionary<(string StoreId, string MenuItemId), Money> prices,
        IReadOnlyDictionary<(string StoreId, string OptionId), bool> options)
    {
        if (prices.TryGetValue((storeId, item.Id), out var price)) item = item with { BasePrice = price };
        if (options.Keys.Any(k => k.StoreId == storeId))
        {
            item = item with
            {
                OptionGroups = item.OptionGroups.Select(g => g with
                {
                    Options = g.Options.Select(o => options.TryGetValue((storeId, o.Id), out var ok) ? o with { IsAvailable = ok } : o).ToImmutableList(),
                }).ToImmutableList(),
            };
        }
        return item;
    }

    /// <summary>Adds (or replaces) the StoreChanged summary or the PriceChanged notice for a revalidation. CART-FR-012, US-CART-04 S3.</summary>
    private Cart WithRevalidationNotice(CartRevalidationResult result, string storeName)
    {
        var cart = result.Cart;
        var now = _clock.Now;
        var priced = result.Changes.OfType<CartLineChange.PriceChanged>().Select(c => c.LineId).ToHashSet();
        var flagged = result.Changes.OfType<CartLineChange.Flagged>().Select(c => c.LineId).ToHashSet();
        string Names(IEnumerable<Guid> ids) => string.Join(", ", cart.Lines.Where(l => ids.Contains(l.LineId)).Select(l => l.ItemName).Distinct());
        string N(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        if (result.Trigger == RevalidationTrigger.StoreChanged)
        {
            var unchanged = cart.Lines.Count(l => !priced.Contains(l.LineId) && !flagged.Contains(l.LineId));
            var notice = new CartNotice(Guid.NewGuid(), CartNoticeKind.StoreChanged,
                ImmutableList.Create(storeName, N(priced.Count), N(flagged.Count), N(unchanged), Names(priced), Names(flagged)), now);
            return cart with { Notices = cart.Notices.RemoveAll(n => n.Kind is CartNoticeKind.StoreChanged or CartNoticeKind.PriceChanged).Add(notice) };
        }
        if (priced.Count > 0)
        {
            var notice = new CartNotice(Guid.NewGuid(), CartNoticeKind.PriceChanged, ImmutableList.Create(N(priced.Count), Names(priced)), now);
            return cart with { Notices = cart.Notices.RemoveAll(n => n.Kind == CartNoticeKind.PriceChanged).Add(notice) };
        }
        return cart;
    }

    private async ValueTask<string> StoreNameAsync(string storeId, CancellationToken ct)
    {
        try
        {
            var store = _services?.GetService<IStoreService>() is { } stores ? await stores.GetStoreAsync(storeId, ct) : null;
            return store?.Name ?? storeId;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return storeId;
        }
    }

    private CartLimits CurrentLimits()
    {
        if (_control.CartLimitsOverride is { } overridden) return overridden;
        var perLine = int.TryParse(_config?["Cart:MaxPerLine"], out var l) && l > 0 ? l : CartLimits.Default.MaxPerLine;
        var perCart = int.TryParse(_config?["Cart:MaxPerCart"], out var c) && c > 0 ? c : CartLimits.Default.MaxPerCart;
        return new CartLimits(perLine, perCart);
    }

    /// <summary>Local-first: offline still edits the device Cart; other simulated failures propagate.</summary>
    private async ValueTask SimulateAsync(CancellationToken ct)
    {
        try
        {
            await _control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (_control.IsOffline)
        {
            // Spec edge case "Offline": Cart edits work locally; Member changes wait in the outbox.
        }
    }

    /// <summary>US-CART-04 S3: the Cart moves to the new store and every line is revalidated with a summary.</summary>
    private async Task OnPickupStoreChangedAsync(PickupStoreChangedMessage message)
    {
        if (string.IsNullOrEmpty(message.NewStoreId)) return;
        try
        {
            var moved = await MutateIfAsync(c => c.StoreId != message.NewStoreId, c => c with { StoreId = message.NewStoreId, UpdatedAt = _clock.Now });
            if (moved is { IsEmpty: false }) await RevalidateAsync(RevalidationTrigger.StoreChanged, CancellationToken.None);
        }
        catch (Exception)
        {
            // Never let a store switch crash the app; the Cart revalidates again when opened.
        }
    }

    private void OnControlChanged(object? sender, EventArgs e) => _ = OnControlChangedAsync();

    /// <summary>
    /// DevPanel "reset device state" clears the cache: drop the in-memory copy too. Mock sign-in/out (<see cref="IMockControl.SignInAs"/>)
    /// stands in for 006 calling <see cref="MergeOnSignInAsync"/> / <see cref="OnSignedOutAsync"/>.
    /// </summary>
    private async Task OnControlChangedAsync()
    {
        try
        {
            var signedIn = _control.SignedInMemberId;
            if (signedIn != _lastSignedIn)
            {
                _lastSignedIn = signedIn;
                if (signedIn is not null) await MergeOnSignInAsync(CancellationToken.None);
                else if (_cart?.Owner is MemberOwner) await OnSignedOutAsync(CancellationToken.None);
                return;
            }
            if (_cart is null || _cart.IsEmpty) return;
            if (await _cache.GetAsync<Cart>(CurrentKey) is null) await ResetAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Best effort.
        }
    }

    /// <summary>Reconnect: replay the outbox and pull remote changes (research R4).</summary>
    private void OnConnectivityChanged(object? sender, bool online)
    {
        if (online) _ = PollAsync();
    }

    private async Task PollAsync()
    {
        if (_disposed || _cart?.Owner is not MemberOwner) return;
        try
        {
            await SyncNowAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // The next poll retries.
        }
    }

    private async ValueTask<Cart?> MutateIfAsync(Func<Cart, bool> when, Func<Cart, Cart> change)
    {
        Cart? cart = null;
        await _gate.WaitAsync();
        try
        {
            var current = await EnsureLoadedAsync(CancellationToken.None);
            if (when(current))
            {
                cart = change(current);
                await CommitAsync(cart, CancellationToken.None);
            }
        }
        finally
        {
            _gate.Release();
        }
        if (cart is not null) _messenger.Send(new EntityMessage<Cart>(EntityChange.Updated, cart));
        return cart;
    }

    private void TrackLimit(CartMutationResult result)
    {
        if (result.Outcome == CartMutationOutcome.LineLimitReached) Track(TelemetryEvents.CartLimitReached, ("limit", "line"));
        else if (result.Outcome == CartMutationOutcome.CartLimitReached) Track(TelemetryEvents.CartLimitReached, ("limit", "cart"));
    }

    private void Track(string name, params (string Key, object? Value)[] properties) =>
        _telemetry?.Track(name, properties.ToDictionary(p => p.Key, p => p.Value));
}

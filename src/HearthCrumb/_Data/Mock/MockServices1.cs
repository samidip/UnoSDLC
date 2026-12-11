using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>Real time unless MockControl.SetNow froze it (F015).</summary>
public sealed class MockClock(IMockControl control) : IClock
{
    public DateTimeOffset Now => control.NowOverride ?? DateTimeOffset.Now;
}

/// <summary>Online unless MockControl.SetOffline(true). Used in Mock data mode.</summary>
public sealed class MockConnectivity : IConnectivity
{
    private readonly IMockControl _control;
    private bool _last;

    public MockConnectivity(IMockControl control)
    {
        _control = control;
        _last = IsOnline;
        control.Changed += (_, _) =>
        {
            var now = IsOnline;
            if (now == _last) return;
            _last = now;
            Changed?.Invoke(this, now);
        };
    }

    public bool IsOnline => !_control.IsOffline;

    public event EventHandler<bool>? Changed;
}

/// <summary>Mock device location for US-STORE-01 (find stores near me), driven by IMockControl.SetLocation.</summary>
public sealed class MockLocationService(MockControl control) : ILocationService
{
    private readonly Lock _gate = new();
    private bool _deniedThisSession;
    private bool _grantedThisSession;
    private GeoPoint? _lastKnown;

    public bool DeniedThisSession
    {
        get { lock (_gate) return _deniedThisSession; }
    }

    public GeoPoint? LastKnownPosition
    {
        get { lock (_gate) return _lastKnown; }
    }

    public ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct) => ValueTask.FromResult(Effective());

    public ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct)
    {
        var current = Effective();
        if (current != LocationPermission.NotDetermined)
        {
            if (current == LocationPermission.Denied) lock (_gate) _deniedThisSession = true;
            return ValueTask.FromResult(current);
        }

        var allowed = control.DevicePosition is not null;
        lock (_gate)
        {
            if (allowed) _grantedThisSession = true;
            else _deniedThisSession = true;
        }
        return ValueTask.FromResult(allowed ? LocationPermission.Granted : LocationPermission.Denied);
    }

    public ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct)
    {
        if (Effective() != LocationPermission.Granted || control.DevicePosition is not { } position)
            return ValueTask.FromResult<GeoPoint?>(null);
        lock (_gate) _lastKnown = position;
        return ValueTask.FromResult<GeoPoint?>(position);
    }

    internal void ResetSession()
    {
        lock (_gate)
        {
            _deniedThisSession = false;
            _grantedThisSession = false;
            _lastKnown = null;
        }
    }

    private LocationPermission Effective()
    {
        lock (_gate)
        {
            if (_deniedThisSession) return LocationPermission.Denied;
            var state = control.LocationPermission;
            return state == LocationPermission.NotDetermined && _grantedThisSession ? LocationPermission.Granted : state;
        }
    }
}

/// <summary>Seeded store catalog and search (stores.json + places.json, with overrides).</summary>
public sealed class MockStoreService(MockControl control, IOfflineCache cache, IClock clock) : IStoreService
{
    public const string Area = "STORE";

    public const string CacheKey = "stores";

    public async ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct)
    {
        var (all, retrievedAt, fromCache) = await LoadAllAsync(ct);
        return new StoreCatalog(all.Where(s => s.IsActive).ToImmutableList(), retrievedAt, fromCache);
    }

    public async ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct)
    {
        var (all, _, _) = await LoadAllAsync(ct);
        return all.FirstOrDefault(s => s.Id == storeId);
    }

    public async ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct)
    {
        var (all, _, fromCache) = await LoadAllAsync(ct);
        var trimmed = query.Trim();
        if (fromCache) return StoreSearchRules.MatchLocally(all, trimmed);

        var places = SeedLoader.Load<IReadOnlyDictionary<string, GeoPoint>>("places.json");
        var place = places.FirstOrDefault(p => string.Equals(p.Key, trimmed, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(p.Key, trimmed.Split(',')[0].Trim(), StringComparison.OrdinalIgnoreCase));
        var origin = place.Key is null ? null : place.Value;
        var nameIds = all.Where(s => s.IsActive && s.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)).Select(s => s.Id).ToList();

        var result = StoreSearchRules.Merge(all, trimmed, origin, nameIds);
        return place.Key is null ? result : result with { OriginLabel = PlaceLabel(place.Key, all) };
    }

    private async ValueTask<(IImmutableList<Store> All, DateTimeOffset RetrievedAt, bool FromCache)> LoadAllAsync(CancellationToken ct)
    {
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            var cached = await cache.GetAsync<ImmutableList<Store>>(CacheKey, ct);
            if (cached is null) throw;
            return (cached.Value, cached.LastUpdated, true);
        }

        var all = ApplyOverrides(SeedLoader.Load<IImmutableList<Store>>("stores.json"), control.StoreOverrides);
        await cache.SetAsync(CacheKey, all, ct);
        return (all, clock.Now, false);
    }

    private static ImmutableList<Store> ApplyOverrides(IImmutableList<Store> seed, IReadOnlyDictionary<string, MockStoreOverride> overrides) =>
        seed.Select(s => overrides.TryGetValue(s.Id, out var o)
                ? s with
                {
                    IsAcceptingOrders = o.IsAcceptingOrders ?? s.IsAcceptingOrders,
                    NotAcceptingOrdersReason = o.IsAcceptingOrders is null ? s.NotAcceptingOrdersReason : o.NotAcceptingOrdersReason,
                    IsActive = o.IsActive ?? s.IsActive,
                }
                : s)
            .ToImmutableList();

    private static string PlaceLabel(string placeKey, IEnumerable<Store> stores)
    {
        if (!StoreSearchRules.IsZip(placeKey)) return placeKey;
        var inZip = stores.FirstOrDefault(s => s.Address.PostalCode == placeKey);
        return inZip is null ? placeKey : $"{inZip.Address.City}, {inZip.Address.Region} {placeKey}";
    }
}

/// <summary>Deterministic menu from Seed/menu.json (US-MENU-01, US-MENU-02).</summary>
public sealed class MockMenuService(MockControl control, IOfflineCache cache, IClock clock) : IMenuService
{
    private const string Area = "MENU";

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> StorePriceDeltas =
        new Dictionary<string, IReadOnlyDictionary<string, decimal>>
        {
            ["pike-place"] = new Dictionary<string, decimal> { ["drinks"] = 0.25m },
        };

    public async ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct)
    {
        var key = CacheKey(storeId);
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            var cached = await cache.GetAsync<StoreMenu>(key, ct);
            if (cached is not null) return cached.Value;
            throw;
        }

        var menu = Build(storeId);
        await cache.SetAsync(key, menu, ct);
        return menu;
    }

    public async ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct)
    {
        var menu = await GetMenuAsync(storeId, ct);
        return menu.MenuItems.FirstOrDefault(i => i.Id == menuItemId);
    }

    public async ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct)
    {
        var menu = await GetMenuAsync(storeId, ct);
        return MenuFilterRules.Search(menu.MenuItems, query);
    }

    public static string CacheKey(string? storeId) => $"menu:{storeId ?? "catalog"}";

    private StoreMenu Build(string? storeId)
    {
        var seed = SeedLoader.Load<StoreMenu>("menu.json");
        var removed = control.RemovedMenuItems;
        IEnumerable<MenuItem> items = seed.MenuItems.Where(i => !removed.Contains(i.Id));
        if (storeId is not null && StorePriceDeltas.TryGetValue(storeId, out var deltas))
        {
            items = items.Select(i => deltas.TryGetValue(i.CategoryId, out var d) ? i with { BasePrice = i.BasePrice + Money.Usd(d) } : i);
        }
        return seed with { StoreId = storeId, MenuItems = items.ToImmutableList(), UpdatedAt = clock.Now };
    }
}

/// <summary>Per-store availability from Seed/availability.json plus SetAvailability overrides.</summary>
public sealed class MockAvailabilityService(MockControl control, IOfflineCache cache, IClock clock) : IAvailabilityService
{
    private const string Area = "MENU";

    public async ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct)
    {
        var key = $"availability:{storeId}";
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            var cached = await cache.GetAsync<IImmutableList<StoreAvailability>>(key, ct);
            if (cached is not null) return cached.Value;
            throw;
        }

        var rows = Build(storeId);
        await cache.SetAsync(key, rows, ct);
        return rows;
    }

    public async IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, [EnumeratorCancellation] CancellationToken ct)
    {
        var changed = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        void OnChanged(object? s, EventArgs e) => changed.Writer.TryWrite(true);
        control.Changed += OnChanged;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                yield return await GetAvailabilityAsync(storeId, ct);
                using var tick = CancellationTokenSource.CreateLinkedTokenSource(ct);
                tick.CancelAfter(AvailabilityRules.RefreshInterval);
                try { await changed.Reader.ReadAsync(tick.Token); }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            }
        }
        finally
        {
            control.Changed -= OnChanged;
        }
    }

    private IImmutableList<StoreAvailability> Build(string storeId)
    {
        var now = clock.Now;
        var rows = SeedLoader.Load<IImmutableList<StoreAvailability>>("availability.json")
            .Where(a => a.StoreId == storeId)
            .ToDictionary(a => a.MenuItemId, a => a with
            {
                AvailableFrom = a.AvailableFrom is { } from ? OnDate(now, from.Offset, TimeOnly.FromTimeSpan(from.TimeOfDay)) : null,
                UpdatedAt = now,
            }, StringComparer.Ordinal);

        foreach (var ((store, item), (status, from)) in control.AvailabilityOverrides)
        {
            if (store != storeId) continue;
            var offset = rows.TryGetValue(item, out var existing) && existing.AvailableFrom is { } f ? f.Offset : StoreOffset(now);
            rows[item] = new StoreAvailability(item, storeId, status, from is { } t ? OnDate(now, offset, t) : null, now);
        }
        return rows.Values.OrderBy(a => a.MenuItemId, StringComparer.Ordinal).ToImmutableList();
    }

    private static DateTimeOffset OnDate(DateTimeOffset now, TimeSpan offset, TimeOnly time)
    {
        var local = now.ToOffset(offset);
        return new DateTimeOffset(DateOnly.FromDateTime(local.DateTime).ToDateTime(time), offset);
    }

    private static TimeSpan StoreOffset(DateTimeOffset now)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles").GetUtcOffset(now); }
        catch (TimeZoneNotFoundException) { return TimeSpan.FromHours(-8); }
    }
}

/// <summary>Deterministic mock processor (research R-01): test tokens only, never card data (NFR-SEC-01).</summary>
public sealed class MockPaymentService(MockControl control) : IPaymentService
{
    public async Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct)
    {
        await control.SimulateRequestAsync("ORDER", ct);
        return ImmutableList.Create(PaymentMethodType.Card, PaymentMethodType.ApplePay, PaymentMethodType.GooglePay);
    }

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

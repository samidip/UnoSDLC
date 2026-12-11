using HearthCrumb.Abstractions;
using HearthCrumb.Data.Shared;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Changes the mock world for tests, demos and the DevPanel (F014, F039).</summary>
public partial interface IMockControl
{
    event EventHandler? Changed;

    DateTimeOffset? NowOverride { get; }

    bool IsOffline { get; }

    TimeSpan Latency { get; }

    string? SignedInMemberId { get; }

    IReadOnlyList<MockScenario> Scenarios { get; }

    void SetNow(DateTimeOffset? now);

    void SetOffline(bool offline);

    void FailNextRequest(string area);

    void SetLatency(TimeSpan latency);

    ValueTask ResetDeviceStateAsync(CancellationToken ct = default);

    void SignInAs(string? memberId);

    ValueTask ApplyScenarioAsync(string name, CancellationToken ct = default);

    // Cart
    CartLimits? CartLimitsOverride { get; }

    void SetCartLimits(CartLimits? limits);

    void SetPrice(string storeId, string menuItemId, Money? price);

    void SetOptionAvailability(string storeId, string optionId, bool isAvailable);

    void SimulateRemoteCartChange(string memberId, string menuItemId, int quantity);

    // Menu
    void SetAvailability(string storeId, string menuItemId, Availability status, TimeOnly? availableFrom = null);

    void RemoveMenuItem(string menuItemId);

    // Order
    string? PendingPaymentDecline { get; }

    bool DropNextSubmit { get; }

    void FailNextPayment(string declineCode = "card_declined");

    void DropNextSubmitResponse();

    bool AdvanceOrderStatus(string? orderNumber = null);

    // Stores
    LocationPermission LocationPermission { get; }

    GeoPoint? DevicePosition { get; }

    void SetLocation(LocationPermission permission, GeoPoint? position = null);

    IReadOnlyDictionary<string, MockStoreOverride> StoreOverrides { get; }

    void SetStoreAcceptingOrders(string storeId, bool accepting, string? reason = null);

    void SetStoreActive(string storeId, bool active);

    ValueTask SetPickupStoreAsync(string storeId, CancellationToken ct = default);
}

/// <summary>A named world state.</summary>
public sealed record MockScenario(string Name, string Area, string Description, Func<MockControl, CancellationToken, ValueTask> Apply);

/// <summary>Thrown by mock services for a simulated failure.</summary>
public sealed class MockFailureException(string message) : Exception(message);

/// <summary>A mock override for one store. Null fields keep the seed value.</summary>
public sealed record MockStoreOverride(bool? IsAcceptingOrders = null, string? NotAcceptingOrdersReason = null, bool? IsActive = null);

public sealed partial class MockControl(IServiceProvider services, IEnumerable<MockScenario> scenarios) : IMockControl
{
    public const string AnyArea = "*";

    private readonly HashSet<string> _failNext = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public event EventHandler? Changed;

    public DateTimeOffset? NowOverride { get; private set; }

    public bool IsOffline { get; private set; }

    public TimeSpan Latency { get; private set; }

    public string? SignedInMemberId { get; private set; }

    public IReadOnlyList<MockScenario> Scenarios { get; } =
        [new MockScenario("default", AnyArea, "Fresh install: no overrides, no device state", (c, ct) => c.ResetDeviceStateAsync(ct)), .. scenarios];

    public void SetNow(DateTimeOffset? now) => Update(() => NowOverride = now);

    public void SetOffline(bool offline) => Update(() => IsOffline = offline);

    public void FailNextRequest(string area) => Update(() => _failNext.Add(area));

    public void SetLatency(TimeSpan latency) => Update(() => Latency = latency < TimeSpan.Zero ? TimeSpan.Zero : latency);

    public void SignInAs(string? memberId) => Update(() => SignedInMemberId = memberId);

    public async ValueTask ResetDeviceStateAsync(CancellationToken ct = default)
    {
        await services.GetRequiredService<IOfflineCache>().ClearAsync(ct);
        Update(() =>
        {
            NowOverride = null;
            IsOffline = false;
            Latency = TimeSpan.Zero;
            SignedInMemberId = null;
            _failNext.Clear();
            ResetAreas();
        });
    }

    public async ValueTask ApplyScenarioAsync(string name, CancellationToken ct = default)
    {
        var scenario = Scenarios.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"Unknown mock scenario '{name}'", nameof(name));
        await scenario.Apply(this, ct);
    }

    public async ValueTask SimulateRequestAsync(string area, CancellationToken ct = default)
    {
        if (Latency > TimeSpan.Zero) await Task.Delay(Latency, ct);
        if (IsOffline) throw new MockFailureException("Offline (mock)");
        bool fail;
        lock (_gate)
        {
            fail = _failNext.Remove(area) || _failNext.Remove(AnyArea);
        }
        if (fail) throw new MockFailureException($"Simulated failure in {area} (mock)");
    }

    private void ResetAreas()
    {
        ResetHome();
        ResetMenu();
        ResetStores();
        ResetCart();
        ResetOrder();
        ResetAccount();
    }

    partial void ResetHome();
    partial void ResetMenu();
    partial void ResetStores();
    partial void ResetCart();
    partial void ResetOrder();
    partial void ResetAccount();

    internal void Update(Action change)
    {
        lock (_gate)
        {
            change();
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

// ---------------------------------------------------------------- Cart
public sealed partial class MockControl
{
    private readonly Dictionary<(string StoreId, string MenuItemId), Money> _priceOverrides = [];
    private readonly Dictionary<(string StoreId, string OptionId), bool> _optionOverrides = [];

    private bool _failNextCartOpen;

    public CartLimits? CartLimitsOverride { get; private set; }

    internal void FailNextCartOpen() => Update(() => _failNextCartOpen = true);

    internal bool ConsumeCartOpenFailure()
    {
        lock (_gate)
        {
            var fail = _failNextCartOpen;
            _failNextCartOpen = false;
            return fail;
        }
    }

    public IReadOnlyDictionary<(string StoreId, string MenuItemId), Money> PriceOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), Money>(_priceOverrides); }
    }

    public IReadOnlyDictionary<(string StoreId, string OptionId), bool> OptionAvailabilityOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), bool>(_optionOverrides); }
    }

    internal event Action<string, string, int>? RemoteCartChangeRequested;

    public void SetCartLimits(CartLimits? limits) => Update(() => CartLimitsOverride = limits);

    public void SetPrice(string storeId, string menuItemId, Money? price) => Update(() =>
    {
        if (price is { } p) _priceOverrides[(storeId, menuItemId)] = p;
        else _priceOverrides.Remove((storeId, menuItemId));
    });

    public void SetOptionAvailability(string storeId, string optionId, bool isAvailable) => Update(() =>
    {
        if (isAvailable) _optionOverrides.Remove((storeId, optionId));
        else _optionOverrides[(storeId, optionId)] = false;
    });

    public void SimulateRemoteCartChange(string memberId, string menuItemId, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        RemoteCartChangeRequested?.Invoke(memberId, menuItemId, quantity);
        Update(() => { });
    }

    internal event Action? ServerCartsResetRequested;

    partial void ResetCart()
    {
        ServerCartsResetRequested?.Invoke();
        CartLimitsOverride = null;
        _failNextCartOpen = false;
        _priceOverrides.Clear();
        _optionOverrides.Clear();
    }
}

// ---------------------------------------------------------------- Menu
public sealed partial class MockControl
{
    private readonly Dictionary<(string StoreId, string MenuItemId), (Availability Status, TimeOnly? AvailableFrom)> _availabilityOverrides = [];
    private readonly HashSet<string> _removedMenuItems = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<(string StoreId, string MenuItemId), (Availability Status, TimeOnly? AvailableFrom)> AvailabilityOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), (Availability, TimeOnly?)>(_availabilityOverrides); }
    }

    public IReadOnlySet<string> RemovedMenuItems
    {
        get { lock (_gate) return new HashSet<string>(_removedMenuItems, StringComparer.Ordinal); }
    }

    public void SetAvailability(string storeId, string menuItemId, Availability status, TimeOnly? availableFrom = null)
    {
        if (status == Availability.AvailableFrom && availableFrom is null)
            throw new ArgumentException("AvailableFrom needs a time", nameof(availableFrom));
        Update(() => _availabilityOverrides[(storeId, menuItemId)] = (status, status == Availability.AvailableFrom ? availableFrom : null));
    }

    public void RemoveMenuItem(string menuItemId) => Update(() => _removedMenuItems.Add(menuItemId));

    partial void ResetMenu()
    {
        _availabilityOverrides.Clear();
        _removedMenuItems.Clear();
    }

    internal void ClearMenuOverrides() => ResetMenu();
}

// ---------------------------------------------------------------- Order
public sealed partial class MockControl
{
    private string? _pendingPaymentDecline;
    private bool _dropNextSubmit;

    public string? PendingPaymentDecline => _pendingPaymentDecline;

    public bool DropNextSubmit => _dropNextSubmit;

    public void FailNextPayment(string declineCode = "card_declined") =>
        Update(() => _pendingPaymentDecline = string.IsNullOrWhiteSpace(declineCode) ? "card_declined" : declineCode);

    public void DropNextSubmitResponse() => Update(() => _dropNextSubmit = true);

    public bool AdvanceOrderStatus(string? orderNumber = null)
    {
        var advanced = services.GetRequiredService<MockOrderBackOffice>().Advance(orderNumber);
        if (advanced) Changed?.Invoke(this, EventArgs.Empty);
        return advanced;
    }

    internal void SeedActiveOrder(HearthCrumb.Models.OrderStatus status) =>
        services.GetRequiredService<MockOrderBackOffice>().SeedActiveOrder(status);

    internal string? TakePaymentDecline()
    {
        string? code = null;
        Update(() => { code = _pendingPaymentDecline; _pendingPaymentDecline = null; });
        return code;
    }

    internal bool TakeDropSubmit()
    {
        var drop = false;
        Update(() => { drop = _dropNextSubmit; _dropNextSubmit = false; });
        return drop;
    }

    partial void ResetOrder()
    {
        _pendingPaymentDecline = null;
        _dropNextSubmit = false;
        services.GetService<MockOrderBackOffice>()?.Reset();
    }
}

// ---------------------------------------------------------------- Stores
public sealed partial class MockControl
{
    public LocationPermission LocationPermission { get; private set; } = LocationPermission.Unsupported;

    public GeoPoint? DevicePosition { get; private set; }

    public void SetLocation(LocationPermission permission, GeoPoint? position = null)
    {
        Update(() =>
        {
            LocationPermission = permission;
            DevicePosition = position;
        });
        services.GetService<MockLocationService>()?.ResetSession();
    }

    private readonly Dictionary<string, MockStoreOverride> _storeOverrides = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, MockStoreOverride> StoreOverrides
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<string, MockStoreOverride>(_storeOverrides);
            }
        }
    }

    public void SetStoreAcceptingOrders(string storeId, bool accepting, string? reason = null) =>
        Update(() => _storeOverrides[storeId] = Override(storeId) with
        {
            IsAcceptingOrders = accepting,
            NotAcceptingOrdersReason = accepting ? null : reason ?? "Not taking app orders right now",
        });

    public void SetStoreActive(string storeId, bool active) =>
        Update(() => _storeOverrides[storeId] = Override(storeId) with { IsActive = active });

    internal async ValueTask GoOfflineAfterNearMeAsync(GeoPoint position, CancellationToken ct)
    {
        SetLocation(LocationPermission.Granted, position);
        await services.GetRequiredService<IStoreService>().GetStoresAsync(ct);
        await services.GetRequiredService<MockLocationService>().GetCurrentPositionAsync(ct);
        SetOffline(true);
    }

    public async ValueTask SetPickupStoreAsync(string storeId, CancellationToken ct = default)
    {
        var store = await services.GetRequiredService<IStoreService>().GetStoreAsync(storeId, ct)
            ?? throw new ArgumentException($"Unknown store '{storeId}'", nameof(storeId));
        await services.GetRequiredService<IPickupStoreService>().SetPickupStoreAsync(store, ct);
    }

    private MockStoreOverride Override(string storeId) =>
        _storeOverrides.TryGetValue(storeId, out var current) ? current : new MockStoreOverride();

    partial void ResetStores()
    {
        _storeOverrides.Clear();
        LocationPermission = LocationPermission.Unsupported;
        DevicePosition = null;
        services.GetService<MockLocationService>()?.ResetSession();
        services.GetService<PickupStoreService>()?.ForgetLocalSelection();
    }
}

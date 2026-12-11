using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>Cart (004) mock controls. US-CART-01, US-CART-03, US-CART-04.</summary>
public sealed partial class MockControl
{
    private readonly Dictionary<(string StoreId, string MenuItemId), Money> _priceOverrides = [];
    private readonly Dictionary<(string StoreId, string OptionId), bool> _optionOverrides = [];

    private bool _failNextCartOpen;

    public CartLimits? CartLimitsOverride { get; private set; }

    /// <summary>
    /// Scenario <c>cart-load-error</c>: the next revalidation on Cart open fails, so the Cart page shows its FeedView error
    /// (<c>Cart.Error</c> + <c>Cart.Retry</c>, 004 ui-contract "Error"). Unlike <see cref="FailNextRequest"/>, the header's
    /// count read can't use it up first. One-shot; a device reset clears it.
    /// </summary>
    internal void FailNextCartOpen() => Update(() => _failNextCartOpen = true);

    /// <summary>True once after <see cref="FailNextCartOpen"/>.</summary>
    internal bool ConsumeCartOpenFailure()
    {
        lock (_gate)
        {
            var fail = _failNextCartOpen;
            _failNextCartOpen = false;
            return fail;
        }
    }

    /// <summary>Snapshot of <see cref="SetPrice"/> overrides (base price per store and item).</summary>
    public IReadOnlyDictionary<(string StoreId, string MenuItemId), Money> PriceOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), Money>(_priceOverrides); }
    }

    /// <summary>Snapshot of <see cref="SetOptionAvailability"/> overrides (false = unavailable).</summary>
    public IReadOnlyDictionary<(string StoreId, string OptionId), bool> OptionAvailabilityOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), bool>(_optionOverrides); }
    }

    /// <summary>Raised by <see cref="SimulateRemoteCartChange"/>; <c>MockCartServer</c> applies it.</summary>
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

    /// <summary>Raised by a reset: the mock server drops Members' saved Carts and reloads them from Seed/carts.json, so a
    /// sign-in merge starts from the same saved Cart every time (mock only).</summary>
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

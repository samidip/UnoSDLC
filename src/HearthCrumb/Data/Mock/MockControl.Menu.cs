using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>Menu (002) state of the mock world, read by MockMenuService and MockAvailabilityService. US-MENU-01, US-MENU-02.</summary>
public sealed partial class MockControl
{
    private readonly Dictionary<(string StoreId, string MenuItemId), (Availability Status, TimeOnly? AvailableFrom)> _availabilityOverrides = [];
    private readonly HashSet<string> _removedMenuItems = new(StringComparer.Ordinal);

    /// <summary>Snapshot of SetAvailability overrides.</summary>
    public IReadOnlyDictionary<(string StoreId, string MenuItemId), (Availability Status, TimeOnly? AvailableFrom)> AvailabilityOverrides
    {
        get { lock (_gate) return new Dictionary<(string, string), (Availability, TimeOnly?)>(_availabilityOverrides); }
    }

    /// <summary>Snapshot of removed item ids.</summary>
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
}

public sealed partial class MockControl
{
    /// <summary>Clears Menu overrides; call inside <see cref="Update"/>.</summary>
    internal void ClearMenuOverrides() => ResetMenu();
}

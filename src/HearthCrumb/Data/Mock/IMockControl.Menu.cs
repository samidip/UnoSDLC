using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>Menu (002) members of the mock control (plan Foundation change request 1). US-MENU-01, US-MENU-02.</summary>
public partial interface IMockControl
{
    /// <summary>
    /// Overrides an item's Availability at a store. <paramref name="availableFrom"/> is the store-local time on the mock
    /// clock's current date (required for <see cref="Availability.AvailableFrom"/>). MENU-FR-010.
    /// </summary>
    void SetAvailability(string storeId, string menuItemId, Availability status, TimeOnly? availableFrom = null);

    /// <summary>Removes an item from every menu (edge case "item removed while detail is open").</summary>
    void RemoveMenuItem(string menuItemId);
}

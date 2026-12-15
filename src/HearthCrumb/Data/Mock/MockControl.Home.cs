using HearthCrumb.Abstractions;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Home (001) state of the mock world. US-HOME-01.</summary>
public sealed partial class MockControl
{
    /// <summary>
    /// Home keeps no mock overrides: its device state (dismissed announcements, cached content) lives in the offline cache,
    /// which <see cref="ResetDeviceStateAsync"/> has already cleared, and its scenarios use the Menu and Stores controls.
    /// </summary>
    partial void ResetHome()
    {
    }

    /// <summary>US-HOME-02 offline: everything Home shows for the Pickup Store is saved while online, then the device goes offline.</summary>
    internal async ValueTask GoOfflineAfterHomeAsync(string storeId, CancellationToken ct)
    {
        await services.GetRequiredService<IStoreService>().GetStoresAsync(ct);
        await services.GetRequiredService<IContentService>().GetFeaturedPlacementsAsync(storeId, ct);
        await services.GetRequiredService<IMenuService>().GetMenuAsync(storeId, ct);
        await services.GetRequiredService<IAvailabilityService>().GetAvailabilityAsync(storeId, ct);
        SetOffline(true);
    }

    /// <summary>HOME-FR-010: offline with a Pickup Store chosen but no saved store catalog, so the store section can't load.</summary>
    internal async ValueTask GoOfflineWithoutStoresAsync(CancellationToken ct)
    {
        SetOffline(true);
        await services.GetRequiredService<IOfflineCache>().RemoveAsync(MockStoreService.CacheKey, ct);
    }
}

using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Presentation.Home;
using HearthCrumb.Services;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>The Home state a preview pins (home-cart.md "Home" states, US-HOME-02 store card by StartOrderMode).</summary>
public enum PreviewHomeMode
{
    /// <summary>8:00 AM: "Open until 7:00 PM", "Ready in ~10 min", Start order (S1).</summary>
    Open,

    /// <summary>7:40 PM: "Closed", "Opens tomorrow at 7:00 AM", Schedule pickup (S4).</summary>
    Closed,

    /// <summary>Guest with no Pickup Store: choose-store prompt, chain-wide tiles (S3, US-HOME-01 S3).</summary>
    NoStore,

    /// <summary>The store isn't taking app orders: reason and Choose another store (edge case).</summary>
    NotAccepting,

    /// <summary>Offline: banner, Browse saved menu, no estimate (HOME-FR-011).</summary>
    Offline,

    /// <summary>Featured content fails while the store card keeps working (HOME-FR-010).</summary>
    FeaturedError,

    /// <summary>Nothing has arrived yet: every section shows progress.</summary>
    Loading,
}

internal static class PreviewHome
{
    private static readonly TimeSpan Seattle = TimeSpan.FromHours(-8);

    /// <summary>The mockups' scene: Mon, Dec 7, 2026 at Elm Street (home-cart.md), so a preview looks the same on any day.</summary>
    public static DateTimeOffset At(int hour, int minute) => new(2026, 12, 7, hour, minute, 0, Seattle);

    /// <summary>A Home page view model pinned to <paramref name="mode"/>, isolated from the app's Pickup Store, clock and messages.</summary>
    public static HomeViewModel Create(PreviewHomeMode mode)
    {
        var now = mode == PreviewHomeMode.Closed ? At(19, 40) : At(8, 0);
        var store = SeedLoader.Load<IImmutableList<Store>>("stores.json").First(s => s.Id == "elm-street") with { AsapEstimateMinutes = 10 };
        if (mode == PreviewHomeMode.NotAccepting)
            store = store with { IsAcceptingOrders = false, NotAcceptingOrdersReason = "Oven maintenance: back tomorrow" };

        // The banner and the card show the device's clock, so "9:41" is made in the device's own time zone
        var savedAt = new DateTimeOffset(new DateTime(2026, 12, 7, 9, 41, 0, DateTimeKind.Local));
        return PreviewServices.Create<HomeViewModel>(
            new PreviewClock(now),
            new PreviewConnectivity(mode != PreviewHomeMode.Offline),
            new PreviewPickupStoreService(mode == PreviewHomeMode.NoStore ? null : store, mode == PreviewHomeMode.Loading),
            new PreviewStoreService(store, savedAt),
            new PreviewContentService(mode, savedAt),
            new PreviewMenuService(),
            new PreviewAvailabilityService(now),
            new WeakReferenceMessenger(),
            PreviewServices.Navigator);
    }
}

internal sealed class PreviewClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now => now;
}

internal sealed class PreviewConnectivity(bool isOnline) : IConnectivity
{
    public bool IsOnline => isOnline;

    public event EventHandler<bool>? Changed { add { } remove { } }
}

/// <summary>A fixed Pickup Store, or none; with <paramref name="loading"/> it never answers.</summary>
internal sealed class PreviewPickupStoreService(Store? store, bool loading) : IPickupStoreService
{
    public PickupStoreSelection? Current => null;

    public async ValueTask<Store?> GetPickupStoreAsync(CancellationToken ct)
    {
        if (loading) await Task.Delay(Timeout.Infinite, ct);
        return store;
    }

    public ValueTask<PickupStoreRestoreResult> RestoreAsync(CancellationToken ct) => ValueTask.FromResult(PickupStoreRestoreResult.NoneSaved);

    public ValueTask SetPickupStoreAsync(Store value, CancellationToken ct) => throw new NotSupportedException("Hot Design preview: the Pickup Store is read-only.");
}

/// <summary>A one-store catalog saved at <paramref name="savedAt"/>.</summary>
internal sealed class PreviewStoreService(Store store, DateTimeOffset savedAt) : IStoreService
{
    public ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct) => ValueTask.FromResult(new StoreCatalog(ImmutableList.Create(store), savedAt, true));

    public ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct) => ValueTask.FromResult(storeId == store.Id ? store : null);

    public ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>The seeded featured placements, saved copies of them (Offline), or a failure (FeaturedError).</summary>
internal sealed class PreviewContentService(PreviewHomeMode mode, DateTimeOffset savedAt) : IContentService
{
    public ValueTask<CachedContent<IImmutableList<FeaturedPlacement>>> GetFeaturedPlacementsAsync(string? storeId, CancellationToken ct) =>
        mode == PreviewHomeMode.FeaturedError
            ? throw new InvalidOperationException("Preview: featured content could not be loaded.")
            : ValueTask.FromResult(new CachedContent<IImmutableList<FeaturedPlacement>>(
                SeedLoader.Load<ContentSeed>("content.json").FeaturedPlacements, savedAt, mode == PreviewHomeMode.Offline));

    public ValueTask<CachedContent<IImmutableList<Announcement>>> GetAnnouncementsAsync(string? storeId, CancellationToken ct) =>
        ValueTask.FromResult(new CachedContent<IImmutableList<Announcement>>(ImmutableList<Announcement>.Empty, savedAt, false));

    public ValueTask<IImmutableSet<string>> GetDismissedAnnouncementIdsAsync(CancellationToken ct) =>
        ValueTask.FromResult<IImmutableSet<string>>(ImmutableHashSet<string>.Empty);

    public ValueTask DismissAnnouncementAsync(string announcementId, CancellationToken ct) => ValueTask.CompletedTask;
}

/// <summary>The seeded menu (Elm Street's prices are the catalog's), whatever offline or failure state the running app is in.</summary>
internal sealed class PreviewMenuService : IMenuService
{
    public ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct) =>
        ValueTask.FromResult(SeedLoader.Load<StoreMenu>("menu.json") with { StoreId = storeId });

    public async ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct) =>
        (await GetMenuAsync(storeId, ct)).MenuItems.FirstOrDefault(i => i.Id == menuItemId);

    public ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>Seeded availability with "available from" times moved to the preview's day. Emits once.</summary>
internal sealed class PreviewAvailabilityService(DateTimeOffset now) : IAvailabilityService
{
    public ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct) =>
        ValueTask.FromResult<IImmutableList<StoreAvailability>>(SeedLoader.Load<IImmutableList<StoreAvailability>>("availability.json")
            .Where(a => a.StoreId == storeId)
            .Select(a => a with { AvailableFrom = a.AvailableFrom is { } from ? new DateTimeOffset(now.Date + from.TimeOfDay, now.Offset) : null })
            .ToImmutableList());

    public async IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return await GetAvailabilityAsync(storeId, ct);
        await Task.Delay(Timeout.Infinite, ct);
    }
}

using System.Diagnostics;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Messaging;
using Uno.Extensions.Reactive;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Menu;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Home;

/// <summary>
/// What the featured section is built from: the Pickup Store (null = none chosen), its menu (or the catalog), the content
/// service's placements and the store's availability when the section loaded. US-HOME-01.
/// </summary>
public sealed record HomeFeaturedSource(
    Store? Store,
    StoreMenu Menu,
    IImmutableList<FeaturedPlacement> Placements,
    IReadOnlyDictionary<string, StoreAvailability>? Availability,
    DateTimeOffset Now,
    DateTimeOffset LastUpdated,
    bool IsFromCache);

/// <summary>Latest availability observed for the Pickup Store while Home is shown (US-HOME-01 S2, MENU-FR-010). <see cref="None"/> before the first emission.</summary>
public sealed record HomeAvailabilitySnapshot(string? StoreId, IReadOnlyDictionary<string, StoreAvailability>? Rows, DateTimeOffset At)
{
    public static readonly HomeAvailabilitySnapshot None = new(null, null, default);
}

/// <summary>
/// The <c>Home</c> tab root. Each Home section is its own feed rendered by its own FeedView, so one slow or failing section
/// never blocks another (HOME-FR-010, research R-01). US-HOME-01 builds the featured section: up to 8 tiles for the Pickup
/// Store with price and live Availability, Sold Out hidden and backfilled, or chain-wide tiles and a choose-store prompt
/// without a store; tapping a tile opens ItemDetail (002). Reloads when the Pickup Store changes. HOME-FR-001, HOME-FR-002,
/// HOME-FR-003, HOME-FR-011. The store card (WI-HOME-02), last order (WI-HOME-03), announcements (WI-HOME-04) and greeting
/// (WI-HOME-05) add their feeds here.
/// </summary>
public partial record HomeModel
{
    private const string FeaturedSection = "featured";

    private readonly IContentService _content;
    private readonly IPickupStoreService _pickupStore;
    private readonly IMenuService _menu;
    private readonly IAvailabilityService _availability;
    private readonly IClock _clock;
    private readonly ITelemetry _telemetry;
    private readonly INavigator _navigator;
    private readonly MenuSession _menuSession;
    private readonly Signal _reload = new();
    private readonly long _createdAt = Stopwatch.GetTimestamp();

    /// <summary>Cancelled on every Pickup Store change so the availability observation restarts for the new store.</summary>
    private CancellationTokenSource _storeEpoch = new();
    private int _contentShown;

    // One instance of each source feed, shared by every derived feed (one load and one availability observation per store).
    private readonly IFeed<HomeFeaturedSource> _source;
    private readonly IFeed<HomeAvailabilitySnapshot> _liveAvailability;
    private readonly IFeed<IImmutableList<HomeFeaturedItem>> _featured;

    public HomeModel(
        IContentService content,
        IPickupStoreService pickupStore,
        IMenuService menu,
        IAvailabilityService availability,
        IClock clock,
        ITelemetry telemetry,
        IMessenger messenger,
        INavigator navigator,
        MenuSession menuSession)
    {
        _content = content;
        _pickupStore = pickupStore;
        _menu = menu;
        _availability = availability;
        _clock = clock;
        _telemetry = telemetry;
        _navigator = navigator;
        _menuSession = menuSession;
        _source = Feed.Async(LoadFeaturedAsync, _reload);
        _liveAvailability = Feed.AsyncEnumerable(ObserveAvailabilityAsync);
        _featured = Feed.Combine(_source, _liveAvailability).Select(t => BuildFeatured(t.Item1, t.Item2));
        // Same propagation as the Menu (002): PickupStoreService sends PickupStoreChangedMessage after every change.
        messenger.Register<HomeModel, PickupStoreChangedMessage>(this, static (model, _) => model.OnPickupStoreChanged());
    }

    /// <summary>"Fresh today" tiles (FeedView <c>Home.FeaturedSection</c>); empty → None → top categories. HOME-FR-001..003.</summary>
    public IListFeed<HomeFeaturedItem> Featured => _featured.AsListFeed();

    /// <summary>Spec edge case "No featured items": the store's top categories instead of an empty section.</summary>
    public IListFeed<Category> TopCategories =>
        _source.Select(s => FeaturedRules.TopCategories(s.Menu, s.Availability, DateOnly.FromDateTime(s.Now.DateTime))).AsListFeed();

    /// <summary>True shows <c>Home.ChooseStorePrompt</c> (US-HOME-01 S3). False while loading.</summary>
    public IFeed<bool> NeedsStore => _source.Select(s => s.Store is null);

    /// <summary>True when the featured content came from the offline cache (HOME-FR-011): shows <c>Home.OfflineBanner</c>.</summary>
    public IFeed<bool> IsShowingCachedContent => _source.Select(s => s.IsFromCache);

    /// <summary>When the featured content was fetched: the OfflineBanner's "Last updated" time (HOME-FR-011), shown only with <see cref="IsShowingCachedContent"/>.</summary>
    public IFeed<DateTimeOffset> LastUpdated => _source.Select(s => s.LastUpdated);

    /// <summary>Opens the tile's item in ItemDetail (US-HOME-01 S4, 002 route data <see cref="ItemDetailArgs"/>).</summary>
    public async ValueTask SelectFeatured(HomeFeaturedItem item, CancellationToken ct)
    {
        _telemetry.Track(TelemetryEvents.HomeFeaturedSelected, new Dictionary<string, object?>
        {
            ["menuItemId"] = item.MenuItemId,
            ["position"] = item.Position,
            ["hasStore"] = !item.IsChainWide,
        });
        await _navigator.NavigateDataAsync(this, new ItemDetailArgs(item.MenuItemId), cancellation: ct);
    }

    /// <summary>A top category (no-featured edge case) opens the Menu tab on that category (002 <see cref="MenuSession"/>).</summary>
    public async ValueTask SelectCategory(Category category, CancellationToken ct)
    {
        _menuSession.SelectedCategoryId = category.Id;
        await _navigator.NavigateRouteAsync(this, "-/Main/Menu", cancellation: ct);
    }

    /// <summary>
    /// "Try again" on the featured section's error state (<c>Home.Featured.Retry</c>, HOME-FR-010): loads it again. A model
    /// command, as in the Cart (004): the FeedView's own Refresh didn't re-run <see cref="LoadFeaturedAsync"/> here.
    /// </summary>
    public void Retry() => _reload.Raise();

    /// <summary>"Choose a store" (US-HOME-01 S3) → 003 StorePicker; Home reloads through PickupStoreChangedMessage.</summary>
    public async ValueTask ChooseStore(CancellationToken ct)
    {
        _telemetry.Track(TelemetryEvents.HomeStorePickerOpened, new Dictionary<string, object?> { ["trigger"] = "choose_store_prompt" });
        await _navigator.NavigateRouteForResultAsync<Store>(this, "StorePicker", cancellation: ct);
    }

    private void OnPickupStoreChanged()
    {
        Interlocked.Exchange(ref _storeEpoch, new CancellationTokenSource()).Cancel();
        _reload.Raise();
    }

    /// <summary>Loads the featured section's inputs. Errors surface as the section's Error state only (HOME-FR-010).</summary>
    private async ValueTask<HomeFeaturedSource> LoadFeaturedAsync(CancellationToken ct)
    {
        try
        {
            var store = await _pickupStore.GetPickupStoreAsync(ct);
            var placements = await _content.GetFeaturedPlacementsAsync(store?.Id, ct);
            var menu = await _menu.GetMenuAsync(store?.Id, ct);
            IReadOnlyDictionary<string, StoreAvailability>? availability = store is null
                ? null
                : (await _availability.GetAvailabilityAsync(store.Id, ct)).ToDictionary(a => a.MenuItemId, StringComparer.Ordinal);
            return new HomeFeaturedSource(store, menu, placements.Value, availability, _clock.Now, placements.LastUpdated, placements.IsFromCache);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _telemetry.Track(TelemetryEvents.HomeSectionFailed, new Dictionary<string, object?>
            {
                ["section"] = FeaturedSection,
                ["errorType"] = ex.GetType().Name,
            });
            throw;
        }
    }

    private IImmutableList<HomeFeaturedItem> BuildFeatured(HomeFeaturedSource source, HomeAvailabilitySnapshot live)
    {
        IImmutableList<HomeFeaturedItem> tiles;
        if (source.Store is null)
        {
            tiles = FeaturedRules.SelectChainWide(source.Placements, source.Menu.MenuItems, source.Now); // HOME-FR-003
        }
        else
        {
            // MENU-FR-010: the newest availability observed for this store wins over the snapshot taken at load.
            var useLive = live.StoreId == source.Store.Id && live.Rows is not null;
            tiles = FeaturedRules.SelectForStore(
                source.Placements,
                source.Menu.MenuItems,
                useLive ? live.Rows : source.Availability,
                source.Store.Id,
                useLive ? live.At : source.Now); // HOME-FR-001, HOME-FR-002
        }

        if (Interlocked.Exchange(ref _contentShown, 1) == 0)
        {
            _telemetry.Track(TelemetryEvents.HomeContentShown, new Dictionary<string, object?>
            {
                ["elapsedMs"] = (long)Stopwatch.GetElapsedTime(_createdAt).TotalMilliseconds, // FCR-02 fallback: from model creation
                ["hasStore"] = source.Store is not null,
                ["fromCache"] = source.IsFromCache,
            });
        }
        return tiles;
    }

    /// <summary>
    /// Follows the Pickup Store's availability (on change and every 30 s, 002) and restarts on a store change, so a sell-out
    /// removes its tile while Home is open (US-HOME-01 S2). Errors (offline) retry after <see cref="AvailabilityRules.RefreshInterval"/>.
    /// </summary>
    private async IAsyncEnumerable<HomeAvailabilitySnapshot> ObserveAvailabilityAsync([EnumeratorCancellation] CancellationToken ct)
    {
        yield return HomeAvailabilitySnapshot.None;
        while (!ct.IsCancellationRequested)
        {
            using var epoch = CancellationTokenSource.CreateLinkedTokenSource(ct, _storeEpoch.Token);
            Store? store = null;
            try { store = await _pickupStore.GetPickupStoreAsync(epoch.Token); }
            catch (Exception) when (!ct.IsCancellationRequested) { }

            if (store is null)
            {
                await WaitAsync(Timeout.InfiniteTimeSpan, epoch.Token); // until the store changes
                continue;
            }

            var failed = false;
            var rows = _availability.ObserveAvailability(store.Id, epoch.Token).GetAsyncEnumerator(epoch.Token);
            try
            {
                while (true)
                {
                    bool has;
                    try { has = await rows.MoveNextAsync(); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested) { break; }
                    catch (Exception) when (!ct.IsCancellationRequested) { failed = true; break; }
                    if (!has) break;
                    yield return new HomeAvailabilitySnapshot(store.Id, rows.Current.ToDictionary(a => a.MenuItemId, StringComparer.Ordinal), _clock.Now);
                }
            }
            finally
            {
                try { await rows.DisposeAsync(); } catch (Exception) { }
            }

            if (failed) await WaitAsync(AvailabilityRules.RefreshInterval, epoch.Token);
        }
    }

    private static async Task WaitAsync(TimeSpan delay, CancellationToken ct)
    {
        try { await Task.Delay(delay, ct); }
        catch (OperationCanceledException) { }
    }
}

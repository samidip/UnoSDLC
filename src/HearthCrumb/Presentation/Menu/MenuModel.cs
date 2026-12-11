using System.Runtime.CompilerServices;
using Uno.Extensions.Reactive;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Menu;

/// <summary>Everything the Menu shows for the current Pickup Store (null store = catalog, US-MENU-01 S4).</summary>
public sealed record MenuData(
    Store? Store,
    StoreMenu Menu,
    IReadOnlyDictionary<string, StoreAvailability>? Availability,
    IImmutableList<Category> Categories,
    DateTimeOffset Now);

/// <summary>
/// Latest availability observed for a store while the Menu is visible (US-MENU-04 S5, MENU-FR-010). <see cref="None"/> until
/// the first emission; cards fall back to <see cref="MenuData.Availability"/>.
/// </summary>
public sealed record AvailabilitySnapshot(string? StoreId, IReadOnlyDictionary<string, StoreAvailability>? Rows, DateTimeOffset At)
{
    public static readonly AvailabilitySnapshot None = new(null, null, default);
}

/// <summary>
/// The customer's category choice for the session (<see cref="CategoryId"/> null = none yet). <see cref="Version"/> forces a re-emit so
/// the selectors are re-synced after they dropped their selection. Never None, so feeds combining it always have a value.
/// </summary>
public sealed record CategoryChoice(string? CategoryId, int Version = 0);

/// <summary>What the Menu shows: data, the category resolved from the choice (US-MENU-01 S1), and its cards.</summary>
public sealed record MenuView(MenuData Data, Category? Selected, IImmutableList<MenuItemCard> Cards, int ChoiceVersion);

/// <summary>
/// The <c>Menu</c> tab root (US-MENU-01, US-MENU-04): categories in bakery order, product cards with price and live Availability
/// for the Pickup Store (observed while visible, at most 60 s stale), or a choose-store prompt without one. Reloads when the
/// Pickup Store changes (PickupStoreChangedMessage) and keeps the session's category when the new store has it.
/// MENU-FR-001, MENU-FR-002, MENU-FR-009, MENU-FR-010, MENU-FR-017.
/// </summary>
public partial record MenuModel
{
    private readonly IMenuService _menu;
    private readonly IAvailabilityService _availability;
    private readonly IPickupStoreService _pickupStore;
    private readonly IConnectivity _connectivity;
    private readonly IClock _clock;
    private readonly ITelemetry _telemetry;
    private readonly INavigator _navigator;
    private readonly MenuSession _session;
    private readonly Signal _reload = new();

    /// <summary>Cancelled on every Pickup Store change so the availability observation restarts for the new store.</summary>
    private CancellationTokenSource _storeEpoch = new();
    private string? _shownCategoryId;
    private IImmutableList<Category> _lastCategories = ImmutableList<Category>.Empty;
    private bool _viewTracked;

    // One instance of each source feed, shared by every derived feed: one menu load and one availability observation per
    // Pickup Store, instead of one per bound property.
    private readonly IFeed<MenuData> _data;
    private readonly IFeed<AvailabilitySnapshot> _liveAvailability;
    private readonly IFeed<MenuView> _view;
    private readonly IFeed<Category> _selected;

    public MenuModel(
        IMenuService menu,
        IAvailabilityService availability,
        IPickupStoreService pickupStore,
        IConnectivity connectivity,
        IClock clock,
        ITelemetry telemetry,
        IMessenger messenger,
        INavigator navigator,
        MenuSession session)
    {
        _menu = menu;
        _availability = availability;
        _pickupStore = pickupStore;
        _connectivity = connectivity;
        _clock = clock;
        _telemetry = telemetry;
        _navigator = navigator;
        _session = session;
        _data = Feed.Async(LoadAsync, _reload);
        _liveAvailability = Feed.AsyncEnumerable(ObserveAvailabilityAsync);
        _view = Feed.Combine(_data, Choice, _liveAvailability).Select(t => BuildView(t.Item1, t.Item2, t.Item3));
        // The selectors depend on the menu and the choice only: a live availability tick must not touch them (I2: a tick
        // re-emitted the categories, the ChipGroup rebuilt its chips and lost the Pastries highlight).
        _selected = Feed.Combine(_data, Choice).Select(t => ResolveShown(t.Item1, t.Item2)!);
        messenger.Register<MenuModel, PickupStoreChangedMessage>(this, static (model, _) => model.OnPickupStoreChanged());
    }

    /// <summary>Menu + availability for the current Pickup Store. MENU-FR-001, MENU-FR-009.</summary>
    public IFeed<MenuData> Data => _data;

    /// <summary>The customer's category choice, from <see cref="MenuSession"/> (US-MENU-01 S1). Only selector writes change it.</summary>
    public IState<CategoryChoice> Choice => State.Value(this, () => new CategoryChoice(_session.SelectedCategoryId));

    /// <summary>Data + resolved category + cards, all from one combine (US-MENU-01, US-MENU-04).</summary>
    public IFeed<MenuView> View => _view;

    /// <summary>Visible categories in bakery-defined order. MENU-FR-001.</summary>
    /// <remarks>From the menu load only (not from live availability), and the same list instance while the categories are
    /// unchanged (see <see cref="LoadAsync"/>), so the selectors never rebuild their items on an availability tick.</remarks>
    public IListFeed<Category> Categories => _data.Select(d => d.Categories).AsListFeed();

    /// <summary>
    /// The category the selectors show: the choice when the store has it, else the first (US-MENU-01 S1, O-2). Display only:
    /// <see cref="Items"/> does not depend on it, so a selector that drops or changes its selection while its items refresh can
    /// never blank the item list (I2 integration bug).
    /// </summary>
    /// <remarks>[Value] keeps it a plain <see cref="Category"/>: the default de-normalized proxy never equals the
    /// selector's items, so ChipGroup/ListView SelectedItem two-way binding silently failed (DV-08, caught in I1).</remarks>
    [Value]
    public IState<Category> SelectedCategory => State
        .FromFeed(this, _selected)
        .ForEach(OnSelectorWrite);

    /// <summary>Category title (Expanded header).</summary>
    public IFeed<string> CategoryTitle => _selected.Select(c => c?.Name ?? string.Empty);

    /// <summary>Availability observed for the Pickup Store while the Menu is shown (US-MENU-04 S5). MENU-FR-010.</summary>
    public IFeed<AvailabilitySnapshot> LiveAvailability => _liveAvailability;

    /// <summary>Cards of the shown category with live availability (US-MENU-01 S2, US-MENU-04 S1). MENU-FR-002, MENU-FR-010.</summary>
    public IListFeed<MenuItemCard> Items => _view.Select(v => v.Cards).AsListFeed();

    /// <summary>True shows the choose-store prompt; availability is hidden (US-MENU-01 S4). False while loading.</summary>
    public IFeed<bool> NeedsStore => _data.Select(d => d.Store is null);

    /// <summary>"Availability at Elm Street" header (Expanded).</summary>
    public IFeed<string> StoreName => _data.Select(d => d.Store?.Name ?? string.Empty);

    /// <summary>Offline with a Pickup Store: "Availability may be out of date" (spec edge case Offline, MENU-FR-017).</summary>
    public IFeed<bool> IsAvailabilityStale =>
        Feed.Combine(_data, Feed.AsyncEnumerable(ObserveOnlineAsync)).Select(t => t.Item1.Store is not null && !t.Item2);

    /// <summary>Opens ItemDetail in browse mode (route data <see cref="ItemDetailArgs"/>). US-MENU-02.</summary>
    public async ValueTask OpenItem(MenuItemCard card, CancellationToken ct) =>
        await _navigator.NavigateDataAsync(this, new ItemDetailArgs(card.Id), cancellation: ct);

    /// <summary>"Choose a store" → 003 StorePicker (US-MENU-01 S4).</summary>
    public async ValueTask ChooseStore(CancellationToken ct) =>
        await _navigator.NavigateRouteAsync(this, "StorePicker", cancellation: ct);

    private void OnPickupStoreChanged()
    {
        Interlocked.Exchange(ref _storeEpoch, new CancellationTokenSource()).Cancel();
        _reload.Raise();
    }

    private async ValueTask<MenuData> LoadAsync(CancellationToken ct)
    {
        var started = _clock.Now;
        var store = await _pickupStore.GetPickupStoreAsync(ct);
        var menu = await _menu.GetMenuAsync(store?.Id, ct);
        IReadOnlyDictionary<string, StoreAvailability>? availability = store is null
            ? null
            : (await _availability.GetAvailabilityAsync(store.Id, ct)).ToDictionary(a => a.MenuItemId, StringComparer.Ordinal);
        var now = _clock.Now;
        var categories = MenuCatalogRules.VisibleCategories(menu, availability, DateOnly.FromDateTime(now.DateTime));
        // Keep the previous list instance when nothing changed (store switch with the same categories): the selectors then
        // see no collection change and keep their selection.
        if (MenuCatalogRules.SameCategories(_lastCategories, categories)) categories = _lastCategories;
        else _lastCategories = categories;

        if (!_viewTracked)
        {
            _viewTracked = true;
            _telemetry.Track(TelemetryEvents.MenuScreenViewed, new Dictionary<string, object?>
            {
                ["storeId"] = store?.Id,
                ["categoryCount"] = categories.Count,
                ["itemCount"] = menu.MenuItems.Count,
                ["loadMs"] = (long)(now - started).TotalMilliseconds,
            });
        }
        return new MenuData(store, menu, availability, categories, now);
    }

    /// <summary>
    /// Follows the Pickup Store's availability (IAvailabilityService.ObserveAvailability: on change and every 30 s) and
    /// restarts on a store change. Errors (offline) retry after <see cref="AvailabilityRules.RefreshInterval"/>. MENU-FR-010.
    /// </summary>
    private async IAsyncEnumerable<AvailabilitySnapshot> ObserveAvailabilityAsync([EnumeratorCancellation] CancellationToken ct)
    {
        yield return AvailabilitySnapshot.None;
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
            IReadOnlyDictionary<string, StoreAvailability>? previous = null;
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

                    var current = rows.Current.ToDictionary(a => a.MenuItemId, StringComparer.Ordinal);
                    var now = _clock.Now;
                    if (previous is not null) TrackRefreshed(store.Id, previous, current, now);
                    previous = current;
                    yield return new AvailabilitySnapshot(store.Id, current, now);
                }
            }
            finally
            {
                try { await rows.DisposeAsync(); } catch (Exception) { }
            }

            if (failed) await WaitAsync(AvailabilityRules.RefreshInterval, epoch.Token);
        }
    }

    private async IAsyncEnumerable<bool> ObserveOnlineAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var changed = System.Threading.Channels.Channel.CreateBounded<bool>(new System.Threading.Channels.BoundedChannelOptions(1)
        {
            FullMode = System.Threading.Channels.BoundedChannelFullMode.DropOldest,
        });
        void OnChanged(object? sender, bool online) => changed.Writer.TryWrite(online);
        _connectivity.Changed += OnChanged;
        try
        {
            yield return _connectivity.IsOnline;
            while (!ct.IsCancellationRequested)
            {
                bool online;
                try { online = await changed.Reader.ReadAsync(ct); }
                catch (OperationCanceledException) { yield break; }
                yield return online;
            }
        }
        finally
        {
            _connectivity.Changed -= OnChanged;
        }
    }

    private static async Task WaitAsync(TimeSpan delay, CancellationToken ct)
    {
        try { await Task.Delay(delay, ct); }
        catch (OperationCanceledException) { }
    }

    private void TrackRefreshed(string storeId, IReadOnlyDictionary<string, StoreAvailability> before, IReadOnlyDictionary<string, StoreAvailability> after, DateTimeOffset now)
    {
        var changed = after.Count(kv => !before.TryGetValue(kv.Key, out var b) || b.Status != kv.Value.Status || b.AvailableFrom != kv.Value.AvailableFrom)
            + before.Keys.Count(k => !after.ContainsKey(k));
        var oldest = after.Count == 0 ? now : after.Values.Min(a => a.UpdatedAt);
        _telemetry.Track(TelemetryEvents.MenuAvailabilityRefreshed, new Dictionary<string, object?>
        {
            ["storeId"] = storeId,
            ["changedCount"] = changed,
            ["stalenessSec"] = (long)Math.Max(0, (now - oldest).TotalSeconds),
        });
    }

    private MenuView BuildView(MenuData data, CategoryChoice choice, AvailabilitySnapshot live)
    {
        // US-MENU-01 S1, O-2: the choice when this store has it, else the first category; the choice itself is kept.
        var selected = MenuCatalogRules.ResolveCategory(data.Categories, choice.CategoryId);
        var cards = selected is null ? ImmutableList<MenuItemCard>.Empty : BuildCards(data, selected, live);
        return new MenuView(data, selected, cards, choice.Version);
    }

    /// <summary>The category the selectors show (US-MENU-01 S1, O-2); remembered to tell echoes from picks.</summary>
    private Category? ResolveShown(MenuData data, CategoryChoice choice)
    {
        var selected = MenuCatalogRules.ResolveCategory(data.Categories, choice.CategoryId);
        _shownCategoryId = selected?.Id;
        return selected;
    }

    private static IImmutableList<MenuItemCard> BuildCards(MenuData data, Category category, AvailabilitySnapshot live)
    {

        // MENU-FR-010: the newest observation for this store wins over the snapshot taken with the menu.
        var useLive = data.Store is not null && live.StoreId == data.Store.Id && live.Rows is not null;
        var availability = useLive ? live.Rows : data.Availability;
        var now = useLive ? live.At : data.Now;

        return MenuCatalogRules.ItemsInCategory(data.Menu, category.Id, availability)
            .Select(item =>
            {
                var (price, isFrom) = PricingRules.FromPrice(item);
                var row = availability?.GetValueOrDefault(item.Id);
                Availability? status = data.Store is null ? null : AvailabilityRules.Effective(row, now);
                return new MenuItemCard(item, price, isFrom, status == Availability.AvailableFrom ? row?.AvailableFrom : null, IsFavorite: false, status);
            })
            .ToImmutableList();
    }

    /// <summary>
    /// A write from a category selector (two-way SelectedItem). Echoes of what is shown are ignored; a dropped selection (items
    /// refreshed after a store change, or the selected chip unchecked) re-syncs the selectors from <see cref="Choice"/>; a real
    /// pick is saved in <see cref="MenuSession"/> (US-MENU-01 S1, O-2). Never writes <see cref="SelectedCategory"/> itself.
    /// </summary>
    private async ValueTask OnSelectorWrite(Category? category, CancellationToken ct)
    {
        var choice = await Choice ?? new CategoryChoice(_session.SelectedCategoryId);
        switch (MenuCatalogRules.ClassifySelectorWrite(category?.Id, _shownCategoryId, choice.CategoryId))
        {
            case MenuCatalogRules.SelectorWrite.Restore:
                await Choice.UpdateAsync(c => (c ?? choice) with { Version = (c ?? choice).Version + 1 }, ct);
                break;
            case MenuCatalogRules.SelectorWrite.Choose:
                var first = _session.SelectedCategoryId is null;
                _session.SelectedCategoryId = category!.Id;
                await Choice.UpdateAsync(_ => new CategoryChoice(category.Id, choice.Version), ct);
                if (!first) _telemetry.Track(TelemetryEvents.MenuCategorySelected, new Dictionary<string, object?> { ["categoryId"] = category.Id });
                break;
        }
    }
}

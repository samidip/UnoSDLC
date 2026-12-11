using System.Diagnostics;
using System.Runtime.CompilerServices;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Stores;

/// <summary>
/// StorePicker (F-02): find stores near me (US-STORE-01), find a store without sharing location (US-STORE-03) and choose
/// the Pickup Store (US-STORE-02). Returns the chosen <see cref="Store"/> to callers of
/// <c>NavigateRouteForResultAsync&lt;Store&gt;("StorePicker")</c>; the Pickup Store is already persisted when the result
/// arrives. Store details (I5) and the map (I7) come in later iterations.
/// </summary>
public partial record StorePickerModel
{
    /// <summary>US-STORE-01 S4 / T041: store status is re-evaluated this often while the picker is open.</summary>
    public static readonly TimeSpan StatusRefreshInterval = TimeSpan.FromSeconds(60);

    private readonly IStoreService _stores;
    private readonly IPickupStoreService _pickupStore;
    private readonly ILocationService _location;
    private readonly INavigator _navigator;
    private readonly ITelemetry _telemetry;
    private readonly IClock _clock;
    private readonly IServiceProvider _services;
    private readonly StorePickerSession _session;
    private readonly long _openedAt = Stopwatch.GetTimestamp();
    private readonly bool _firstTime;
    private readonly Lazy<Task<StorePickerLocation>> _initialLocation;

    public StorePickerModel(
        IStoreService stores,
        IPickupStoreService pickupStore,
        ILocationService location,
        INavigator navigator,
        ITelemetry telemetry,
        IClock clock,
        IServiceProvider services)
    {
        _stores = stores;
        _pickupStore = pickupStore;
        _location = location;
        _navigator = navigator;
        _telemetry = telemetry;
        _clock = clock;
        _services = services;
        _session = services.GetService<StorePickerSession>() ?? new StorePickerSession();
        _firstTime = pickupStore.Current is null;
        _initialLocation = new Lazy<Task<StorePickerLocation>>(OpenAsync);
    }

    /// <summary>Mode + permission, and which location UI shows (US-STORE-01 S2/S3, research R2).</summary>
    public IState<StorePickerLocation> Location => State.Async(this, async ct => await _initialLocation.Value);

    /// <summary>ui-contract <c>Mode</c>: LocationPrompt, Nearby or ManualSearch.</summary>
    public IFeed<StorePickerMode> Mode => Location.Select(l => l.Mode);

    /// <summary>ui-contract <c>Permission</c>, as last checked or answered.</summary>
    public IFeed<LocationPermission> Permission => Location.Select(l => l.Permission);

    /// <summary>The search box text (two-way). STORE-FR-003.</summary>
    public IState<string> Query => State.Value(this, () => string.Empty);

    /// <summary>The last submitted request: near me (US-STORE-01) when location is granted, else every store A to Z.</summary>
    public IState<StoreSearchRequest> Request => State.Async(this, async ct =>
        (await _initialLocation.Value).Mode == StorePickerMode.Nearby ? StoreSearchRequest.InitialNearMe : StoreSearchRequest.Initial);

    /// <summary>Ticks every <see cref="StatusRefreshInterval"/> so open/closing soon/closed stays current (STORE-FR-004).</summary>
    public IFeed<DateTimeOffset> StatusClock => Feed.AsyncEnumerable(TickAsync);

    /// <summary>The list. STORE-FR-001, STORE-FR-003, STORE-FR-004, STORE-FR-011.</summary>
    public IFeed<StorePickerResults> Results => Feed.Combine(Request.SelectAsync(LoadAsync), StatusClock).Select(t => Build(t.Item1, t.Item2));

    /// <summary>Set while the switch warning is showing (US-STORE-02 S3, STORE-FR-007).</summary>
    public IState<StoreSwitchPrompt> PendingSwitch => State<StoreSwitchPrompt>.Empty(this);

    /// <summary>
    /// US-STORE-01 S1/S2: "Use my location" (pre-prompt button and the manual-mode chip). Shows the OS prompt only now,
    /// after the explanation (STORE-FR-002); granted → nearest first; denied → manual search, not asked again this session.
    /// </summary>
    public async ValueTask UseLocation(CancellationToken ct)
    {
        var before = (await Location)?.Permission;
        var permission = await _location.RequestPermissionAsync(ct);
        switch (permission)
        {
            case LocationPermission.Granted:
                if (before != LocationPermission.Granted) _telemetry.Track(TelemetryEvents.StoreLocationGranted);
                await Location.UpdateAsync(_ => new StorePickerLocation(StorePickerMode.Nearby, permission), ct);
                await Query.SetAsync(string.Empty, ct);
                await Request.UpdateAsync(r => (r ?? StoreSearchRequest.Initial).NextNearMe(), ct);
                return;
            case LocationPermission.Denied:
                TrackDeclined("os");
                break;
            case LocationPermission.ServicesOff:
                TrackDeclined("services_off");
                break;
        }
        await Location.UpdateAsync(_ => new StorePickerLocation(StorePickerMode.ManualSearch, permission), ct);
    }

    /// <summary>US-STORE-01 S2: "Search by city or ZIP instead". No OS prompt; the pre-prompt won't return this session.</summary>
    public async ValueTask SearchInstead(CancellationToken ct)
    {
        _session.PromptDeclined = true;
        TrackDeclined("preprompt");
        await Location.UpdateAsync(l => (l ?? new StorePickerLocation(StorePickerMode.ManualSearch, LocationPermission.NotDetermined))
            with { Mode = StorePickerMode.ManualSearch }, ct);
    }

    /// <summary>Edge case "location services off": opens the OS privacy settings (research R2).</summary>
    public async ValueTask OpenLocationSettings(CancellationToken ct)
    {
        if (_services.GetService<ILauncherService>() is not { } launcher) return;
        try
        {
            await launcher.OpenUriAsync(new Uri("ms-settings:privacy"), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Some targets have no settings handler: the card still says how to turn location on
        }
    }

    /// <summary>US-STORE-03 S1: search by city, ZIP or store name. Enter in the box passes its text.</summary>
    public async ValueTask Search(string? text, CancellationToken ct)
    {
        var query = (text ?? await Query ?? string.Empty).Trim();
        await Query.SetAsync(query, ct);
        await ToManualSearchAsync(ct);
        await Request.UpdateAsync(r => (r ?? StoreSearchRequest.Initial).Next(query, fromUser: query.Length > 0), ct);
    }

    /// <summary>US-STORE-03 S3: list every store.</summary>
    public async ValueTask SeeAllStores(CancellationToken ct)
    {
        _telemetry.Track(TelemetryEvents.StoreListExpanded);
        await Query.SetAsync(string.Empty, ct);
        await ToManualSearchAsync(ct);
        await Request.UpdateAsync(r => (r ?? StoreSearchRequest.Initial).Next(string.Empty, fromUser: false), ct);
    }

    /// <summary>Error state retry (NFR-REL-02): reloads the same search.</summary>
    public async ValueTask Retry(CancellationToken ct) =>
        await Request.UpdateAsync(r => r is null ? StoreSearchRequest.Initial : r with { Version = r.Version + 1, FromUser = false }, ct);

    /// <summary>
    /// US-STORE-02 S1/S3/S4: "Order from here". Blocked stores are refused (STORE-FR-006); switching with a non-empty Cart
    /// warns first (STORE-FR-007); otherwise the store is persisted and returned to the caller.
    /// </summary>
    public async ValueTask ChooseStore(Store store, CancellationToken ct)
    {
        var (lines, items) = await CartSizeAsync(ct);
        var check = StoreSelectionRules.Check(store, _pickupStore.Current?.StoreId, lines);
        switch (check)
        {
            case StoreSelectionCheck.Inactive:
            case StoreSelectionCheck.NotAcceptingOrders:
                TrackBlocked(store, check);
                return;
            case StoreSelectionCheck.AlreadySelected:
                await _navigator.NavigateBackWithResultAsync(this, data: store, cancellation: ct);
                return;
            case StoreSelectionCheck.RequiresSwitchWarning:
                var current = await _pickupStore.GetPickupStoreAsync(ct);
                var currentName = current?.Name ?? string.Empty;
                var prompt = new StoreSwitchPrompt(
                    store,
                    Strings.Format("StorePicker.SwitchWarning.Title.Format", store.Name),
                    Strings.Format("StorePicker.SwitchWarning.Message.Format", items, store.Name),
                    Strings.Format("StorePicker.SwitchWarning.Cancel.Format", currentName));
                await PendingSwitch.UpdateAsync(_ => prompt, ct);
                return;
            default:
                await CommitAsync(store, ct);
                return;
        }
    }

    /// <summary>US-STORE-02 S3: "Switch store". The Cart revalidates on PickupStoreChangedMessage (004).</summary>
    public async ValueTask ConfirmSwitch(CancellationToken ct)
    {
        if (await PendingSwitch is not { } prompt) return;
        _telemetry.Track(TelemetryEvents.StoreSwitchWarned, new Dictionary<string, object?> { ["confirmed"] = true });
        await PendingSwitch.UpdateAsync(_ => null, ct);
        await CommitAsync(prompt.Target, ct);
    }

    /// <summary>US-STORE-02 S3: "Keep &lt;store&gt;".</summary>
    public async ValueTask CancelSwitch(CancellationToken ct)
    {
        if (await PendingSwitch is null) return;
        _telemetry.Track(TelemetryEvents.StoreSwitchWarned, new Dictionary<string, object?> { ["confirmed"] = false });
        await PendingSwitch.UpdateAsync(_ => null, ct);
    }

    /// <summary>Research R2: the opening mode from a permission check that never prompts.</summary>
    private async Task<StorePickerLocation> OpenAsync()
    {
        LocationPermission permission;
        try
        {
            permission = await _location.CheckPermissionAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            permission = LocationPermission.Unsupported;
        }

        var mode = permission switch
        {
            LocationPermission.Granted => StorePickerMode.Nearby,
            // US-STORE-01 S2: explain first, unless "search instead" was chosen earlier this session
            LocationPermission.NotDetermined when !_session.PromptDeclined && !_location.DeniedThisSession => StorePickerMode.LocationPrompt,
            // S3 (denied), services off, unsupported (Desktop): straight to manual search, no prompt
            _ => StorePickerMode.ManualSearch,
        };
        var location = new StorePickerLocation(mode, permission);

        // SC-STORE-001: the clock for store_selection_completed.elapsedMs started in the constructor
        _telemetry.Track(TelemetryEvents.StoreSearchOpened, new Dictionary<string, object?>
        {
            ["mode"] = location.TelemetryMode,
            ["caller"] = "other",
            ["hasPickupStore"] = !_firstTime,
        });
        if (mode == StorePickerMode.LocationPrompt) _telemetry.Track(TelemetryEvents.StorePromptShown);
        return location;
    }

    private async ValueTask ToManualSearchAsync(CancellationToken ct)
    {
        if (await Location is { Mode: not StorePickerMode.ManualSearch })
        {
            await Location.UpdateAsync(l => l is null ? l! : l with { Mode = StorePickerMode.ManualSearch }, ct);
        }
    }

    private async IAsyncEnumerable<DateTimeOffset> TickAsync([EnumeratorCancellation] CancellationToken ct)
    {
        // Ends when the picker's model is disposed (the page is gone): "while visible"
        while (!ct.IsCancellationRequested)
        {
            yield return _clock.Now;
            try
            {
                await Task.Delay(StatusRefreshInterval, ct);
            }
            catch (OperationCanceledException)
            {
                yield break;
            }
        }
    }

    private async ValueTask<StorePickerLoad> LoadAsync(StoreSearchRequest request, CancellationToken ct)
    {
        // STORE-FR-011: the catalog says whether it came from the offline cache, and when it was saved
        var catalog = await _stores.GetStoresAsync(ct);
        var (result, note) = request.NearMe
            ? await NearMeAsync(catalog, ct)
            : await SearchAsync(request, catalog, ct);

        if (result.Stores.Count == 0) return null!; // FeedView None: "No stores available right now"
        var showSeeAll = result.Outcome is StoreSearchOutcome.PlaceMatches or StoreSearchOutcome.NameMatches or StoreSearchOutcome.Nearby;
        return new StorePickerLoad(result.Stores, note, catalog.IsFromCache, catalog.RetrievedAt, showSeeAll);
    }

    /// <summary>
    /// US-STORE-01 S1: nearest first (STORE-FR-001). Offline (edge case), distances come from the last known position;
    /// with no position at all, every store A to Z without distances.
    /// </summary>
    private async ValueTask<(StoreSearchResult Result, string Note)> NearMeAsync(StoreCatalog catalog, CancellationToken ct)
    {
        // STORE-FR-001, STORE-FR-002: coordinates stay on the device; never in telemetry
        var fresh = catalog.IsFromCache ? null : await _location.GetCurrentPositionAsync(ct);
        var origin = fresh ?? _location.LastKnownPosition;
        if (origin is null)
        {
            var all = StoreSearchRules.All(catalog.Stores);
            return (all, Strings.Format("StorePicker.ResultsNote.NoPosition.Format", all.Stores.Count));
        }

        var result = StoreSearchRules.SortByDistance(catalog.Stores, origin);
        var note = result.Outcome == StoreSearchOutcome.NoneNearby ? Strings.Get("StorePicker.ResultsNote.NoneNearby")
            : fresh is null ? Strings.Get("StorePicker.ResultsNote.NearbyLastKnown")
            : Strings.Get("StorePicker.ResultsNote.Nearby");
        return (result, note);
    }

    private async ValueTask<(StoreSearchResult Result, string Note)> SearchAsync(StoreSearchRequest request, StoreCatalog catalog, CancellationToken ct)
    {
        var result = string.IsNullOrWhiteSpace(request.Query)
            ? StoreSearchRules.All(catalog.Stores)
            : await _stores.SearchAsync(request.Query, ct);

        if (request.FromUser)
        {
            // No query text in telemetry (ui-contract): only its kind and the outcome
            _telemetry.Track(TelemetryEvents.StoreSearchSubmitted, new Dictionary<string, object?>
            {
                ["queryKind"] = QueryKind(request.Query, result),
                ["outcome"] = result.Outcome.ToString(),
            });
        }

        var label = result.OriginLabel ?? result.Query ?? string.Empty;
        var note = result.Outcome switch
        {
            StoreSearchOutcome.PlaceMatches => Strings.Format("StorePicker.ResultsNote.PlaceMatches.Format", label),
            StoreSearchOutcome.NameMatches => Strings.Format("StorePicker.ResultsNote.NameMatches.Format", label),
            StoreSearchOutcome.NoMatches or StoreSearchOutcome.NoneNearby => Strings.Format("StorePicker.ResultsNote.NoMatches.Format", label),
            _ => Strings.Format("StorePicker.ResultsNote.All.Format", result.Stores.Count),
        };
        return (result, note);
    }

    /// <summary>Rows with status at <paramref name="now"/> (store-local, STORE-FR-004; Closing soon = US-STORE-01 S4).</summary>
    private StorePickerResults Build(StorePickerLoad load, DateTimeOffset now)
    {
        var pickupStoreId = _pickupStore.Current?.StoreId;
        var rows = load.Stores.Select(s => StoreRow.Create(s, now, pickupStoreId)).ToImmutableList();
        return new StorePickerResults(rows, load.Note, load.IsOffline, load.LastUpdated, load.ShowSeeAll);
    }

    private void TrackDeclined(string stage) =>
        _telemetry.Track(TelemetryEvents.StoreLocationDeclined, new Dictionary<string, object?> { ["stage"] = stage });

    private async ValueTask CommitAsync(Store store, CancellationToken ct)
    {
        try
        {
            // STORE-FR-005: persisted (and broadcast) before the caller gets the result
            await _pickupStore.SetPickupStoreAsync(store, ct);
        }
        catch (StoreNotSelectableException ex)
        {
            TrackBlocked(store, ex.Reason);
            return;
        }

        var permission = await _location.CheckPermissionAsync(ct);
        _telemetry.Track(TelemetryEvents.StoreSelectionCompleted, new Dictionary<string, object?>
        {
            ["storeId"] = store.Id,
            ["elapsedMs"] = (long)Stopwatch.GetElapsedTime(_openedAt).TotalMilliseconds,
            ["locationDeclined"] = permission != LocationPermission.Granted,
            ["firstTime"] = _firstTime,
            ["via"] = "list",
        });
        await _navigator.NavigateBackWithResultAsync(this, data: store, cancellation: ct);
    }

    private void TrackBlocked(Store store, StoreSelectionCheck reason) =>
        _telemetry.Track(TelemetryEvents.StoreSelectionBlocked, new Dictionary<string, object?>
        {
            ["storeId"] = store.Id,
            ["reason"] = reason == StoreSelectionCheck.Inactive ? "inactive" : "not_accepting",
        });

    /// <summary>Cart lines (for the rule) and items (for the message). 0 when the Cart (004) isn't available.</summary>
    private async ValueTask<(int Lines, int Items)> CartSizeAsync(CancellationToken ct)
    {
        if (_services.GetService<ICartService>() is not { } cart) return (0, 0);
        try
        {
            var current = await cart.GetCartAsync(ct);
            return current is null ? (0, 0) : (current.Lines.Count, current.ItemCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (0, 0);
        }
    }

    private static string QueryKind(string query, StoreSearchResult result) =>
        StoreSearchRules.IsZip(query) ? "zip"
        : result.Outcome is StoreSearchOutcome.PlaceMatches or StoreSearchOutcome.NoneNearby ? "city"
        : result.Outcome == StoreSearchOutcome.NameMatches ? "name"
        : "unknown";
}

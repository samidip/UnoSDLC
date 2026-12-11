# Research: Home & Discovery (001-home)

**Date**: 2026-12-07 · **Plan**: [plan.md](plan.md) · Foundation choices (MVUX, Navigation Extensions, Material + Toolkit, mock-first data) are inherited from the [foundation plan](../../sdlc/02-planning/foundation/plan.md) and not re-decided here.

**Uno docs consulted** (Uno Platform docs MCP):
- MVUX FeedView: https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/FeedView.html
- MVUX overview (FeedView states): https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Overview.html#view
- MVUX lists how-to: https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Walkthrough/ListFeed.howto.html
- MVUX messaging (`Observe`, `EntityMessage<T>`): https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Messaging.html#observe
- Responsive extension how-to: https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/helpers/walkthroughs/responsive-extension.howto.html
- ResponsiveView / custom breakpoints: https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls/walkthroughs/ResponsiveView.howto.html
- Card & CardContentControl: https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls/CardAndCardContentControl.html
- Navigate for result / `ResultDataViewMap`: https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Navigation/Navigator.html#navigates-to-a-route-and-retrieving-result-data and https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Navigation/HowTo-SelectValue.html

---

## R-01 Section independence (HOME-FR-010)

- **Decision**: One `HomeModel` exposing five separate feeds (`StoreSummary`, `Featured`, `LastOrder`, `Announcements`, `Greeting`), each bound to its own `mvux:FeedView` with the shared Progress/Error/None templates (F028). No feed awaits another except the shared `PickupStore` state.
- **Rationale**: FeedView renders each feed's own state (progress, error with `Refresh`, none, value), so a slow Announcements fetch shows a local progress indicator while Featured is already in Value state. Error templates bind the FeedView `Refresh` command for per-section retry (NFR-REL-02).
- **Alternatives considered**: One aggregated `IFeed<HomeScreen>` (one failure blanks the page, violates FR-010); five child pages/regions (more routes and navigation overhead for no benefit).

## R-02 Featured list: `IListFeed` + `ItemsRepeater` in a `CardContentControl`

- **Decision**: `IListFeed<HomeFeaturedItem> Featured`, derived from `PickupStore` via `SelectAsync(...)` and `AsListFeed()`. Rendered by `ItemsRepeater` with `UniformGridLayout`. Each item is a `utu:CardContentControl` (`ElevatedCardContentControlStyle`, `IsClickable`). Item tap invokes the `SelectFeatured` command through `utu:CommandExtensions.Command`.
- **Rationale**: `IListFeed` gives a None state for an empty list, which Home uses for the "show top categories" fallback. A list of at most 8 does not need virtualization or pagination. The Toolkit guidance says to use `CardContentControl` instead of hand-built bordered cards (constitution III). Using a command instead of `uen:Navigation.Request` lets the model emit telemetry and resolve the full `MenuItem` before navigating.
- **Alternatives considered**: `GridView` (selection chrome and a focus model that are wrong for tiles); `Card` (fixed slots can't hold `AvailabilityChip` + `PriceText`); `IListState` (Home never mutates the list).

## R-03 Sold Out handling (HOME-FR-002, US-HOME-01 S2)

- **Decision**: **Hide** Sold Out and Not Offered items, then backfill from lower-priority placements up to 8. Low Stock is shown labeled. Available From is shown labeled "From <time>" and opens ItemDetail, where 002 handles scheduling.
- **Rationale**: The spec allows hide or label. Hiding keeps every Home tile orderable, which supports SC-HOME-002 conversion, and removes the "shown but not orderable" state from the UI.
- **Alternatives considered**: Show a "Sold out" label (a dead tile on the first screen).

## R-04 Pickup Store change propagation

- **Decision**: `IState<PickupStoreSelection?> PickupStore` is loaded from `IPickupStoreService` (003) and subscribed with `messenger.Observe(PickupStore, _ => "current")`. The selection is a per-device singleton, so the constant key makes every `EntityMessage<PickupStoreSelection>` Updated message replace the state. All store-dependent feeds derive from it.
- **Rationale**: This follows the foundation's change-propagation rule and the MVUX messaging integration. Home refreshes after StorePicker without coupling to it.
- **Alternatives considered**: Re-query on `NavigatedTo` (misses changes made from the global StoreChip while Home stays in the visual tree inside its region); a polling loop.

## R-05 Store card refresh cadence (HOME-FR-004)

- **Decision**: `StoreSummary = Feed.Combine(PickupStore, Tick).SelectAsync(...)`. `Tick` is a `Feed.AsyncEnumerable` that yields `IClock.Now` immediately and then every 5 minutes using `PeriodicTimer`. `HomeStoreRules` decides open/closed, the ASAP estimate, or the next opening.
- **Rationale**: The spec says the ASAP estimate refreshes at least every 5 minutes. The tick also flips open to closed at closing time without user action (SC-HOME-004). `IClock` keeps it deterministic under `IMockControl.SetNow`.
- **Alternatives considered**: Fetching only on load (stale estimate, wrong open/closed after closing time); a server push channel (none exists for stores).

## R-06 Responsive layout (NFR-PLAT-02)

- **Decision**: One page. The root `Grid` column definitions and the `UniformGridLayout.MaximumRowsOrColumns` value come from `{utu:Responsive}` using the foundation `ResponsiveLayout` (F025). Compact (< 600): single column, featured grid of 2. Medium (600–1023): single column, featured grid of 3. Expanded (≥ 1024): 2 columns. The left column holds greeting, store card + Start order, and last order. The right column holds featured (grid of 4) and announcements.
- **Rationale**: Only property values change across breakpoints, not the tree, so the `Responsive` extension is enough. This matches the feature map ("page, 2-column").
- **Alternatives considered**: `ResponsiveView` with three DataTemplates (duplicates every AutomationId three times, so tests become fragile); VisualStateManager triggers (more XAML, and the foundation mandates the Toolkit tools).

## R-07 Navigation from Home

- **Decision**:
  - Featured / announcement item: `navigator.NavigateDataAsync(this, menuItem)` (ItemDetail `DataViewMap`, 002).
  - Category: `NavigateDataAsync(this, category)` to Menu (002).
  - Start order with a store: `NavigateRouteAsync(this, "Menu")`.
  - Start order without a store, or store name: `NavigateRouteForResultAsync<Store>(this, "StorePicker")` (003 `ResultDataViewMap`). On a non-empty result from Start order, continue to `Menu`.
  - Reorder: Cart (004).
  - Rewards / SignIn: routes owned by 006.
  - URL announcement links: `ILauncherService`.
- **Rationale**: Result navigation implements US-HOME-02 S3 ("returns to the Menu once a store is chosen") without Home knowing StorePicker internals.
- **Alternatives considered**: Pass a "continue to Menu" flag into StorePicker (leaks Home intent into 003); XAML `Navigation.Request` (can't branch on store presence or send telemetry).

## R-08 Offline and caching (HOME-FR-011, D-09)

- **Decision**: `IContentService` implementations use cache-through on `IOfflineCache` keyed per store. Calls return `CachedContent<T>(Value, LastUpdated, IsFromCache)`. `HomeModel.LastUpdated` is the oldest `LastUpdated` among the sections currently served from cache, and it is bound to the shared `OfflineBanner`. Store, menu and order data come from their owning services, which follow the same foundation rule. FCR-01 proposes moving the helper into the foundation.
- **Rationale**: The service layer is the only place that knows whether data came from the network. Keeping it out of the model leaves the model testable with mocks.
- **Alternatives considered**: An HTTP-level cache via Uno.Extensions.Http (no "last updated" metadata, and it doesn't cover mock mode, which needs `SetOffline`).

## R-09 Per-device announcement dismissal (US-HOME-04 S3)

- **Decision**: Dismissed Announcement ids are stored as a set under the `IOfflineCache` key `home.dismissed-announcements`, through `IContentService.DismissAnnouncementAsync` and `GetDismissedAnnouncementIdsAsync`. `AnnouncementRules` filters them out. Ids that have expired are pruned whenever the set is written.
- **Rationale**: The spec says dismissal is per device, so nothing is sent to the back-office. File storage persists across restarts on all four TFMs, including browser storage on WebAssembly. Core stays free of Uno types.
- **Alternatives considered**: `IKeyValueStorage` (an Uno type, so it can't be referenced from Data/Core); server-side dismissal (the spec says per device).

## R-10 Last order source (US-HOME-03)

- **Decision**: Use the most recent non-Cancelled Order of the signed-in Member from `IOrderService` (005). Summary lines show the first 3 lines as `"{qty}× {name}"`, followed by "and N more" where N is the number of remaining lines. "Order again" calls the 005 Reorder operation and opens Cart (004), which shows any unavailable lines. That is 2 steps (SC-HOME-003).
- **Rationale**: A cancelled order is not a "usual". Reusing Reorder keeps the revalidation logic in one place (005/004).
- **Alternatives considered**: Rebuild the cart in Home (duplicates US-ORDER-05); include cancelled orders (surprising).

## R-11 Greeting (US-HOME-05)

- **Decision**: `GreetingRules` maps the device's local time to Morning (05:00–11:59), Afternoon (12:00–16:59), or Evening (17:00–04:59). It uses the first name from `Profile` (006). The text comes from resources `Home.Greeting.Morning|Afternoon|Evening` with a `{0}` placeholder (D-11). Points progress reuses `LoyaltyRules` (006) for the next tier (50/100/200, D-10).
- **Rationale**: Deterministic under `IClock`. Localizable. No duplicated loyalty math.
- **Alternatives considered**: Server-computed greeting (unnecessary round trip).

## R-12 Telemetry for success criteria

- **Decision**: These constants are added to `TelemetryEvents`:
  - `home_content_shown` (SC-HOME-001, elapsed ms since launch, first Value of `Featured`)
  - `home_featured_selected` and `home_order_started` (SC-HOME-002)
  - `home_reorder_started` / `home_reorder_completed` (SC-HOME-003)
  - `home_store_status_shown` (SC-HOME-004, status = open/closed/unavailable)
  - `home_storepicker_opened`, `home_announcement_selected`, `home_announcement_dismissed`, `home_rewards_selected`, `home_signin_selected`, `home_section_failed` (NFR-OBS-02).

  Properties carry ids and enums only. Names never go into telemetry.
- **Rationale**: NFR-OBS-01 requires one event per SC. Constitution VII forbids personal data.
- **Alternatives considered**: Generic `screen_view` events (can't compute SC-HOME-002 attribution).

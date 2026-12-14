# UI Contract: Store Picker (F-02)

**Plan**: [../plan.md](../plan.md) · Conventions are from the [foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions):
- AutomationId: `<Route>.<Element>[.<key>]`
- x:Uid: same as the AutomationId, for elements with text
- `<storeId>` = `Store.Id` (e.g., `elm-street`)

All text comes from `Strings/en/Resources.resw`. Status is always shown as text plus an icon, never color alone (NFR-A11Y-04).

## Route: `StorePicker`

| Item | Contract |
|---|---|
| View / Model | `HearthCrumb.Presentation.Stores.StorePickerPage` / `StorePickerModel` (`partial record`) |
| Registration | `new ResultDataViewMap<StorePickerPage, StorePickerModel, Store>()` + `new RouteMap("StorePicker", View: views.FindByResultData<Store>())` in `Presentation/Stores/StoresRoutes.cs` |
| Data in | none |
| Result out | `Store` (the new Pickup Store) via `NavigateBackWithResultAsync`. Back or cancel returns no result. Pickup Store is already persisted when the result is returned |
| Callers | Home (001), `StoreChip` in the Menu header (002) and other headers, Checkout (005): `NavigateRouteForResultAsync<Store>("StorePicker")` |
| Feeds / states | `IFeed<StoreCatalog> Catalog` · `IState<StorePickerMode> Mode` (`LocationPrompt`, `Nearby`, `ManualSearch`) · `IState<LocationPermission> Permission` · `IState<string> Query` · `IFeed<StoreSearchResult> Results` · `IState<StorePickerView> View` (`List`, `Map`) · `IState<Store?> PendingSwitch` · `IState<string?> SelectedMapStoreId` |
| Commands | `UseLocation`, `SearchInstead`, `Search`, `SeeAllStores`, `ChooseStore(Store)`, `ConfirmSwitch`, `CancelSwitch`, `OpenDetails(Store)`, `ShowOnMap(Store)`, `OpenLocationSettings`, `Retry` |

### FeedView states (`Results`)

| State | Template | AutomationId |
|---|---|---|
| Progress | Shared skeleton list (F028) | `StorePicker.Loading` |
| Error | Shared `ErrorState` with retry (NFR-REL-02) | `StorePicker.Error`, `StorePicker.Retry` |
| None | Shared `EmptyState`: "No stores available right now" | `StorePicker.Empty` |
| Value | Store list (plus map from US-STORE-05) | `StorePicker.List` |
| Offline | Shared `OfflineBanner`: "Last updated <time>" (STORE-FR-011) | `StorePicker.Offline` |

### Responsive behavior (foundation breakpoints)

| Width | Layout |
|---|---|
| Compact < 600 | Single column. Search box on top, then the list. From US-STORE-05, a List/Map segmented control (`StorePicker.ViewToggle`) switches between them full-width |
| Medium 600–1023 | Same as compact, with 2-column card grid for the list |
| Expanded ≥ 1024 | **List (left, 400 effective px) + map (right, fills the rest) side by side** (US-STORE-05 S3). Toggle hidden. Before US-STORE-05 ships, the list is centered with a max width of 720 |

Implemented with the Toolkit `Responsive` markup extension (column widths and toggle visibility). No platform checks.

### AutomationIds: StorePicker

| AutomationId | Element | Story / FR |
|---|---|---|
| `StorePicker.Title` | Page header | — |
| `StorePicker.LocationPrompt` | Pre-prompt card | US-STORE-01 S2, FR-002 |
| `StorePicker.LocationPrompt.UseLocation` | "Use my location" button | US-STORE-01 S2 |
| `StorePicker.LocationPrompt.SearchInstead` | "Search by city or ZIP instead" button | US-STORE-01 S2 |
| `StorePicker.LocationHelp` | "Location services are off" card | edge case |
| `StorePicker.LocationHelp.OpenSettings` | Open OS settings | edge case |
| `StorePicker.UseLocationLink` | Re-offer location in manual mode (hidden when denied this session) | US-STORE-01 S3 |
| `StorePicker.SearchBox` | City, ZIP, or store name (`TextBox`, Enter runs `Search`) | US-STORE-03 S1, FR-003 |
| `StorePicker.SearchButton` | Search | US-STORE-03 S1 |
| `StorePicker.SeeAll` | "See all stores" | US-STORE-03 S3 |
| `StorePicker.ResultsNote` | "No stores near <query>" / "No stores nearby" / "Showing stores near <place>" | US-STORE-03 S2, edge case |
| `StorePicker.List` | Results list (`ListView`) | FR-001, FR-003 |
| `StorePicker.Store.<storeId>` | Store card (container; `AutomationProperties.Name` = name, status, distance) | FR-001 |
| `StorePicker.Store.<storeId>.Name` | Name | US-STORE-01 S1 |
| `StorePicker.Store.<storeId>.Address` | Single-line address | US-STORE-01 S1 |
| `StorePicker.Store.<storeId>.Distance` | "1.2 mi" (hidden without origin) | US-STORE-01 S1 |
| `StorePicker.Store.<storeId>.Status` | "Open until 6pm" / "Closing soon" / "Closed · Opens 7am" | US-STORE-01 S1/S4, FR-004 |
| `StorePicker.Store.<storeId>.OrderFromHere` | "Order from here" (disabled when not selectable) | US-STORE-02 S1 |
| `StorePicker.Store.<storeId>.NotAccepting` | Reason text when not accepting orders | US-STORE-02 S4, FR-006 |
| `StorePicker.Store.<storeId>.Selected` | "Your store" badge on the current Pickup Store | US-STORE-02 |
| `StorePicker.Store.<storeId>.Details` | "Details" | US-STORE-04 |
| `StorePicker.Store.<storeId>.ShowOnMap` | "Show on map" (map visible only) | US-STORE-05 S2/S4 |
| `StorePicker.SwitchWarning` | Inline warning card: "Items and prices in your cart may change" | US-STORE-02 S3, FR-007 |
| `StorePicker.SwitchWarning.Confirm` | "Switch store" | US-STORE-02 S3 |
| `StorePicker.SwitchWarning.Cancel` | "Keep <store>" | US-STORE-02 S3 |
| `StorePicker.ViewToggle` | Segmented control (List/Map), compact/medium only | US-STORE-05 S1 |
| `StorePicker.ViewToggle.List` / `StorePicker.ViewToggle.Map` | Segments | US-STORE-05 S1 |
| `StorePicker.Map` | `StoreMap` container. `AutomationProperties.Name` = "Map of stores. The store list has the same information." | US-STORE-05, FR-010 |
| `StorePicker.MapSummary` | Selected-marker summary card | US-STORE-05 S2 |
| `StorePicker.MapSummary.Name` / `.Status` / `.Distance` | Summary fields | US-STORE-05 S2 |
| `StorePicker.MapSummary.OrderFromHere` / `.Details` / `.Close` | Summary actions | US-STORE-05 S2 |
| `StorePicker.Loading`, `StorePicker.Error`, `StorePicker.Retry`, `StorePicker.Empty`, `StorePicker.Offline` | FeedView states | NFR-REL-01/02 |

## Route: `StoreDetail`

| Item | Contract |
|---|---|
| View / Model | `StoreDetailPage` / `StoreDetailModel` (`partial record`, ctor receives `Store`) |
| Registration | `new DataViewMap<StoreDetailPage, StoreDetailModel, Store>()` + `new RouteMap("StoreDetail", View: views.FindByData<Store>())`, nested under `StorePicker` |
| Data in | `Store` |
| Result out | `Store` when "Order from here" is chosen (`NavigateBackWithResultAsync`). StorePicker then runs `ChooseStore` (warning, block, persist) |
| Feeds | `IFeed<Store> Store` (refreshed via `IStoreService.GetStoreAsync`), `IFeed<StoreStatus> Status` (re-evaluated every 60 s), `IListFeed<StoreDayHours> Week`, `IListFeed<SpecialHours> UpcomingSpecialHours`, `bool CanCall` |
| FeedView states | Progress / Error (retry) / Value. None does not apply (Store is passed in). OfflineBanner when catalog is cached |
| Responsive | Compact/medium: full page, photo on top. Expanded: page with a 2-column layout (photo + contact on the left, hours on the right) |

### AutomationIds: StoreDetail

| AutomationId | Element | Story / FR |
|---|---|---|
| `StoreDetail.Name`, `StoreDetail.Photo`, `StoreDetail.Status` | Header | US-STORE-04 S1 |
| `StoreDetail.Address` | Address text | US-STORE-04 S1 |
| `StoreDetail.Directions` | "Directions" | US-STORE-04 S3, FR-009 |
| `StoreDetail.Phone` | Phone (a call button when `CanCall`, text otherwise) | US-STORE-04 S4 |
| `StoreDetail.CopyPhone` | "Copy number" (shown when `!CanCall`) | US-STORE-04 S4 |
| `StoreDetail.PhoneCopied` | "Copied" confirmation | US-STORE-04 S4 |
| `StoreDetail.SpecialHours` | Special Hours section (above regular hours; hidden when none in 14 days) | US-STORE-04 S2 |
| `StoreDetail.SpecialHours.<yyyy-MM-dd>` | One Special Hours row ("Thu Dec 24 · 7am–2pm · Christmas Eve") | US-STORE-04 S2 |
| `StoreDetail.Hours` | 7-day hours list | US-STORE-04 S1 |
| `StoreDetail.Hours.<day>` | Row (`monday` … `sunday`). The today row shows a "Today" label (text) and `AutomationProperties.Name` includes "today" | US-STORE-04 S1 |
| `StoreDetail.Amenity.<seating\|wifi\|parking\|accessible-entrance>` | Amenity (icon + text) | US-STORE-04 S1 |
| `StoreDetail.OrderFromHere` | "Order from here" (disabled when not selectable) | US-STORE-02 |
| `StoreDetail.NotAccepting` | Not-accepting reason | FR-006 |
| `StoreDetail.Error`, `StoreDetail.Retry` | Error state | NFR-REL-02 |

## Shared control: `StoreChip`

Lives in `src/HearthCrumb/Presentation/Controls/StoreChip.xaml` (fills the F023 placeholder). It is a
presentation-only `UserControl` with no service lookups. Hosts own the data.

| Dependency property | Type | Meaning |
|---|---|---|
| `StoreName` | `string?` | Current Pickup Store name. Null → "Choose a store" |
| `StatusText` | `string?` | Short status from `StoreStatusText` (e.g., "Open until 6pm") |
| `NeedsAttention` | `bool` | True when the saved store was deactivated (`PickupStoreRestoreResult.StoreDeactivated`). Shows "Your store is unavailable: choose again" with a warning icon and text |
| `Command` | `ICommand?` | Invoked on tap/click/Enter/Space. Hosts bind it to a model method that calls `NavigateRouteForResultAsync<Store>("StorePicker")` |

- **AutomationId**: hosts set `<HostRoute>.StoreChip`. The global header instance (F023) is `Main.StoreChip`; page-level hosts use e.g. `Checkout.StoreChip`. The inner label is `<HostRoute>.StoreChip.Name`.
- **Accessibility**: `AutomationProperties.Name` = "Pickup store: <name>, <status>. Change store". 44×44 minimum target. Keyboard focusable.
- **Style**: Toolkit `Chip` with `AssistChipStyle` and a store icon. No hard-coded colors.
- **Data source for hosts**: `IPickupStoreService.GetPickupStoreAsync` + `StoreHoursRules.GetStatus`, refreshed on `EntityMessage<PickupStoreSelection>`.

## Telemetry events (constants in `src/HearthCrumb/Core/Telemetry/TelemetryEvents.cs`)

No coordinates, no query text, no store-to-user linkage beyond `storeId`. All events honor consent (NFR-OBS-03).

| Event | When | Properties | Ref |
|---|---|---|---|
| `store_search_opened` | StorePicker shown | `mode`, `caller` (home/menu/checkout/other), `hasPickupStore` | SC-STORE-001, US-STORE-01/03 |
| `store_prompt_shown` | Pre-prompt card shown | — | US-STORE-01 S2, FR-002 |
| `store_location_granted` | Permission granted | — | US-STORE-01, SC-STORE-002 |
| `store_location_declined` | Pre-prompt "search instead", or OS denial | `stage` (preprompt/os/services_off) | SC-STORE-002 |
| `store_search_submitted` | Manual search run | `queryKind` (zip/city/name/unknown), `outcome` | US-STORE-03, FR-003 |
| `store_list_expanded` | "See all stores" | — | US-STORE-03 S3 |
| `store_selection_completed` | Pickup Store set | `storeId`, `elapsedMs` since `store_search_opened`, `locationDeclined`, `firstTime`, `via` (list/map/detail) | **SC-STORE-001, SC-STORE-002**, US-STORE-02 |
| `store_selection_blocked` | Selection prevented | `storeId`, `reason` (not_accepting/inactive) | US-STORE-02 S4, FR-006 |
| `store_switch_warned` | Switch warning shown | `confirmed` (bool, sent on resolve) | US-STORE-02 S3, FR-007 |
| `store_selection_invalidated` | Saved store deactivated at launch | — | edge case |
| `store_detail_viewed` | StoreDetail shown | `storeId`, `hasSpecialHours` | US-STORE-04 |
| `store_directions_opened` | Directions launched | `target` (android/ios/web) | US-STORE-04 S3, FR-009 |
| `store_call_started` / `store_phone_copied` | Call or copy | `storeId` | US-STORE-04 S4 |
| `store_map_opened` | Map view shown | `layout` (toggle/side_by_side) | US-STORE-05 S1 |
| `store_marker_selected` | Marker or Show-on-map selected | `storeId` | US-STORE-05 S2 |

SC-STORE-003 is measured by 005 (orders whose pickup time fails `StoreHoursRules.IsOpenAt`). SC-STORE-004 is
verified by tests (`StoreHoursRulesTests`), not by runtime telemetry.

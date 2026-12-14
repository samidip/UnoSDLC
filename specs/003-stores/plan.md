# Implementation Plan: Store Locator & Pickup Store

**Branch**: `003-stores` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md) | **Area**: STORE | **Feature**: F-02 Store Picker
**Input**: [spec.md](spec.md), [foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding), [feature map](../../sdlc/02-planning/feature-map.md), [backlog](../../sdlc/02-planning/backlog.md), [PM decisions](../../sdlc/02-planning/pm-decisions.md) (PD-09), [constitution](../../.specify/memory/constitution.md)
**Grounding**: Uno Platform docs MCP (Geolocation, URI Launcher, MapControl, WebView2, Passing Navigation Data); skill `uno-navigation-data`. Sources are cited in [research.md](research.md).

## Summary

F-02 Store Picker lets customers find a Store with or without sharing location, read status and hours in the
store's local time, and choose a Pickup Store. The Pickup Store persists on the device, syncs for Members, and
drives Menu, Cart, Home, and Checkout. It delivers two routes from the feature map: `StorePicker` (returns a
`Store` via `ResultDataViewMap`, invoked from Home, the Menu header `StoreChip`, and Checkout) and `StoreDetail`.
It also delivers the shared `StoreChip` control.

Technical approach:
- Store hours logic is pure and lives in `src/HearthCrumb/Core/Rules/StoreHoursRules.cs`. It computes status
  (Open, Closing soon ≤ 30 min, Closed with next opening), hours that span midnight, Special Hours overrides, and
  the store's time zone (IANA id) from `IClock`. It is tested exhaustively for SC-STORE-004.
- Search and distance logic lives in `StoreSearchRules.cs`: haversine distance in miles, the 50-mile "nearby"
  threshold, and the alphabetical fallback. Device coordinates never leave the device (NFR-SEC-05).
  Geocoding of city/ZIP text goes through the back-office `GET /stores/search?q=`.
- `ILocationService` (platform seam) wraps Uno `Geolocator` on Android, iOS, and WASM. On Desktop it reports
  `Unsupported`, and the app goes straight to manual search. An in-app pre-prompt always runs before the OS prompt.
- `IPickupStoreService` persists a `PickupStoreSelection` and publishes `PickupStoreChangedMessage`. Spec 004
  consumes that message to revalidate the Cart (STORE-FR-007).
- Map (US-STORE-05) is gated by the PD-09 spike. The recommended candidate is Mapsui (SkiaSharp-based, so one
  code path on every target), wrapped in a feature-local `StoreMap` control so the technology can be swapped.

### Story → feature → iteration (from the backlog)

| Story | Title | Feature | Release | Iteration | WI |
|---|---|---|---|---|---|
| US-STORE-03 | Find a store without sharing location | F-02 | R1 | I1 (walking skeleton, first) | WI-STORE-03 |
| US-STORE-02 | Choose my Pickup Store | F-02 | R1 | I1 (second) | WI-STORE-02 |
| US-STORE-01 | Find stores near me | F-02 | R1 | I2 | WI-STORE-01 |
| US-STORE-04 | View store details and hours | F-02 | R2 | I5 | WI-STORE-04 |
| US-STORE-05 | Browse stores on a map | F-02 | R2 | I7 (PD-09 spike in I5) | WI-STORE-05 |

## Technical Context

Only deltas from the [foundation plan](../../sdlc/02-planning/foundation/plan.md#technical-context) are listed.

**Language/Version**: unchanged (C# 14 / .NET 10, Uno Platform 7.x)
**Primary Dependencies**: Foundation `UnoFeatures` only for US-STORE-01..04. US-STORE-05 adds **Mapsui** (`Mapsui.Uno.WinUI`; package id and version to confirm in spike) only if the PD-09 spike passes. Justification: no first-party cross-platform map exists (MapControl is Android/iOS only).
**Storage**: Store catalog cached through `IOfflineCache` (key `stores`, with last-updated). `PickupStoreSelection` persisted through `IOfflineCache` (key `pickup-store-selection`); see FCR-03.
**Testing**: `HearthCrumb.Core.Tests/Stores` (StoreHoursRules across 4 time zones, DST, midnight spans, Special Hours; StoreSearchRules; StoreSelectionRules; StoreLinkRules), `HearthCrumb.Data.Tests/Stores` (mock services, contract), `HearthCrumb.UITests/Stores/US_STORE_0nTests.cs` (one test per scenario).
**Target Platform**: unchanged. Geolocation is live on Android, iOS, and WASM. Desktop uses manual search (see research R1).
**Project Type**: unchanged
**Performance Goals**: StorePicker content ≤ 300 ms from cache (NFR-PERF-02); first location fix bounded to 10 s, then the app falls back to manual search; status recomputed every minute while the page is visible.
**Constraints**: NFR-SEC-05 (location in-use only, never sent to the server); hours shown in store local time (STORE-FR-004); offline list with "last updated" (STORE-FR-011, NFR-REL-01); distances in miles, formatted per locale (NFR-L10N-02, D-11).
**Scale/Scope**: 12 stores, 2 routes, 1 shared control, 3 rule classes, 1 seam implementation.

### Cross-spec contracts

| Direction | Contract | Counterpart |
|---|---|---|
| 003 → 004 | `PickupStoreChangedMessage` (see [data-model.md](data-model.md#pickupstorechangedmessage)). 004 calls Cart revalidation (US-CART-04) | specs/004-cart |
| 003 ← 004 | Read-only Cart line count used to decide the switch warning (STORE-FR-007): `ICartService` as defined in specs/004-cart | specs/004-cart |
| 003 → 005 | `StoreHoursRules.IsOpenAt(store, instant)` for pickup-slot validity (SC-STORE-003); `Store.AsapEstimateMinutes` | specs/005-order |
| 003 ↔ 006 | Member sync of the Pickup Store via `Profile` preferred store (`IAccountService`, defined in specs/006-customer-account); last-write-wins on `SelectedAt` | specs/006-customer-account |
| 003 → 001/002/005 | `StoreChip` control plus `StorePicker` for-result route | [ui-contract.md](contracts/ui-contract.md) |

## Constitution Check

| Principle | Gate (feature-specific) | Status |
|---|---|---|
| I. Spec Before Code | Every task, rule method (`// STORE-FR-xxx`), AutomationId group, and telemetry event traces to US-STORE-01..05 / STORE-FR-001..011 / SC-STORE-001..004 | ✅ PASS |
| II. One Codebase | One StorePicker page and model for all targets. Location and launcher handoff sit behind `ILocationService` / `ILauncherService` in `Infrastructure/Platform/`. The map is a single Skia-based path, pending the spike | ✅ PASS (seams in Complexity Tracking) |
| III. Design System | Status chips, cards (`CardContentControl`), and the segmented List/Map toggle use Toolkit and Material styles. Expanded list + map layout via the `Responsive` extension; no hex colors and no font sizes | ✅ PASS |
| IV. Grounded, Verified | Uno docs cited in research.md; each story phase ends with an Uno App MCP verification on Desktop, WASM, and Android | ✅ PASS |
| V. Scenarios → Tests | All 19 Given/When/Then scenarios map to `US_STORE_0n_Sn_*` UI tests; hours rules have exhaustive unit tests (SC-STORE-004) | ✅ PASS |
| VI. Accessible | Status uses text plus icon, never color alone (NFR-A11Y-04). The map has an equivalent accessible list (STORE-FR-010). 44×44 targets; keyboard reaches every store action | ✅ PASS |
| VII. Observable | `store_*` events for SC-STORE-001/002 and every story; no coordinates or query text sent; honors consent through `ITelemetry` | ✅ PASS |
| VIII. Simplicity | MVUX, Navigation Extensions, Toolkit. Only new dependency: Mapsui (US-STORE-05, after spike), justified above. No IP geolocation and no client-side geocoder | ✅ PASS |

Post-design re-check: ✅ PASS (no change after Phase 1 design).

## Project Structure

### Documentation (this feature)

```text
specs/003-stores/
├── plan.md            # this file
├── research.md        # Phase 0
├── data-model.md      # Phase 1
├── quickstart.md      # Phase 1
├── contracts/
│   ├── stores-api.yaml   # OpenAPI 3.1 fragment (merged into src/HearthCrumb/Data/Api/openapi.yaml)
│   └── ui-contract.md    # routes, states, AutomationIds, telemetry, StoreChip
├── spike-map.md       # PD-09 spike report (produced by task in US5 phase)
└── tasks.md           # Phase 2
```

### Source code (only within foundation folders)

```text
src/HearthCrumb/Core/
├── Models/
│   ├── Store.cs                      # Store, StoreAddress, StoreAmenity, GeoPoint
│   ├── OpeningHours.cs               # OpeningHours, SpecialHours
│   ├── PickupStoreSelection.cs       # PickupStoreSelection, PickupStoreChangedMessage, PickupStoreChangeReason
│   ├── StoreStatus.cs                # StoreStatus, StoreOpenState, StoreDayHours
│   ├── StoreSearch.cs                # StoreCatalog, StoreSearchResult, StoreWithDistance, StoreSearchOutcome
│   └── LocationPermission.cs         # LocationPermission enum
├── Rules/
│   ├── StoreHoursRules.cs            # STORE-FR-004, -008
│   ├── StoreSearchRules.cs           # STORE-FR-001, -003
│   ├── StoreSelectionRules.cs        # STORE-FR-006, -007
│   └── StoreLinkRules.cs             # STORE-FR-009 (directions/tel URIs)
├── Services/
│   ├── IStoreService.cs              # signatures filled (F013 file)
│   ├── IPickupStoreService.cs        # signatures filled (F013 file)
│   └── ILocationService.cs           # signatures filled (FCR-02)
└── Telemetry/TelemetryEvents.cs      # + store_* constants
src/HearthCrumb/Data/
├── Mock/
│   ├── MockStoreService.cs
│   ├── MockLocationService.cs
│   └── Seed/stores.json, places.json
├── Api/ApiStoreService.cs            # Kiota client over stores-api.yaml
├── Api/openapi.yaml                  # + /stores paths (append)
└── Shared/PickupStoreService.cs      # mode-independent (FCR-03)
src/HearthCrumb/
├── Presentation/Stores/
│   ├── StoresRoutes.cs               # RegisterStoresRoutes (F024 stub filled)
│   ├── StorePickerPage.xaml(.cs), StorePickerModel.cs
│   ├── StoreDetailPage.xaml(.cs),  StoreDetailModel.cs
│   ├── StoreStatusText.cs            # localized status strings from StoreStatus
│   └── StoreMap.xaml(.cs)            # US-STORE-05 map wrapper (after spike)
├── Presentation/Controls/StoreChip.xaml(.cs)   # shared control (F023 placeholder filled)
├── Infrastructure/Platform/Location/GeolocatorLocationService.cs   # Android/iOS/WASM; Desktop → Unsupported
├── Infrastructure/Platform/Launcher/LauncherService.cs             # ILauncherService impl (FCR-04)
└── Strings/en/Resources.resw         # + StorePicker.*, StoreDetail.*, StoreChip.* keys
tests/
├── HearthCrumb.Core.Tests/Stores/    # StoreHoursRulesTests, StoreSearchRulesTests, StoreSelectionRulesTests, StoreLinkRulesTests
├── HearthCrumb.Data.Tests/Stores/    # MockStoreServiceTests, PickupStoreServiceTests, MockLocationServiceTests, StoresContractTests
└── HearthCrumb.UITests/Stores/       # US_STORE_01Tests … US_STORE_05Tests
```

**Structure Decision**: The foundation's three-project layout is used unchanged. Store rules go in Core so they
can be tested without a UI runtime (SC-STORE-004). Presentation lives in `Presentation/Stores/`. The shared chip
lives in `Presentation/Controls/`. Platform code exists only under `Infrastructure/Platform/`.

## Foundation change requests

| ID | Request | Why |
|---|---|---|
| FCR-01 | Extend `IMockControl` with `SetLocation(LocationPermission permission, GeoPoint? position)`, `SetStoreAcceptingOrders(string storeId, bool accepting, string? reason)`, `SetStoreActive(string storeId, bool active)`, and a read-only `LastLaunchedUri` (recorded by a launcher decorator in Mock mode). Add DevPanel AutomationIds `DevPanel.SetLocation`, `DevPanel.SetStoreAcceptingOrders`, `DevPanel.SetStoreActive`, `DevPanel.LastLaunchedUri` | US-STORE-01 S2/S3 and the OS-off edge case, US-STORE-02 S4, the deactivated-store edge case, and US-STORE-04 S3/S4 must be reproducible on every platform by Layer 5 and the Uno App MCP |
| FCR-02 | Place the `ILocationService` interface in `src/HearthCrumb/Core/Services/` (as the Services table says) rather than `Infrastructure/Platform/` (F032). Only the platform implementation stays in `Infrastructure/Platform/` | `MockLocationService` lives in `HearthCrumb.Data`, which cannot reference the app project |
| FCR-03 | Allow `src/HearthCrumb/Data/Shared/` for mode-independent service implementations (first use: `PickupStoreService`), and guarantee that `IOfflineCache` entries are never evicted (or add an `ISettingsStore` abstraction) | Pickup Store persistence is the same in Mock and Api modes. Selection must survive restarts (US-STORE-02 S2) |
| FCR-04 | Fill `ILauncherService` signatures: `bool CanCall`, `ValueTask<bool> OpenUriAsync(Uri uri)` (synchronous call path, see research R7), `ValueTask CopyToClipboardAsync(string text)`. Desktop implementation falls back to the OS shell when `Launcher.LaunchUriAsync` is unsupported | STORE-FR-009, US-STORE-04 S3/S4 |

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| Location seam (`ILocationService` → `GeolocatorLocationService`, `MockLocationService`) | Permission states differ per platform (Android `IsLocationEnabled`, WASM prompt on `RequestAccessAsync`, Desktop unsupported). Tests need deterministic location | Calling `Geolocator` from the model would hide the Desktop gap and block deterministic UI tests |
| Launcher seam (`ILauncherService`) | Directions/dialer handoff differs per OS (`geo:` intent, Apple Maps URL, browser tab). Desktop Skia lacks documented `LaunchUriAsync` support | A single web-map URL everywhere would skip the device's default maps app (US-STORE-04 S3) |
| Map (`StoreMap` wrapper + Mapsui, US-STORE-05 only) | Uno `MapControl` supports Android/iOS only (PD-09). One Skia-based map runs on every target | Native MapControl + static fallback means two code paths and no interactive map on Desktop/Web. WebView2 + JS map needs a JS bridge and is weak on accessibility (research R6) |
| New dependency: Mapsui | Only candidate that renders through SkiaSharp on all targets (to confirm in spike) | Writing a tile renderer violates VIII |

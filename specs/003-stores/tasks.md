---
description: "Task list for 003-stores: Store Locator & Pickup Store (F-02 Store Picker)"
---

# Tasks: Store Locator & Pickup Store

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)
**Prerequisites**:
- Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md))
- Foundation change requests FCR-01..04 ([plan.md](plan.md#foundation-change-requests)) approved

**Tests**: Mandatory (constitution V). In each story phase, tests are written first and must FAIL before implementation.
**Conventions**: naming, AutomationIds, x:Uid, telemetry, and test names follow the [foundation plan](../../sdlc/02-planning/foundation/plan.md#conventions). UI test names use the pattern `US_STORE_0n_S<n>_<Behavior>`.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an incomplete task)
- **[USn]**: user story label. Phases 3–7 follow spec order. The recommended *execution* order (backlog) is US3 → US2 → US1 → US4 → US5

---

## Phase 1: Setup (feature-specific)

**Purpose**: Feature folders, contract merge, platform permissions, and approved foundation extensions.

- [ ] T001 Confirm Foundation F001–F038 are complete, then create feature folders src/HearthCrumb/Presentation/Stores/, tests/HearthCrumb.Core.Tests/Stores/, tests/HearthCrumb.Data.Tests/Stores/, tests/HearthCrumb.UITests/Stores/
- [ ] T002 [P] Append the paths and schemas from specs/003-stores/contracts/stores-api.yaml into src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client with src/HearthCrumb.Data/Api/generate.sh
- [ ] T003 [P] Add `ACCESS_FINE_LOCATION` and `ACCESS_COARSE_LOCATION` uses-permissions to src/HearthCrumb/Platforms/Android/AndroidManifest.xml (research R1)
- [ ] T004 [P] Add `NSLocationWhenInUseUsageDescription` (string: "Find the Hearth & Crumb bakery closest to you. Your location stays on this device.") to src/HearthCrumb/Platforms/iOS/Info.plist (NFR-SEC-05)
- [ ] T005 [P] Ensure `InvariantTimezone` is not `true` for `net10.0-browserwasm` in src/HearthCrumb/HearthCrumb.csproj so IANA time zones resolve on WASM (research R5)
- [ ] T006 Implement FCR-01: add `SetLocation(LocationPermission, GeoPoint?)`, `SetStoreAcceptingOrders(string, bool, string?)`, `SetStoreActive(string, bool)`, and read-only `LastLaunchedUri` to `IMockControl`/`MockControl` in src/HearthCrumb.Data/Mock/MockControl.cs
- [ ] T007 Add DevPanel actions with AutomationIds `DevPanel.SetLocation`, `DevPanel.SetStoreAcceptingOrders`, `DevPanel.SetStoreActive`, and `DevPanel.LastLaunchedUri` (read-only text) in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml
- [ ] T008 [P] Implement FCR-04: fill `ILauncherService` with `bool CanCall`, `ValueTask<bool> OpenUriAsync(Uri)`, and `ValueTask CopyToClipboardAsync(string)` in src/HearthCrumb/Infrastructure/Platform/ILauncherService.cs

---

## Phase 2: Foundational (blocking prerequisites)

**Purpose**: Models, StoreHoursRules (SC-STORE-004), distance, service signatures, mocks, 12-store seed, and a StorePicker skeleton every story extends.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [ ] T009 [P] Create `GeoPoint`, `Store`, `StoreAddress` (with `FormatSingleLine()`), and `[Flags] StoreAmenity` records per data-model.md in src/HearthCrumb.Core/Models/Store.cs
- [ ] T010 [P] Create `OpeningHours` and `SpecialHours` records (null Opens/Closes = closed; Closes ≤ Opens = spans midnight) in src/HearthCrumb.Core/Models/OpeningHours.cs
- [ ] T011 [P] Create `StoreStatus`, `StoreOpenState`, and `StoreDayHours` in src/HearthCrumb.Core/Models/StoreStatus.cs
- [ ] T012 [P] Create `StoreCatalog`, `StoreWithDistance`, `StoreSearchResult`, and `StoreSearchOutcome` in src/HearthCrumb.Core/Models/StoreSearch.cs
- [ ] T013 [P] Create `PickupStoreSelection`, `PickupStoreSelectionSource`, `PickupStoreChangedMessage`, `PickupStoreChangeReason`, `PickupStoreRestoreResult`, and `StoreNotSelectableException` in src/HearthCrumb.Core/Models/PickupStoreSelection.cs
- [ ] T014 [P] Create the `LocationPermission` enum (`NotDetermined, Granted, Denied, ServicesOff, Unsupported`) in src/HearthCrumb.Core/Models/LocationPermission.cs
- [ ] T015 [P] Write exhaustive StoreHoursRules tests in tests/HearthCrumb.Core.Tests/Stores/StoreHoursRulesTests.cs (SC-STORE-004). Use `[TestCaseSource]` over 4 zones: America/Los_Angeles, America/New_York, Pacific/Honolulu, Australia/Lord_Howe. Cover:
  - open/closed at the exact open and close boundaries
  - closed all day
  - an interval spanning midnight, checked at 23:59, 00:30, and 01:00 the next day
  - Special Hours closure and override, including a Special Hours day following a day that spans midnight
  - the next opening on a later day, and none within 14 days
  - the DST transitions 2027-03-14 and 2027-11-07
  - device zone ≠ store zone
  - `IsOpenAt` parity with `GetStatus`
- [ ] T016 Implement `StoreHoursRules.GetEffectiveInterval`, `GetStatus`, `IsOpenAt`, `GetWeek`, and `GetUpcomingSpecialHours` (pure; `TimeZoneInfo.FindSystemTimeZoneById` cached; `// STORE-FR-004`, `// STORE-FR-008` comments) in src/HearthCrumb.Core/Rules/StoreHoursRules.cs
- [ ] T017 [P] Write `DistanceMiles` tests (zero distance, known Seattle→Tacoma ≈ 25 mi ± 0.5, antipodal, symmetry) in tests/HearthCrumb.Core.Tests/Stores/StoreDistanceTests.cs
- [ ] T018 Implement `StoreSearchRules.DistanceMiles` (haversine, R = 3958.8 mi, `// STORE-FR-001`) in src/HearthCrumb.Core/Rules/StoreSearchRules.cs
- [ ] T019 [P] Fill `IStoreService` and `IPickupStoreService` signatures per data-model.md in src/HearthCrumb.Core/Services/IStoreService.cs and src/HearthCrumb.Core/Services/IPickupStoreService.cs
- [ ] T020 [P] Add `ILocationService` (FCR-02) per data-model.md in src/HearthCrumb.Core/Services/ILocationService.cs
- [ ] T021 [P] Create the 12-store seed per the data-model.md table in src/HearthCrumb.Data/Mock/Seed/stores.json. Include:
  - capitol-hill hours that span midnight, ballard closed on Sunday
  - fremont renovation closure, queen-anne not accepting orders
  - Special Hours for 2026-12-24, 2026-12-25, and 2027-01-01
- [ ] T022 [P] Create the mock geocoding table (98101, 98103, 98004, 98033, 98402, Seattle, Bellevue, Kirkland, Tacoma, 99201 Spokane) in src/HearthCrumb.Data/Mock/Seed/places.json
- [ ] T023 [P] Write MockStoreService catalog tests in tests/HearthCrumb.Data.Tests/Stores/MockStoreServiceTests.cs. Cover:
  - 12 stores load; `GetStoreAsync` returns inactive stores but `GetStoresAsync` excludes them
  - `SetStoreAcceptingOrders` and `SetStoreActive` are reflected
  - offline returns the cached catalog with `IsFromCache` and `RetrievedAt`
- [ ] T024 Implement `MockStoreService.GetStoresAsync`/`GetStoreAsync` (seed + `IMockControl` overrides + `IOfflineCache` key `stores`; `// STORE-FR-011`) in src/HearthCrumb.Data/Mock/MockStoreService.cs
- [ ] T025 [P] Implement `MockLocationService` driven by `IMockControl.SetLocation` (tracks `DeniedThisSession` and `LastKnownPosition`) in src/HearthCrumb.Data/Mock/MockLocationService.cs
- [ ] T026 Register `MockStoreService`/`ApiStoreService`, `MockLocationService` (Mock mode), and `PickupStoreService` in `AddHearthCrumbData` in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T027 [P] Add every `store_*` telemetry constant from contracts/ui-contract.md, with SC/story refs, in src/HearthCrumb.Core/Telemetry/TelemetryEvents.cs
- [ ] T028 [P] Implement `StoreStatusText` mapping `StoreStatus` → localized "Open until {time}", "Closing soon", "Closed · Opens {time}", "Closed · Opens {day} {time}", "Closed until further notice" (store-local time, zone suffix only when it differs from the device) in src/HearthCrumb/Presentation/Stores/StoreStatusText.cs
- [ ] T029 Create the StorePicker skeleton: `StorePickerModel` with an `IFeed<StoreCatalog>` and an alphabetical list in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T030 Create `StorePickerPage` with FeedView Progress/Error/None/Value templates (`StorePicker.Loading`, `.Error`, `.Retry`, `.Empty`, `.List`), the shared `OfflineBanner` (`StorePicker.Offline`), and an item template with `StorePicker.Store.<storeId>`, `.Name`, `.Address`, `.Status` (text + icon) in src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml
- [ ] T031 Register `ResultDataViewMap<StorePickerPage, StorePickerModel, Store>` and `RouteMap("StorePicker")` in `RegisterStoresRoutes` in src/HearthCrumb/Presentation/Stores/StoresRoutes.cs
- [ ] T032 Implement the `StoreChip` control (DPs `StoreName`, `StatusText`, `NeedsAttention`, `Command`; Toolkit Chip, AssistChipStyle, accessible name, 44×44) per contracts/ui-contract.md in src/HearthCrumb/Presentation/Controls/StoreChip.xaml
- [ ] T033 [P] Add `StorePicker.*` and `StoreChip.*` base strings (x:Uid keys) in src/HearthCrumb/Strings/en/Resources.resw

**Checkpoint**: StorePicker opens from the header chip and lists 12 stores alphabetically with correct status. StoreHoursRules tests pass.

---

## Phase 3: User Story 1 - Find stores near me (Priority: P1) US-STORE-01

**Goal**: With location permission, list stores nearest first, with distance and open/closed status. Explain location before the OS prompt, and respect a denial for the session.
**Independent Test**: Grant location permission. The store list is sorted by distance, and each store shows distance, address, and open/closed status.
**Iteration**: I2 (WI-STORE-01), Feature F-02.

### Tests for User Story 1 ⚠️ write first, must fail

- [ ] T034 [P] [US1] Write `SortByDistance` tests in tests/HearthCrumb.Core.Tests/Stores/StoreSearchRulesNearbyTests.cs. Cover:
  - ascending order, ties broken by name, inactive stores excluded
  - min distance > 50 mi → `NoneNearby` + alphabetical list
  - null origin → no distances
- [ ] T035 [P] [US1] Write closing-soon boundary tests (31/30/1/0 minutes before close, close past midnight, Special Hours early close) in tests/HearthCrumb.Core.Tests/Stores/StoreClosingSoonTests.cs
- [ ] T036 [P] [US1] Write MockLocationService tests in tests/HearthCrumb.Data.Tests/Stores/MockLocationServiceTests.cs. Cover:
  - `CheckPermissionAsync` never prompts
  - `RequestPermissionAsync` is a no-op once `DeniedThisSession`
  - `ServicesOff` mapping
  - `LastKnownPosition` updates
- [ ] T037 [P] [US1] Write UI tests in tests/HearthCrumb.UITests/Stores/US_STORE_01Tests.cs:
  - `US_STORE_01_S1_GrantedListsNearestFirstWithNameAddressDistanceStatus`
  - `US_STORE_01_S2_NotDeterminedShowsPrePromptBeforeSystemPromptWithSearchInstead`
  - `US_STORE_01_S3_DeniedGoesStraightToManualSearchWithoutAsking`
  - `US_STORE_01_S4_StoreClosingWithin30MinShowsClosingSoon`
  - `US_STORE_01_Edge_ServicesOffShowsHowToEnable`
  - `US_STORE_01_Edge_FarFromStoresShowsNoStoresNearby`
  - `US_STORE_01_Edge_OfflineShowsLastUpdated`

### Implementation for User Story 1

- [ ] T038 [US1] Implement `StoreSearchRules.SortByDistance` with the 50-mile `NoneNearby` rule (`// STORE-FR-001`) in src/HearthCrumb.Core/Rules/StoreSearchRules.cs
- [ ] T039 [P] [US1] Implement `GeolocatorLocationService` in src/HearthCrumb/Infrastructure/Platform/Location/GeolocatorLocationService.cs (`// STORE-FR-002`, NFR-SEC-05). Behavior:
  - Android: check `IsLocationEnabled` first → `ServicesOff`
  - `RequestAccessAsync` only from `RequestPermissionAsync`
  - `GetGeopositionAsync` with a 10 s timeout → null
  - Desktop → `Unsupported`
  - cache `LastKnownPosition`; set `DeniedThisSession`
- [ ] T040 [US1] Register `GeolocatorLocationService` as `ILocationService` when `DataMode=Api` (Mock mode keeps `MockLocationService`) in src/HearthCrumb/App.xaml.cs
- [ ] T041 [US1] Extend `StorePickerModel` in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs:
  - `Mode`/`Permission` states, with the initial mode from `CheckPermissionAsync` per research R2
  - `UseLocation`, `SearchInstead`, `OpenLocationSettings` (via `ILauncherService`, `ms-settings:privacy`)
  - Nearby results via `SortByDistance`, with the offline origin from `LastKnownPosition` (`// STORE-FR-001`, `// STORE-FR-002`)
  - status refresh every 60 s while visible
- [ ] T042 [US1] Add `StorePicker.LocationPrompt` (`.UseLocation`, `.SearchInstead`), `StorePicker.LocationHelp` (`.OpenSettings`), `StorePicker.UseLocationLink`, `StorePicker.ResultsNote`, and `StorePicker.Store.<storeId>.Distance` with x:Uid strings in src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml
- [ ] T043 [US1] Add pre-prompt, location-help, distance ("{0} mi", culture-formatted), and "No stores nearby" strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T044 [US1] Emit `store_search_opened`, `store_prompt_shown`, `store_location_granted`, and `store_location_declined` (stage) via `ITelemetry`, with no coordinates (SC-STORE-001/002), in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T045 [US1] Verify US-STORE-01 S1–S4 and the edge cases in the running app with the Uno App MCP on Desktop, WebAssembly, and Android, per quickstart.md (DevPanel `SetLocation`/`SetNow`; compact and expanded screenshots), for src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml

**Checkpoint**: Location-based listing works where Geolocator exists. Desktop falls back to manual search.

---

## Phase 4: User Story 2 - Choose my Pickup Store (Priority: P1) US-STORE-02

**Goal**: Set a persisted Pickup Store, return to the caller, warn on switch with a non-empty Cart, and block stores not accepting orders.
**Independent Test**: Choose "Elm Street". Restart the app. Elm Street is still selected and the Menu reflects its availability.
**Iteration**: I1 (WI-STORE-02, after US-STORE-03), Feature F-02.

### Tests for User Story 2 ⚠️ write first, must fail

- [ ] T046 [P] [US2] Write `StoreSelectionRules.Check` tests for `Allowed`, `NotAcceptingOrders` (reason propagated), `Inactive`, `RequiresSwitchWarning` (different store, cart > 0), `AlreadySelected`, and first selection with no warning, in tests/HearthCrumb.Core.Tests/Stores/StoreSelectionRulesTests.cs
- [ ] T047 [P] [US2] Write PickupStoreService tests in tests/HearthCrumb.Data.Tests/Stores/PickupStoreServiceTests.cs. Cover:
  - set → persisted → `RestoreAsync` = `Restored` after re-instantiation
  - exactly one `PickupStoreChangedMessage` and one `EntityMessage<PickupStoreSelection>`, published after persist
  - `StoreNotSelectableException` for a not-accepting store
  - deactivated store → `StoreDeactivated` + cleared + message with `NewStoreId = null`
  - Member last-write-wins with a fake `IAccountService`
- [ ] T048 [P] [US2] Write UI tests in tests/HearthCrumb.UITests/Stores/US_STORE_02Tests.cs:
  - `US_STORE_02_S1_OrderFromHereSetsPickupStoreAndReturnsToCaller`
  - `US_STORE_02_S2_SelectionPersistsAcrossRestart`
  - `US_STORE_02_S3_SwitchWithNonEmptyCartWarnsAndRevalidates`
  - `US_STORE_02_S4_NotAcceptingStoreShowsReasonAndPreventsSelection`
  - `US_STORE_02_Edge_DeactivatedStoreAsksToChooseAgainAndKeepsCart`

### Implementation for User Story 2

- [ ] T049 [P] [US2] Implement `StoreSelectionRules.Check` (`// STORE-FR-006`, `// STORE-FR-007`) in src/HearthCrumb.Core/Rules/StoreSelectionRules.cs
- [ ] T050 [US2] Implement `PickupStoreService` (FCR-03) in src/HearthCrumb.Data/Shared/PickupStoreService.cs (`// STORE-FR-005`):
  - `Current`, `GetPickupStoreAsync`, `SetPickupStoreAsync`, `RestoreAsync`
  - persist via `IOfflineCache` key `pickup-store-selection`
  - publish `PickupStoreChangedMessage` + `EntityMessage<PickupStoreSelection>` via `IMessenger`
  - throw `StoreNotSelectableException`
- [ ] T051 [US2] Add Member sync to `PickupStoreService`: push to the `Profile` preferred store via `IAccountService` (specs/006-customer-account) when signed in, and reconcile on sign-in with last-write-wins on `SelectedAt` (NFR-PLAT-03). File: src/HearthCrumb.Data/Shared/PickupStoreService.cs
- [ ] T052 [US2] Call `IPickupStoreService.RestoreAsync` during startup and keep `PickupStoreRestoreResult` for the header in src/HearthCrumb/Presentation/Shell/ShellModel.cs
- [ ] T053 [US2] Add `ChooseStore(Store)` to `StorePickerModel` in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs:
  - flow: `StoreSelectionRules.Check` with the Cart line count from `ICartService` (specs/004-cart) → block / `PendingSwitch` / set → `NavigateBackWithResultAsync(this, data: store)`
  - add `ConfirmSwitch` and `CancelSwitch`
- [ ] T054 [US2] Add `StorePicker.Store.<storeId>.OrderFromHere` (disabled when blocked), `.NotAccepting`, `.Selected`, and the `StorePicker.SwitchWarning` card (`.Confirm`, `.Cancel`) with x:Uid strings in src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml
- [ ] T055 [US2] Bind the global header `StoreChip` (`AutomationId` `Main.StoreChip`) to the Pickup Store name/status, `NeedsAttention` from `StoreDeactivated`, and a `ChooseStore` command calling `NavigateRouteForResultAsync<Store>("StorePicker")`, in src/HearthCrumb/Presentation/Shell/MainModel.cs
- [ ] T056 [US2] Emit `store_selection_completed` (`elapsedMs`, `locationDeclined`, `firstTime`, `via`), `store_selection_blocked`, `store_switch_warned`, and `store_selection_invalidated` (SC-STORE-001/002) in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T057 [US2] Verify US-STORE-02 S1–S4 and the deactivated-store edge case in the running app with the Uno App MCP on Desktop, WebAssembly, and Android, per quickstart.md (choose Elm Street, restart via `uno_app_close`/`uno_app_start`, switch with a Cart, queen-anne blocked), for src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml

**Checkpoint**: The walking skeleton (with US3) can set and persist a Pickup Store that Menu (002) and Cart (004) consume.

---

## Phase 5: User Story 3 - Find a store without sharing location (Priority: P1) US-STORE-03

**Goal**: Search by city, ZIP, or store name with no location, with an alphabetical fallback and "See all stores".
**Independent Test**: With location denied, search "98101". Stores near that ZIP are listed by distance from it.
**Iteration**: I1 (WI-STORE-03, first: walking skeleton), Feature F-02.

### Tests for User Story 3 ⚠️ write first, must fail

- [ ] T058 [P] [US3] Write search rule tests in tests/HearthCrumb.Core.Tests/Stores/StoreSearchRulesSearchTests.cs. Cover:
  - `Merge` with an origin → distance sort, `PlaceMatches`
  - name matches → prefix before contains, then name
  - no matches → `NoMatches` + all 12 alphabetical
  - origin > 50 mi → `NoneNearby`
  - `MatchLocally` on name/city/postal code, case-insensitive
  - `All` returns every active store alphabetically
- [ ] T059 [P] [US3] Write `MockStoreService.SearchAsync` tests in tests/HearthCrumb.Data.Tests/Stores/MockStoreServiceSearchTests.cs. Cover:
  - "98101" → elm-street first; "Ballard" → ballard first
  - "zzzz" → `NoMatches`; "99201" → `NoneNearby`
  - offline → local match
- [ ] T060 [P] [US3] Write contract tests in tests/HearthCrumb.Data.Tests/Stores/StoresContractTests.cs. Using a stub `HttpMessageHandler`, check that `ApiStoreService` maps the `/stores`, `/stores/{storeId}`, and `/stores/search` sample payloads (validated against specs/003-stores/contracts/stores-api.yaml) and never sends coordinates
- [ ] T061 [P] [US3] Write UI tests in tests/HearthCrumb.UITests/Stores/US_STORE_03Tests.cs:
  - `US_STORE_03_S1_ZipSearchListsStoresByDistanceFromPlace`
  - `US_STORE_03_S1_NameSearchListsNameMatchFirst`
  - `US_STORE_03_S2_NoMatchesListsAllAlphabeticallyWithNote`
  - `US_STORE_03_S3_SeeAllStoresListsEveryStore`

### Implementation for User Story 3

- [ ] T062 [US3] Implement `StoreSearchRules.Merge`, `MatchLocally`, and `All` (`// STORE-FR-003`) in src/HearthCrumb.Core/Rules/StoreSearchRules.cs
- [ ] T063 [US3] Implement `MockStoreService.SearchAsync`: resolve via places.json, name matches, `Merge`, and offline `MatchLocally`. File: src/HearthCrumb.Data/Mock/MockStoreService.cs
- [ ] T064 [P] [US3] Implement `ApiStoreService` in src/HearthCrumb.Data/Api/ApiStoreService.cs (`// STORE-FR-003`, `// STORE-FR-011`):
  - Kiota client for `listStores`, `getStore`, `searchStores`
  - cache-first catalog via `IOfflineCache`
  - search falls back to `MatchLocally` when offline
- [ ] T065 [US3] Add `Query` state and `Search`/`SeeAllStores` commands to `StorePickerModel`. `ManualSearch` mode focuses the search box when permission is `Denied`/`Unsupported`. File: src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T066 [US3] Add `StorePicker.SearchBox` (Enter = Search, `CommandExtensions`), `StorePicker.SearchButton`, `StorePicker.SeeAll`, and `ResultsNote` texts ("Showing stores near {0}", "No stores near {0}") with x:Uid strings in src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml
- [ ] T067 [US3] Emit `store_search_submitted` (`queryKind`, `outcome`; never the query text) and `store_list_expanded` in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T068 [US3] Verify US-STORE-03 S1–S3 in the running app with the Uno App MCP on Desktop, WebAssembly, and Android, per quickstart.md (`SetLocation(Denied)`, search 98101/Ballard/zzzz, See all; compact and expanded screenshots), for src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml

**Checkpoint**: Every customer can find and list stores without location (SC-STORE-002 path).

---

## Phase 6: User Story 4 - View store details and hours (Priority: P2) US-STORE-04

**Goal**: Show full details, 7-day hours with today highlighted, Special Hours within 14 days above regular hours, and directions/call handoff.
**Independent Test**: Open a store with a holiday closure next week. Weekly hours, the Special Hours notice, and a working "Directions" link are shown.
**Iteration**: I5 (WI-STORE-04), Feature F-02.

### Tests for User Story 4 ⚠️ write first, must fail

- [ ] T069 [P] [US4] Write `GetWeek`/`GetUpcomingSpecialHours` tests in tests/HearthCrumb.Core.Tests/Stores/StoreWeekRulesTests.cs. Cover:
  - 7 rows starting today (store-local), with `IsToday` on the first row
  - Special Hours at day 13 included and at day 14 excluded
  - a special row overrides that weekday
  - spans-midnight display
- [ ] T070 [P] [US4] Write `StoreLinkRules` tests in tests/HearthCrumb.Core.Tests/Stores/StoreLinkRulesTests.cs:
  - `geo:` for Android, `maps.apple.com` for iOS, Google Maps search URL for Desktop/Web
  - address URL-encoding
  - `tel:` E.164
- [ ] T071 [P] [US4] Write UI tests in tests/HearthCrumb.UITests/Stores/US_STORE_04Tests.cs:
  - `US_STORE_04_S1_DetailsShowAddressPhoneWeekHoursTodayAmenitiesPhoto`
  - `US_STORE_04_S2_SpecialHoursWithin14DaysShownAboveRegularHours`
  - `US_STORE_04_S3_DirectionsOpensMapsWithStoreAddress` (asserts `DevPanel.LastLaunchedUri`)
  - `US_STORE_04_S4_PhoneOffersCallOrCopy`

### Implementation for User Story 4

- [ ] T072 [P] [US4] Implement `StoreLinkRules.DirectionsUri` and `CallUri` (`// STORE-FR-009`) in src/HearthCrumb.Core/Rules/StoreLinkRules.cs
- [ ] T073 [P] [US4] Implement `LauncherService : ILauncherService` in src/HearthCrumb/Infrastructure/Platform/Launcher/LauncherService.cs:
  - `Launcher.LaunchUriAsync` on Android/iOS/WASM
  - Desktop fallback `Process.Start` with `UseShellExecute`
  - `CanCall`: Android telephony feature; iOS can-open `tel:`; false on Desktop/WASM
  - clipboard via `DataPackage`
- [ ] T074 [US4] Add `RecordingLauncherService` (Mock mode decorator) that records into `IMockControl.LastLaunchedUri` before delegating, registered in Mock mode, in src/HearthCrumb/Infrastructure/Platform/Launcher/RecordingLauncherService.cs
- [ ] T075 [US4] Implement `StoreDetailModel` in src/HearthCrumb/Presentation/Stores/StoreDetailModel.cs:
  - constructor receives `Store`
  - feeds `Store`, `Status` (60 s), `Week`, `UpcomingSpecialHours`
  - `Directions` and `Call`: build the URI synchronously and call the launcher with no prior await (research R7, WASM)
  - `CopyPhone`; `OrderFromHere` → `NavigateBackWithResultAsync(store)`
  - `// STORE-FR-008`, `// STORE-FR-009`
- [ ] T076 [US4] Build `StoreDetailPage` in src/HearthCrumb/Presentation/Stores/StoreDetailPage.xaml:
  - AutomationIds `StoreDetail.Name`, `.Photo`, `.Status`, `.Address`, `.Directions`, `.Phone`, `.CopyPhone`, `.PhoneCopied`, `.SpecialHours` (+ `.<yyyy-MM-dd>`) above `.Hours` (+ `.<day>`, Today label), `.Amenity.<key>`, `.OrderFromHere`, `.NotAccepting`, `.Error`, `.Retry`, all with x:Uid strings
  - responsive 2-column layout at Expanded via the `Responsive` extension
- [ ] T077 [US4] Register `DataViewMap<StoreDetailPage, StoreDetailModel, Store>` and the nested `RouteMap("StoreDetail")` in src/HearthCrumb/Presentation/Stores/StoresRoutes.cs
- [ ] T078 [US4] Add the `OpenDetails(Store)` command (`NavigateDataForResultAsync<Store, Store>`; a returned Store goes to `ChooseStore`) and the `StorePicker.Store.<storeId>.Details` button in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T079 [US4] Add StoreDetail strings and emit `store_detail_viewed`, `store_directions_opened`, `store_call_started`, and `store_phone_copied` in src/HearthCrumb/Presentation/Stores/StoreDetailModel.cs
- [ ] T080 [US4] Verify US-STORE-04 S1–S4 in the running app with the Uno App MCP on Desktop, WebAssembly, and Android, per quickstart.md (`SetNow(2026-12-18T09:00-08:00)`, pike-place details, Directions/LastLaunchedUri, call vs copy), and confirm the Launcher/clipboard behaviors marked "to confirm" in research R7, for src/HearthCrumb/Presentation/Stores/StoreDetailPage.xaml

**Checkpoint**: Details and hours are correct in store-local time. Handoffs work per platform.

---

## Phase 7: User Story 5 - Browse stores on a map (Priority: P2) US-STORE-05

**Goal**: Map view with store markers and a summary card, side by side with the list on wide windows, and an accessible list equivalent.
**Independent Test**: Switch to map view. All stores appear as markers, and selecting one shows its summary with "Order from here".
**Iteration**: PD-09 spike in I5, story in I7 (WI-STORE-05), Feature F-02.

### Spike (I5, gates the rest of this phase)

- [ ] T081 [US5] Run the PD-09 map spike (2-day time-box): prototype Mapsui (`Mapsui.Uno.WinUI`), with WebView2 + Leaflet as runner-up, against the 7 exit criteria in research R6 on Desktop, WebAssembly, Android, and iOS. Record go/no-go, the package id/version, the tile provider and terms, WASM size delta, and FCRs in specs/003-stores/spike-map.md

### Tests for User Story 5 ⚠️ write first, must fail

- [ ] T082 [P] [US5] Write `StoreSearchRules.MapViewport` tests in tests/HearthCrumb.Core.Tests/Stores/StoreMapViewportTests.cs:
  - centered on the device position when present, else on the search origin, else bounds of all stores
  - padding included; a single store gets a minimum zoom span
- [ ] T083 [P] [US5] Write UI tests in tests/HearthCrumb.UITests/Stores/US_STORE_05Tests.cs:
  - `US_STORE_05_S1_MapViewShowsMarkersCenteredOnUserOrSearchArea`
  - `US_STORE_05_S2_SelectingMarkerShowsSummaryWithOrderAndDetails` (via `StorePicker.Store.<id>.ShowOnMap`)
  - `US_STORE_05_S3_WideWindowShowsListAndMapSideBySide`
  - `US_STORE_05_S4_ScreenReaderHasEquivalentAccessibleList`

### Implementation for User Story 5

- [ ] T084 [US5] Add the map package version chosen in specs/003-stores/spike-map.md to Directory.Packages.props and reference it from src/HearthCrumb/HearthCrumb.csproj
- [ ] T085 [P] [US5] Implement `StoreSearchRules.MapViewport` (`// STORE-FR-010`) in src/HearthCrumb.Core/Rules/StoreSearchRules.cs
- [ ] T086 [US5] Implement the `StoreMap` wrapper control in src/HearthCrumb/Presentation/Stores/StoreMap.xaml:
  - DPs `Stores`, `Center`, `SelectedStoreId` (two-way), `StoreSelectedCommand`
  - Mapsui types stay internal; marker colors from theme resources
  - `AutomationProperties.Name` "Map of stores. The store list has the same information."
- [ ] T087 [US5] Add `View` (List/Map), `SelectedMapStoreId`, `ShowOnMap(Store)`, and map summary commands that reuse `ChooseStore`/`OpenDetails` to `StorePickerModel` in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T088 [US5] Update `StorePickerPage` in src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml:
  - add `StorePicker.ViewToggle` (`.List`/`.Map`, Toolkit segmented style), `StorePicker.Map`, `StorePicker.MapSummary` (`.Name`, `.Status`, `.Distance`, `.OrderFromHere`, `.Details`, `.Close`), and `StorePicker.Store.<storeId>.ShowOnMap`
  - Expanded ≥ 1024: list + map side by side via the `Responsive` extension, toggle hidden
  - the list stays in tab order
- [ ] T089 [US5] Add map strings and emit `store_map_opened` (layout) and `store_marker_selected` in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs
- [ ] T090 [US5] Verify US-STORE-05 S1–S4 in the running app with the Uno App MCP on Desktop, WebAssembly, and Android, per quickstart.md (toggle to map, ShowOnMap → summary, ≥ 1024 side by side, keyboard-only selection via the list; compact map and expanded screenshots), for src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml

**Checkpoint**: All five stories work independently on every verified target.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T091 [P] Accessibility pass (NFR-A11Y-01..05) on src/HearthCrumb/Presentation/Stores/StorePickerPage.xaml, StoreDetailPage.xaml, and Controls/StoreChip.xaml. Check:
  - every interactive element has an AutomationId and a Name
  - keyboard order
  - text at 200% without truncating status, distance, or hours
  - light/dark contrast
  - status never conveyed by color alone
- [ ] T092 [P] Performance check (NFR-PERF-02) in src/HearthCrumb/Presentation/Stores/StorePickerModel.cs. Confirm:
  - the list is virtualized
  - the cached catalog renders ≤ 300 ms
  - the 60 s status timer runs only while the page is visible
- [ ] T093 [P] Confirm that every rule method enforcing STORE-FR-001..011 carries its `// STORE-FR-xxx` comment, and that no hex colors or font sizes appear in src/HearthCrumb/Presentation/Stores/
- [ ] T094 Run the full specs/003-stores/quickstart.md validation and `node sdlc/02-planning/scripts/validate-plan.mjs --spec 003-stores --check`. Record results for Layer 5 in specs/003-stores/quickstart.md

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: needs Foundation F001–F038. T006–T008 need FCR-01/04 approval.
- **Foundational (Phase 2)**: needs Setup. Blocks every story.
- **Stories (Phases 3–7)**: each needs Phase 2. All of them edit `StorePickerModel.cs`/`StorePickerPage.xaml`, so story phases run sequentially in the backlog order: **US3 → US2 → US1 → US4 → US5**.
- **Polish (Phase 8)**: after the stories in the current release slice.

### Story dependencies

| Story | Depends on | Cross-spec |
|---|---|---|
| US-STORE-03 (I1) | Phase 2 | none |
| US-STORE-02 (I1) | Phase 2 (US3 recommended first for search) | S3 needs `ICartService` (004 US-CART-01, I1) to show the warning, and 004 US-CART-04 (I2) to complete revalidation. Member sync (S2) needs 006 US-ACCT-02 (I3) and the Profile preferred store (US-ACCT-04, I6) |
| US-STORE-01 (I2) | Phase 2. Reuses US2 selection when present | none |
| US-STORE-04 (I5) | Phase 2. "Order from here" on details reuses US2 `ChooseStore` | none |
| US-STORE-05 (I7) | T081 spike (I5) go decision. Reuses US2 `ChooseStore` and US4 `OpenDetails` | none |

### Within each story

Tests (fail) → Core rules → Data services → platform seams → Model → XAML → strings/telemetry → Uno App MCP verification.

## Parallel Examples

```text
# Phase 2: models and seeds together
T009 Store.cs · T010 OpeningHours.cs · T011 StoreStatus.cs · T012 StoreSearch.cs · T013 PickupStoreSelection.cs · T014 LocationPermission.cs · T021 stores.json · T022 places.json

# US-STORE-03: all tests together, then the API service alongside the rules
T058 StoreSearchRulesSearchTests · T059 MockStoreServiceSearchTests · T060 StoresContractTests · T061 US_STORE_03Tests
T064 ApiStoreService (parallel with T062 → T063)

# US-STORE-02
T046 StoreSelectionRulesTests · T047 PickupStoreServiceTests · T048 US_STORE_02Tests, then T049 StoreSelectionRules

# US-STORE-01
T034 · T035 · T036 · T037 together, then T039 GeolocatorLocationService alongside T038

# US-STORE-04
T069 · T070 · T071 together, then T072 StoreLinkRules alongside T073 LauncherService
```

## Implementation Strategy

### Walking skeleton (I1): MVP

1. Phases 1–2 (Setup + Foundational): StorePicker lists all stores with correct status.
2. **US-STORE-03** (Phase 5): manual search by city, ZIP, or name.
3. **US-STORE-02** (Phase 4): choose and persist the Pickup Store, with the switch warning and the blocked store. **Stop and validate**: Menu (002 US-MENU-01) can now read the Pickup Store. This unblocks WI-MENU-01 and the rest of the I1 loop.

### Incremental delivery

| Iteration | Release | Add | Gate |
|---|---|---|---|
| I1 | R1 | US-STORE-03, US-STORE-02 | Uno App MCP on Desktop, WASM, Android (PD-06); human demo (PD-07) |
| I2 | R1 | US-STORE-01 (location) | Same. Pre-prompt observed on WASM and Android |
| I4 | R1 | Hardening: iOS, Windows, Linux, a11y audit | WI-R1-HARDEN |
| I5 | R2 | US-STORE-04 + **PD-09 spike (T081)** | spike-map.md go/no-go |
| I7 | R2 | US-STORE-05 (map) | Map verified on all 3 per-iteration targets |

If the spike returns no-go for every option, US-STORE-05 goes back to Layer 1 as a change proposal.
US-STORE-01..04 are unaffected.

## Notes

- `[P]` = different files with no pending dependency. Story phases share `StorePickerModel.cs`/`StorePickerPage.xaml`, so they serialize.
- Write only within the foundation folders listed in plan.md. Foundation files touched (MockControl, DevPanel, ShellModel, MainModel, App.xaml.cs, ServiceCollectionExtensions) are extended, not redefined.
- Commit after each task or logical group. Stop at each checkpoint to validate the story independently.

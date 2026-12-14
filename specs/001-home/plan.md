# Implementation Plan: Home & Discovery

**Branch**: `001-home` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/001-home/spec.md`
**Builds on**: [Foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding; nothing it defines is redefined here) · [Foundation tasks F001–F038](../../sdlc/02-planning/foundation/tasks.md)
**Feature**: F-03 Home ([feature map](../../sdlc/02-planning/feature-map.md)) · **Route owned**: `Home`

## Summary

Home is the first screen in the `Home` region of the responsive shell. It composes five
independently loading sections (HOME-FR-010) on one MVUX `HomeModel`: Pickup Store card with
"Start order" (US-HOME-02), featured items (US-HOME-01), last order with "Order again"
(US-HOME-03), Announcements (US-HOME-04), and greeting + Loyalty Points (US-HOME-05). Each
section is its own feed rendered by its own `FeedView`, so one slow or failing section never
blocks another. Home owns only content (`FeaturedPlacement`, `Announcement`, API `/content/*`,
`IContentService`). Everything else (store, menu, availability, orders, account) is consumed
from the owning specs. Pure selection logic lives in four Core rule classes with exhaustive unit
tests; screens are built with Toolkit `CardContentControl`, `ItemsRepeater` and the
`Responsive` markup extension. A Pickup Store change refreshes Home through
`EntityMessage<PickupStoreSelection>` (foundation change propagation).

### Story → feature → iteration

| Story | Priority | Feature | Work item | Release / Iteration | Depends on |
|---|---|---|---|---|---|
| US-HOME-01 See what's fresh today | P1 | F-03 | WI-HOME-01 | R1 / I3 | WI-MENU-04 (002), WI-STORE-02 (003) |
| US-HOME-02 Start an order in one step | P1 | F-03 | WI-HOME-02 | R1 / I3 | WI-HOME-01, US-STORE-02 StorePicker (003) |
| US-HOME-03 Reorder my usual from Home | P2 | F-03 | WI-HOME-03 | R2 / I5 | WI-ORDER-05 Reorder (005), US-ACCT-02 (006) |
| US-HOME-04 Bakery announcements | P3 | F-03 | WI-HOME-04 | R3 / I9 | WI-HOME-01 |
| US-HOME-05 Greeting and rewards snapshot | P3 | F-03 | WI-HOME-05 | R3 / I9 | WI-ACCT-08 Loyalty (006) |

Sections for stories not yet released are hidden by feature flags (`Features:HomeReorder`,
`Features:HomeAnnouncements`, `Features:HomeRewards`) per the spec assumption that greeting and
loyalty stay hidden until their dependencies ship.

## Technical Context

Inherited unchanged from the [foundation plan](../../sdlc/02-planning/foundation/plan.md#technical-context):
.NET 10 / C# 14, Uno Platform 7 `Uno.Sdk`, MVUX, Navigation Extensions, Material + Toolkit,
NUnit + Uno.UITest, TFMs `net10.0-android; net10.0-ios; net10.0-browserwasm; net10.0-desktop`.

Feature-specific deltas:

**New dependencies**: none (all constructs come from existing `UnoFeatures`: MVUX, Toolkit, Navigation, Storage).
**Storage**: `IOfflineCache` keys `home.featured.<storeId|chain>`, `home.announcements.<storeId|chain>`, `home.dismissed-announcements` (per device, HOME-FR-008/011).
**Refresh cadence**: store summary re-evaluated every 5 min and on Pickup Store change (spec assumption); featured re-evaluated on availability change from `IAvailabilityService` (≤ 60 s, 002); content refetched on pull-to-refresh / FeedView retry and on app resume.
**Performance goals**: SC-HOME-001: featured content ≤ 3 s after launch for 90% of sessions; measured by `home_content_shown`. Featured list ≤ 8 items, images decoded at card size.
**Constraints**: guest-first (no sign-in for US-HOME-01/02/04, Web deep link `/Main/Home`); offline shows cache + "last updated" (D-09); no personal data in telemetry (first name never logged).
**Scale/Scope**: 1 route, 1 page, 1 model, 4 rule classes, 1 service (2 impls), 2 API paths.

### Cross-spec dependencies (consumed, not defined here)

Member names are the needs Home places on the owner; the owning spec's `data-model.md` and
interface define the final signatures.

| Need | Owner | Used by |
|---|---|---|
| `IPickupStoreService`: current `PickupStoreSelection`, `EntityMessage<PickupStoreSelection>` on change | 003 | all sections |
| `IStoreService`: `Store` by id (name, time zone, accepting-orders flag + reason, ASAP estimate); `StoreHoursRules` (is open at, next opening) | 003 | US-HOME-02 |
| Routes `StorePicker` (`ResultDataViewMap` → `Store`), `StoreDetail` (`Store`) | 003 | US-HOME-02, US-HOME-04 |
| `IMenuService`: menu items for a store (with price) and chain-wide (no store), `MenuItem` by id, top `Category` list | 002 | US-HOME-01, US-HOME-04 |
| `IAvailabilityService`: per-store `Availability` + change stream | 002 | US-HOME-01 |
| Routes `ItemDetail` (`DataViewMap` `MenuItem`), `Menu` (optional `Category`) | 002 | US-HOME-01/02/04 |
| `IOrderService`: Member's most recent `Order`; Reorder → `CartRevalidationResult` (004 type) | 005 | US-HOME-03 |
| Route `Cart` | 004 | US-HOME-03 |
| `IAuthService` current Member + sign-in change; `IAccountService` `Profile` first name; `ILoyaltyService` `LoyaltyAccount`; `LoyaltyRules` next tier (D-10) | 006 | US-HOME-03, US-HOME-05 |
| Routes `SignIn`, `Rewards` | 006 | US-HOME-05 |
| Scheduled pickup at checkout for a closed store (US-HOME-02 S4) | 005 (US-ORDER-03, R2/I5) | US-HOME-02 |

## Constitution Check

*GATE: passed before Phase 0 research; re-checked after Phase 1 design.*

| Principle | Gate for this feature | Status |
|---|---|---|
| I. Spec Before Code | Every rule method carries `// HOME-FR-NNN`; every test named `US_HOME_NN_Sn_*`; telemetry events cite SC-HOME-00N | ✅ PASS |
| II. One Codebase | No platform code; URL announcement links use the foundation `ILauncherService` seam; verified on Desktop, WebAssembly, Android | ✅ PASS |
| III. Design System | `CardContentControl` Material styles, `FilledButtonStyle`, typography resources; `Responsive` extension for Compact/Medium/Expanded; no hex colors or font sizes | ✅ PASS |
| IV. Grounded, Verified | Choices grounded in Uno docs MCP (see [research.md](research.md)); one Uno App MCP verification task per story | ✅ PASS |
| V. Scenarios → Tests | All 19 acceptance scenarios map to UI tests in `tests/HearthCrumb.UITests/Home/`; rule and service unit tests written first | ✅ PASS |
| VI. Accessible | Availability and store status as text + icon (NFR-A11Y-04); 44×44 dismiss/store targets; `AutomationProperties.Name` on every card; logical keyboard order | ✅ PASS |
| VII. Observable | `home_content_shown` (SC-HOME-001), `home_order_started`/`home_featured_selected` (SC-HOME-002), `home_reorder_completed` (SC-HOME-003), `home_store_status_shown` (SC-HOME-004); no PII | ✅ PASS |
| VIII. Simplicity | One page, one model, paved-road MVUX + Toolkit; no new packages or patterns | ✅ PASS |

## Project Structure

### Documentation (this feature)

```text
specs/001-home/
├── plan.md              # this file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── home-api.yaml    # OpenAPI 3.1 fragment: /content/featured, /content/announcements
│   └── ui-contract.md   # Home route, AutomationIds, telemetry
└── tasks.md             # Phase 2
```

### Source Code (files this feature adds or edits; all inside foundation folders)

```text
src/
├── HearthCrumb/
│   ├── appsettings.json / appsettings.development.json      # edit: Features:Home* flags
│   ├── Presentation/Home/
│   │   ├── HomeRoutes.cs          # edit stub (F024): RegisterHomeRoutes
│   │   ├── HomeOptions.cs         # feature flags bound from configuration
│   │   ├── HomeModel.cs           # MVUX partial record: 5 section feeds + commands
│   │   ├── HomePage.xaml(.cs)     # FeedView per section, responsive layout
│   ├── Strings/en/Resources.resw  # edit: Home.* x:Uid strings
│   ├── Core/
│   │   ├── Models/
│   │   │   ├── FeaturedPlacement.cs
│   │   │   ├── Announcement.cs        # + AnnouncementLink, AnnouncementLinkType
│   │   │   ├── CachedContent.cs       # until FCR-01 lands
│   │   │   ├── HomeFeaturedItem.cs
│   │   │   ├── HomeStoreSummary.cs    # + StartOrderMode
│   │   │   ├── LastOrderSummary.cs
│   │   │   └── HomeGreeting.cs        # + TimeOfDay
│   │   ├── Rules/
│   │   │   ├── FeaturedRules.cs
│   │   │   ├── HomeStoreRules.cs
│   │   │   ├── LastOrderSummaryRules.cs
│   │   │   ├── AnnouncementRules.cs
│   │   │   └── GreetingRules.cs
│   │   ├── Services/IContentService.cs   # fill signatures (F013 stub)
│   │   └── Telemetry/TelemetryEvents.cs  # edit: Home constants
│   └── Data/
│       ├── Mock/MockContentService.cs
│       ├── Mock/Seed/content.json
│       ├── Api/ApiContentService.cs
│       ├── Api/openapi.yaml              # edit: append home-api.yaml
│       └── ServiceCollectionExtensions.cs # edit: register IContentService
tests/
├── HearthCrumb.Core.Tests/Home/      # FeaturedRulesTests, HomeStoreRulesTests, LastOrderSummaryRulesTests,
│                                     #   AnnouncementRulesTests, GreetingRulesTests
├── HearthCrumb.Data.Tests/Home/      # MockContentServiceTests, AnnouncementDismissalTests, ContentContractTests
└── HearthCrumb.UITests/Home/         # HomeUiTestBase, US_HOME_01Tests … US_HOME_05Tests, HomeEdgeCaseTests
```

**Structure decision**: foundation three-project layout, unchanged. Home adds no shared control;
it reuses `StoreChip`, `PriceText`, `AvailabilityChip`, `OfflineBanner`, `EmptyState`,
`ErrorState` and the shared FeedView templates (F027, F028).

## Foundation change requests

| ID | Request | Why | Fallback if declined |
|---|---|---|---|
| FCR-01 | Add a cache-through helper to `IOfflineCache`: `GetOrFetchAsync<T>(key, fetch, ct)` returning `Cached<T>(Value, LastUpdated, IsFromCache)` | Every feature with offline read (D-09) needs the same "fetch, store, fall back with timestamp" logic | Home keeps `CachedContent<T>` in `Core/Models` and does it inside `IContentService` impls |
| FCR-02 | Record app launch time once (e.g., `ShellModel` stamps `ITelemetry.LaunchedAt`) | SC-HOME-001 and NFR-PERF-01 need "time since launch"; `Process.StartTime` is unavailable on WebAssembly | Home measures from `HomeModel` construction (under-reports) |
| FCR-03 | Extend `IMockControl` with `FailNextRequest(string service)`, `SetLatency(string service, TimeSpan)`, `ResetDeviceState()` (clears Pickup Store, dismissals, cache), each exposed on DevPanel | HOME-FR-010 (independent sections) and per-device dismissal scenarios cannot be reproduced deterministically otherwise | UI tests for those scenarios run against a debug-only `MockContentService` switch |

## Complexity Tracking

No violations. No entries required.

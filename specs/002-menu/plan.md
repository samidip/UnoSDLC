# Implementation Plan: Menu & Product Catalog

**Branch**: `002-menu` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/002-menu/spec.md`
**Builds on**: [Foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding: structure, naming,
services, data mode, navigation, breakpoints, UI states, testing) · [Constitution](../../.specify/memory/constitution.md)
**Features**: F-04 Menu Browse & Search, F-05 Item Detail & Customize, F-12 Favorites (toggle only) — see [feature map](../../sdlc/02-planning/feature-map.md)

## Summary

Customers browse the Pickup Store's menu by Category, open an item to read allergen-safe details,
configure Option Groups and quantity with a live total, see per-store Availability refreshed within
60 s, search, filter by Dietary Tags / excluded Allergens, and toggle Favorites. Technically: two
routes (`Menu`, `ItemDetail`) built with MVUX feeds over `IMenuService` + `IAvailabilityService`
(owned here), pure rule classes in `src/HearthCrumb/Core/Rules` (catalog, pricing, selection,
availability, filter) with exhaustive unit tests, deterministic mock services seeded with 61 items,
and a `CartLine` hand-off to 004. Research decisions: [research.md](research.md).

### Story → feature → iteration ([backlog](../../sdlc/02-planning/backlog.md))

| Story | Title | Priority | Feature | Release / Iter | Depends on |
|---|---|---|---|---|---|
| US-MENU-01 | Browse the menu by category | P1 | F-04 | R1 / I1 | WI-STORE-02 (003) |
| US-MENU-02 | View item details and allergens | P1 | F-05 | R1 / I1 | US-MENU-01 |
| US-MENU-03 | Choose options and see the price update | P1 | F-05 | R1 / I2 | US-MENU-02; feeds US-CART-01 |
| US-MENU-04 | See what's available at my store right now | P1 | F-04 | R1 / I2 | US-MENU-01; US-ORDER-03 (I5) for full scheduled flow |
| US-MENU-05 | Search the menu | P2 | F-04 | R2 / I6 | US-MENU-01 |
| US-MENU-06 | Filter by dietary needs | P2 | F-04 | R2 / I6 | US-ACCT-04 (006) for S4 |
| US-MENU-07 | Mark an item as a favorite | P3→R2 (PD-01) | F-12 | R2 / I6 | US-ACCT-02 (006) |

## Technical Context

Inherits everything in the foundation plan (C# 14 / .NET 10, Uno 7 single project, MVUX, Navigation
Extensions, Material + Toolkit, NUnit + Uno.UITest, 4 TFMs). Feature-specific deltas only:

**New dependencies**: none. Uses Toolkit `ChipGroup`, `DrawerFlyoutPresenter`, `Responsive` (already in `Toolkit` feature).
**Storage**: `IOfflineCache` keys `menu:{storeId|catalog}`, `availability:{storeId}` (MENU-FR-017, D-09).
**Performance goals**: Menu list ≥ 100 items scrolls smoothly (SC-MENU-003) via virtualized `ListView`;
ItemDetail opens < 300 ms from cached menu (NFR-PERF-02); availability staleness ≤ 60 s (30 s poll).
**Constraints**: Allergen info text-labelled + disclaimer in first viewport (NFR-A11Y-04, NFR-COMP-02,
SC-MENU-001); quantity ≤ 24 (D-06); per-store price & availability (D-05).
**Scale/Scope**: 2 routes, 7 categories, 61 seed items, 5 rule classes, 2 services, 16 telemetry events.

## Constitution Check

*Re-checked after Phase 1 design: all gates pass.*

| Principle | Feature-specific evidence | Status |
|---|---|---|
| I. Spec Before Code | Every task, rule method (`// MENU-FR-NNN`), AutomationId table row and telemetry event traces to US-MENU-01..07 / MENU-FR-001..017 / SC-MENU-001..005 | ✅ PASS |
| II. One Codebase | No platform-specific code; responsive layout via `{utu:Responsive}`; each story verified on Desktop, WebAssembly, Android (PD-06) | ✅ PASS |
| III. Design System | Material chip/list/button styles and `AvailabilityChip`, `AllergenList`, `PriceText`, `EmptyState` shared controls; no hex colors or font sizes in Menu pages | ✅ PASS |
| IV. Grounded, Verified | Choices grounded in Uno docs U1–U8 ([research.md](research.md)); one Uno App MCP verification task per story ([quickstart.md](quickstart.md)) | ✅ PASS |
| V. Scenarios → Tests | 27 acceptance scenarios → 27+ UI tests `US_MENU_0n_Sn_*`; rule classes unit-tested; mock service tests; tests written first | ✅ PASS |
| VI. Accessible | Allergens/Dietary Tags/Availability always text; logical reading order defined in [ui-contract](contracts/ui-contract.md); 44×44 chips; keyboard search + list nav | ✅ PASS |
| VII. Observable | P1 success signals: `menu_allergens_viewed` (SC-MENU-001), `menu_item_add_blocked`/`menu_availability_refreshed` (SC-MENU-002), `menu_list_scrolled` (SC-MENU-003); no personal data | ✅ PASS |
| VIII. Simplicity | Client-side filter/search rules, MVUX feed cancellation as debounce, no new packages, no image library | ✅ PASS |

## Project Structure

### Documentation (this feature)

```text
specs/002-menu/
├── spec.md              # Layer 1 (read-only here)
├── plan.md              # this file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── menu-api.yaml    # OpenAPI 3.1 fragment (/menu, /stores/{storeId}/menu, /stores/{storeId}/availability, /menu/search)
│   └── ui-contract.md   # routes, states, AutomationIds, telemetry
└── tasks.md             # Phase 2
```

### Source code added by this feature (inside foundation folders only)

```text
src/HearthCrumb/Core/
├── Models/        Category.cs, MenuItem.cs, OptionGroup.cs (OptionGroup + Option), Allergen.cs, DietaryTag.cs,
│                  Availability.cs, StoreAvailability.cs, StoreMenu.cs, MenuFilter.cs, OptionSelection.cs, AddDecision.cs
├── Rules/         MenuCatalogRules.cs, PricingRules.Menu.cs, ItemSelectionRules.cs, AvailabilityRules.cs, MenuFilterRules.cs
├── Services/      IMenuService.cs, IAvailabilityService.cs        (fill foundation stubs, F013)
└── Telemetry/     TelemetryEvents.Menu.cs
src/HearthCrumb/Data/
├── Mock/          MockMenuService.cs, MockAvailabilityService.cs, Scenarios/MenuScenarios.cs
│   └── Seed/      menu.json, availability.json
├── Api/           ApiMenuService.cs, ApiAvailabilityService.cs (+ paths merged into openapi.yaml)
└── ServiceCollectionExtensions.cs   (register Menu services)
src/HearthCrumb/
├── Presentation/Menu/  MenuRoutes.cs, MenuPage.xaml(.cs), MenuModel.cs, ItemDetailPage.xaml(.cs), ItemDetailModel.cs,
│                       MenuItemCard.cs, ItemDetailArgs.cs, MenuSession.cs, MenuFilterPanel.xaml(.cs)
├── Assets/Menu/        placeholder.png + 7 category images (mock photos)
└── Strings/en/Resources.resw   (Menu.* / ItemDetail.* / Allergen.* / DietaryTag.* keys)
tests/
├── HearthCrumb.Core.Tests/Menu/   MenuCatalogRulesTests.cs, PricingRulesMenuTests.cs, ItemSelectionRulesTests.cs,
│                                  AvailabilityRulesTests.cs, MenuFilterRulesTests.cs, MenuSeedValidationTests.cs
├── HearthCrumb.Data.Tests/Menu/   MockMenuServiceTests.cs, MockAvailabilityServiceTests.cs, MenuApiContractTests.cs
└── HearthCrumb.UITests/Menu/      MenuTestHelpers.cs, US_MENU_01Tests.cs … US_MENU_07Tests.cs
```

**Structure decision**: Foundation three-project layout unchanged. Menu rules in Core; Mock/Api services
in Data; pages and models in `Presentation/Menu`. Shared controls (`AvailabilityChip`, `AllergenList`,
`PriceText`) are foundation-owned placeholders (F027/F023 area); this feature fills `AvailabilityChip` and
`AllergenList` content (they are Menu-domain) and other specs consume them.

## Cross-spec dependencies

| Need | From | Contract assumed |
|---|---|---|
| Current Pickup Store + change notification | 003 `IPickupStoreService` | current `Store?` and `EntityMessage<PickupStoreSelection>` on change (IC-01); Menu, ItemDetail refresh price/availability in place |
| Add / edit line | 004 `ICartService`, `CartLine` | `AddLineAsync(CartLine, ct)`; `CartLine` carries `MenuItemId, StoreId, Options (OptionSelection list), Quantity, UnitPrice, Note`; edit returns `CartLine` via navigation result; `PricingRules` is a `static partial class` shared with 004; 004 reuses `ItemSelectionRules.MaxQuantityPerLine` |
| Current Pickup Time; request scheduled pickup ≥ t | 004/005 (`PickupTime` from 005) | Cart exposes the requested `PickupTime`; a call to set Scheduled with an earliest bound. Until US-ORDER-03 (I5) ships, ASAP adds of AvailableFrom items stay blocked with the explanation and the schedule option is hidden behind feature flag `ScheduledPickup` |
| Favorites | 006 `IFavoritesService`, `Favorite` | `IsFavoriteAsync`, `ToggleAsync(menuItemId)`; `SignIn` route returns `Member` |
| Saved dietary preferences | 006 `IAccountService`, `Preferences` | Dietary Tags + excluded Allergens for the signed-in Member |
| Cart side panel content | 004 `Cart` view | hosted in `Menu.CartPanel` region at expanded width |

## Foundation change requests

1. **`IMockControl` signatures** (F014): `SetAvailability(string storeId, string menuItemId, Availability status, TimeOnly? availableFrom = null)`; add `RemoveMenuItem(string menuItemId)` (edge case "item removed while detail open"); add `SignInAs(string? memberId)` (needed by 002 US-MENU-06/07 and 006 tests; `null` = Guest).
2. **Named mock scenarios**: add `IMockControl.ApplyScenario(string name)` + DevPanel `DevPanel.Scenario` text box/`DevPanel.ApplyScenario` button, with features registering scenarios (002 registers `MenuScenarios`: `menu-baseline`, `menu-us04-availability`, `menu-guest`, `menu-member-gf`). Makes UI tests and Uno App MCP runs one step per precondition.
3. **`PricingRules` as `static partial class`** split per area (`PricingRules.Menu.cs`, `PricingRules.Cart.cs`) to avoid file ownership conflicts between 002 and 004.
4. **Store-agnostic `/menu` endpoint** added to the contract (US-MENU-01 S4: no Pickup Store yet).

## Complexity Tracking

No constitution violations; nothing to justify.

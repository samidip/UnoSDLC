---
description: "Task list for 002-menu: Menu & Product Catalog"
---

# Tasks: Menu & Product Catalog (002-menu)

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)
**Prerequisites**: Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md)); 003 US-STORE-02 (Pickup Store) for US-MENU-01 S4 / US-MENU-04.
**Tests**: Mandatory (constitution V). Within each story: write tests first, watch them fail, then implement.

## Format: `- [ ] T### [P]? [US#]? Description with file path`

- **[P]**: different files, no dependency on an incomplete task. **[US#]**: User Story n of this spec (US1 = US-MENU-01 … US7 = US-MENU-07).
- Code conventions: rule methods carry `// MENU-FR-NNN`; AutomationIds and x:Uid per [ui-contract.md](contracts/ui-contract.md); UI test names `US_MENU_0n_Sn_<Behavior>`; preconditions via `IMockControl` scenarios (`MenuScenarios`).

---

## Phase 1: Setup (feature-specific)

- [ ] T001 Confirm Foundation F001–F038 are complete (solution builds for all 4 TFMs, DevPanel reachable) and create empty folders src/HearthCrumb/Presentation/Menu/, tests/HearthCrumb.Core.Tests/Menu/, tests/HearthCrumb.Data.Tests/Menu/, tests/HearthCrumb.UITests/Menu/
- [ ] T002 Merge paths and schemas from specs/002-menu/contracts/menu-api.yaml into src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client with src/HearthCrumb.Data/Api/generate.sh
- [ ] T003 [P] Add branded placeholder and 7 category mock photos (placeholder.png, breads.png, pastries.png, cakes-tarts.png, cookies-bars.png, savory.png, drinks.png, seasonal.png) in src/HearthCrumb/Assets/Menu/
- [ ] T004 [P] Add `Allergen.<Value>` and `DietaryTag.<Value>` display strings (9 + 5 keys) and the allergen disclaimer text `Menu.AllergenDisclaimer` in src/HearthCrumb/Strings/en/Resources.resw

---

## Phase 2: Foundational (blocking prerequisites for all Menu stories)

- [ ] T005 [P] Create enums `Allergen`, `DietaryTag`, `Availability` (glossary values, kebab-case JSON converters) in src/HearthCrumb.Core/Models/Allergen.cs, src/HearthCrumb.Core/Models/DietaryTag.cs, src/HearthCrumb.Core/Models/Availability.cs
- [ ] T006 [P] Create records `Category`, `MenuItem`, `OptionGroup`, `Option` with fields per data-model.md in src/HearthCrumb.Core/Models/Category.cs, src/HearthCrumb.Core/Models/MenuItem.cs, src/HearthCrumb.Core/Models/OptionGroup.cs
- [ ] T007 [P] Create records `StoreAvailability`, `StoreMenu`, `MenuFilter` (with `Empty`, `ActiveCount`), `OptionSelection` (sorted, order-insensitive equality) and `AddDecision` cases in src/HearthCrumb.Core/Models/StoreAvailability.cs, src/HearthCrumb.Core/Models/StoreMenu.cs, src/HearthCrumb.Core/Models/MenuFilter.cs, src/HearthCrumb.Core/Models/OptionSelection.cs, src/HearthCrumb.Core/Models/AddDecision.cs
- [ ] T008 Fill service signatures `IMenuService` (GetMenuAsync, GetMenuItemAsync, SearchAsync) and `IAvailabilityService` (GetAvailabilityAsync, ObserveAvailability) per data-model.md in src/HearthCrumb.Core/Services/IMenuService.cs and src/HearthCrumb.Core/Services/IAvailabilityService.cs
- [ ] T009 [P] Add the 16 Menu telemetry constants with story/SC refs from contracts/ui-contract.md in src/HearthCrumb.Core/Telemetry/TelemetryEvents.Menu.cs
- [ ] T010 [P] Author seed menu (7 categories, 61 items with photos, ingredients, Allergens, may-contain, Dietary Tags, calories, Option Groups; fixtures `latte`, `butter-croissant`, `sourdough-loaf`, `cinnamon-roll`, `cinnamon-raisin-bread`, `snickerdoodle`, `flourless-chocolate-cake`, `vegan-gf-brownie`, `sparkling-water`, `pistachio-macaron`, Seasonal window; `harbor-point` Drinks price override) in src/HearthCrumb.Data/Mock/Seed/menu.json
- [ ] T011 [P] Author seed availability for every store in stores.json (default Available; `elm-street`: `pistachio-macaron` NotOffered, two LowStock items) in src/HearthCrumb.Data/Mock/Seed/availability.json
- [ ] T012 Write seed validation tests (61 items, 7 categories, unique ids, valid CategoryId, Option Group invariants, Dietary Tag/Allergen consistency via `MenuCatalogRules.Validate`) in tests/HearthCrumb.Core.Tests/Menu/MenuSeedValidationTests.cs
- [ ] T013 Implement `MockMenuService.GetMenuAsync(storeId)` (store prices or catalog when null, writes `IOfflineCache` key `menu:{storeId|catalog}`, returns cache when `SetOffline`) and `GetMenuItemAsync` (null after `RemoveMenuItem`) in src/HearthCrumb.Data/Mock/MockMenuService.cs
- [ ] T014 Implement `MockAvailabilityService.GetAvailabilityAsync` backed by availability.json and `IMockControl.SetAvailability` overrides in src/HearthCrumb.Data/Mock/MockAvailabilityService.cs
- [ ] T015 [P] Implement `ApiMenuService.GetMenuAsync`/`GetMenuItemAsync` via the Kiota client (`/menu`, `/stores/{storeId}/menu`) with `IOfflineCache` fallback in src/HearthCrumb.Data/Api/ApiMenuService.cs
- [ ] T016 [P] Implement `ApiAvailabilityService.GetAvailabilityAsync` (`/stores/{storeId}/availability`) with cache in src/HearthCrumb.Data/Api/ApiAvailabilityService.cs
- [ ] T017 Register Mock/Api Menu and Availability services by `DataMode` in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T018 [P] Write API contract tests deserializing sample payloads for all 4 operations against menu schemas in tests/HearthCrumb.Data.Tests/Menu/MenuApiContractTests.cs
- [ ] T019 Register mock scenarios `menu-baseline`, `menu-us04-availability` (butter-croissant SoldOut, sourdough-loaf AvailableFrom 11:00, now 09:30), `menu-guest`, `menu-member-gf`, `menu-large` (150 items) per Foundation change request 2 in src/HearthCrumb.Data/Mock/Scenarios/MenuScenarios.cs
- [ ] T020 [P] Create `MenuSession` singleton (session-scoped `MenuFilter`, last `SelectedCategory`, preferences-applied flag) and register it in DI in src/HearthCrumb/Presentation/Menu/MenuSession.cs
- [ ] T021 Register routes `Menu` (`ViewMap` + `DataViewMap<…, Category>`) and `ItemDetail` (`ResultDataViewMap<ItemDetailPage, ItemDetailModel, ItemDetailArgs, CartLine>`) with stub pages, wired into the shell `Menu` region, in src/HearthCrumb/Presentation/Menu/MenuRoutes.cs
- [ ] T022 [P] Add UI test helpers (`OpenMenu`, `ApplyScenario` via `DevPanel.Scenario`, `SetPickupStore`, `OpenItem`, `IsCompact`) in tests/HearthCrumb.UITests/Menu/MenuTestHelpers.cs

**Checkpoint**: models, rules skeletons, services, seed and routes exist; `dotnet test` runs contract tests green; seed validation tests compile and go green once `MenuCatalogRules.Validate` lands in US1.

---

## Phase 3: User Story 1 - Browse the menu by category (Priority: P1) US-MENU-01 🎯 MVP

**Goal**: Categories in bakery order with item cards (photo, name, short description, price / "from" price); responsive selector; no-store prompt.
**Independent Test**: Open Menu with `menu-baseline`; categories listed, cards show photo/name/price, switching category updates list.

### Tests for User Story 1 (write first)

- [ ] T023 [P] [US1] Unit tests `VisibleCategories` (SortOrder, Seasonal hidden outside window, empty category hidden) and `ItemsInCategory` ordering in tests/HearthCrumb.Core.Tests/Menu/MenuCatalogRulesTests.cs
- [ ] T024 [P] [US1] Unit tests `PricingRules.FromPrice` (no options → base, isFrom false; latte → $4.25 isFrom true; required-only cheapest modifier) in tests/HearthCrumb.Core.Tests/Menu/PricingRulesMenuTests.cs
- [ ] T025 [P] [US1] Mock service tests: catalog vs `elm-street` vs `pike-place` prices, offline returns cached menu in tests/HearthCrumb.Data.Tests/Menu/MockMenuServiceTests.cs
- [ ] T026 [P] [US1] UI tests `US_MENU_01_S1_CategoriesInOrderFirstSelected`, `US_MENU_01_S2_SelectCategoryShowsCards` (photo, name, description, "from $4.25"), `US_MENU_01_S3a_CompactChipSelectorAboveList`, `US_MENU_01_S3b_ExpandedCategoriesBesideItems`, `US_MENU_01_S4_NoStoreShowsPromptWithoutAvailability` in tests/HearthCrumb.UITests/Menu/US_MENU_01Tests.cs

### Implementation for User Story 1

- [ ] T027 [P] [US1] Implement `MenuCatalogRules.VisibleCategories`, `ItemsInCategory`, `Validate` with `// MENU-FR-001`, `// MENU-FR-002` refs in src/HearthCrumb.Core/Rules/MenuCatalogRules.cs
- [ ] T028 [P] [US1] Implement `PricingRules.FromPrice` as `static partial class` with `// MENU-FR-002` in src/HearthCrumb.Core/Rules/PricingRules.Menu.cs
- [ ] T029 [P] [US1] Create `MenuItemCard` presentation record (DisplayPrice, IsFromPrice, Availability, IsFavorite) in src/HearthCrumb/Presentation/Menu/MenuItemCard.cs
- [ ] T030 [US1] Implement `MenuModel`: `PickupStore` feed (003 `IPickupStoreService`, refresh on `EntityMessage<PickupStoreSelection>`), `Menu` feed, `Categories` list feed, `SelectedCategory` state (default first, data-in `Category`, persisted in `MenuSession`), `Items` list feed, `ChooseStore` command → `StorePicker` in src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T031 [US1] Build `MenuPage.xaml`: FeedView (Progress/Error+Retry/None/Value), compact `ChipGroup` `Menu.CategorySelector` in horizontal ScrollViewer, expanded `ListView` `Menu.CategoryList`, `{utu:Responsive}` column widths/visibility, virtualized `ListView` `Menu.ItemList` with fixed-size photo box + placeholder, `PriceText`, `Menu.StorePrompt`, `Menu.CartPanel` region; all AutomationIds/x:Uid from ui-contract.md in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T032 [P] [US1] Add `Menu.*` strings (selector, prompt, states, price "from {0}") in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T033 [US1] Emit `menu_screen_viewed`, `menu_category_selected`, `menu_list_scrolled` via `ITelemetry` from src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T034 [US1] Uno App MCP: with `menu-baseline` on Desktop, WebAssembly and Android, start app, open Menu, assert `Menu.Category.*` order, select `Menu.Category.drinks`, assert `Menu.ItemPrice.latte` = "from $4.25", run S4 with no store, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/MenuPage.xaml

**Checkpoint**: Menu browsable on all targets; MVP slice for I1.

---

## Phase 4: User Story 2 - View item details and allergens (Priority: P1) US-MENU-02

**Goal**: ItemDetail with all fields, text-labelled Allergens + disclaimer in first viewport, logical screen-reader order.
**Independent Test**: Open any item; all detail fields render, allergens are text labels, disclaimer visible.

### Tests for User Story 2 (write first)

- [ ] T035 [P] [US2] Mock service tests `GetMenuItemAsync` (store price, null after `RemoveMenuItem`) in tests/HearthCrumb.Data.Tests/Menu/MockMenuServiceTests.cs
- [ ] T036 [P] [US2] UI tests `US_MENU_02_S1_DetailShowsAllFields`, `US_MENU_02_S2_AllergensTextLabelledDisclaimerVisible` (butter-croissant: `ItemDetail.Allergen.milk|eggs|wheat` text, `ItemDetail.AllergenDisclaimer` on-screen without scroll), `US_MENU_02_S3_NoAllergensDeclared` (sparkling-water), `US_MENU_02_S4_ScreenReaderOrder` (automation tree order: Name, Price, Availability, Allergens, Disclaimer), `US_MENU_02_Edge_ItemRemovedWhileOpen` in tests/HearthCrumb.UITests/Menu/US_MENU_02Tests.cs

### Implementation for User Story 2

- [ ] T037 [P] [US2] Implement shared `AllergenList` control ("Contains:" / "May contain:" headed text lists, decorative icons `AccessibilityView=Raw`, disclaimer slot, "No major allergens declared") with `// MENU-FR-004` in src/HearthCrumb/Presentation/Controls/AllergenList.xaml
- [ ] T038 [P] [US2] Create `ItemDetailArgs(string MenuItemId, CartLine? EditLine)` in src/HearthCrumb/Presentation/Menu/ItemDetailArgs.cs
- [ ] T039 [US2] Implement `ItemDetailModel` base: `MenuItem` feed re-fetched per Pickup Store (in-place update on store change), None when removed, `BackToMenu` command in src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T040 [US2] Build `ItemDetailPage.xaml` in the reading order from ui-contract.md (photo, name, price, availability, `AllergenList` + `ItemDetail.AllergenDisclaimer`, Dietary Tags as text chips, description, ingredients, calories), heading levels, FeedView states incl. `ItemDetail.Removed`, responsive dialog-size width, AutomationIds/x:Uid in src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml
- [ ] T041 [US2] Navigate from `Menu.Item.<id>` ItemClick to `ItemDetail` with `ItemDetailArgs(id, null)` using `uen:Navigation.Request`/`Navigation.Data` in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T042 [P] [US2] Add `ItemDetail.*` strings (sections, disclaimer, removed state) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T043 [US2] Emit `menu_item_viewed` and `menu_allergens_viewed` (aboveFold from viewport check, SC-MENU-001) from src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T044 [US2] Uno App MCP: on Desktop, WebAssembly and Android open `butter-croissant` and `sparkling-water`, assert allergen labels/disclaimer/no-allergen text by AutomationId, inspect automation order, trigger `RemoveMenuItem` via DevPanel, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml

---

## Phase 5: User Story 3 - Choose options and see the price update (Priority: P1) US-MENU-03

**Goal**: Option Groups (required/optional, single/multi, min/max, defaults, modifiers), quantity ≤ 24, live total, valid `CartLine` hand-off to 004 (add and edit modes).
**Independent Test**: Open `latte`, select Large + Oat → total $5.60; Add to cart enabled only when required groups satisfied.

### Tests for User Story 3 (write first)

- [ ] T045 [P] [US3] Unit tests `ItemSelectionRules` (Defaults, single-select replace, multi-select max refuses + MaxReached, UnsatisfiedRequiredGroups, CanAdd, ClampQuantity 0/1/24/25, unavailable option disabled) in tests/HearthCrumb.Core.Tests/Menu/ItemSelectionRulesTests.cs
- [ ] T046 [P] [US3] Unit tests `PricingRules.UnitPrice`/`Total` (latte Large+Oat = $5.60, ×2 = $11.20, add-ons sum, store price base) in tests/HearthCrumb.Core.Tests/Menu/PricingRulesMenuTests.cs
- [ ] T047 [P] [US3] UI tests `US_MENU_03_S1_RequiredGroupDisablesAdd`, `US_MENU_03_S2_TotalUpdatesOnOptionAndQuantity`, `US_MENU_03_S3_MultiSelectMaxDisablesWithExplanation`, `US_MENU_03_S4_DefaultPreselected`, `US_MENU_03_S5_QuantityCappedAt24WithMessage`, `US_MENU_03_EditLine_PreselectsAndReturnsCartLine` in tests/HearthCrumb.UITests/Menu/US_MENU_03Tests.cs

### Implementation for User Story 3

- [ ] T048 [P] [US3] Implement `ItemSelectionRules` with `MaxQuantityPerLine = 24` and `// MENU-FR-005`, `// MENU-FR-007`, `// MENU-FR-008` refs in src/HearthCrumb.Core/Rules/ItemSelectionRules.cs
- [ ] T049 [P] [US3] Implement `PricingRules.UnitPrice` and `Total` with `// MENU-FR-006` in src/HearthCrumb.Core/Rules/PricingRules.Menu.cs
- [ ] T050 [US3] Extend `ItemDetailModel`: `Selections` state (defaults or `EditLine.Options`), `Quantity` state, `Total`/`CanAdd`/`UnsatisfiedGroups` feeds, `ToggleOption`, `IncreaseQuantity`, `DecreaseQuantity` commands, `AddToCart` (builds 004 `CartLine`, calls `ICartService.AddLineAsync`), `UpdateCartLine` (edit mode, `NavigateBackWithResultAsync(CartLine)`) in src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T051 [US3] Add Option Group UI to `ItemDetailPage.xaml`: per group header with `ItemDetail.OptionGroupRequired.<groupId>`, RadioButtons (single) / CheckBoxes (multi) `ItemDetail.Option.<optionId>` with "+$x.xx", `ItemDetail.OptionGroupLimit.<groupId>`, quantity stepper with `ItemDetail.QuantityLimit`, sticky bar `ItemDetail.Total` + `ItemDetail.AddToCart` / `ItemDetail.UpdateCartLine` in src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml
- [ ] T052 [P] [US3] Add option/quantity/total strings ("Required", "Up to {0}", "Maximum {0} per item", "Add to cart · {0}", "Update cart line") in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T053 [US3] Emit `menu_option_changed`, `menu_quantity_limited`, `menu_item_add_blocked` (reason required-options) from src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T054 [US3] Uno App MCP: on Desktop, WebAssembly and Android open `latte`, assert Add disabled until Milk chosen, pick Large + Oat and assert `ItemDetail.Total` $5.60, select 3 add-ons and assert limit message, set quantity 25 and assert cap message, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml

---

## Phase 6: User Story 4 - See what's available at my store right now (Priority: P1) US-MENU-04

**Goal**: Per-store Availability on cards and detail, NotOffered hidden, Sold Out blocked with alternative, Available From routed to scheduled pickup, refresh ≤ 60 s, offline stale notice.
**Independent Test**: `menu-us04-availability` at `elm-street`: Butter Croissant shows Sold Out and can't be added; Sourdough shows Available From 11:00.

### Tests for User Story 4 (write first)

- [ ] T055 [P] [US4] Unit tests `AvailabilityRules` (Effective maps past AvailableFrom → Available; IsVisible hides NotOffered; EvaluateAdd: Available/LowStock → Allowed, SoldOut, ASAP before t → RequiresScheduledPickup(t), scheduled ≥ t → Allowed; SuggestAlternative same category, available, tag overlap, null when none; RefreshInterval ≤ 60 s) in tests/HearthCrumb.Core.Tests/Menu/AvailabilityRulesTests.cs
- [ ] T056 [P] [US4] Mock service tests: `ObserveAvailability` emits initial list, emits within 1 s of `SetAvailability`, emits on `RefreshInterval` with `MockClock`, stops on cancellation in tests/HearthCrumb.Data.Tests/Menu/MockAvailabilityServiceTests.cs
- [ ] T057 [P] [US4] UI tests `US_MENU_04_S1_StatusShownPerItem` (Available, "Only a few left", Sold Out, Available From 11:00 AM), `US_MENU_04_S2_SoldOutBlockedWithAlternative`, `US_MENU_04_S3_AvailableFromOffersScheduledPickup`, `US_MENU_04_S4_NotOfferedHidden`, `US_MENU_04_S5_StatusUpdatesWithin60s`, `US_MENU_04_Edge_OfflineStaleNotice` in tests/HearthCrumb.UITests/Menu/US_MENU_04Tests.cs

### Implementation for User Story 4

- [ ] T058 [P] [US4] Implement `AvailabilityRules` (`RefreshInterval`, `Effective`, `IsVisible`, `EvaluateAdd`, `SuggestAlternative`) with `// MENU-FR-009`..`// MENU-FR-012` refs in src/HearthCrumb.Core/Rules/AvailabilityRules.cs
- [ ] T059 [P] [US4] Implement `MockAvailabilityService.ObserveAvailability` (yield on `SetAvailability` change event and every `RefreshInterval` of `MockClock`) in src/HearthCrumb.Data/Mock/MockAvailabilityService.cs
- [ ] T060 [P] [US4] Implement `ApiAvailabilityService.ObserveAvailability` polling `/stores/{storeId}/availability?since=` every 30 s, merging deltas, caching `availability:{storeId}` in src/HearthCrumb.Data/Api/ApiAvailabilityService.cs
- [ ] T061 [P] [US4] Implement shared `AvailabilityChip` control (text always; Material tokens per status; LowStock text "Only a few left") with `// MENU-FR-010` in src/HearthCrumb/Presentation/Controls/AvailabilityChip.xaml
- [ ] T062 [US4] Extend `MenuModel`: `Availability` feed via `Feed.AsyncEnumerable(ObserveAvailability)` per Pickup Store, `Feed.Combine` into `Items` cards, filter `IsVisible` (also in `VisibleCategories`), `IsAvailabilityStale` from `IConnectivity` in src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T063 [US4] Add `Menu.ItemAvailability.<id>` chip to the item template (hidden with no store) and `Menu.AvailabilityStaleNotice` under `OfflineBanner` in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T064 [US4] Extend `ItemDetailModel`: availability feed, `EvaluateAdd` with current Pickup Time from 004 before `AddToCart`, `Alternative` feed, `OpenAlternative` command, schedule-pickup dialog (`ShowMessageDialogAsync`/ContentDialog) that adds the line and requests Scheduled pickup ≥ t (behind `ScheduledPickup` flag until US-ORDER-03) in src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T065 [US4] Add `ItemDetail.Availability`, `ItemDetail.SoldOutNotice`, `ItemDetail.Alternative` card, `ItemDetail.AvailableFromNotice`, `ItemDetail.ScheduleDialog` (`ScheduleConfirm`/`ScheduleCancel`) in src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml
- [ ] T066 [P] [US4] Add availability strings ("Available", "Only a few left", "Sold out", "Available from {0:t}", "Availability may be out of date", schedule dialog text) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T067 [US4] Emit `menu_availability_refreshed`, `menu_item_add_blocked` (sold-out / available-from), `menu_alternative_selected`, `menu_pickup_scheduled` from src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T068 [US4] Uno App MCP: on Desktop, WebAssembly and Android apply `menu-us04-availability`, assert chips for butter-croissant/sourdough-loaf, confirm pistachio-macaron absent, try adding Sold Out item and open the alternative, trigger schedule dialog, change availability in DevPanel and observe update within 60 s, toggle `SetOffline` for the stale notice, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/MenuPage.xaml

---

## Phase 7: User Story 5 - Search the menu (Priority: P2) US-MENU-05

**Goal**: Search by name, description, ingredient from 2 chars as-you-type; helpful empty state; keyboard-only on desktop/Web.
**Independent Test**: Search "cinnamon" → matches across categories; "zzzz" → empty state.

### Tests for User Story 5 (write first)

- [ ] T069 [P] [US5] Unit tests `MenuFilterRules.Search` (< 2 chars → empty, name/description/ingredient match, case/diacritic-insensitive, name matches ranked first, NotOffered excluded by caller) in tests/HearthCrumb.Core.Tests/Menu/MenuFilterRulesTests.cs
- [ ] T070 [P] [US5] Mock service tests `SearchAsync("cinnamon")` returns 3 fixtures across categories and works offline in tests/HearthCrumb.Data.Tests/Menu/MockMenuServiceTests.cs
- [ ] T071 [P] [US5] UI tests `US_MENU_05_S1_TypeTwoCharsShowsMatches`, `US_MENU_05_S2_NoMatchesShowsBrowseEmptyState`, `US_MENU_05_S3_KeyboardFocusAndNavigateResults` (Ctrl+F, arrows, Enter opens ItemDetail; desktop/Web only) in tests/HearthCrumb.UITests/Menu/US_MENU_05Tests.cs

### Implementation for User Story 5

- [ ] T072 [P] [US5] Implement `MenuFilterRules.Search` with `MinSearchLength = 2` and `// MENU-FR-013` in src/HearthCrumb.Core/Rules/MenuFilterRules.cs
- [ ] T073 [P] [US5] Implement `MockMenuService.SearchAsync` (rule over seed) and `ApiMenuService.SearchAsync` (`/menu/search`, falls back to cached menu + rule offline) in src/HearthCrumb.Data/Mock/MockMenuService.cs and src/HearthCrumb.Data/Api/ApiMenuService.cs
- [ ] T074 [US5] Extend `MenuModel`: `SearchText` state, `IsSearching`, `SearchResults` list feed (`SelectAsync` with 250 ms `Task.Delay` debounce on the loaded store menu, visible items only), `ClearSearch`, `BrowseCategories` commands in src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T075 [US5] Add `Menu.SearchBox` (KeyboardAccelerators Ctrl+F and `/`, Escape clears), `Menu.SearchClear`, `Menu.SearchResults` ListView (same card template), `Menu.SearchEmpty` + `Menu.SearchEmptyBrowse` in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T076 [P] [US5] Add search strings (placeholder, empty-state text, accessible names) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T077 [US5] Emit `menu_search_started`, `menu_search_result_opened` (elapsedMs, SC-MENU-004), `menu_search_empty` from src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T078 [US5] Uno App MCP: on Desktop, WebAssembly and Android type "cinnamon" in `Menu.SearchBox`, assert 3 results, type "zzzz" and assert `Menu.SearchEmpty`, on Desktop/Web navigate results with keyboard only, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/MenuPage.xaml

---

## Phase 8: User Story 6 - Filter by dietary needs (Priority: P2) US-MENU-06

**Goal**: Dietary Tag filters (AND), exclude-Allergen filters (incl. may-contain), session persistence with count, Member preferences pre-applied.
**Independent Test**: Apply Gluten-Free → only GF items; filter state visible; clear restores all.

### Tests for User Story 6 (write first)

- [ ] T079 [P] [US6] Unit tests `MenuFilterRules.Matches` (AND across tags, exclude Allergen hides contains and may-contain, empty filter matches all, `FromPreferences` builds removable filter, `ActiveCount`) in tests/HearthCrumb.Core.Tests/Menu/MenuFilterRulesTests.cs
- [ ] T080 [P] [US6] UI tests `US_MENU_06_S1_TagFiltersUseAndLogic`, `US_MENU_06_S2_ExcludeAllergenHidesMayContain` (tree-nuts hides vegan-gf-brownie), `US_MENU_06_S3_FiltersPersistAcrossNavigationWithCount`, `US_MENU_06_S4_MemberPreferencesPreAppliedAndClearable` (`menu-member-gf`) in tests/HearthCrumb.UITests/Menu/US_MENU_06Tests.cs

### Implementation for User Story 6

- [ ] T081 [P] [US6] Implement `MenuFilterRules.Matches` and `FromPreferences` with `// MENU-FR-014`, `// MENU-FR-015` in src/HearthCrumb.Core/Rules/MenuFilterRules.cs
- [ ] T082 [US6] Extend `MenuModel`: `Filter` state backed by `MenuSession`, applied to `Items`, `Categories` (hide categories emptied by filter) and `SearchResults`; pre-apply 006 `IAccountService` Preferences once per session for Members; `ToggleTag`, `ToggleAllergen`, `ClearFilters` commands in src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T083 [P] [US6] Build `MenuFilterPanel` (two `ChipGroup SelectionMode=Multiple` filter-chip groups `Menu.FilterTag.<tag>` / `Menu.FilterAllergen.<allergen>`, `Menu.FilterClear`, `Menu.FilterApply`; compact `DrawerFlyoutPresenter` bottom sheet, expanded flyout) in src/HearthCrumb/Presentation/Menu/MenuFilterPanel.xaml
- [ ] T084 [US6] Add `Menu.FilterButton` with `Menu.FilterCount` badge (text, announced), `Menu.FilterSummary` ("from your preferences"), and `Menu.FilterEmpty` + `Menu.FilterEmptyClear` None template in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T085 [P] [US6] Add filter strings ("Filters", "{0} active", "Exclude {0}", "From your preferences", empty-state text) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T086 [US6] Emit `menu_filter_applied` from src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T087 [US6] Uno App MCP: on Desktop, WebAssembly and Android apply Gluten-Free + Vegan, assert only vegan-gf-brownie remains, add exclude tree-nuts and assert empty state, navigate to Home and back to see count persisted, apply `menu-member-gf` and confirm pre-applied filter clears, screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/MenuPage.xaml

---

## Phase 9: User Story 7 - Mark an item as a favorite (Priority: P3) US-MENU-07

**Goal**: Favorite toggle on cards and ItemDetail; immediate for Members with account sync; Guests prompted to sign in, applied after sign-in.
**Independent Test**: As a Member favorite an item; it shows favorited and appears in 006 Favorites list.

### Tests for User Story 7 (write first)

- [ ] T088 [P] [US7] UI tests `US_MENU_07_S1_MemberToggleImmediateAndSynced` (toggle on `Menu.ItemFavorite.latte`, reflected on ItemDetail and in `Favorites` route), `US_MENU_07_S2_GuestPromptedThenAppliedAfterSignIn` in tests/HearthCrumb.UITests/Menu/US_MENU_07Tests.cs

### Implementation for User Story 7

- [ ] T089 [US7] Add `ToggleFavorite(menuItemId)` to `MenuModel`: Member → optimistic update + 006 `IFavoritesService.ToggleAsync`, rollback + `ErrorState` toast on failure; Guest → `ItemDetail.SignInPrompt`-style dialog then `NavigateForResultAsync` to `SignIn`, apply pending toggle on `Member` result; `IsFavorite` merged into cards via `EntityMessage<Favorite>` with `// MENU-FR-016` in src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T090 [US7] Add the same favorite flow to `ItemDetailModel` (shared helper `FavoriteToggle` in Presentation/Menu) in src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs
- [ ] T091 [US7] Add `Menu.ItemFavorite.<id>` toggle (44×44, text state "Favorited"/"Add to favorites" as accessible name) to the card template in src/HearthCrumb/Presentation/Menu/MenuPage.xaml
- [ ] T092 [US7] Add `ItemDetail.Favorite` toggle and `ItemDetail.SignInPrompt` dialog (`SignInConfirm`/`SignInCancel`) in src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml
- [ ] T093 [P] [US7] Add favorite strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T094 [US7] Emit `menu_favorite_toggled` from src/HearthCrumb/Presentation/Menu/MenuModel.cs
- [ ] T095 [US7] Uno App MCP: on Desktop, WebAssembly and Android as `menu-guest` toggle a favorite, assert sign-in prompt, sign in via mock, assert item favorited; as Member toggle on ItemDetail and confirm in Favorites; screenshot compact and expanded; verifies src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml

---

## Phase 10: Polish & Cross-Cutting Concerns

- [ ] T096 [P] UI tests for spec edge cases: price differs by store (switch `elm-street` → `pike-place` updates `Menu.ItemPrice.latte` and open ItemDetail in place), missing photo keeps layout, Seasonal hidden after `SetNow` out of window in tests/HearthCrumb.UITests/Menu/MenuEdgeCaseTests.cs
- [ ] T097 [P] Accessibility pass: 200% text (names wrap, price/availability/allergens never truncated), contrast in light/dark, keyboard tab order, 44×44 targets, screen-reader labels on all AutomationIds in src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml
- [ ] T098 Performance check with `menu-large` (150 items): smooth scroll on Android mid-range emulator and WebAssembly, ItemDetail open < 300 ms, record results in specs/002-menu/quickstart.md
- [ ] T099 [P] Confirm every `MENU-FR-001`..`017` has a `// MENU-FR-NNN` reference in src/HearthCrumb.Core/Rules/ and every AutomationId in contracts/ui-contract.md exists in src/HearthCrumb/Presentation/Menu/MenuPage.xaml or ItemDetailPage.xaml
- [ ] T100 Run full specs/002-menu/quickstart.md validation on Desktop, WebAssembly and Android and attach compact/expanded screenshots for the I2 and I6 demo gates

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)** → requires Foundation F001–F038.
- **Foundational (Phase 2)** → blocks all stories.
- **US1** (I1) → first; US2 (I1) needs US1 navigation; US3 (I2) needs US2 page; US4 (I2) needs US1 (Menu) and US2 (ItemDetail) for S2/S3; US5 (I6) needs US1; US6 (I6) needs US1 (S4 needs 006 US-ACCT-04); US7 (I6) needs US1 + US2 and 006 US-ACCT-02.
- **Polish** after the stories in the current iteration.

### Cross-spec dependencies

| Story | Needs | Fallback until available |
|---|---|---|
| US-MENU-01 S4, US-MENU-04 | 003 US-STORE-02 `IPickupStoreService`, `StorePicker` route (I1) | Mock Pickup Store set via `MenuScenarios` |
| US-MENU-03 (add/edit) | 004 US-CART-01 `ICartService.AddLineAsync`, `CartLine` (I1); US-CART-02 edit entry | US-MENU-03 tests assert enablement/total; add path covered once 004 lands |
| US-MENU-04 S3 | 005 US-ORDER-03 scheduled pickup (I5) and 004 Cart Pickup Time | ASAP add blocked with explanation; dialog behind `ScheduledPickup` flag |
| US-MENU-06 S4 | 006 US-ACCT-04 Preferences (I6) | none (same iteration; 006 first) |
| US-MENU-07 | 006 US-ACCT-02 `SignIn`, `IFavoritesService` (I3/I6); US-ACCT-05 list consumes toggles | n/a (I6) |

### Within each story

Tests → rules (Core) → services (Data) → model → page → strings → telemetry → Uno App MCP verification.

## Parallel Examples

```text
# Phase 2 models in parallel:
T005 enums · T006 Category/MenuItem/OptionGroup · T007 StoreAvailability/StoreMenu/MenuFilter/OptionSelection/AddDecision
# US1 tests in parallel:
MenuCatalogRulesTests · PricingRulesMenuTests · MockMenuServiceTests · US_MENU_01Tests
# US4 implementation in parallel (different files):
AvailabilityRules.cs · MockAvailabilityService.cs · ApiAvailabilityService.cs · AvailabilityChip.xaml
```

## Implementation Strategy

- **I1 (R1)**: Phases 1–2, US-MENU-01, US-MENU-02 → demo browse + allergen-safe detail; unblocks 004 US-CART-01.
- **I2 (R1)**: US-MENU-03, US-MENU-04 (with `ScheduledPickup` flag off) → unblocks 004 US-CART-04 and 001 US-HOME-01.
- **I4 (R1 hardening)**: Polish a11y/perf tasks; full platform matrix (iOS, Windows, Linux) per PD-06.
- **I5 (R2)**: enable `ScheduledPickup` flag when 005 US-ORDER-03 ships; re-run US-MENU-04 S3.
- **I6 (R2)**: US-MENU-07 (with 006 US-ACCT-05), US-MENU-06 (after 006 US-ACCT-04), US-MENU-05.
- Each story stops at its checkpoint: tests green + Uno App MCP evidence on Desktop, WebAssembly, Android.

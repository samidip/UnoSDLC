# UI Contract: Menu & Product Catalog (002-menu)

Binding for Layer 3 (Design), Layer 4 (Dev) and Layer 5 (UI tests). Conventions per the
[foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions): AutomationId
`<Route>.<Element>[.<key>]` (keys are entity ids / kebab-case enum values), `x:Uid` = AutomationId for
static text, every interactive element also has `AutomationProperties.Name`.

## Route `Menu` (F-04: US-MENU-01, -04, -05, -06; favorite toggle F-12: US-MENU-07)

| Item | Value |
|---|---|
| View / Model | `Presentation/Menu/MenuPage.xaml` / `MenuModel` (`partial record`) |
| Registration | `ViewMap<MenuPage, MenuModel>` + `DataViewMap<MenuPage, MenuModel, Category>` in `MenuRoutes.RegisterMenuRoutes`; nested in the `Main` shell region `Menu` |
| Data in | optional `Category` (from Home 001 deep links) → pre-selects category |
| Data out | navigates to `ItemDetail` with `ItemDetailArgs(menuItemId, null)`; to `StorePicker` (003) for "Choose a store"; to `SignIn` (006, for result) for guest favorite |
| Feeds | `IFeed<Store?> PickupStore` (003) → `IFeed<StoreMenu> Menu` → `IListFeed<Category> Categories`, `IState<Category> SelectedCategory`, `IListFeed<MenuItemCard> Items`; `IFeed<IImmutableList<StoreAvailability>> Availability` (30 s observe); `IState<string> SearchText`; `IListFeed<MenuItemCard> SearchResults`; `IState<MenuFilter> Filter` (backed by `MenuSession`) |

### FeedView states (`Menu.ItemsFeed`)

| State | Shows | AutomationId |
|---|---|---|
| Progress | skeleton cards (shared template F028) | `Menu.Loading` |
| Error | `ErrorState` "Couldn't load the menu" + Retry (NFR-REL-02) | `Menu.Error`, `Menu.ErrorRetry` |
| None (filters) | `EmptyState` "No items match your filters" + Clear filters | `Menu.FilterEmpty`, `Menu.FilterEmptyClear` |
| None (search) | `EmptyState` "No results for '…'. Try browsing categories" + Browse | `Menu.SearchEmpty`, `Menu.SearchEmptyBrowse` |
| Value | category selector + item list | `Menu.ItemList` |
| Offline overlay | `OfflineBanner` + "Availability may be out of date" (MENU-FR-017) | `Menu.AvailabilityStaleNotice` |

### Responsive behavior

| Breakpoint | Layout |
|---|---|
| Compact < 600 | Header: search box, Filters button with count. Horizontal `ChipGroup` category selector **above** the single-column item list. No cart panel (Cart via header badge). |
| Medium 600–1023 | As compact; item cards wider (photo + text side by side), 2 columns of text metadata. |
| Expanded ≥ 1024 | Three columns: vertical category list (left, 240) · item list (flex) · `CartPanel` region hosting 004 `Cart` view (right, 360). Search + filters in item column header. |

### AutomationIds

| AutomationId | Element | Story |
|---|---|---|
| `Menu.SearchBox` | search TextBox (Ctrl+F / `/` focuses it on desktop/Web) | US-MENU-05 |
| `Menu.SearchClear` | clear search | US-MENU-05 |
| `Menu.SearchResults` | results ListView | US-MENU-05 |
| `Menu.SearchEmpty`, `Menu.SearchEmptyBrowse` | empty state, "Browse categories" | US-MENU-05 |
| `Menu.CategorySelector` | compact/medium ChipGroup | US-MENU-01 |
| `Menu.CategoryList` | expanded category ListView | US-MENU-01 |
| `Menu.Category.<categoryId>` | a category chip/list item (e.g., `Menu.Category.pastries`) | US-MENU-01 |
| `Menu.ItemList` | item ListView | US-MENU-01 |
| `Menu.Item.<menuItemId>` | item card (invokes ItemDetail) | US-MENU-01 |
| `Menu.ItemPhoto.<menuItemId>` | photo / placeholder | US-MENU-01 |
| `Menu.ItemName.<menuItemId>` / `Menu.ItemDescription.<menuItemId>` | name / short description | US-MENU-01 |
| `Menu.ItemPrice.<menuItemId>` | price text ("$3.75" / "from $4.25") | US-MENU-01 |
| `Menu.ItemAvailability.<menuItemId>` | `AvailabilityChip` text (hidden when no Pickup Store) | US-MENU-04 |
| `Menu.ItemFavorite.<menuItemId>` | favorite toggle | US-MENU-07 |
| `Menu.StorePrompt`, `Menu.StorePromptChoose` | "Choose a store to see availability" banner + button | US-MENU-01 |
| `Menu.AvailabilityStaleNotice` | offline availability notice | US-MENU-04 |
| `Menu.FilterButton`, `Menu.FilterCount` | opens filter panel; active count badge | US-MENU-06 |
| `Menu.FilterPanel` | filter flyout (compact: bottom `DrawerFlyoutPresenter`; expanded: flyout) | US-MENU-06 |
| `Menu.FilterTag.<dietaryTag>` | Dietary Tag filter chip (e.g., `Menu.FilterTag.gluten-free`) | US-MENU-06 |
| `Menu.FilterAllergen.<allergen>` | exclude-Allergen chip (e.g., `Menu.FilterAllergen.tree-nuts`) | US-MENU-06 |
| `Menu.FilterClear`, `Menu.FilterApply` | clear all, apply/close | US-MENU-06 |
| `Menu.FilterSummary` | "2 filters active (from your preferences)" text | US-MENU-06 |
| `Menu.FilterEmpty`, `Menu.FilterEmptyClear` | empty state | US-MENU-06 |
| `Menu.Loading`, `Menu.Error`, `Menu.ErrorRetry` | feed states | all |
| `Menu.CartPanel` | expanded cart region (content owned by 004) | US-MENU-01 S3 |

## Route `ItemDetail` (F-05: US-MENU-02, -03; F-12 favorite: US-MENU-07; US-MENU-04 S2/S3)

| Item | Value |
|---|---|
| View / Model | `Presentation/Menu/ItemDetailPage.xaml` / `ItemDetailModel` |
| Registration | `ResultDataViewMap<ItemDetailPage, ItemDetailModel, ItemDetailArgs, CartLine>` in `MenuRoutes` |
| Data in | `ItemDetailArgs(string MenuItemId, CartLine? EditLine)`; callers: Menu, Home (001), Cart (004 edit) |
| Data out | Browse mode: calls 004 `ICartService.AddLineAsync(CartLine)` and stays/returns per 004 confirmation (US-CART-01). Edit mode: `NavigateBackWithResultAsync(CartLine)`. Alternative suggestion: navigates to `ItemDetail` for the alternative. |
| Feeds | `IFeed<MenuItem?> MenuItem` (null → removed state), `IFeed<StoreAvailability?> Availability`, `IState<ImmutableList<OptionSelection>> Selections`, `IState<int> Quantity`, `IFeed<Money> Total`, `IFeed<bool> CanAdd`, `IFeed<bool> IsFavorite` |

### FeedView states (`ItemDetail.Feed`)

Progress `ItemDetail.Loading`; Error `ItemDetail.Error` + `ItemDetail.ErrorRetry`; None (item removed from
menu, edge case) `ItemDetail.Removed` + `ItemDetail.BackToMenu`; Value: detail content.

### Responsive behavior

Compact: full page, sticky bottom bar (total + Add to cart). Medium: same, content max width 720.
Expanded: dialog-sized page (max width 720, centered over Menu) with photo left, details right; bottom bar inline.
Allergen section + disclaimer must be within the first viewport at 360×640 and 200% text scale allows
scrolling but never truncates price, quantity or allergen text (NFR-A11Y-03).

### Reading / focus order (US-MENU-02 S4)

Photo (decorative alt = name) → Name (heading 1) → Price → Availability → Allergens (heading 2) →
May contain → Disclaimer → Dietary Tags → Description → Ingredients → Calories → Option Groups → Quantity →
Total → Add to cart.

### AutomationIds

| AutomationId | Element | Story |
|---|---|---|
| `ItemDetail.Close` | back/close | US-MENU-02 |
| `ItemDetail.Photo` | photo carousel / placeholder | US-MENU-02 |
| `ItemDetail.Name`, `ItemDetail.Description` | text | US-MENU-02 |
| `ItemDetail.Price` | base or from price | US-MENU-02 |
| `ItemDetail.Availability` | availability text | US-MENU-04 |
| `ItemDetail.Allergens` | "Contains:" list | US-MENU-02 |
| `ItemDetail.Allergen.<allergen>` | one Allergen label | US-MENU-02 |
| `ItemDetail.MayContain`, `ItemDetail.MayContainAllergen.<allergen>` | may-contain list / label | US-MENU-02 |
| `ItemDetail.NoAllergens` | "No major allergens declared" | US-MENU-02 |
| `ItemDetail.AllergenDisclaimer` | cross-contact disclaimer | US-MENU-02 |
| `ItemDetail.DietaryTags`, `ItemDetail.DietaryTag.<dietaryTag>` | tags | US-MENU-02 |
| `ItemDetail.Ingredients`, `ItemDetail.Calories` | text | US-MENU-02 |
| `ItemDetail.OptionGroup.<groupId>` | group container (header includes "Required") | US-MENU-03 |
| `ItemDetail.OptionGroupRequired.<groupId>` | "Required" marker | US-MENU-03 |
| `ItemDetail.OptionGroupLimit.<groupId>` | "Up to 3 — maximum reached" message | US-MENU-03 |
| `ItemDetail.Option.<optionId>` | RadioButton (single) / CheckBox (multi), label includes "+$0.60" | US-MENU-03 |
| `ItemDetail.QuantityDecrease`, `ItemDetail.Quantity`, `ItemDetail.QuantityIncrease` | stepper (NumberBox) | US-MENU-03 |
| `ItemDetail.QuantityLimit` | "Maximum 24 per item" message | US-MENU-03 |
| `ItemDetail.Total` | live total | US-MENU-03 |
| `ItemDetail.AddToCart` | add (browse mode) | US-MENU-03 |
| `ItemDetail.UpdateCartLine` | save (edit mode) | US-MENU-03 |
| `ItemDetail.SoldOutNotice` | "Sold out at Elm Street today" | US-MENU-04 |
| `ItemDetail.Alternative`, `ItemDetail.AlternativeItem.<menuItemId>` | suggestion card | US-MENU-04 |
| `ItemDetail.AvailableFromNotice` | "Available from 11:00 AM" | US-MENU-04 |
| `ItemDetail.ScheduleDialog`, `ItemDetail.ScheduleConfirm`, `ItemDetail.ScheduleCancel` | scheduled-pickup offer | US-MENU-04 |
| `ItemDetail.StorePrompt` | "Choose a store before ordering" | US-MENU-01 S4 |
| `ItemDetail.Favorite` | favorite toggle | US-MENU-07 |
| `ItemDetail.SignInPrompt`, `ItemDetail.SignInConfirm`, `ItemDetail.SignInCancel` | guest favorite dialog | US-MENU-07 |
| `ItemDetail.Loading`, `ItemDetail.Error`, `ItemDetail.ErrorRetry`, `ItemDetail.Removed`, `ItemDetail.BackToMenu` | states | all |

## Telemetry events (constants in `src/HearthCrumb/Core/Telemetry/TelemetryEvents.Menu.cs`)

No personal data; store id and item id only (constitution VII).

| Event | When | Properties | Ref |
|---|---|---|---|
| `menu_screen_viewed` | Menu Value state first shown | storeId?, categoryCount, itemCount, loadMs | US-MENU-01, NFR-PERF-01 |
| `menu_category_selected` | category changed | categoryId | US-MENU-01 |
| `menu_list_scrolled` | scroll session end | itemCount, droppedFrames (if available) | SC-MENU-003 |
| `menu_item_viewed` | ItemDetail Value shown | menuItemId, entry (menu/search/home/cart) | US-MENU-02 |
| `menu_allergens_viewed` | allergen section realized in viewport | menuItemId, aboveFold (bool) | SC-MENU-001, SC-MENU-005 |
| `menu_option_changed` | option toggled | menuItemId, groupId, maxReached | US-MENU-03 |
| `menu_quantity_limited` | quantity clamp at 24 | menuItemId | US-MENU-03 (D-06) |
| `menu_item_add_blocked` | add refused | menuItemId, reason (sold-out / available-from / required-options) | SC-MENU-002, US-MENU-04 |
| `menu_alternative_selected` | suggestion opened | fromItemId, toItemId | SC-MENU-002 |
| `menu_pickup_scheduled` | schedule dialog confirmed | menuItemId, earliest | US-MENU-04 (MENU-FR-012) |
| `menu_availability_refreshed` | availability feed emits | storeId, changedCount, stalenessSec | SC-MENU-002, MENU-FR-010 |
| `menu_search_started` | first ≥ 2-char query | — | SC-MENU-004 |
| `menu_search_result_opened` | result invoked | menuItemId, resultRank, elapsedMs since start | SC-MENU-004 |
| `menu_search_empty` | no results shown | queryLength | US-MENU-05 |
| `menu_filter_applied` | filter changed | tagCount, allergenCount, fromPreferences | US-MENU-06 |
| `menu_favorite_toggled` | favorite toggled | menuItemId, isFavorite, signedIn | US-MENU-07 |

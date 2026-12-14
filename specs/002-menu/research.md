# Research: Menu & Product Catalog (002-menu)

**Phase 0 output** for [plan.md](plan.md) · **Date**: 2026-12-07
All choices inherit the [foundation plan](../../sdlc/02-planning/foundation/plan.md) (MVUX, Navigation
Extensions, Material + Toolkit, `HearthCrumb.Core` rules, mock-first data). Only feature-specific
choices are recorded here. No open clarifications remain.

**Uno docs consulted** (Uno Platform docs MCP, 2026-12-07):

| # | Topic | URL |
|---|---|---|
| U1 | Chip & ChipGroup, `ChipSelectionMode` | https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls/ChipAndChipGroup.html |
| U2 | MVUX list filtering: compose state + feed | https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Walkthrough/ListFeed.howto.html#4-filter-a-list-by-criteria |
| U3 | ListFeed `Where` operator (empty → `None` state) | https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Reactive/listfeed.html#where |
| U4 | MVUX Selection operator | https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Selection.html |
| U5 | ListView / ItemsRepeater performance & virtualization | https://platform.uno/docs/articles/guides/xf-migration/control-mappings.html#performance |
| U6 | ResponsiveExtension / ResponsiveView resolution logic | https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/helpers/responsive-extension.html |
| U7 | FeedView templates (Progress, Error, None, Undefined) | https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/FeedView.html |
| U8 | Image control and Skia image memory | https://platform.uno/docs/articles/features/image.html, https://platform.uno/docs/articles/feature-flags.html#memory-kept-for-undisplayed-images |

---

## R-01 Item list control and virtualization (SC-MENU-003, NFR-PERF-02)

- **Decision**: `ListView` with its default virtualizing `ItemsStackPanel` for the item list (all
  breakpoints), bound to an MVUX `IListFeed<MenuItemCard>`. Item templates have a fixed photo box
  (`Width/Height` from design tokens) so containers are uniformly sized and recycled.
- **Rationale**: U5 states `ListView` and `ItemsRepeater` are both optimized for large lists and
  recommends virtualization. `ListView` additionally gives `ItemClick`, keyboard arrow navigation,
  focus visuals and UIA list semantics out of the box (US-MENU-05 S3, NFR-A11Y-02), which
  `ItemsRepeater` requires us to build. ~60 seed items, but search/"all items" can exceed 100.
- **Alternatives considered**: `ItemsRepeater` + `ItemsRepeaterExtensions` (more layout freedom, but
  no built-in keyboard/selection semantics); `GridView`/`ItemsWrapGrid` for expanded (rejected for R1:
  a single list column next to the categories and cart panel already fills 1024 px; revisit in Layer 3);
  MVUX `PaginatedAsync` (rejected: the whole store menu is one small payload; YAGNI).

## R-02 Category selector (US-MENU-01 S1, S3)

- **Decision**: Compact/Medium: Toolkit `ChipGroup` with `SelectionMode="Single"` inside a horizontal
  `ScrollViewer` above the list (`Menu.CategorySelector`). Expanded: a vertical `ListView` of categories
  in a left column (`Menu.CategoryList`). Both bind two-way to the same `IState<Category> SelectedCategory`;
  only one is visible per breakpoint via `{utu:Responsive}` on `Visibility`.
- **Rationale**: U1: `Single` guarantees exactly one selection, matching "a category is always selected".
  Chips scroll horizontally and meet 44×44 targets with Material chip styles. A vertical list is the
  desktop convention for "categories and items side by side".
- **Alternatives considered**: Toolkit `TabBar` (top style) — built for navigation regions, not data
  selection; `SegmentedControl` — designed for 2–5 fixed segments, does not scroll for 7+ categories;
  `ResponsiveView` swapping whole templates — rebuilds the item list on resize (state/scroll loss).

## R-03 Responsive layout (NFR-PLAT-02)

- **Decision**: One `MenuPage` Grid with three columns (categories · items · cart panel). Column widths
  and visibilities set with `{utu:Responsive Narrow=…, Wide=…}` using the foundation `ResponsiveLayout`
  (F025). Expanded shows the 004 `Cart` view in a `Region.Name="CartPanel"` content region; compact hides it.
  `ItemDetail` is a page on compact and a dialog-sized page (max width token) on expanded.
- **Rationale**: U6: ResponsiveExtension resolves the first layout whose breakpoint matches, falling back
  sensibly; property-level swaps keep the visual tree (no reload).
- **Alternatives considered**: VisualStateManager adaptive triggers (more XAML, duplicated breakpoints);
  platform checks (forbidden by foundation).

## R-04 Availability refresh ≤ 60 s (MENU-FR-010, US-MENU-04 S5)

- **Decision**: `IAvailabilityService.ObserveAvailability(storeId, ct)` returns
  `IAsyncEnumerable<IImmutableList<StoreAvailability>>`. The Api implementation polls
  `/stores/{storeId}/availability` every `AvailabilityRules.RefreshInterval` (30 s) while enumerated;
  the Mock implementation yields immediately on `IMockControl.SetAvailability` and on the same 30 s tick.
  `MenuModel`/`ItemDetailModel` expose it as `Feed.AsyncEnumerable(...)`, re-created per Pickup Store,
  so enumeration (and polling) stops when the page is not visible (model disposed / ct cancelled).
- **Rationale**: 30 s interval leaves headroom for network latency under the 60 s bound. `Core` stays
  free of Uno types (foundation), while MVUX feeds cancel the enumeration on navigation away (U2/U7
  feed lifetime). Availability is merged into item cards with `Feed.Combine` so the menu list itself
  is not reloaded (no scroll jump).
- **Alternatives considered**: Manual `Signal` + `DispatcherTimer` refresh (UI-timer in model, harder to
  test); server push/SignalR (no back-office support, new dependency — VIII); refreshing the whole menu
  feed (resets FeedView to Progress and scroll position).

## R-05 Search and debounce (MENU-FR-013, US-MENU-05)

- **Decision**: `IState<string> SearchText` two-way bound to a `TextBox` (`Menu.SearchBox`).
  `SearchResults` = `SearchText.SelectAsync(async (q, ct) => { await Task.Delay(250, ct); return …; })`.
  MVUX cancels the previous `ct` when the state changes, which yields a natural 250 ms debounce.
  Queries < 2 chars return the browse view. Matching runs in `MenuFilterRules.Search` over the already
  loaded store menu (name, short/long description, ingredients; case/diacritic-insensitive).
  `ApiMenuService.SearchAsync` calls `/menu/search` only when the local menu is not loaded.
- **Rationale**: U2 shows exactly this "state → re-invoke feed" composition. Local matching works
  offline (D-09) and is instant for a ~60–150 item catalog (SC-MENU-004 < 10 s).
- **Alternatives considered**: `AutoSuggestBox` (suggestion popup hides results list; weaker keyboard
  flow on Skia); server-only search (fails offline); Rx `Throttle` (new dependency).

## R-06 Dietary / allergen filtering location (MENU-FR-014, MENU-FR-015)

- **Decision**: Pure function `MenuFilterRules.Matches(MenuItem, MenuFilter)` in `src/HearthCrumb/Core/Rules`
  (AND over Dietary Tags; excludes items whose `Allergens` **or** `MayContain` intersect
  `ExcludedAllergens`). Applied client-side via the ListFeed `Where`/`Select` pipeline (U3: if everything
  is filtered out the feed goes to `None` → empty-state template). Filter UI: Toolkit `ChipGroup`
  `SelectionMode="Multiple"`, Filter chip style (U1). The active `MenuFilter` lives in a singleton
  `MenuSession` so it survives navigation for the session (US-MENU-06 S3). Saved preferences come from
  006 `IAccountService` and are applied once per session with `FromPreferences = true`.
- **Rationale**: Safety-relevant logic must be exhaustively unit-testable without UI (constitution V).
- **Alternatives considered**: Server-side filter query parameters (not usable offline; logic duplicated);
  filtering in XAML/CollectionViewSource (untestable).

## R-07 Allergen presentation and accessibility (MENU-FR-004, NFR-A11Y-04, SC-MENU-001)

- **Decision**: Reuse foundation `AllergenList` control: each Allergen rendered as a text label (icon
  optional, decorative `AccessibilityView="Raw"`), "Contains:" and "May contain:" as separate headed
  lists, and the disclaimer text placed immediately after them. On `ItemDetail` the order is:
  photo → name → price → Availability → **Allergens + disclaimer** → Dietary Tags → description →
  ingredients → calories → Option Groups → quantity → Add to cart. Section headers use
  `AutomationProperties.HeadingLevel`; no-allergen items show "No major allergens declared".
  Dietary Tags use `AvailabilityChip`-style text chips, never color only.
- **Rationale**: Putting allergens above options keeps them on the first screen at compact width
  (SC-MENU-001) and gives screen readers the S4 order (price, allergens, availability-adjacent) through
  natural XAML order.
- **Alternatives considered**: Icon grid of allergens (fails NFR-A11Y-04); collapsible `Expander`
  (hides safety info; extra tap).

## R-08 Images and caching (MENU-FR-002, missing-photo edge case)

- **Decision**: Plain `Image` inside a fixed-aspect container with a branded placeholder
  (`ms-appx:///Assets/Menu/placeholder.png`) shown underneath; `ImageFailed`/null URL leaves the
  placeholder visible, so layout never shifts. Rely on the platform HTTP cache and Uno's Skia decoded-
  image retention (U8); mock mode uses packaged category images under `Assets/Menu/`.
- **Rationale**: No third-party image library needed (VIII). Fixed-size boxes also keep ListView
  container recycling cheap (R-01).
- **Alternatives considered**: Custom disk image cache via `IOfflineCache` (YAGNI for R1; photos are not
  required offline — text, price and allergens are).

## R-09 Item detail hand-off to Cart and edit mode (US-MENU-03, US-CART-01)

- **Decision**: `ItemDetail` is registered with
  `ResultDataViewMap<ItemDetailPage, ItemDetailModel, ItemDetailArgs, CartLine>`.
  `ItemDetailArgs(string MenuItemId, CartLine? EditLine)`: browse mode when `EditLine` is null; edit
  mode pre-selects `EditLine.Options`/`Quantity`. In browse mode "Add to cart" builds a `CartLine`
  (defined in specs/004-cart/data-model.md) and calls 004's `ICartService.AddLineAsync`; in edit mode
  "Update cart line" returns the new `CartLine` with `NavigateBackWithResultAsync` and 004 replaces it.
- **Rationale**: One route covers Menu, Home (001) and Cart (004) entry points; 004 owns cart mutation
  and confirmation (US-CART-01), 002 owns configuration validity (MENU-FR-005..008, 011, 012).
- **Alternatives considered**: Two routes (`ItemDetail`, `EditCartLine`) — duplicated page; passing the
  whole `MenuItem` — stale price/availability, so the id is passed and the item re-fetched per store.

## R-10 Available From → scheduled pickup (MENU-FR-012, US-MENU-04 S3)

- **Decision**: `AvailabilityRules.EvaluateAdd(StoreAvailability, DateTimeOffset? scheduledPickup, now)`
  returns `AddDecision` (`Allowed`, `SoldOut`, `RequiresScheduledPickup(earliest)`, `NotOffered`).
  For `RequiresScheduledPickup`, ItemDetail shows a `ContentDialog` (via `uno-navigation-dialogs`)
  offering "Schedule pickup at or after 11:00"; confirming adds the line and asks 004 to set the Cart's
  Pickup Time to Scheduled with that earliest bound; slot choice is 005's (US-ORDER-03 S3).
- **Rationale**: Keeps the rule pure (null = ASAP) and avoids a Core dependency on 005 types.
- **Alternatives considered**: Silently adding and failing at checkout (violates FR-012).

## R-11 Favorite toggle (MENU-FR-016)

- **Decision**: `ToggleButton`-styled icon+text button bound to a command calling 006
  `IFavoritesService.ToggleAsync(menuItemId)`; optimistic local state with rollback on failure.
  Guests: navigate to 006 `SignIn` with `NavigateForResultAsync`; on a `Member` result, apply the pending
  toggle. Favorite changes arrive as `EntityMessage<Favorite>` (foundation messaging) to keep Menu and
  ItemDetail in sync.
- **Alternatives considered**: Local-only favorites for guests (violates "syncs to their account").

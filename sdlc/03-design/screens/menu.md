# Screens: Menu & Item (group `menu`)

**Specs**: [002-menu](../../../specs/002-menu/spec.md) · **UI contract**: [002 ui-contract](../../../specs/002-menu/contracts/ui-contract.md) · add-to-cart hand-off: [004 ui-contract](../../../specs/004-cart/contracts/ui-contract.md)
**Canvas page**: `menu` · **Boards**: `Menu-Compact`, `Menu-Expanded`, `ItemDetail-Compact`, `ItemDetail-Expanded`, `Menu-States` in [canvas/project](../canvas/project/) · **Manifest**: [menu.json](../canvas/manifests/menu.json)
**Data shown**: Pickup Store Elm Street, Member Maya Chen, Cart of 2 (Latte Large · Oat milk $5.60, Almond croissant $4.75; subtotal $10.35, tax $1.07, total $11.42). Items and ids from the [002 seed](../../../specs/002-menu/data-model.md). Latte Large + Oat = $5.60 (US-MENU-03).

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: menu). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| ItemDetail | [ItemDetail-Compact.png](../mockups/menu/ItemDetail-Compact.png) | [ItemDetail-Expanded.png](../mockups/menu/ItemDetail-Expanded.png) |
| Menu | [Menu-Compact.png](../mockups/menu/Menu-Compact.png) | [Menu-Expanded.png](../mockups/menu/Menu-Expanded.png) |
| States | [Menu-States.png](../mockups/menu/Menu-States.png) | |

**Walking skeleton (interactive)**: `Menu-Compact` category chips switch the grid (setState), the Filters button opens a working filter sheet (tags AND, exclude allergens incl. "may contain", count badge, filter-empty state), favorite hearts toggle, and every card links to `ItemDetail-Compact`. `ItemDetail-Compact` has working option selection (required Size/Milk, Add-ons max 3), a 1–24 quantity stepper, a live total, and **Add to cart** (`<a>` → `Cart-Compact`) that is disabled until Milk is chosen.

**Availability decision (PD-12, R1)**: an Available From item shows the time with an explanation ("Fresh loaves come out of the oven at 11:00 AM… Ordering ahead for a later pickup is coming soon") and a disabled "Add to cart from 11:00 AM". No schedule offer in R1; `ItemDetail.ScheduleDialog` is designed in R2 with US-ORDER-03.

## Menu (US-MENU-01, -04, -05, -06, -07)

**Layout**

| Width | Layout | Uno intent |
|---|---|---|
| Compact (< 600) | TopBar (wordmark, StoreChip, CartBadge) → search box + Filters button (count badge) → horizontally scrolling category `ChipGroup` → active-filter summary (when any) → 2-up product grid → TabBar. Filters open a bottom sheet | `Grid` rows Auto/Auto/Auto/*; `ChipGroup` in horizontal `ScrollViewer`; `ItemsRepeater` + `UniformGridLayout` (`MinItemWidth` 160, 2 columns); `DrawerFlyoutPresenter` bottom for `Menu.FilterPanel` |
| Medium (600–1023) | As compact, wider cards (photo + text side by side), rail nav | `{utu:Responsive}` on the item template |
| Expanded (≥ 1024) | Three regions that wrap: category list (left, ~200) · item column (header: title + "Availability at Elm Street", search, Filters, quick dietary chips + summary; grid auto-fill min 200) · `Menu.CartPanel` (right, ~360) hosting the 004 Cart view with lines, PriceSummary, Go to checkout | `ResponsiveView` Wide template: `Grid` columns `Auto` / `*` / `360`; `ListView` for categories; `ContentControl` region `Cart` for the panel |

**Components**

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Search | SearchBar | `TextBox` `OutlinedTextBoxStyle` + search icon; Ctrl+F and `/` focus it | `Menu.SearchBox`, `Menu.SearchClear` |
| Filters button + count | outlined button + badge | `Button` `OutlinedButtonStyle` + `InfoBadge` | `Menu.FilterButton`, `Menu.FilterCount` |
| Category selector (compact) | Chip filter, single | `ChipGroup SelectionMode=Single` `FilterChipStyle` | `Menu.CategorySelector`, `Menu.Category.<id>` |
| Category list (expanded) | nav list, selected pill | `ListView` `ListViewItemStyle`, selected = `SecondaryContainerBrush` | `Menu.CategoryList`, `Menu.Category.<id>` |
| Product card | ProductCard composite | `CardContentControl` `FilledCardContentControlStyle` (surface-container-low), `KitPhoto` → `Image` + placeholder | `Menu.Item.<id>`, `Menu.ItemPhoto.<id>`, `Menu.ItemName.<id>`, `Menu.ItemDescription.<id>`, `Menu.ItemPrice.<id>` |
| Availability tag | AvailabilityTag composite | `Border` `HC*ContainerBrush` + icon + text (Available / Only N left / Sold out / Available from 11:00 AM) | `Menu.ItemAvailability.<id>` |
| Sold-out alternative | text link in card footer | `HyperlinkButton` / `TextButtonStyle` "Try Almond croissant instead" | `ItemDetail.AlternativeItem.<id>` (opens ItemDetail of the alternative) |
| Favorite toggle | IconButton toggle | `ToggleButton` `IconToggleButtonStyle` on a surface circle | `Menu.ItemFavorite.<id>` |
| Filter sheet | BottomSheet + Chip filter (multi) | `DrawerFlyoutPresenter`; `ChipGroup SelectionMode=Multiple`; Clear all `TextButtonStyle`; "Show N items" `FilledButtonStyle` | `Menu.FilterPanel`, `Menu.FilterTag.<tag>`, `Menu.FilterAllergen.<allergen>`, `Menu.FilterClear`, `Menu.FilterApply` |
| Active filter summary | secondary-container strip | `Border` + `TextBlock` + Clear | `Menu.FilterSummary`, `Menu.FilterClear` |
| Cart side panel (expanded) | surface panel | region `Cart` (004 owns content) | `Menu.CartPanel`, `Cart.Title`, `Cart.Lines`, `Cart.Line.<key>`, `Cart.Checkout` |

**States** (board `Menu-States`, plus inline)

| State | Pattern | AutomationId |
|---|---|---|
| Loading | Skeleton search, chips and 4 cards + `ProgressRing` | `Menu.Loading` |
| No search results | "No results for "zzzz"" + ingredient hint + Browse categories | `Menu.SearchEmpty`, `Menu.SearchEmptyBrowse` |
| No filter matches (inline, Menu-Compact) | "No items match your filters" + Clear filters | `Menu.FilterEmpty`, `Menu.FilterEmptyClear` |
| Error | Error-container card "Couldn't load the menu" + Retry | `Menu.Error`, `Menu.ErrorRetry` |
| Offline | OfflineBanner "You're offline. Showing what we saved at 9:41 AM." + low-stock strip "Availability may be out of date"; cached cards say "Last known: …"; add to cart still allowed (spec edge case), revalidated before checkout | `Menu.AvailabilityStaleNotice` |
| Sold out | Card dimmed 60%, "Sold out" tag, same-category alternative link | `Menu.ItemAvailability.<id>` |
| No Pickup Store | Not drawn: banner "Choose a store to see availability" + Choose a store (→ StorePicker) above the grid; tags hidden | `Menu.StorePrompt`, `Menu.StorePromptChoose` |

**Stories**: US-MENU-01 S1–S3 (bakery order Breads first, chips vs side list), US-MENU-04 S1–S2 (all four tags, sold-out alternative), US-MENU-05 S1–S3 (search box, `/` shortcut, empty state), US-MENU-06 S1–S4 (sheet, AND tags, exclude incl. may-contain, count, "from your preferences" summary on expanded), US-MENU-07 S1 (heart toggles).

## ItemDetail (US-MENU-02, -03, -04, -07)

**Layout**

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Full page (pushed, no TabBar): photo with favorite → name (H1) → price + availability → Allergens card (Contains, May contain, disclaimer) → Dietary Tags → description, ingredients, calories → Option groups. Sticky bottom bar: quantity stepper + Add to cart with total | `ScrollViewer` + `AutoLayout` (Spacing 16); bottom bar in a `Grid` row `Auto` outside the scroller. Allergens are within the first viewport (SC-MENU-001) |
| Expanded | Dialog-sized page (max 640–720, radius 28) centered over a dimmed Menu: photo left, name/price/availability/notice/allergens/tags right (wrap below 600), then description and options full width, bottom bar inline | Navigation dialog route or `ContentDialog`-styled page; `Grid` `*`/`1.4*` with `{utu:Responsive}` to stack |

Reading/focus order follows the contract: Photo → Name → Price → Availability → Allergens → May contain → Disclaimer → Dietary Tags → Description → Ingredients → Calories → Options → Quantity → Total → Add to cart.

**Components**

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Close / back | IconButton / TopBar back | `NavigationBar` back (compact), `IconButtonStyle` close (expanded) | `ItemDetail.Close` |
| Photo | KitPhoto | `Image` + placeholder | `ItemDetail.Photo` |
| Favorite | IconButton toggle | `IconToggleButtonStyle` | `ItemDetail.Favorite` |
| Name, price | text | `HeadlineMedium` (H1, `AutomationProperties.HeadingLevel=Level1`), `TitleMedium` | `ItemDetail.Name`, `ItemDetail.Price` |
| Availability | AvailabilityTag | `Border` `HC*ContainerBrush` + icon + text | `ItemDetail.Availability` |
| Available-from notice | secondary-container banner (PD-12) | `Border` `SecondaryContainerBrush`, `LiveSetting=Polite` | `ItemDetail.AvailableFromNotice` |
| Allergens | outlined text labels (solid = contains, dashed = may contain) | `ItemsRepeater` of bordered `TextBlock` | `ItemDetail.Allergens`, `ItemDetail.Allergen.<a>`, `ItemDetail.MayContain`, `ItemDetail.MayContainAllergen.<a>`, `ItemDetail.NoAllergens` |
| Disclaimer | body-small text | `TextBlock` `BodySmall` | `ItemDetail.AllergenDisclaimer` |
| Dietary Tags | DietaryTag (tertiary container + check) | non-interactive `Chip` | `ItemDetail.DietaryTags`, `ItemDetail.DietaryTag.<tag>` |
| Description, ingredients, calories | text | `BodyMedium` | `ItemDetail.Description`, `ItemDetail.Ingredients`, `ItemDetail.Calories` |
| Option group header | title + Required / Optional / Up to 3 badge | `TextBlock` + `Border` (`PrimaryContainerBrush` for Required) | `ItemDetail.OptionGroup.<g>`, `ItemDetail.OptionGroupRequired.<g>` |
| Single-select option | RadioButton | `RadioButton` (label + modifier "+$0.60" / "Included") | `ItemDetail.Option.<o>` |
| Multi-select option | Checkbox (disabled at max) | `CheckBox` | `ItemDetail.Option.<o>`, `ItemDetail.OptionGroupLimit.<g>` |
| Missing required hint | error text "Choose one to continue" | `TextBlock` `ErrorBrush` | (within `ItemDetail.OptionGroup.latte-milk`) |
| Quantity | QuantityStepper | 2 × `IconButton` 48×48 + value, live region; clamps at 24 | `ItemDetail.QuantityDecrease`, `ItemDetail.Quantity`, `ItemDetail.QuantityIncrease`, `ItemDetail.QuantityLimit` |
| Total + Add to cart | Button filled (disabled until valid) | `FilledButtonStyle`, label "Add to cart · $5.60"; disabled label states the reason ("Choose a milk", "Add to cart from 11:00 AM") | `ItemDetail.Total`, `ItemDetail.AddToCart` (`ItemDetail.UpdateCartLine` in edit mode) |

**States**

| State | Pattern | AutomationId |
|---|---|---|
| Loading / Error | Shared F028 skeleton (photo block + text lines) / ErrorState + Retry | `ItemDetail.Loading`, `ItemDetail.Error`, `ItemDetail.ErrorRetry` |
| Removed from menu | EmptyState "This item is no longer on the menu" + Back to menu | `ItemDetail.Removed`, `ItemDetail.BackToMenu` |
| Sold out (not drawn as its own board) | Sold-out tag, Add to cart disabled "Sold out at Elm Street today", alternative card below the notice | `ItemDetail.SoldOutNotice`, `ItemDetail.Alternative`, `ItemDetail.AlternativeItem.<id>` |
| Available from (Expanded board) | Clock tag + PD-12 notice + disabled add | `ItemDetail.AvailableFromNotice` |
| Required option missing (Compact board, initial) | Required badge + "Choose one to continue", Add disabled | `ItemDetail.OptionGroupRequired.latte-milk` |
| Add-on maximum reached | Remaining checkboxes disabled + "Up to 3 add-ons. Maximum reached…" | `ItemDetail.OptionGroupLimit.latte-addons` |
| Quantity limit | "Maximum 24 per item…" error text | `ItemDetail.QuantityLimit` |
| No allergens (e.g. sparkling-water) | "No major allergens declared" + disclaimer | `ItemDetail.NoAllergens` |
| Guest favorite | Dialog "Sign in to save favorites" Sign in / Not now | `ItemDetail.SignInPrompt`, `ItemDetail.SignInConfirm`, `ItemDetail.SignInCancel` |

**Stories**: US-MENU-02 S1–S4 (Latte: Contains Milk, May contain Tree nuts; Sourdough: Wheat, may contain Sesame; disclaimer above the fold), US-MENU-03 S1–S5 (Milk required with no default, Small pre-selected, live total, add-ons max 3, 24 cap), US-MENU-04 S1 and S3 per PD-12, US-MENU-07 S1.

## Kit requests and open questions

1. **Kit request**: an `AvailabilityTag` and a `ProductCard` kit board would remove the inline copies in Menu-Compact, Menu-Expanded and Cart boards (other groups draw the same tag).
2. **Contract vs brief**: the 002 ui-contract says compact is a "single-column item list"; the design system and this board use a **2-up grid**. Proposal: update the contract's compact row to "2-up grid" (Layer 2).
3. **TabBar on ItemDetail compact**: hidden so the sticky quantity + Add bar owns the bottom edge. Confirm with the PO; the brief keeps the TabBar on pushed pages.
4. **Sold-out alternative id**: the card-level link reuses `ItemDetail.AlternativeItem.<id>`; Layer 2 may want a `Menu.ItemAlternative.<id>` id instead.
5. **Offline add to cart**: the spec allows it (revalidated at checkout); the generic offline pattern disables ordering. Boards follow the spec.

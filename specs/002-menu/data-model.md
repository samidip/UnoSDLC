# Data Model: Menu & Product Catalog (002-menu)

**Phase 1 output** for [plan.md](plan.md). C# immutable records in `src/HearthCrumb.Core/Models/`
(namespace `HearthCrumb.Core.Models`), names per the [glossary](../../sdlc/01-requirements/glossary.md).
`Money` is foundation (F012). Ids are lowercase kebab-case slugs (e.g., `butter-croissant`) and are
reused in AutomationIds. Records expose `Id` so MVUX key equality matches list items.

## Owned entities

### Category — `Models/Category.cs` (MENU-FR-001)

| Field | Type | Rules |
|---|---|---|
| `Id` | `string` | required, unique; one of `breads, pastries, cakes-tarts, cookies-bars, savory, drinks, seasonal` |
| `Name` | `string` | required, display text from back-office |
| `SortOrder` | `int` | ≥ 0, unique; bakery-defined order (MENU-FR-001) |
| `ImageUrl` | `string?` | optional |
| `ActiveFrom` / `ActiveUntil` | `DateOnly?` | both null = always active; used by Seasonal. `ActiveFrom ≤ ActiveUntil` |

### MenuItem — `Models/MenuItem.cs` (MENU-FR-002, -003, -005)

| Field | Type | Rules |
|---|---|---|
| `Id` | `string` | required, unique slug |
| `CategoryId` | `string` | must reference a `Category.Id` |
| `Name` | `string` | required, ≤ 80 chars |
| `ShortDescription` | `string` | required, ≤ 140 chars (list card, MENU-FR-002) |
| `Description` | `string` | required (detail) |
| `PhotoUrls` | `ImmutableList<string>` | 0..n; empty → placeholder (edge case) |
| `BasePrice` | `Money` | > 0; the Pickup Store's price when loaded per store (D-05), else catalog price |
| `Ingredients` | `ImmutableList<string>` | ≥ 1 |
| `Allergens` | `ImmutableHashSet<Allergen>` | may be empty → "No major allergens declared" (US-MENU-02 S3) |
| `MayContain` | `ImmutableHashSet<Allergen>` | disjoint from `Allergens` |
| `DietaryTags` | `ImmutableHashSet<DietaryTag>` | consistency: `NutFree` ⇒ no `TreeNuts`/`Peanuts` in `Allergens ∪ MayContain`; `DairyFree`/`Vegan` ⇒ no `Milk`; `Vegan` ⇒ no `Eggs`/`Fish`/`Shellfish`; `GlutenFree` ⇒ no `Wheat` (validated by `MenuCatalogRules.Validate`, seed test) |
| `CaloriesPerServing` | `int` | ≥ 0 |
| `OptionGroups` | `ImmutableList<OptionGroup>` | ordered; may be empty |
| `SortOrder` | `int` | order within category |

### OptionGroup and Option — `Models/OptionGroup.cs` (MENU-FR-005)

| OptionGroup field | Type | Rules |
|---|---|---|
| `Id` | `string` | unique within item, e.g. `latte-size` |
| `Name` | `string` | e.g. "Size", "Milk", "Add-ons" |
| `IsRequired` | `bool` | `IsRequired ⇔ MinSelections ≥ 1` |
| `MinSelections` | `int` | 0 ≤ Min ≤ Max |
| `MaxSelections` | `int` | ≥ 1; `Max == 1` ⇒ single-select |
| `Options` | `ImmutableList<Option>` | ≥ 1; count(`IsDefault`) ≤ `MaxSelections` |
| `IsSingleSelect` | `bool` (computed) | `MaxSelections == 1` |

| Option field | Type | Rules |
|---|---|---|
| `Id` | `string` | globally unique, e.g. `latte-milk-oat` |
| `Name` | `string` | |
| `PriceModifier` | `Money` | ≥ 0 (USD) |
| `IsDefault` | `bool` | pre-selected on open (US-MENU-03 S4) |
| `IsAvailable` | `bool` | unavailable options are shown disabled with text "Unavailable" |

### Allergen, DietaryTag — `Models/Allergen.cs`, `Models/DietaryTag.cs` (MENU-FR-004, -014)

```csharp
public enum Allergen { Milk, Eggs, Fish, Shellfish, TreeNuts, Peanuts, Wheat, Soybeans, Sesame }
public enum DietaryTag { Vegan, Vegetarian, GlutenFree, DairyFree, NutFree }
```
Wire format (API/seed/AutomationId keys): kebab-case (`tree-nuts`, `gluten-free`). Display text is
localized via x:Uid resources `Allergen.<Value>` / `DietaryTag.<Value>` (NFR-L10N-01).

### Availability and StoreAvailability — `Models/Availability.cs`, `Models/StoreAvailability.cs` (MENU-FR-009..012)

```csharp
public enum Availability { Available, LowStock, SoldOut, NotOffered, AvailableFrom }
public sealed record StoreAvailability(string MenuItemId, string StoreId, Availability Status,
    DateTimeOffset? AvailableFrom, DateTimeOffset UpdatedAt);
```
Rules: `AvailableFrom` non-null **iff** `Status == AvailableFrom`. An item with no row for the store is
treated as `Available`. Store-local time; displayed with NFR-L10N-02 formatting ("Available from 11:00 AM").

State transitions (driven by back-office / `IMockControl.SetAvailability`; the app never writes):

```text
AvailableFrom(t) ──now ≥ t──▶ Available ──▶ LowStock ──▶ SoldOut
     ▲                          ▲   ▲──────────┘ (restock)  │
     └──────── next Daily Bake ─┴───────────────────────────┘
NotOffered: static per store, hidden (MENU-FR-009). AvailabilityRules.Effective(...) maps
AvailableFrom(t) with now ≥ t to Available client-side so the UI is correct between polls.
```

### MenuFilter — `Models/MenuFilter.cs` (MENU-FR-013..015)

| Field | Type | Rules |
|---|---|---|
| `DietaryTags` | `ImmutableHashSet<DietaryTag>` | AND logic |
| `ExcludedAllergens` | `ImmutableHashSet<Allergen>` | excludes `Allergens ∪ MayContain` |
| `FromPreferences` | `bool` | true when pre-applied from 006 Preferences (US-MENU-06 S4) |
| `ActiveCount` | `int` (computed) | `DietaryTags.Count + ExcludedAllergens.Count` (US-MENU-06 S3 badge) |
`MenuFilter.Empty` static instance.

### OptionSelection — `Models/OptionSelection.cs` (MENU-FR-005..008; hand-off to 004)

```csharp
public sealed record OptionSelection(string OptionGroupId, ImmutableList<string> OptionIds);
```
The chosen Options for one Option Group. Equality is order-insensitive on `OptionIds` (sorted on
construction) so 004 can merge identical configurations (US-CART-01 S2).

### StoreMenu — `Models/StoreMenu.cs` (API payload)

`StoreMenu(string? StoreId, ImmutableList<Category> Categories, ImmutableList<MenuItem> MenuItems, DateTimeOffset UpdatedAt)`.
`StoreId == null` = store-agnostic catalog (US-MENU-01 S4). `UpdatedAt` drives the offline "last updated" label.

### Presentation-only records (app project, not Core)

- `MenuItemCard(MenuItem MenuItem, Money DisplayPrice, bool IsFromPrice, StoreAvailability? Availability, bool IsFavorite)` in `Presentation/Menu/MenuItemCard.cs`.
- `ItemDetailArgs(string MenuItemId, CartLine? EditLine)` in `Presentation/Menu/ItemDetailArgs.cs` — route data for `ItemDetail`.

## Referenced entities (not owned)

| Entity | Owner | Used for |
|---|---|---|
| `Store`, Pickup Store selection | specs/003-stores/data-model.md | `StoreId` scoping prices/availability; "choose a store" prompt |
| `CartLine` | specs/004-cart/data-model.md | ItemDetail output / edit-mode input. 002 relies on: `Id`, `MenuItemId`, `StoreId`, `ImmutableList<OptionSelection> Options`, `int Quantity`, `Money UnitPrice`, `string? Note` |
| `PickupTime` | specs/005-order/data-model.md | ASAP vs Scheduled for `AvailabilityRules.EvaluateAdd` |
| `Favorite`, `Preferences` (dietary), `Member` | specs/006-customer-account/data-model.md | Favorite toggle (US-MENU-07), pre-applied filters (US-MENU-06 S4) |

Relationships: `Category 1─* MenuItem 1─* OptionGroup 1─* Option`; `MenuItem *─* Store` via
`StoreAvailability`; `MenuItem 1─* CartLine` (004); `Member *─* MenuItem` via `Favorite` (006).

## Core rule classes — `src/HearthCrumb.Core/Rules/`

Static, pure, deterministic (time passed in). Each public method carries its `// MENU-FR-NNN` comment.

| Class (file) | Methods | Enforces |
|---|---|---|
| `MenuCatalogRules` (`MenuCatalogRules.cs`) | `VisibleCategories(StoreMenu, IReadOnlyDictionary<string,StoreAvailability>?, DateOnly today)` — ordered by `SortOrder`, hides inactive Seasonal and categories with zero visible items; `ItemsInCategory(...)` ordered by `SortOrder`; `Validate(StoreMenu)` → list of data errors (tag/allergen consistency, option group invariants) | MENU-FR-001, -002, -009 |
| `PricingRules` (`PricingRules.Menu.cs`, `static partial class` — 004 adds `PricingRules.Cart.cs`) | `FromPrice(MenuItem)` → (`Money price`, `bool isFrom`) = base + cheapest required modifiers, `isFrom` if any modifier > 0; `UnitPrice(MenuItem, IEnumerable<OptionSelection>)`; `Total(MenuItem, selections, int quantity)` | MENU-FR-002, -006 |
| `ItemSelectionRules` (`ItemSelectionRules.cs`) | `MaxQuantityPerLine = 24` (D-06); `Defaults(MenuItem)`; `Toggle(MenuItem, selections, groupId, optionId)` → `SelectionChange(selections, bool MaxReached)` (single-select replaces; multi-select refuses beyond Max); `IsOptionEnabled(...)`; `UnsatisfiedRequiredGroups(...)`; `CanAdd(MenuItem, selections, quantity)`; `ClampQuantity(int)` → `(int value, bool limited)` | MENU-FR-005, -007, -008 |
| `AvailabilityRules` (`AvailabilityRules.cs`) | `RefreshInterval = 30 s`; `MaxStaleness = 60 s`; `Effective(StoreAvailability?, now)`; `IsVisible(...)` (NotOffered hidden); `EvaluateAdd(StoreAvailability?, DateTimeOffset? scheduledPickup, DateTimeOffset now)` → `AddDecision`; `SuggestAlternative(MenuItem soldOut, StoreMenu, availability)` → first Available/LowStock item in same category, sharing most Dietary Tags, else null | MENU-FR-009, -010, -011, -012 |
| `MenuFilterRules` (`MenuFilterRules.cs`) | `MinSearchLength = 2`; `Search(IEnumerable<MenuItem>, string query)` over name, descriptions, ingredients (case- and diacritic-insensitive, ranked name-first); `Matches(MenuItem, MenuFilter)`; `FromPreferences(IEnumerable<DietaryTag>, IEnumerable<Allergen>)` | MENU-FR-013, -014, -015 |

`AddDecision` (`Models/AddDecision.cs`): `abstract record AddDecision` with cases `Allowed`, `SoldOut`,
`NotOffered`, `RequiresScheduledPickup(DateTimeOffset Earliest)`.

## Service interfaces (signatures filled into foundation files F013)

```csharp
// src/HearthCrumb.Core/Services/IMenuService.cs (owner 002)
public interface IMenuService {
    ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct);           // MENU-FR-001, -017 (offline cache)
    ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct); // null = removed
    ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct); // MENU-FR-013
}
// src/HearthCrumb.Core/Services/IAvailabilityService.cs (owner 002)
public interface IAvailabilityService {
    ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct);
    IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, CancellationToken ct); // MENU-FR-010
}
```
Mock (`MockMenuService`, `MockAvailabilityService`) read `Seed/menu.json` + `Seed/availability.json`
and honor `IMockControl` (`SetAvailability`, `SetOffline`, `SetNow`). Api implementations call
[contracts/menu-api.yaml](contracts/menu-api.yaml) and write successful responses to `IOfflineCache`
keys `menu:{storeId|catalog}` and `availability:{storeId}`.

## Seed data — `src/HearthCrumb.Data/Mock/Seed/menu.json`, `availability.json`

61 items in 7 categories (Breads 9, Pastries 10, Cakes & Tarts 8, Cookies & Bars 9, Savory 8,
Drinks 12, Seasonal 5). Required fixtures for acceptance tests:

| Fixture | Purpose |
|---|---|
| `latte` (Drinks, base $4.25; Allergens Milk; MayContain TreeNuts because of the almond-milk option). Groups: `latte-size` required single (`latte-size-small` default $0 / `latte-size-large` +$0.75); `latte-milk` required single, **no default** (`latte-milk-whole` / `latte-milk-oat` +$0.60 / `latte-milk-almond` +$0.60); `latte-addons` optional multi max 3 (`latte-addon-shot` +$1.00, `latte-addon-vanilla` +$0.50, `latte-addon-caramel` +$0.50, `latte-addon-hazelnut` +$0.50) | US-MENU-03 S1–S5 ("from $4.25"; Large+Oat = $5.60) |
| `butter-croissant` (Pastries; Milk, Eggs, Wheat) | US-MENU-04 S2 Sold Out; alternative `almond-croissant`/`pain-au-chocolat` |
| `sourdough-loaf` (Breads; Wheat) Available From 11:00 at `elm-street` | US-MENU-04 S3 |
| `cinnamon-roll`, `cinnamon-raisin-bread`, `snickerdoodle` (cinnamon in ingredients/description) | US-MENU-05 S1 |
| `flourless-chocolate-cake` (GlutenFree, Vegetarian; Eggs, Milk), `vegan-gf-brownie` (Vegan, GlutenFree, DairyFree; may contain TreeNuts) | US-MENU-06 S1–S2 |
| `sparkling-water` (no allergens) | US-MENU-02 S3 |
| `pistachio-macaron` NotOffered at `elm-street` | US-MENU-04 S4 |
| Seasonal (`ActiveFrom 2026-11-20`, `ActiveUntil 2027-01-06`) | Seasonal hidden when out of window (`SetNow`) |

Store ids (`elm-street`, `pike-place`, …) must match `Seed/stores.json` owned by 003 (IC-04); `pike-place`
overrides prices (+$0.25 on Drinks) for the "price differs by store" edge case.

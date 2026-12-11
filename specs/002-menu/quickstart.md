# Quickstart: Menu & Product Catalog (002-menu)

Run and validate each story's Independent Test against the **running app** (constitution IV), using
mock data. Conventions and DevPanel per the [foundation plan](../../sdlc/02-planning/foundation/plan.md);
AutomationIds per [contracts/ui-contract.md](contracts/ui-contract.md).

## 1. Run

```bash
# appsettings.development.json → "DataMode": "Mock" (Debug default)
dotnet build src/HearthCrumb/HearthCrumb.csproj -f net10.0-desktop
dotnet test tests/HearthCrumb.Core.Tests --filter "FullyQualifiedName~Menu"
dotnet test tests/HearthCrumb.Data.Tests --filter "FullyQualifiedName~Menu"
dotnet test tests/HearthCrumb.UITests   --filter "FullyQualifiedName~Menu"   # per target, PD-06
```

Uno App MCP (agents): call `uno_discover_tools` once, then (exact names from discovery)
`uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: <TFM>, connectionTimeoutSeconds: 120)`
with `net10.0-desktop`, `net10.0-browserwasm`, `net10.0-android`. Locate elements with
`uno_app_find_elements` by AutomationId, act with click/type/key tools, capture `uno_app_screenshot`.
Close with `uno_app_close` before switching target.

**Widths**: compact = Android phone emulator (and desktop window < 600 px); expanded = Desktop and
WebAssembly at ≥ 1280 px. Every story: one screenshot per width per target, named
`002-<story>-<target>-<compact|expanded>.png`.

## 2. Mock setup (DevPanel / IMockControl)

Open DevPanel (Account → tap version label 7×, or `DevPanel` route in Debug). Preferred: type a
scenario in `DevPanel.Scenario` and press `DevPanel.ApplyScenario` (Foundation change request 2).
Equivalent individual `IMockControl` calls are listed for each scenario.

| Scenario | Effect (IMockControl) |
|---|---|
| `menu-baseline` | `SetNow(2026-12-07 09:30 local)`, Pickup Store `elm-street`, seed availability, Guest |
| `menu-us04-availability` | baseline + `SetAvailability("elm-street","butter-croissant",SoldOut)` + `SetAvailability("elm-street","sourdough-loaf",AvailableFrom,11:00)` |
| `menu-guest` | baseline, `SignInAs(null)` |
| `menu-member-gf` | baseline, `SignInAs("rosa")` (006 seed Member with Preferences: Gluten-Free) |
| `menu-large` | baseline + 150 generated items (performance) |
| no store | baseline then clear Pickup Store (003 DevPanel action / fresh install) |
| offline | any + `SetOffline(true)` |

## 3. Validate each story

### US-MENU-01 Browse by category (`menu-baseline`)
1. Open Menu tab (`Main.Tab.Menu`). Expect `Menu.Category.breads` … `Menu.Category.seasonal` in order; first selected; `Menu.ItemList` shows Breads (S1).
2. Click `Menu.Category.drinks`. Expect `Menu.Item.latte` with `Menu.ItemPhoto.latte`, `Menu.ItemName.latte`, `Menu.ItemDescription.latte`, `Menu.ItemPrice.latte` = "from $4.25" (S2).
3. Compact: `Menu.CategorySelector` visible above list, `Menu.CategoryList` absent. Expanded: `Menu.CategoryList` left of `Menu.ItemList`, `Menu.CartPanel` visible (S3).
4. Clear Pickup Store: `Menu.StorePrompt` visible, no `Menu.ItemAvailability.*` elements; `Menu.StorePromptChoose` opens `StorePicker` (S4).

### US-MENU-02 Item details and allergens (`menu-baseline`)
1. Open `Menu.Item.butter-croissant`. Expect `ItemDetail.Photo`, `Name`, `Description`, `Price`, `Ingredients`, `Allergens`, `MayContain`, `DietaryTags`, `Calories` (S1).
2. Expect `ItemDetail.Allergen.milk`, `.eggs`, `.wheat` with text; `ItemDetail.AllergenDisclaimer` within the first viewport screenshot at compact (S2).
3. Open `sparkling-water`: `ItemDetail.NoAllergens` + `ItemDetail.AllergenDisclaimer` (S3).
4. Visual tree / automation order: Name → Price → Availability → Allergens → Disclaimer (S4).
5. Edge: DevPanel `RemoveMenuItem("butter-croissant")` with detail open → `ItemDetail.Removed`, `ItemDetail.BackToMenu`.

### US-MENU-03 Options and price (`menu-baseline`)
1. Open `latte`. `ItemDetail.Option.latte-size-small` selected (S4); `ItemDetail.OptionGroupRequired.latte-milk` shown; `ItemDetail.AddToCart` disabled (S1).
2. Click `latte-size-large`, `latte-milk-oat` → `ItemDetail.Total` "$5.60", Add enabled; `QuantityIncrease` → "$11.20" (S2).
3. Select 3 add-ons → 4th `ItemDetail.Option.latte-addon-hazelnut` disabled, `ItemDetail.OptionGroupLimit.latte-addons` visible (S3).
4. Type 25 into `ItemDetail.Quantity` → value 24, `ItemDetail.QuantityLimit` visible (S5).
5. Edit mode (after 004 US-CART-02): open the line from Cart → options pre-selected, `ItemDetail.UpdateCartLine` shown.

### US-MENU-04 Availability (`menu-us04-availability`)
1. `Menu.ItemAvailability.butter-croissant` = "Sold out"; `Menu.Category.breads` → `Menu.ItemAvailability.sourdough-loaf` = "Available from 11:00 AM"; a LowStock item shows "Only a few left" (S1).
2. Open butter-croissant: `ItemDetail.SoldOutNotice`, Add disabled, `ItemDetail.AlternativeItem.<id>` (same category) opens that item (S2).
3. Open sourdough-loaf (ASAP, 09:30) → Add → `ItemDetail.ScheduleDialog` offering ≥ 11:00 (with `ScheduledPickup` flag on) or the explanation text (flag off) (S3).
4. `Menu.Item.pistachio-macaron` absent (S4).
5. With Menu open, DevPanel `SetAvailability("elm-street","cinnamon-roll",SoldOut)` → chip updates in ≤ 60 s without refresh; time it (S5).
6. `SetOffline(true)` → `Menu.AvailabilityStaleNotice` + `OfflineBanner` with last updated (MENU-FR-017).

### US-MENU-05 Search (`menu-baseline`)
1. Type "ci" then "cinnamon" in `Menu.SearchBox` → `Menu.SearchResults` contains `cinnamon-roll`, `cinnamon-raisin-bread`, `snickerdoodle` (S1).
2. "zzzz" → `Menu.SearchEmpty`; `Menu.SearchEmptyBrowse` returns to categories (S2).
3. Desktop/Web: press Ctrl+F (focus box), type, Down arrow into results, Enter opens ItemDetail; no pointer used (S3).

### US-MENU-06 Dietary filters (`menu-baseline`, then `menu-member-gf`)
1. `Menu.FilterButton` → `Menu.FilterTag.gluten-free` + `Menu.FilterTag.vegan` → only `vegan-gf-brownie` (S1).
2. Add `Menu.FilterAllergen.tree-nuts` → brownie hidden (may contain) → `Menu.FilterEmpty` (S2).
3. Go to Home and back → filters still on, `Menu.FilterCount` = "3" (S3).
4. Apply `menu-member-gf`, reopen app → Gluten-Free pre-applied, `Menu.FilterSummary` mentions preferences; `Menu.FilterClear` removes it (S4).

### US-MENU-07 Favorites (`menu-guest`, then Member)
1. Guest: click `Menu.ItemFavorite.latte` → `ItemDetail`/Menu sign-in prompt → `SignInConfirm` → sign in with mock Member → latte shows favorited (S2).
2. Member: toggle `ItemDetail.Favorite` on `butter-croissant` → state flips immediately; open `Favorites` (006) → item listed (S1).

## 4. Done criteria per story

Unit + mock + UI tests green for the story; every step above observed on Desktop, WebAssembly and
Android with compact and expanded screenshots attached to the iteration demo (PD-07).

## 5. Performance record (filled by Polish task)

| Target | Scenario | Scroll (dropped frames) | ItemDetail open (ms) | Date |
|---|---|---|---|---|
| Android | `menu-large` | | | |
| WebAssembly | `menu-large` | | | |
| Desktop | `menu-large` | | | |

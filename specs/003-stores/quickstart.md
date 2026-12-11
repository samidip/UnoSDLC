# Quickstart: Validate Store Picker (003-stores)

**Plan**: [plan.md](plan.md) · **UI contract**: [contracts/ui-contract.md](contracts/ui-contract.md)
**Prerequisites**:
- Foundation F001–F038 complete
- FCR-01 (`IMockControl` store and location actions) available
- `DataMode=Mock` (the Debug default, set in `src/HearthCrumb/appsettings.development.json`)

## 1. Build and unit tests

```bash
dotnet test tests/HearthCrumb.Core.Tests --filter "FullyQualifiedName~Stores"   # StoreHoursRules (SC-STORE-004), search, selection, links
dotnet test tests/HearthCrumb.Data.Tests --filter "FullyQualifiedName~Stores"   # mock services, PickupStoreService, contract
dotnet test tests/HearthCrumb.UITests   --filter "FullyQualifiedName~Stores"    # US_STORE_01..05 (per iteration on Desktop, WASM, Android)
```

All tests must pass before the running-app checks below.

## 2. Start the app with the Uno App MCP

Use the Uno App MCP. Never use `dotnet run`. Exact interaction and screenshot tool names come from `uno_discover_tools`.

| Target | Call |
|---|---|
| Desktop | `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-desktop", connectionTimeoutSeconds: 120)` |
| WebAssembly | same, with `targetFramework: "net10.0-browserwasm"` |
| Android | same, with `targetFramework: "net10.0-android"` (emulator running) |

Switch targets with `uno_app_close`, then `uno_app_start`. After XAML/C# edits, call
`uno_app_hot_reload_status(file, waitForMs: 10000)`. Do not restart.

## 3. Set up the world (DevPanel / `IMockControl`)

Open DevPanel (7 taps on the version label in Account, F035). Then drive it by AutomationId:

| Action | AutomationId | Typical values |
|---|---|---|
| Set the clock (store-local times in `America/Los_Angeles`) | `DevPanel.SetNow` | `2026-12-18T09:00-08:00` (Christmas within 14 days); `2026-12-18T14:35-08:00` (`university-district` closing soon); `2026-12-19T00:30-08:00` (Sat 00:30, `capitol-hill` open across midnight); `2026-12-20T10:00-08:00` (Sunday, `ballard` closed) |
| Simulate location | `DevPanel.SetLocation` | `NotDetermined`; `Granted` + `47.6101,-122.3421` (downtown); `Denied`; `ServicesOff`; `Granted` + `47.6588,-117.4260` (Spokane, > 50 mi) |
| Stop a store accepting orders | `DevPanel.SetStoreAcceptingOrders` | `queen-anne` is seeded as not accepting. Toggle others as needed |
| Deactivate a store | `DevPanel.SetStoreActive` | `elm-street`, `false` |
| Go offline | `DevPanel.SetOffline` | `true` |
| Read the last launched URI | `DevPanel.LastLaunchedUri` | read-only text |

Clock and location changes take effect at the next StorePicker open. Use navigate back, then reopen it.

## 4. Validate each story's Independent Test

For each story:
- Run on Desktop, WebAssembly, and Android.
- Assert with element lookups by AutomationId (`uno_app_find_elements`), not by pixels.
- Capture one screenshot at **compact** (≈ 400 px wide; Android portrait) and one at **expanded** (≥ 1280 px; Desktop/WASM window).

The steps below are the manual mirror of `tests/HearthCrumb.UITests/Stores/US_STORE_0nTests.cs`.

### US-STORE-03: Find a store without sharing location (I1)
1. `SetLocation(Denied)`. Open StorePicker from `Main.StoreChip`. Expect `StorePicker.SearchBox` focused and no `StorePicker.LocationPrompt`.
2. Type `98101` into `StorePicker.SearchBox` and click `StorePicker.SearchButton`. Expect `StorePicker.ResultsNote` = "Showing stores near Seattle, WA 98101", with `StorePicker.Store.elm-street` first and its `.Distance` ascending down the list (S1).
3. Search `Ballard`. Expect `StorePicker.Store.ballard` first (S1, name match).
4. Search `zzzz`. Expect `StorePicker.ResultsNote` = "No stores near zzzz" and all 12 stores alphabetical (S2).
5. Click `StorePicker.SeeAll`. Expect 12 `StorePicker.Store.*` items (S3).
6. Screenshot compact and expanded.

### US-STORE-02: Choose my Pickup Store (I1)
1. On StorePicker (opened from `Main.StoreChip`), click `StorePicker.Store.elm-street.OrderFromHere`. Expect a return to Menu, with `Main.StoreChip.Name` = "Elm Street" (S1).
2. `uno_app_close`, then `uno_app_start`. Expect `Main.StoreChip.Name` still "Elm Street" (S2). Member sync is checked after 006 US-ACCT-02 lands (sign in on a second target and expect the same store).
3. Add any item to the Cart (004). Reopen StorePicker and click `StorePicker.Store.pike-place.OrderFromHere`. Expect `StorePicker.SwitchWarning`. Click `.Confirm`. Expect `Main.StoreChip.Name` = "Pike Place" and Cart revalidation by 004 (S3).
4. Reopen StorePicker. Expect `StorePicker.Store.queen-anne.NotAccepting` = "Oven maintenance: back tomorrow" and `.OrderFromHere` disabled (S4).
5. Edge case: `SetStoreActive(elm-street,false)` with Elm Street selected, then restart. Expect `Main.StoreChip` in needs-attention state.
6. Screenshot compact and expanded.

### US-STORE-01: Find stores near me (I2)
1. `SetNow(2026-12-18T14:35-08:00)`, `SetLocation(Granted, 47.6101,-122.3421)`. Open StorePicker. Expect the list sorted by `.Distance`, with each item showing `.Name`, `.Address`, `.Distance`, and `.Status` (S1).
2. Expect `StorePicker.Store.university-district.Status` = "Closing soon" and `StorePicker.Store.pike-place.Status` = "Open until 6pm" (S4).
3. `SetLocation(NotDetermined)`. Reopen. Expect `StorePicker.LocationPrompt` with `.UseLocation` and `.SearchInstead` *before* any OS prompt (S2). On Android/WASM with the real seam (`DataMode=Api` dev build), confirm the OS/browser prompt appears only after `.UseLocation`.
4. `SetLocation(Denied)`. Reopen twice. Expect manual search, no `StorePicker.LocationPrompt`, and no `StorePicker.UseLocationLink` (S3).
5. Edge cases: `ServicesOff` → `StorePicker.LocationHelp`. Spokane position → `StorePicker.ResultsNote` = "No stores nearby" plus the full list. `SetOffline(true)` → `StorePicker.Offline` with "last updated".
6. Screenshot compact and expanded.

### US-STORE-04: View store details and hours (I5)
1. `SetNow(2026-12-18T09:00-08:00)`. Open StorePicker and click `StorePicker.Store.pike-place.Details`.
2. Expect `StoreDetail.Address`, `.Phone`, `.Photo`, 7 `StoreDetail.Hours.*` rows (the `friday` row labeled "Today"), and `StoreDetail.Amenity.*` items (S1).
3. Expect `StoreDetail.SpecialHours` above `StoreDetail.Hours`, with `StoreDetail.SpecialHours.2026-12-24` and `.2026-12-25` (S2).
4. Click `StoreDetail.Directions`:
   - Desktop/WASM: a browser tab opens with the Google Maps URL.
   - Android: the maps chooser opens.
   - In every case, `DevPanel.LastLaunchedUri` shows the URI (S3).
5. Desktop/WASM: expect `StoreDetail.CopyPhone`. Click it and expect `StoreDetail.PhoneCopied`. Android phone: click `StoreDetail.Phone` and expect the dialer with the number (S4).
6. Screenshot compact and expanded.

### US-STORE-05: Browse stores on a map (I7, after the PD-09 spike)
1. Compact: click `StorePicker.ViewToggle.Map`. Expect `StorePicker.Map` centered on the location or the search origin (S1).
2. Click `StorePicker.Store.elm-street.ShowOnMap` (or tap the marker). Expect `StorePicker.MapSummary` with `.Name`, `.Status`, `.Distance`, `.OrderFromHere`, and `.Details` (S2).
3. Expanded (≥ 1024): expect `StorePicker.List` and `StorePicker.Map` both visible, and no `StorePicker.ViewToggle` (S3).
4. With keyboard only (Desktop/WASM), Tab through `StorePicker.List` and choose a store without touching the map. Expect `StorePicker.Map` to have its accessible name (S4).
5. Screenshot compact (map view) and expanded (side by side).

## 5. Done criteria

- All `Stores` tests are green.
- Every scenario above has been observed on Desktop, WebAssembly, and Android, with screenshots attached to the Layer 4 evidence.
- `node sdlc/02-planning/scripts/validate-plan.mjs --spec 003-stores --check` reports 0 errors.

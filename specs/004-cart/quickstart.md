# Quickstart: Validate the Shopping Cart (004-cart)

**Plan**: [plan.md](plan.md) · **UI contract**: [contracts/ui-contract.md](contracts/ui-contract.md)

## 1. Run in Mock mode

1. Prerequisite: foundation F001–F038 done; FCR-CART-1..3 applied (plan.md).
2. `src/HearthCrumb/appsettings.development.json`: `"DataMode": "Mock"`, `"Cart": { "MaxPerLine": 24, "MaxPerCart": 100, "SyncIntervalSeconds": 5 }`.
3. Unit tests: `dotnet test tests/HearthCrumb.Core.Tests --filter FullyQualifiedName~Cart` and `dotnet test tests/HearthCrumb.Data.Tests --filter FullyQualifiedName~Cart`.
4. UI tests: `dotnet test tests/HearthCrumb.UITests --filter FullyQualifiedName~Cart`.
5. Start the app with the Uno App MCP (never `dotnet run`):
   `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-desktop", connectionTimeoutSeconds: 120)`.
   Repeat each story check with `net10.0-browserwasm` and `net10.0-android` (`uno_app_close` between platforms).
   If only `uno_health`/`uno_discover_tools`/`uno_execute_tool` are listed, call `uno_discover_tools` once and run the
   tools below through `uno_execute_tool`.

Seed data: Pickup Store `store-downtown` (tax 8.75 %) and `store-riverside`; items `latte`
(Size Small/Large, Milk Whole/Oat), `butter-croissant`, `sourdough-loaf`, `almond-croissant`
(substitute for butter-croissant); Member `daniel@example.com` / `Test123!` with a seeded Member
Cart in `carts.json`; promos `WELCOME10` (10 %, valid), `SPRING5` (expired), `BIG20` (min $20).

## 2. IMockControl setup per scenario (via DevPanel, AutomationIds `DevPanel.<Action>`)

| Scenario | Action |
|---|---|
| Sold out (US-CART-04 S1) | `SetAvailability(store-downtown, butter-croissant, SoldOut)` |
| Not offered after store switch (US-CART-04 S3) | `SetAvailability(store-riverside, latte, NotOffered)`, then choose `store-riverside` |
| Price change (US-CART-04 S2) | `SetPrice(store-downtown, sourdough-loaf, $9.50)` (FCR-CART-2) |
| Option out (US-CART-04 S4) | `SetOptionAvailability(store-downtown, milk-oat, false)` (FCR-CART-2) |
| Offline edits (edge case) | `SetOffline(true)` … edit … `SetOffline(false)` |
| 7-day expiry (US-CART-03 S4) | `SetNow(now + 7 days)` then restart |
| Remote change (US-CART-03 S2, single process) | `SimulateRemoteCartChange(daniel, latte, 3)` (FCR-CART-2) |

## 3. Story validation with the Uno App MCP

For each story: locate elements with `uno_app_find_elements` by AutomationId, act with the click /
type tools, assert text/visibility, and capture `uno_app_screenshot` at **Compact (≈400×800)** and
**Expanded (≈1280×800)** window sizes (desktop resize; WASM browser window; Android portrait vs.
tablet emulator). Save screenshots under `sdlc/04-development/evidence/cart/<StoryId>-<platform>-<width>.png`.

### US-CART-01: Add an item to my cart
1. Menu → `Menu.Item.latte` → ItemDetail: choose Large, Oat, `ItemDetail.Quantity` = 2 → `ItemDetail.AddToCart`.
2. Expect `CartBadge.AddedConfirmation` with `CartBadge.ViewCart`; `CartBadge.Count` = "2"; its accessible name is "Cart, 2 items".
3. Add the same config again ×1 → `CartBadge.Count` = "3", Cart shows only `Cart.Line.latte` with quantity 3.
4. Tap `ItemDetail.AddToCart` 5× rapidly → the count grows by exactly one quantity per completed add (no duplicate lines).
5. Set quantity to 24 on a line then add more → `CartBadge.LimitMessage` explains 24 per line; fill to 100 items → 100-item explanation.

### US-CART-02: Review and edit my cart
1. Build 3 lines (latte, butter-croissant, sourdough-loaf). Open `CartBadge.Button`.
2. Each line shows `.Photo`, `.Name`, `.Options`, `.Quantity`, `.Price`; `Cart.Subtotal`, `Cart.EstimatedTax`, `Cart.EstimatedTotal` present.
3. `Cart.Line.latte.Increase` → line price and totals update immediately. Set `Cart.Line.sourdough-loaf.Quantity` to 0 → `Cart.RemoveConfirm` → `Cart.RemoveConfirm.Remove`.
4. `Cart.Undo` visible ≥ 5 s → tap → line restored in its position.
5. `Cart.Line.latte.Edit` → ItemDetail pre-filled → change to Small → `ItemDetail.Save` → same line updated in place.
6. Remove all lines → `Cart.Empty` + `Cart.BrowseMenu`.
7. Expanded on Menu: `Cart.Lines` renders beside the menu (side panel). Compact: full page. Screenshot both.

### US-CART-03: Keep my cart between visits and devices
1. Guest: add 2 lines, `uno_app_close`, `uno_app_start` → same lines and totals.
2. Single-process sync: sign in as Daniel, run `DevPanel.SimulateRemoteCartChange` → within 10 s `Cart.Line.latte.Quantity` = 3.
3. Merge: as Guest add `latte` (Large, Oat) ×2; sign in (`SignIn.Submit`) whose Member Cart has the same line ×23 → line = 24 (capped), `CartNoticeHost.Notice` summarizes the merge.
4. Expiry: `DevPanel.SetNow` +7 days, restart → Cart empty and `Cart.Notice.Expired` / `CartNoticeHost.Notice` shown.
5. Offline: `SetOffline(true)`, change a quantity, `SetOffline(false)` → change persists; if remote edited the same line, `Cart.Notice.SyncConflict` appears.
6. **Two-device check (desktop + WASM, same Member)**: start `net10.0-desktop` and `net10.0-browserwasm` with
   `DataMode=Api` against the back-office dev endpoint, sign in as Daniel on both, change a quantity on desktop and
   assert the WASM app shows it within 10 s (measure from tap to `uno_app_find_elements` match). Until the dev
   endpoint exists, record this check as **pending** and use step 2 as the gate (research R12).

### US-CART-04: Be warned about sold-out items and price changes
1. Add `butter-croissant`; `SetAvailability(... SoldOut)`; open Cart → `Cart.Line.butter-croissant.Flag` reads "Sold out", line excluded from `Cart.Subtotal`, `Cart.Checkout` disabled with `Cart.CheckoutBlockedReason`, `Cart.Line.butter-croissant.Substitute` suggests Almond Croissant.
2. `SetPrice(sourdough-loaf, $9.50)` → reopen Cart → `Cart.Line.sourdough-loaf.PriceChanged` + `Cart.Notice.PriceChanged`.
3. Switch store to `store-riverside` (latte NotOffered) → `Cart.Notice.StoreChanged` summary; latte flagged.
4. `SetOptionAvailability(milk-oat, false)` → latte flagged "Option unavailable"; `Cart.Line.latte.Edit` → pick Whole → flag clears.

### US-CART-05: Add a note to an item (R3)
1. In `Cart.Line.sourdough-loaf.Note` type "please slice" → `Cart.Line.sourdough-loaf.NoteText` shows it; `NoteCounter` = "12/100".
2. Paste 120 characters → input stops at 100, counter "100/100".
3. Start checkout (005) → the note appears on the Order line.

### US-CART-06: Apply a promo code (R3)
1. Cart subtotal ≥ $20: `Cart.PromoCode` = WELCOME10 → `Cart.PromoApply` → `Cart.Discount` shows "WELCOME10 −$x", totals update.
2. `SPRING5` → `Cart.PromoError` "This code has expired"; `BIG20` with subtotal < $20 → "Minimum order $20".
3. With WELCOME10 applied, remove lines until ineligible (for an eligibility-limited code) → `Cart.Notice.PromoRemoved`.
4. With a code applied, enter another → `Cart.PromoError` "Only one code per order".

## 4. Done criteria

All Cart unit + UI tests green; each story's steps observed on Desktop, WebAssembly and Android with
compact and expanded screenshots; `node sdlc/02-planning/scripts/validate-plan.mjs --spec 004-cart --check` passes.

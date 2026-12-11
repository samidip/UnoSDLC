# Quickstart: Checkout & Orders (005-order)

How to run and validate every story's Independent Test in `DataMode=Mock`, on **Desktop, WebAssembly and
Android** (PD-06), with the Uno App MCP. AutomationIds are from [contracts/ui-contract.md](contracts/ui-contract.md).
DevPanel controls are `DevPanel.<Action>` (foundation F034).

## 1. Prerequisites

- Foundation F001–F038 complete; 003 US2 (Pickup Store) and 004 US1 (Cart) available for US-ORDER-01/02.
- `src/HearthCrumb/appsettings.development.json`: `"DataMode": "Mock"`.
- Seed: `src/HearthCrumb.Data/Mock/Seed/orders.json` provides Member `maya@example.com` (3 past orders, one at a
  different store) and `daniel@example.com` (25 past orders). Password for both in mock auth: `Test1234!`.
- Mock payment tokens: card `tok_mock_visa_4242`; wallets appear only where `MockPaymentService` reports them
  (all three in Mock mode so wallet UI can be exercised on every target).

## 2. Build and automated tests

```bash
dotnet test tests/HearthCrumb.Core.Tests --filter "FullyQualifiedName~Order"
dotnet test tests/HearthCrumb.Data.Tests --filter "FullyQualifiedName~Order"
dotnet test tests/HearthCrumb.UITests --filter "FullyQualifiedName~Order"    # per target, see UITests README
```

## 3. Start the app (Uno App MCP)

| Target | Call |
|---|---|
| Desktop | `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-desktop", connectionTimeoutSeconds: 120)` |
| WebAssembly | `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-browserwasm", connectionTimeoutSeconds: 120)` |
| Android | `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-android", connectionTimeoutSeconds: 120)` |

Between targets: `uno_app_close`, then `uno_app_start`. Find/act on elements with `uno_app_find_elements`
(by automationId), click, type; screenshot at **compact** (≈ 400 px wide) and **expanded** (≈ 1280 px)
on Desktop/WASM; Android = compact only. After editing XAML/C#, use `uno_app_hot_reload_status` rather than restarting.

**Common setup ("valid Cart")**: choose a Pickup Store (`Main.Header.StoreChip` → first store), add one
Butter Croissant from Menu, open Cart, tap Checkout. Reset world between scenarios with `DevPanel.SetNow`
(e.g. `2026-12-11T07:30-05:00`, a Friday).

## 4. Scenario validation per story

### US-ORDER-01 — Checkout ASAP + pay (I1 card; I3 wallets)
1. Valid Cart as Guest → `Checkout.Store`, `Checkout.AsapEstimate`, `Checkout.Contact.Name`, `Checkout.PaymentMethod.Card`, `Checkout.Tax`, `Checkout.Total` all present (S1).
2. Leave email blank, tap `Checkout.PlaceOrder` → `Checkout.Contact.Email.Error` shown; enter `555-0100` → `Checkout.Contact.Phone.Error` (S2).
3. Sign in as Maya → contact fields pre-filled (S3).
4. Payment options: Desktop/WASM card (+ Google Pay on WASM in Chrome); Android card + Google Pay (S4, I3).
5. Fill valid contact, card → `Checkout.PlaceOrder` → `OrderConfirmation.OrderNumber`, `.Total`, `.PickupTime`, `.StoreAddress`, `.TrackOrder` visible; screenshot compact + expanded (S5).
6. `DevPanel.FailNextPayment` → place order → `Checkout.Error` text, Cart badge count unchanged, `Checkout.Retry` and `Checkout.ChooseOtherMethod` present (S6).
7. **Double-submit (NFR-REL-03)**: double-click `Checkout.PlaceOrder` rapidly → exactly one `OrderConfirmation`; open Orders (as Member) → one new order. Then `DevPanel.DropNextSubmitResponse` (FCR-02) → place order → app shows "Checking your order…" then confirmation; `DevPanel` order count = 1. Close app during submit (`uno_app_close` right after click), `uno_app_start` → confirmation shown on launch, still one order (S7).
8. As Guest after confirmation → `OrderConfirmation.SaveDetails` → SignUp pre-filled with name/email/phone (S8).

### US-ORDER-02 — Track status (I1)
1. From confirmation → `OrderConfirmation.TrackOrder` → `OrderStatus.Status` = "Received", steps `OrderStatus.Step.*` labeled (S1).
2. `DevPanel.AdvanceOrderStatus` → within 30 s `OrderStatus.Status` = "Preparing" without refresh (poll until changed, max 30 s) (S2).
3. Advance to Ready → `OrderStatus.PickupInstructions` contains the order number (S3).
4. Navigate to Home and Menu → `ActiveOrderBanner.Root` visible; advance to Picked Up → banner gone (S4).
5. Guest link: copy `StatusToken` from DevPanel (`DevPanel.LastOrderLink`); on WASM navigate to `/order-status?t=<token>` in a fresh browser profile → `OrderStatus.Status` shown without sign-in (S5). Android: `adb shell am start -a android.intent.action.VIEW -d "hearthcrumb://order-status?t=<token>"`.
6. `DevPanel.SetOffline` → `OrderStatus.LastUpdated` visible with last known status (edge case).

### US-ORDER-03 — Schedule (I5)
1. `Checkout.PickupTime.Schedule` → 7 `Checkout.Date.*` chips; slots every 15 min within store hours; a Special Hours date shows reduced slots (S1).
2. `DevPanel.SetSlotCapacity` (store, next Friday 08:00, 0) → `Checkout.Slot.0800` disabled and `Checkout.Slot.0800.Reason` = "Full" (S2).
3. Cart with an item Available From 09:00 → slots before 09:00 disabled with reason (S3).
4. Pick Friday 08:15 → confirm → `OrderConfirmation.PickupTime` shows date + slot; `OrderConfirmation.AddToCalendar` opens `.ics` (S4).
5. Select 08:30, then `DevPanel.SetSlotCapacity` (08:30, 0) → Place order → `Checkout.SlotConflict` shown, no order created, no charge in DevPanel log (S5).

### US-ORDER-04 — History & receipts (I5)
1. Sign in as Maya → Orders tab → 3 `Orders.Item.*` newest first with date, store, summary, total, status (S1).
2. Open one → `OrderDetail.Line.*`, `.Tax`, `.PaymentMethod` ("•••• 4242"), `.Pickup` (S2).
3. `OrderDetail.Receipt` → `Receipt.Save`, `Receipt.Share`; `Receipt.Print` on Desktop/WASM only (S3).
4. Sign in as Daniel → scroll `Orders.List` → `Orders.LoadingMore` → 25 rows total (S4).
5. Place Guest order with `new@example.com`, then create account with that email (006) → Orders shows that order (S5).

### US-ORDER-05 — Reorder (I5)
1. Maya, empty Cart → `OrderDetail.OrderAgain` → `OrderDetail.ReorderSummary`; Cart has the lines (S1).
2. `DevPanel.SetAvailability` (one item SoldOut) → reorder → `OrderDetail.ReorderSummary.Unavailable.<id>` with reason (S2).
3. Non-empty Cart → `OrderDetail.ReorderMerge.Replace` / `.Add` each produce the expected Cart (S3).
4. Order from another store → `OrderDetail.ReorderStore` → `.UseCurrent` or `.Switch` (S4).

### US-ORDER-06 — Cancel (I7)
1. Order in Received → `OrderStatus.Cancel` → `OrderStatus.CancelConfirm.Yes` → "Cancelled" + `OrderStatus.RefundStatus` (S1).
2. `DevPanel.AdvanceOrderStatus` to Preparing → no `OrderStatus.Cancel`; `OrderStatus.CallStore` present (S2).
3. Open cancel panel, then `DevPanel.AdvanceOrderStatus`, then `CancelConfirm.Yes` → `OrderStatus.CancelRefused` + `CallStore` (S3).

### US-ORDER-07 — Ready notification (I7)
1. Android: allow notifications at `OrderConfirmation.NotifyPrompt.Allow`; advance to Ready → system notification with order number + store within 60 s (S1); tap it → `OrderStatus` for that order (S2).
2. Deny permission → advance to Ready → DevPanel log shows "fallback email/SMS requested" per mock Preferences (S3).
3. After denial, place another order → `OrderConfirmation.NotifyPrompt` absent; `DevPanel.SetNow` +31 days → prompt shown again (S4).
4. Desktop/WASM: WASM Web Push where supported; Desktop shows in-app notice while running.

### US-ORDER-08 — Delivery (gated PD-08; I10)
Enable feature flag `Features:Delivery=true`. `Checkout.Fulfillment.Delivery` → in-zone postal code `10001` → `Checkout.Delivery.Fee` and `.Window` (S1); `99999` → `Checkout.Delivery.Unavailable` + `.UsePickup` (S2); advance status → `OrderStatus.Step.OutForDelivery`, `.Delivered` (S3).

## 5. Done criteria

Every scenario above observed on Desktop, WebAssembly and Android with screenshots at compact and expanded
(Desktop/WASM), and the matching `US_ORDER_NN_Sn_*` UI tests green.

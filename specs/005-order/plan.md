# Implementation Plan: Checkout & Orders

**Branch**: `005-order` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/005-order/spec.md`
**Builds on**: [Foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding; not redefined here) and
[foundation tasks](../../sdlc/02-planning/foundation/tasks.md) F001–F038
**Features**: F-07 Checkout & Payment, F-08 Order Tracking & Notifications, F-09 Orders & Receipts ([feature map](../../sdlc/02-planning/feature-map.md))

## Summary

Customers check out their Cart for ASAP or scheduled pickup, pay with card / Apple Pay / Google Pay through a
tokenizing processor, get a confirmation, track live Order Status (with an active-order banner and a
sign-in-free guest link), get a "Ready" notification, browse paginated history with Receipts, reorder, and
cancel while Received. Technical approach ([research.md](research.md)): Stripe tokenization behind the
`IPaymentService` seam (hosted card element in `WebView2` everywhere, native Google Pay / Apple Pay), a
client-generated idempotency key persisted before payment plus attempt reconciliation (NFR-REL-03),
15 s status polling exposed as an MVUX `IAsyncEnumerable` feed, per-platform push behind
`INotificationService` (PD-10), server-rendered Receipts shared as URIs, and `ListFeed.AsyncPaginatedByCursor`
for history. Pure rules (`PickupSlotRules`, `OrderStatusRules`, `CheckoutRules`, …) live in Core with
exhaustive tests.

### Story → feature → iteration ([backlog](../../sdlc/02-planning/backlog.md))

| Story | Priority | Feature | Work item(s) | Release / Iteration |
|---|---|---|---|---|
| US-ORDER-01 | P1 | F-07 | WI-ORDER-01a guest + card · WI-ORDER-01b Apple Pay & Google Pay (PD-02) | R1 / I1 (01a), I3 (01b) |
| US-ORDER-02 | P1 | F-08 | WI-ORDER-02 | R1 / I1 |
| US-ORDER-03 | P2 | F-07 | WI-ORDER-03 | R2 / I5 |
| US-ORDER-04 | P2 | F-09 | WI-ORDER-04 | R2 / I5 |
| US-ORDER-05 | P2 | F-09 | WI-ORDER-05 | R2 / I5 |
| US-ORDER-06 | P2 | F-08 | WI-ORDER-06 | R2 / I7 |
| US-ORDER-07 | P2 | F-08 | WI-ORDER-07 | R2 / I7 |
| US-ORDER-08 | P3 | F-07 | WI-ORDER-08 (gated: PD-08) | R3 / I10 placeholder |

## Technical Context (feature deltas only; everything else per the foundation plan)

**Language/Version**: unchanged (C# 14 / .NET 10, Uno Platform 7)
**Primary Dependencies (new, each justified per constitution VIII)**:
- Stripe (processor; finance confirmation pending, R-01): no client SDK on Desktop/WASM (hosted element in `WebView2`); back-office uses Stripe server-side.
- `Xamarin.GooglePlayServices.Wallet` (Android only, I3): Google Pay sheet, no cross-platform alternative.
- `Xamarin.Firebase.Messaging` (Android only, I7): FCM push (PD-10).
- iOS PassKit and UserNotifications: platform APIs, no package.
**Storage**: `IKeyValueStorage` keys `order.pending-attempt` (R-02), `order.guest-links` (guest status tokens), `order.notify-denied-at` (US-ORDER-07 S4). `IOfflineCache` for last known active Order and first history page (D-09).
**Testing**: Core rule fixtures in `tests/HearthCrumb.Core.Tests/Order/`, service fixtures (incl. idempotency) in `tests/HearthCrumb.Data.Tests/Order/`, one UI test per scenario in `tests/HearthCrumb.UITests/Order/US_ORDER_0NTests.cs`.
**Target Platform**: unchanged; wallet and push seams vary per target (Complexity Tracking).
**Performance Goals**: status update visible ≤ 30 s (15 s poll); Ready push ≤ 60 s (SC-ORDER-005); Guest checkout < 2 min, Member < 60 s (SC-ORDER-001).
**Constraints**: zero double charges (NFR-REL-03, SC-ORDER-002); no raw card data (NFR-SEC-01); checkout disabled offline (D-09); no tipping (D-12); cancel only while Received (D-07).
**Scale/Scope**: 6 routes + 1 shared control, 4 services, 7 rule classes, 17 endpoints.

## Constitution Check

*Gate re-checked after Phase 1 design: all pass.*

| Principle | Feature-specific evidence | Status |
|---|---|---|
| I. Spec Before Code | Every task, route, telemetry event and rule method cites US-ORDER-NN / ORDER-FR-NNN / SC-ORDER-NNN; rules carry `// ORDER-FR-NNN` | ✅ PASS |
| II. One Codebase | One Uno project; payments and push isolated behind `IPaymentService` / `INotificationService` in `Infrastructure/Platform/` (justified below); each story verified on Desktop, WASM, Android | ✅ PASS |
| III. Design System | Pages use Material/Toolkit styles, `CardContentControl`, `Responsive`; status uses text + step labels; no hex colors or font sizes | ✅ PASS |
| IV. Grounded, Verified | research.md cites 10 Uno docs pages; each story phase ends with an Uno App MCP verification task | ✅ PASS |
| V. Scenarios → Tests | All 37 Given/When/Then scenarios map to `US_ORDER_NN_Sn_*` UI tests; rules and idempotency have unit/service tests written first | ✅ PASS |
| VI. Accessible | AutomationIds for every interactive element ([ui-contract](contracts/ui-contract.md)); stepper exposes step state in `AutomationProperties.Name`; keyboard path through checkout; 44×44 targets | ✅ PASS |
| VII. Observable | Events `order_submit_succeeded` (SC-ORDER-003), `order_submit_replayed` (SC-ORDER-002), `order_status_updated` (SC-ORDER-004), `order_notification_opened` (SC-ORDER-005); no payment or contact data in telemetry | ✅ PASS |
| VIII. Simplicity | Polling over SSE/WebSocket; server-rendered receipts; `.ics` via launcher; MVUX pagination operator; 3 new platform packages, each justified | ✅ PASS |

## Project Structure

### Documentation (this feature)

```text
specs/005-order/
├── plan.md  research.md  data-model.md  quickstart.md  tasks.md
└── contracts/
    ├── order-api.yaml          # OpenAPI 3.1, merged into src/HearthCrumb/Data/Api/openapi.yaml
    └── ui-contract.md          # routes, AutomationIds, telemetry, ActiveOrderBanner
```

### Source code (files added inside foundation folders only)

```text
src/HearthCrumb/Core/
├── Models/        Order.cs  OrderStatus.cs  PickupTime.cs  PickupSlot.cs  Payment.cs  Receipt.cs
│                  CustomerContact.cs  DeliveryDetails.cs  Checkout.cs  OrderQueries.cs
├── Rules/         PickupSlotRules.cs  OrderStatusRules.cs  CheckoutRules.cs  OrderLinkRules.cs
│                  NotificationPromptRules.cs  ReorderRules.cs  DeliveryRules.cs
├── Services/      ICheckoutService.cs  IPaymentService.cs  IOrderService.cs  INotificationService.cs
└── Telemetry/     TelemetryEvents.Order.cs
src/HearthCrumb/Data/
├── Mock/          MockOrderBackOffice.cs  MockCheckoutService.cs  MockOrderService.cs  MockPaymentService.cs
│   └── Seed/      orders.json
└── Api/           ApiCheckoutService.cs  ApiOrderService.cs  (Kiota client from order-api.yaml)
src/HearthCrumb/
├── Presentation/Order/   OrderRoutes.cs
│                         CheckoutPage.xaml(.cs)  CheckoutModel.cs  PickupSlotPicker.xaml(.cs)
│                         OrderConfirmationPage.xaml(.cs)  OrderConfirmationModel.cs
│                         OrderStatusPage.xaml(.cs)  OrderStatusModel.cs  OrderProgress.xaml(.cs)
│                         OrdersPage.xaml(.cs)  OrdersModel.cs  OrderDetailPage.xaml(.cs)  OrderDetailModel.cs
│                         ReceiptPage.xaml(.cs)  ReceiptModel.cs  ActiveOrderBannerModel.cs
│                         PendingAttemptReconciler.cs
├── Presentation/Controls/ActiveOrderBanner.xaml   # host from F027, content filled here
├── Infrastructure/Platform/
│   ├── Payments/         HostedCardPaymentService.cs  GooglePayPaymentService.cs  ApplePayPaymentService.cs
│   │                     PaymentsRegistration.cs
│   ├── Notifications/    FcmNotificationService.cs  ApnsNotificationService.cs  WebPushNotificationService.cs
│   │                     DesktopNotificationService.cs  NotificationsRegistration.cs
│   └── DeepLinks/        OrderLinkHandler.cs
├── Platforms/            Android/AndroidManifest.xml (App Links, POST_NOTIFICATIONS)  iOS/Entitlements.plist
│                         iOS/Info.plist (URL scheme, Apple Pay merchant)  WebAssembly/wwwroot/push-sw.js
└── Strings/en/Resources.resw   # Checkout.*, OrderConfirmation.*, OrderStatus.*, Orders.*, OrderDetail.*, Receipt.*
tests/
├── HearthCrumb.Core.Tests/Order/   PickupSlotRulesTests.cs  OrderStatusRulesTests.cs  CheckoutRulesTests.cs
│                                   OrderLinkRulesTests.cs  NotificationPromptRulesTests.cs  ReorderRulesTests.cs  DeliveryRulesTests.cs
├── HearthCrumb.Data.Tests/Order/   MockCheckoutServiceTests.cs  IdempotentSubmitTests.cs  MockOrderServiceTests.cs
│                                   OrderHistoryPaginationTests.cs  CancelOrderTests.cs  ReorderTests.cs  OrderApiContractTests.cs
└── HearthCrumb.UITests/Order/      US_ORDER_01Tests.cs … US_ORDER_08Tests.cs
```

**Structure decision**: Foundation's three-project layout, unchanged. Domain rules in Core, mock/live services in
Data, pages/models/platform seams in the app. Service interfaces live in `src/HearthCrumb/Core/Services/`
(foundation Services table; see FCR-01).

## Cross-spec dependencies

| Needs | From | Used for |
|---|---|---|
| `ICartService` revalidation (CART-FR-011), Cart read, add/replace lines, clear after order | 004-cart | Checkout start (ORDER-FR-001), reorder (ORDER-FR-015) |
| `IStoreService` hours, Special Hours, accepting-orders, phone; `IPickupStoreService` | 003-stores | Slots (ORDER-FR-010), store-closed refusal, reorder store switch |
| `Availability` / `AvailableFrom` on Cart Lines (via `CartRevalidationResult`) | 002-menu / 004-cart | Slot selectability (US-ORDER-03 S3) |
| `IAuthService` (Guest vs Member), `Profile` pre-fill, notification channel `Preferences`, `SignUp` route accepting `CustomerContact` | 006-customer-account | US-ORDER-01 S3/S8, US-ORDER-07 S3, ORDER-FR-014 |
| Consumers of 005: `IOrderService.GetLatestOrderAsync` + reorder flow (US-HOME-03); ActiveOrderBanner on Home/Menu | 001-home, 002-menu | |

## Foundation change requests

| ID | Request | Reason |
|---|---|---|
| FCR-01 | Resolve the location of `IPaymentService` / `INotificationService`: Services table says Core, F032 says `Infrastructure/Platform/`. 005 assumes interfaces in `src/HearthCrumb/Core/Services/` and implementations in `Infrastructure/Platform/`. | Mock implementations in `HearthCrumb.Data` must reference the interface |
| FCR-02 | `IMockControl.FailNextPayment(string declineCode = "card_declined")`, new `DropNextSubmitResponse()` (back-office processes the submit but the client sees a timeout), and a DevPanel read-out `DevPanel.LastOrderLink` (guest status token of the last order). | Deterministic tests for decline reasons and the lost-response case of NFR-REL-03 |
| FCR-03 | Define `IShareService` members `SaveAsync(byte[] bytes, string fileName, string mimeType)`, `ShareUriAsync(Uri uri, string title, string text)`, `bool CanPrint`, and `ILauncherService.LaunchAsync(Uri)`. | Receipt save/print/share and `.ics` / `tel:` (R-06, R-07) |
| FCR-04 | Extend `OrderStatus` with `OutForDelivery`, `Delivered` in R3 only (gated PD-08). | US-ORDER-08 S3 |
| FCR-05 | Make `TelemetryEvents` a `static partial class` so features add `TelemetryEvents.<Area>.cs`. | Avoid merge conflicts across six feature plans |
| FCR-06 | Add a startup activation hook in `ShellModel` (protocol activation, WASM initial URL, notification tap) that dispatches to registered handlers (`OrderLinkHandler`, `PendingAttemptReconciler`). | ORDER-FR-009, US-ORDER-07 S2, R-02 reconciliation after app kill |

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| Payments platform seam (`IPaymentService`: hosted card element, Google Pay on Android, Apple Pay on iOS) | D-03 requires wallets; wallets are native-only on mobile (PD-02 splits them into I3) | Web-only card everywhere loses Apple Pay / Google Pay; native card forms enlarge PCI scope (NFR-SEC-01) |
| Push platform seam (`INotificationService`: FCM, APNs, Web Push, desktop in-app) accepted by PD-10 | US-ORDER-07 needs notifications when the app is closed | No single cross-platform push channel exists; polling-only fails when the app is not running |
| Deep-link handling per target (WASM URL, App Links/Universal Links, custom scheme) | ORDER-FR-009 sign-in-free guest link | Desktop protocol activation is unsupported, so the HTTPS link falls back to the WASM app rather than adding a desktop-only mechanism |

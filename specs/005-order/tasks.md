---
description: "Task list: 005-order Checkout & Orders"
---

# Tasks: Checkout & Orders (005-order)

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md),
[contracts/order-api.yaml](contracts/order-api.yaml), [contracts/ui-contract.md](contracts/ui-contract.md), [quickstart.md](quickstart.md)
**Prerequisites**: Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md)).
**Tests**: mandatory (constitution V). In every story phase, write the tests first and confirm they fail.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: parallelizable (different files, no dependency on an incomplete task)
- **[US#]**: story label; US1 = US-ORDER-01 … US8 = US-ORDER-08
- Naming, AutomationIds (`<Route>.<Element>[.<key>]`), x:Uid, telemetry and `// ORDER-FR-NNN` comments follow the
  [foundation conventions](../../sdlc/02-planning/foundation/plan.md#conventions) and [ui-contract.md](contracts/ui-contract.md).
- UI test names: `US_ORDER_NN_Sn_<Behavior>`; each UI test seeds the world through `IMockControl`.

---

## Phase 1: Setup (feature-specific)

- [ ] T001 Confirm prerequisite Foundation F001–F038 complete (solution builds, DevPanel present, `ActiveOrderBanner` host exists) as listed in sdlc/02-planning/foundation/tasks.md
- [ ] T002 Append all paths and schemas of specs/005-order/contracts/order-api.yaml to src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client with src/HearthCrumb.Data/Api/generate.sh
- [ ] T003 [P] Add `Order:StatusPollSeconds=15`, `Order:BannerPollSeconds=60`, `Payments:HostedCardUrl`, `Features:Delivery=false` to src/HearthCrumb/appsettings.json and src/HearthCrumb/appsettings.development.json
- [ ] T004 [P] Add order telemetry constants (every event in ui-contract.md "Telemetry", each with its SC/story ref in an XML comment) in src/HearthCrumb.Core/Telemetry/TelemetryEvents.Order.cs (needs FCR-05)
- [ ] T005 [P] Create `OrderUiTestBase` (app launch, sign-in helpers, `IMockControl` seeding via DevPanel AutomationIds, "valid Cart" setup from quickstart §3) in tests/HearthCrumb.UITests/Order/OrderUiTestBase.cs

---

## Phase 2: Foundational (blocking prerequisites)

**Purpose**: models, service signatures, status rules, and the mock back-office every story uses.

- [ ] T006 [P] Create `OrderStatus` enum, `StatusEventSource`, `OrderStatusEvent` record in src/HearthCrumb.Core/Models/OrderStatus.cs
- [ ] T007 [P] Create `PickupTimeKind`, `PickupTime` (factories `Asap`, `Scheduled`) in src/HearthCrumb.Core/Models/PickupTime.cs
- [ ] T008 [P] Create `PickupSlot` and `SlotUnavailableReason` in src/HearthCrumb.Core/Models/PickupSlot.cs
- [ ] T009 [P] Create `CustomerContact` record in src/HearthCrumb.Core/Models/CustomerContact.cs
- [ ] T010 [P] Create `Payment`, `Refund`, `PaymentMethodType`, `PaymentOutcome`, `PaymentToken`, `PaymentRequest`, `PaymentTokenResult` (no PAN/CVC fields; `PaymentToken.ToString()` redacts) in src/HearthCrumb.Core/Models/Payment.cs
- [ ] T011 Create `Order`, `OrderLine`, `OrderLineOption`, `FulfillmentMethod` with ID equality per data-model.md in src/HearthCrumb.Core/Models/Order.cs
- [ ] T012 [P] Create `Receipt` record in src/HearthCrumb.Core/Models/Receipt.cs
- [ ] T013 [P] Create `CheckoutDraft`, `CheckoutQuote`, `OrderSubmission`, `CheckoutAttempt`, `AttemptState`, `CheckoutConflict`, `SubmitResult` in src/HearthCrumb.Core/Models/Checkout.cs
- [ ] T014 [P] Create `OrderSummary`, `OrderPage`, `CancelResult`, `ReorderPlan`, `UnavailableLine`, `ReorderMode`, `OrderLink`, `PushRegistration`, `NotificationPermission` in src/HearthCrumb.Core/Models/OrderQueries.cs
- [ ] T015 [P] Define `ICheckoutService` signatures exactly as data-model.md in src/HearthCrumb.Core/Services/ICheckoutService.cs
- [ ] T016 [P] Define `IOrderService` signatures exactly as data-model.md in src/HearthCrumb.Core/Services/IOrderService.cs
- [ ] T017 [P] Define `IPaymentService` signatures in src/HearthCrumb.Core/Services/IPaymentService.cs (FCR-01)
- [ ] T018 [P] Define `INotificationService` signatures in src/HearthCrumb.Core/Services/INotificationService.cs (FCR-01)
- [ ] T019 [P] Write `OrderStatusRulesTests` for `CanTransition` (every allowed and forbidden pair of the state machine in data-model.md) in tests/HearthCrumb.Core.Tests/Order/OrderStatusRulesTests.cs
- [ ] T020 Implement `OrderStatusRules.CanTransition` (`// ORDER-FR-007`) in src/HearthCrumb.Core/Rules/OrderStatusRules.cs
- [ ] T021 [P] Write `MockOrderBackOfficeTests` (AdvanceOrderStatus moves one valid step; SetSlotCapacity; FailNextPayment(code); DropNextSubmitResponse; idempotency ledger keyed by key) in tests/HearthCrumb.Data.Tests/Order/MockOrderBackOfficeTests.cs
- [ ] T022 Implement `MockOrderBackOffice` (in-memory orders, idempotency ledger, slot capacity, charge log, status progression through `IMockControl`, `IClock`, publishes `EntityMessage<Order>`) in src/HearthCrumb.Data/Mock/MockOrderBackOffice.cs
- [ ] T023 [P] Add seed `orders.json` (Maya: 3 orders incl. one at a different store; Daniel: 25 orders; one guest order for `new@example.com`) in src/HearthCrumb.Data/Mock/Seed/orders.json
- [ ] T024 Implement `MockPaymentService` (deterministic tokens `tok_mock_visa_4242`, `tok_mock_applepay`, `tok_mock_googlepay`; all methods available) in src/HearthCrumb.Data/Mock/MockPaymentService.cs
- [ ] T025 Register `MockOrderBackOffice`, Mock*/Api* Checkout and Order services by `DataMode` in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T026 Add DevPanel actions `DevPanel.DropNextSubmitResponse` and `DevPanel.LastOrderLink` (FCR-02) wired to `MockOrderBackOffice` in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml

**Checkpoint**: models compile on all TFMs, mock back-office tests pass, story phases can start.

---

## Phase 3: User Story 1 - Check out for ASAP pickup and pay (Priority: P1) US-ORDER-01 🎯 MVP

**Goal**: Guest or Member checks out a valid Cart for ASAP pickup, pays, and sees a confirmation; never double-charged.
**Independent Test**: quickstart §4 US-ORDER-01. **Work items**: WI-ORDER-01a (I1) then WI-ORDER-01b (I3), PD-02.

### Tests for User Story 1 (write first, must fail)

- [ ] T027 [P] [US1] Write `CheckoutRulesTests`: `ValidateContact` (blank/long name, bad email, non-US mobile), `NormalizeMobile`, `BeginAttempt` new UUID, `NextAttempt` (new key only after Declined; same key after NotFound/Conflict), `CanSubmit` false offline (D-09), `ValidateTotals` rejects any tip (D-12) in tests/HearthCrumb.Core.Tests/Order/CheckoutRulesTests.cs
- [ ] T028 [P] [US1] Write `MockCheckoutServiceTests`: quote has itemized lines + tax + total; store not accepting → `Conflict StoreNotAccepting` before charge; `FailNextPayment` → `Declined` with reason and Cart untouched; quote change → `QuoteChanged` with new quote in tests/HearthCrumb.Data.Tests/Order/MockCheckoutServiceTests.cs
- [ ] T029 [P] [US1] Write `IdempotentSubmitTests` (NFR-REL-03): same key twice → one Order, second `Replayed`; 5 parallel submits with one key → one Order, one charge; `DropNextSubmitResponse` then `ResolveAttemptAsync` → `Succeeded` with same Order; `NotFound` then resubmit same key → one Order; decline then new key → exactly one charge in tests/HearthCrumb.Data.Tests/Order/IdempotentSubmitTests.cs
- [ ] T030 [P] [US1] Write checkout contract tests: `ApiCheckoutService` sends `Idempotency-Key`, maps 201/200-replay/402/409/404-attempt per order-api.yaml (stubbed `HttpMessageHandler`) in tests/HearthCrumb.Data.Tests/Order/OrderApiContractTests.cs
- [ ] T031 [P] [US1] Write UI tests `US_ORDER_01_S1_CheckoutShowsStoreTimeContactPaymentTotal`, `US_ORDER_01_S2_GuestContactRequiredAndValidated`, `US_ORDER_01_S3_MemberContactPrefilled`, `US_ORDER_01_S4_SupportedPaymentMethodsOffered`, `US_ORDER_01_S5_SuccessShowsConfirmation`, `US_ORDER_01_S6_DeclineShowsReasonAndKeepsCart`, `US_ORDER_01_S7_DoubleSubmitCreatesOneOrder`, `US_ORDER_01_S8_GuestSaveDetailsPrefillsSignUp` in tests/HearthCrumb.UITests/Order/US_ORDER_01Tests.cs

### Implementation for User Story 1: WI-ORDER-01a guest + card (I1)

- [ ] T032 [US1] Implement `CheckoutRules` (`ValidateContact`/`NormalizeMobile` `// ORDER-FR-003`, `BeginAttempt`/`NextAttempt` `// ORDER-FR-005`, `CanSubmit` `// ORDER-FR-001`, `ValidateTotals` `// ORDER-FR-002` `// ORDER-FR-019`) in src/HearthCrumb.Core/Rules/CheckoutRules.cs
- [ ] T033 [US1] Implement `MockCheckoutService` (`GetQuoteAsync` from Cart + store tax, `SubmitAsync` via `MockOrderBackOffice` with store-acceptance → quote → charge order, `ResolveAttemptAsync`) in src/HearthCrumb.Data/Mock/MockCheckoutService.cs
- [ ] T034 [P] [US1] Implement `ApiCheckoutService` on the Kiota client (`POST /checkout/quote`, `POST /checkout/orders` with `Idempotency-Key`, `GET /checkout/attempts/{key}`) in src/HearthCrumb.Data/Api/ApiCheckoutService.cs
- [ ] T035 [P] [US1] Implement `HostedCardPaymentService` (WebView2 hosts `Payments:HostedCardUrl`, receives `{token,brand,last4}` via `WebMessageReceived`, cancel → `Cancelled`; never logs token) `// ORDER-FR-004` in src/HearthCrumb/Infrastructure/Platform/Payments/HostedCardPaymentService.cs
- [ ] T036 [US1] Register payment services (Mock → `MockPaymentService`; Api → `HostedCardPaymentService` on all targets for now) in src/HearthCrumb/Infrastructure/Platform/Payments/PaymentsRegistration.cs
- [ ] T037 [US1] Implement `CheckoutModel` per ui-contract.md: revalidate Cart via `ICartService` on entry (CART-FR-011, ORDER-FR-001), `Quote` feed, Member pre-fill from `Profile` (006), `PlaceOrder` persists `CheckoutAttempt` to `IKeyValueStorage` before tokenizing, re-entrancy guard, decline/conflict/estimate-changed/store-not-accepting states, offline disable, navigate `-/OrderConfirmation` on success in src/HearthCrumb/Presentation/Order/CheckoutModel.cs
- [ ] T038 [US1] Build `CheckoutPage` (store, ASAP estimate, contact fields with error text, payment methods, `Checkout.CardHost`, summary lines + totals, `PlaceOrder`, error/retry panels; Compact 1 column, Medium/Expanded 2 columns via `Responsive`; all AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Order/CheckoutPage.xaml
- [ ] T039 [US1] Implement `OrderConfirmationModel` (Order, email resend, `SaveDetails` → `SignUp` route of 006 with `SignUpPrefill` built from `CustomerContact` + guest order link token (IC-05), `TrackOrder`) in src/HearthCrumb/Presentation/Order/OrderConfirmationModel.cs
- [ ] T040 [US1] Build `OrderConfirmationPage` (order number, lines, total, pickup estimate, store address, Track order, email + resend, Save details for Guests; AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Order/OrderConfirmationPage.xaml
- [ ] T041 [US1] Implement `PendingAttemptReconciler` (on app start and Checkout entry: read `order.pending-attempt`, `ResolveAttemptAsync`, navigate to confirmation or restore Checkout with message; registered with the ShellModel activation hook FCR-06) in src/HearthCrumb/Presentation/Order/PendingAttemptReconciler.cs
- [ ] T042 [US1] Register `Checkout` (`DataViewMap<CheckoutPage, CheckoutModel, Cart>`) and `OrderConfirmation` (`DataViewMap<…, Order>`) in src/HearthCrumb/Presentation/Order/OrderRoutes.cs
- [ ] T043 [P] [US1] Add `Checkout.*` and `OrderConfirmation.*` strings (incl. decline reasons per `PaymentDeclined.code`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T044 [US1] Emit `order_checkout_started`, `order_submit_succeeded` (durationMs), `order_submit_failed`, `order_submit_replayed`, `order_attempt_reconciled`, `order_details_saved` with no payment/contact data in src/HearthCrumb/Presentation/Order/CheckoutModel.cs

### Implementation for User Story 1: WI-ORDER-01b Apple Pay & Google Pay (I3)

- [ ] T045 [P] [US1] Implement `GooglePayPaymentService` (`#if __ANDROID__`; `IsReadyToPay` for availability, gateway tokenization `stripe`, falls back to card for `Card`) `// ORDER-FR-004` in src/HearthCrumb/Infrastructure/Platform/Payments/GooglePayPaymentService.cs
- [ ] T046 [P] [US1] Implement `ApplePayPaymentService` (`#if __IOS__`; `PKPaymentAuthorizationController.CanMakePayments`, merchant ID from config, token → back-office) `// ORDER-FR-004` in src/HearthCrumb/Infrastructure/Platform/Payments/ApplePayPaymentService.cs
- [ ] T047 [P] [US1] Add Apple Pay merchant entitlement in src/HearthCrumb/Platforms/iOS/Entitlements.plist and Google Pay `com.google.android.gms.wallet.api.enabled` meta-data in src/HearthCrumb/Platforms/Android/AndroidManifest.xml
- [ ] T048 [US1] Compose wallet + card services by platform and expose `GetAvailableMethodsAsync` in src/HearthCrumb/Infrastructure/Platform/Payments/PaymentsRegistration.cs
- [ ] T049 [US1] Render `Checkout.PaymentMethod.ApplePay` / `.GooglePay` only when available, emit `order_wallet_unavailable` in src/HearthCrumb/Presentation/Order/CheckoutPage.xaml
- [ ] T050 [US1] Verify with the Uno App MCP on Desktop, WebAssembly and Android every US-ORDER-01 scenario S1–S8 (quickstart §4, incl. double-click and app-kill checks for NFR-REL-03), capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/CheckoutPage.xaml and OrderConfirmationPage (re-run S4 after WI-ORDER-01b)

**Checkpoint**: MVP: a Guest can pay by card and get an Order Number (I1); wallets added in I3.

---

## Phase 4: User Story 2 - Track my order status (Priority: P1) US-ORDER-02

**Goal**: live status ≤ 30 s, pickup instructions, active-order banner, sign-in-free guest link.
**Independent Test**: quickstart §4 US-ORDER-02. **Iteration**: I1.

### Tests for User Story 2

- [ ] T051 [P] [US2] Extend `OrderStatusRulesTests` with `IsActive`, `Steps(Pickup)`, `Apply` ignoring stale/backward events in tests/HearthCrumb.Core.Tests/Order/OrderStatusRulesTests.cs
- [ ] T052 [P] [US2] Write `OrderLinkRulesTests` (https link, custom scheme, missing/short token rejected, `BuildStatusUri` round-trip) in tests/HearthCrumb.Core.Tests/Order/OrderLinkRulesTests.cs
- [ ] T053 [P] [US2] Write `MockOrderServiceTests`: `ObserveOrderAsync` yields new status within one interval after `AdvanceOrderStatus` (MockClock); `ObserveActiveOrderAsync` yields null after PickedUp/Cancelled; `GetOrderByLinkAsync` works without auth; offline returns cached Order with timestamp in tests/HearthCrumb.Data.Tests/Order/MockOrderServiceTests.cs
- [ ] T054 [P] [US2] Write status contract tests (`If-None-Match`/304 handling, `/orders/by-link/{token}` unauthenticated) in tests/HearthCrumb.Data.Tests/Order/OrderApiContractTests.cs
- [ ] T055 [P] [US2] Write UI tests `US_ORDER_02_S1_StatusShowsStepsNumberEstimateStore`, `US_ORDER_02_S2_StatusUpdatesWithin30s`, `US_ORDER_02_S3_ReadyShowsPickupInstructions`, `US_ORDER_02_S4_BannerOnHomeAndMenuUntilPickedUp`, `US_ORDER_02_S5_GuestLinkOpensWithoutSignIn` in tests/HearthCrumb.UITests/Order/US_ORDER_02Tests.cs

### Implementation for User Story 2

- [ ] T056 [US2] Add `IsActive`, `Steps`, `Apply` (`// ORDER-FR-007` `// ORDER-FR-008`) in src/HearthCrumb.Core/Rules/OrderStatusRules.cs
- [ ] T057 [P] [US2] Implement `OrderLinkRules` (`// ORDER-FR-009`) in src/HearthCrumb.Core/Rules/OrderLinkRules.cs
- [ ] T058 [US2] Implement `MockOrderService` status members (`ObserveOrderAsync`, `GetOrderAsync`, `GetOrderByLinkAsync`, `ObserveActiveOrderAsync`, `ResendConfirmationAsync`, `IOfflineCache` of last known Order) in src/HearthCrumb.Data/Mock/MockOrderService.cs
- [ ] T059 [P] [US2] Implement `ApiOrderService` status members (15 s poll with ETag, by-link, `/orders/active`, pause when `CancellationToken` cancelled) in src/HearthCrumb.Data/Api/ApiOrderService.cs
- [ ] T060 [P] [US2] Build `OrderProgress` stepper control (labeled steps, state in `AutomationProperties.Name`, vertical Compact / horizontal Expanded) in src/HearthCrumb/Presentation/Order/OrderProgress.xaml
- [ ] T061 [US2] Implement `OrderStatusModel` (`Feed.AsyncEnumerable` over `ObserveOrderAsync` or by-link, `LastUpdated`, `Refresh`) in src/HearthCrumb/Presentation/Order/OrderStatusModel.cs
- [ ] T062 [US2] Build `OrderStatusPage` (FeedView with status, `OrderProgress`, number, estimate, store, pickup instructions at Ready, last-updated when offline; AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Order/OrderStatusPage.xaml
- [ ] T063 [US2] Implement `ActiveOrderBannerModel` (60 s poll + `EntityMessage<Order>` refresh) and fill the banner content (`ActiveOrderBanner.Root/.Status/.Open` → `OrderStatus`) in src/HearthCrumb/Presentation/Controls/ActiveOrderBanner.xaml
- [ ] T064 [US2] Implement `OrderLinkHandler` (WASM initial URL `/order-status?t=`, protocol activation `hearthcrumb://order-status`, stores guest tokens in `order.guest-links`, navigates to `OrderStatus`) in src/HearthCrumb/Infrastructure/Platform/DeepLinks/OrderLinkHandler.cs
- [ ] T065 [P] [US2] Add Android App Link + custom-scheme intent filters in src/HearthCrumb/Platforms/Android/AndroidManifest.xml and iOS `CFBundleURLTypes` + associated domain in src/HearthCrumb/Platforms/iOS/Info.plist
- [ ] T066 [US2] Register `OrderStatus` (`DataViewMap<OrderStatusPage, OrderStatusModel, OrderLink>`) in src/HearthCrumb/Presentation/Order/OrderRoutes.cs
- [ ] T067 [P] [US2] Add `OrderStatus.*` and `ActiveOrderBanner.*` strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T068 [US2] Emit `order_status_viewed` (source), `order_status_updated` (SC-ORDER-004), `order_link_opened` in src/HearthCrumb/Presentation/Order/OrderStatusModel.cs
- [ ] T069 [US2] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S5 (advance status via DevPanel, banner on Home/Menu, WASM guest URL, Android `adb` deep link, offline last-updated), capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/OrderStatusPage.xaml

**Checkpoint**: R1 order loop complete (I1).

---

## Phase 5: User Story 3 - Schedule pickup for later (Priority: P2) US-ORDER-03

**Goal**: 15-minute slots up to 7 days ahead within store hours, capacity-aware, re-checked at submit.
**Independent Test**: quickstart §4 US-ORDER-03. **Iteration**: I5.

### Tests for User Story 3

- [ ] T070 [P] [US3] Write `PickupSlotRulesTests`: 15-min alignment; regular hours; Special Hours closure and shortened day; 7-day horizon (day 8 excluded); past slots `Past`; `Remaining=0` → `Full` but returned; Cart Line `AvailableFrom` 09:00 → earlier slots `BeforeItemAvailable`; DST boundary in tests/HearthCrumb.Core.Tests/Order/PickupSlotRulesTests.cs
- [ ] T071 [P] [US3] Extend `MockCheckoutServiceTests`: `GetPickupSlotsAsync` honors `SetSlotCapacity`; submit into a slot filled after quote → `Conflict SlotFull` and zero charges in tests/HearthCrumb.Data.Tests/Order/MockCheckoutServiceTests.cs
- [ ] T072 [P] [US3] Write UI tests `US_ORDER_03_S1_DatesAndSlotsWithinHours`, `US_ORDER_03_S2_FullSlotShownUnavailable`, `US_ORDER_03_S3_SlotsRespectItemAvailableFrom`, `US_ORDER_03_S4_ConfirmationShowsSlotAndCalendar`, `US_ORDER_03_S5_SlotFilledDuringPaymentAsksNewSlotBeforeCharge` in tests/HearthCrumb.UITests/Order/US_ORDER_03Tests.cs

### Implementation for User Story 3

- [ ] T073 [US3] Implement `PickupSlotRules` (`GenerateSlots`, `Evaluate`, `Horizon`, `EarliestAsap`; `// ORDER-FR-010`) using 003 `OpeningHours`/`SpecialHours` in src/HearthCrumb.Core/Rules/PickupSlotRules.cs
- [ ] T074 [US3] Implement slot generation/capacity in `MockCheckoutService.GetPickupSlotsAsync` and slot re-check in submit (`// ORDER-FR-011`) in src/HearthCrumb.Data/Mock/MockCheckoutService.cs
- [ ] T075 [P] [US3] Implement `GetPickupSlotsAsync` (`GET /stores/{storeId}/pickup-slots`) + `PickupSlotRules.Evaluate` in src/HearthCrumb.Data/Api/ApiCheckoutService.cs
- [ ] T076 [P] [US3] Build `PickupSlotPicker` (date chips, slot grid with disabled-with-reason items, never hidden; `Checkout.Date.*`, `Checkout.Slot.<HHmm>`, `.Reason`) in src/HearthCrumb/Presentation/Order/PickupSlotPicker.xaml
- [ ] T077 [US3] Add scheduling to `CheckoutModel` (`PickupTimeKind`, `SelectedDate`, `Slots` list feed, `SelectedSlot`, `SlotConflict` handling that clears the slot and keeps the attempt key) in src/HearthCrumb/Presentation/Order/CheckoutModel.cs
- [ ] T078 [US3] Add ASAP/Schedule toggle, `PickupSlotPicker`, and `Checkout.SlotConflict` panel to src/HearthCrumb/Presentation/Order/CheckoutPage.xaml
- [ ] T079 [US3] Show scheduled date + slot and `OrderConfirmation.AddToCalendar` (`ILauncherService` → `/orders/{id}/calendar.ics`, FCR-03) in src/HearthCrumb/Presentation/Order/OrderConfirmationPage.xaml
- [ ] T080 [P] [US3] Add slot/schedule strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T081 [US3] Emit `order_slot_selected`, `order_slot_conflicted`, `order_calendar_added` in src/HearthCrumb/Presentation/Order/CheckoutModel.cs
- [ ] T082 [US3] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S5 using `DevPanel.SetNow` and `DevPanel.SetSlotCapacity`, capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/PickupSlotPicker.xaml

---

## Phase 6: User Story 4 - View order history and receipts (Priority: P2) US-ORDER-04

**Goal**: paginated history newest first, order detail, Receipt save/print/share, guest orders linked on sign-up.
**Independent Test**: quickstart §4 US-ORDER-04. **Iteration**: I5. **Depends on**: 006 US-ACCT-01/02.

### Tests for User Story 4

- [ ] T083 [P] [US4] Write `OrderHistoryPaginationTests` (Daniel: pages of 20 then 5, `NextCursor` null at end, newest first, no duplicates when an order is added mid-scroll) in tests/HearthCrumb.Data.Tests/Order/OrderHistoryPaginationTests.cs
- [ ] T084 [P] [US4] Extend `MockOrderServiceTests` with `GetReceiptAsync` (last 4 only) and `ClaimGuestOrdersAsync` links `new@example.com` guest order in tests/HearthCrumb.Data.Tests/Order/MockOrderServiceTests.cs
- [ ] T085 [P] [US4] Write UI tests `US_ORDER_04_S1_OrdersListedNewestFirst`, `US_ORDER_04_S2_DetailShowsFullBreakdown`, `US_ORDER_04_S3_ReceiptSavePrintShare`, `US_ORDER_04_S4_OlderOrdersLoadProgressively`, `US_ORDER_04_S5_GuestOrdersLinkedOnSignUp` in tests/HearthCrumb.UITests/Order/US_ORDER_04Tests.cs

### Implementation for User Story 4

- [ ] T086 [US4] Implement `GetOrdersAsync` (cursor), `GetLatestOrderAsync`, `GetReceiptAsync`, `ClaimGuestOrdersAsync` (`// ORDER-FR-012` `// ORDER-FR-013` `// ORDER-FR-014`) in src/HearthCrumb.Data/Mock/MockOrderService.cs
- [ ] T087 [P] [US4] Implement the same members on `/orders`, `/orders/{id}/receipt`, `/orders/claim` in src/HearthCrumb.Data/Api/ApiOrderService.cs
- [ ] T088 [US4] Implement `OrdersModel` (`ListFeed.AsyncPaginatedByCursor`, 20 per page, first page cached in `IOfflineCache`, `IsMember`) in src/HearthCrumb/Presentation/Order/OrdersModel.cs
- [ ] T089 [US4] Build `OrdersPage` (FeedView, `ListView` incremental loading, rows with date/store/summary/total/status text, empty + guest sign-in states; Expanded list + detail region) in src/HearthCrumb/Presentation/Order/OrdersPage.xaml
- [ ] T090 [US4] Implement `OrderDetailModel` (Order feed, `OpenReceipt`, `TrackOrder`) in src/HearthCrumb/Presentation/Order/OrderDetailModel.cs
- [ ] T091 [US4] Build `OrderDetailPage` (lines with options/notes/prices, tax, total, payment type + last 4, pickup details; AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Order/OrderDetailPage.xaml
- [ ] T092 [US4] Implement `ReceiptModel` (`Save` via `IShareService.SaveAsync` PDF, `Print` via `ILauncherService` when `CanPrint`, `Share` via `IShareService.ShareUriAsync` with `ShareUrl`; FCR-03) in src/HearthCrumb/Presentation/Order/ReceiptModel.cs
- [ ] T093 [US4] Build `ReceiptPage` (printable document layout, `Receipt.Save/Print/Share`, Print hidden on Android/iOS) in src/HearthCrumb/Presentation/Order/ReceiptPage.xaml
- [ ] T094 [US4] Call `ClaimGuestOrdersAsync` when a Member signs in or verifies email (subscribe to 006 auth `EntityMessage`) in src/HearthCrumb/Presentation/Order/OrdersModel.cs
- [ ] T095 [US4] Register `Orders` (`ViewMap`, region `Orders`), `OrderDetail` and `Receipt` (`DataViewMap<…, OrderSummary>`) in src/HearthCrumb/Presentation/Order/OrderRoutes.cs
- [ ] T096 [P] [US4] Add `Orders.*`, `OrderDetail.*`, `Receipt.*` strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T097 [US4] Emit `order_history_viewed`, `order_receipt_shared` in src/HearthCrumb/Presentation/Order/ReceiptModel.cs
- [ ] T098 [US4] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S5 (Maya 3 orders, Daniel 25 with scroll, Receipt actions per platform), capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/OrdersPage.xaml

---

## Phase 7: User Story 5 - Reorder a past order (Priority: P2) US-ORDER-05

**Goal**: one-step reorder into the Cart for the current Pickup Store, reporting unavailable lines.
**Independent Test**: quickstart §4 US-ORDER-05. **Iteration**: I5. **Depends on**: US4, 004 `ICartService`.

### Tests for User Story 5

- [ ] T099 [P] [US5] Write `ReorderRulesTests` (`NeedsStoreChoice` when stores differ, `NeedsMergeChoice` when Cart non-empty) in tests/HearthCrumb.Core.Tests/Order/ReorderRulesTests.cs
- [ ] T100 [P] [US5] Write `ReorderTests` (plan splits available/unavailable with reason after `SetAvailability`; Replace empties Cart first; Add merges identical lines per CART-FR-002) in tests/HearthCrumb.Data.Tests/Order/ReorderTests.cs
- [ ] T101 [P] [US5] Write UI tests `US_ORDER_05_S1_OrderAgainFillsCart`, `US_ORDER_05_S2_UnavailableLinesListedWithReason`, `US_ORDER_05_S3_NonEmptyCartReplaceOrAdd`, `US_ORDER_05_S4_DifferentStoreUsesCurrentOrSwitch` in tests/HearthCrumb.UITests/Order/US_ORDER_05Tests.cs

### Implementation for User Story 5

- [ ] T102 [P] [US5] Implement `ReorderRules` (`// ORDER-FR-015`) in src/HearthCrumb.Core/Rules/ReorderRules.cs
- [ ] T103 [US5] Implement `GetReorderPlanAsync` (availability from 002 mock data for the target store) in src/HearthCrumb.Data/Mock/MockOrderService.cs
- [ ] T104 [P] [US5] Implement `GetReorderPlanAsync` on `POST /orders/{id}/reorder` in src/HearthCrumb.Data/Api/ApiOrderService.cs
- [ ] T105 [US5] Add reorder flow to `OrderDetailModel` (store check → merge choice → Replace: `ICartService.ClearAsync` then `AddLineAsync` per line; Add: `AddLineAsync` per line (IC-06) → summary → open Cart) in src/HearthCrumb/Presentation/Order/OrderDetailModel.cs
- [ ] T106 [US5] Add `OrderDetail.OrderAgain`, `ReorderStore`, `ReorderMerge`, `ReorderSummary` panels to src/HearthCrumb/Presentation/Order/OrderDetailPage.xaml
- [ ] T107 [P] [US5] Add reorder strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T108 [US5] Emit `order_reorder_completed` in src/HearthCrumb/Presentation/Order/OrderDetailModel.cs
- [ ] T109 [US5] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S4 (SoldOut via `DevPanel.SetAvailability`, other-store order from seed), capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/OrderDetailPage.xaml

---

## Phase 8: User Story 6 - Cancel an order before preparation (Priority: P2) US-ORDER-06

**Goal**: self-service cancel with full refund only while Received (D-07).
**Independent Test**: quickstart §4 US-ORDER-06. **Iteration**: I7.

### Tests for User Story 6

- [ ] T110 [P] [US6] Extend `OrderStatusRulesTests` with `CanCancel` true only for `Received` in tests/HearthCrumb.Core.Tests/Order/OrderStatusRulesTests.cs
- [ ] T111 [P] [US6] Write `CancelOrderTests` (Received → Cancelled + Refunded; Preparing → refused with store phone; status advanced between view and confirm → refused; refund failure → `RefundPending`; repeated cancel with same key is idempotent) in tests/HearthCrumb.Data.Tests/Order/CancelOrderTests.cs
- [ ] T112 [P] [US6] Write UI tests `US_ORDER_06_S1_CancelWhileReceivedRefunds`, `US_ORDER_06_S2_NoCancelAfterPreparingShowsPhone`, `US_ORDER_06_S3_RaceToPreparingRefusesCancel` in tests/HearthCrumb.UITests/Order/US_ORDER_06Tests.cs

### Implementation for User Story 6

- [ ] T113 [US6] Add `CanCancel` (`// ORDER-FR-016`) in src/HearthCrumb.Core/Rules/OrderStatusRules.cs
- [ ] T114 [US6] Implement `CancelAsync` with server-side status re-check and refund outcome in src/HearthCrumb.Data/Mock/MockOrderService.cs
- [ ] T115 [P] [US6] Implement `CancelAsync` on `POST /orders/{id}/cancel` with `Idempotency-Key` (200/409) in src/HearthCrumb.Data/Api/ApiOrderService.cs
- [ ] T116 [US6] Add cancel flow (`ConfirmingCancel`, `ConfirmCancel`, `CallStore` via `ILauncherService` `tel:`) to src/HearthCrumb/Presentation/Order/OrderStatusModel.cs
- [ ] T117 [US6] Add `OrderStatus.Cancel`, `CancelConfirm`, `CancelRefused`, `RefundStatus`, `CallStore` to src/HearthCrumb/Presentation/Order/OrderStatusPage.xaml and `OrderDetail.CallStore` to OrderDetailPage.xaml
- [ ] T118 [P] [US6] Add cancel/refund strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T119 [US6] Emit `order_cancel_succeeded`, `order_cancel_refused` in src/HearthCrumb/Presentation/Order/OrderStatusModel.cs
- [ ] T120 [US6] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S3 using `DevPanel.AdvanceOrderStatus`, capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/OrderStatusPage.xaml

---

## Phase 9: User Story 7 - Get notified when my order is ready (Priority: P2) US-ORDER-07

**Goal**: Ready notification ≤ 60 s via push, else email/SMS fallback; tap opens the order; respectful permission prompt.
**Independent Test**: quickstart §4 US-ORDER-07. **Iteration**: I7 (PD-10). **Depends on**: 006 US-ACCT-06 Preferences.

### Tests for User Story 7

- [ ] T121 [P] [US7] Write `NotificationPromptRulesTests` (no prompt before first order; prompt after; not within 30 days of denial; again at day 31) in tests/HearthCrumb.Core.Tests/Order/NotificationPromptRulesTests.cs
- [ ] T122 [P] [US7] Extend `MockOrderServiceTests`: `RegisterPushDeviceAsync` recorded; on Ready the back-office raises `OrderReady` for registered devices or logs email/SMS fallback per Preferences in tests/HearthCrumb.Data.Tests/Order/MockOrderServiceTests.cs
- [ ] T123 [P] [US7] Write UI tests `US_ORDER_07_S1_ReadyNotificationDelivered`, `US_ORDER_07_S2_OpeningNotificationShowsOrder`, `US_ORDER_07_S3_FallbackWhenNotAllowed`, `US_ORDER_07_S4_ExplainFirstAndAskAtMostEvery30Days` in tests/HearthCrumb.UITests/Order/US_ORDER_07Tests.cs

### Implementation for User Story 7

- [ ] T124 [P] [US7] Implement `NotificationPromptRules` in src/HearthCrumb.Core/Rules/NotificationPromptRules.cs
- [ ] T125 [US7] Implement `RegisterPushDeviceAsync` and `OrderReady` event / fallback log (`// ORDER-FR-017`) in src/HearthCrumb.Data/Mock/MockOrderBackOffice.cs
- [ ] T126 [P] [US7] Implement `RegisterPushDeviceAsync` on `PUT /orders/push-devices/{deviceId}` in src/HearthCrumb.Data/Api/ApiOrderService.cs
- [ ] T127 [P] [US7] Implement `FcmNotificationService` (`#if __ANDROID__`; POST_NOTIFICATIONS permission, token, tap → `NotificationOpened`) in src/HearthCrumb/Infrastructure/Platform/Notifications/FcmNotificationService.cs
- [ ] T128 [P] [US7] Implement `ApnsNotificationService` (`#if __IOS__`; `UNUserNotificationCenter`, token, tap) in src/HearthCrumb/Infrastructure/Platform/Notifications/ApnsNotificationService.cs
- [ ] T129 [P] [US7] Implement `WebPushNotificationService` (WASM; `JSImport` to subscribe, `Unsupported` when unavailable) with service worker src/HearthCrumb/Platforms/WebAssembly/wwwroot/push-sw.js in src/HearthCrumb/Infrastructure/Platform/Notifications/WebPushNotificationService.cs
- [ ] T130 [P] [US7] Implement `DesktopNotificationService` (`Unsupported` for remote push; in-app notice when a polled order turns Ready) in src/HearthCrumb/Infrastructure/Platform/Notifications/DesktopNotificationService.cs
- [ ] T131 [US7] Register notification services per platform; in Mock mode bridge `MockOrderBackOffice.OrderReady` to a local notification in src/HearthCrumb/Infrastructure/Platform/Notifications/NotificationsRegistration.cs
- [ ] T132 [P] [US7] Add `POST_NOTIFICATIONS` + FCM service declarations in src/HearthCrumb/Platforms/Android/AndroidManifest.xml and `aps-environment` in src/HearthCrumb/Platforms/iOS/Entitlements.plist
- [ ] T133 [US7] Route `NotificationOpened` to `OrderStatus` through `OrderLinkHandler` in src/HearthCrumb/Infrastructure/Platform/DeepLinks/OrderLinkHandler.cs
- [ ] T134 [US7] Add pre-permission panel (`OrderConfirmation.NotifyPrompt`, Allow / Not now, denial timestamp in `order.notify-denied-at`) to src/HearthCrumb/Presentation/Order/OrderConfirmationModel.cs and OrderConfirmationPage.xaml
- [ ] T135 [P] [US7] Add notification strings (prompt explainer, notification title/body with Order Number and store) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T136 [US7] Emit `order_notification_opened` (latencyMs, SC-ORDER-005), `order_notification_prompted`, `order_notification_decided` in src/HearthCrumb/Infrastructure/Platform/DeepLinks/OrderLinkHandler.cs
- [ ] T137 [US7] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S4 (Android system notification + tap, WASM Web Push where supported, Desktop in-app notice, denial + `DevPanel.SetNow` +31 days), capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/OrderConfirmationPage.xaml

---

## Phase 10: User Story 8 - Local delivery (Priority: P3) US-ORDER-08

**⚠️ GATED by PD-08**: do not start until the delivery-partner decision is recorded; placeholder iteration I10 (R3).
Requires FCR-04 (`OutForDelivery`, `Delivered`). Feature flag `Features:Delivery`.
**Independent Test**: quickstart §4 US-ORDER-08.

### Tests for User Story 8

- [ ] T138 [P] [US8] Write `DeliveryRulesTests` (required address fields, 5-digit postal code) in tests/HearthCrumb.Core.Tests/Order/DeliveryRulesTests.cs
- [ ] T139 [P] [US8] Extend `OrderStatusRulesTests` with Delivery transitions (Preparing → OutForDelivery → Delivered; not for Pickup) in tests/HearthCrumb.Core.Tests/Order/OrderStatusRulesTests.cs
- [ ] T140 [P] [US8] Extend `MockCheckoutServiceTests` with delivery quote in-zone (fee, window) and out-of-zone (`SuggestPickup`) in tests/HearthCrumb.Data.Tests/Order/MockCheckoutServiceTests.cs
- [ ] T141 [P] [US8] Write UI tests `US_ORDER_08_S1_DeliveryQuoteShowsFeeAndWindow`, `US_ORDER_08_S2_OutOfZoneSuggestsPickup`, `US_ORDER_08_S3_DeliveryStatusesTracked` in tests/HearthCrumb.UITests/Order/US_ORDER_08Tests.cs

### Implementation for User Story 8

- [ ] T142 [P] [US8] Create `DeliveryDetails` and `DeliveryQuote` records in src/HearthCrumb.Core/Models/DeliveryDetails.cs
- [ ] T143 [P] [US8] Implement `DeliveryRules` (`// ORDER-FR-018`) in src/HearthCrumb.Core/Rules/DeliveryRules.cs
- [ ] T144 [US8] Add Delivery transitions to `OrderStatusRules` (FCR-04) in src/HearthCrumb.Core/Rules/OrderStatusRules.cs
- [ ] T145 [US8] Implement `GetDeliveryQuoteAsync` with seeded zones (postal 10001 in, 99999 out) in src/HearthCrumb.Data/Mock/MockCheckoutService.cs
- [ ] T146 [P] [US8] Implement `GetDeliveryQuoteAsync` on `POST /checkout/delivery-quote` in src/HearthCrumb.Data/Api/ApiCheckoutService.cs
- [ ] T147 [US8] Add Fulfillment choice and delivery address/quote panel (`Checkout.Fulfillment.*`, `Checkout.Delivery.*`) behind `Features:Delivery` in src/HearthCrumb/Presentation/Order/CheckoutPage.xaml and CheckoutModel.cs
- [ ] T148 [US8] Add `OutForDelivery` / `Delivered` steps in src/HearthCrumb/Presentation/Order/OrderProgress.xaml
- [ ] T149 [US8] Emit `order_delivery_quoted` in src/HearthCrumb/Presentation/Order/CheckoutModel.cs
- [ ] T150 [US8] Verify with the Uno App MCP on Desktop, WebAssembly and Android scenarios S1–S3 with `Features:Delivery=true`, capturing compact and expanded screenshots of src/HearthCrumb/Presentation/Order/CheckoutPage.xaml

---

## Phase 11: Polish & Cross-Cutting Concerns

- [ ] T151 [P] Accessibility pass on all Order pages: screen-reader names, keyboard order through Checkout, 200% text scaling without truncating prices (NFR-A11Y-01..04) in src/HearthCrumb/Presentation/Order/CheckoutPage.xaml
- [ ] T152 [P] Add `TelemetryPrivacyTests` asserting no order telemetry event carries token, last 4, email, phone or name in tests/HearthCrumb.Data.Tests/Order/TelemetryPrivacyTests.cs
- [ ] T153 [P] Pause status/banner polling when the app is backgrounded and refresh on resume in src/HearthCrumb/Presentation/Order/ActiveOrderBannerModel.cs
- [ ] T154 Validate merged contract against src/HearthCrumb.Data/Api/openapi.yaml and re-run all `OrderApiContractTests` in tests/HearthCrumb.Data.Tests/Order/OrderApiContractTests.cs
- [ ] T155 Record I1 spike outcomes (WebView2 messaging, wallet bindings, FCM, FileSavePicker, launcher) in specs/005-order/research.md
- [ ] T156 Run the full quickstart validation for all shipped stories in specs/005-order/quickstart.md

---

## Phase 12: Change request PCR-01 - Order times in the store's time zone (I2)

**Goal**: every order time reads in the store's local time (STORE-FR-004, SC-STORE-004), whatever the device's zone.

Accepted from Layer 4 [DCR-01](../../sdlc/04-development/change-requests.md#dcr-01-orders-need-the-stores-time-zone);
see [integration review](../../sdlc/02-planning/integration-review.md#pcr-01-orders-carry-the-stores-time-zone-dcr-01).

- [ ] T157 [P] [US2] Write `StoreTimeTests` (US_ORDER_02_S1: a 7:45 AM Seattle order reads "8:00 AM" on a device in another zone; across a daylight-saving change; an unknown zone id falls back to UTC and logs) in tests/HearthCrumb.Core.Tests/Order/StoreTimeTests.cs
- [ ] T158 [US2] Add `StoreTime.ToStoreLocal(DateTimeOffset, string timeZoneId)` reusing the `StoreHoursRules` zone lookup (`// STORE-FR-004`) in src/HearthCrumb.Core/Rules/StoreTime.cs
- [ ] T159 [US2] Add `StoreTimeZoneId` to `Order`, `OrderSummary` and `CheckoutQuote` in src/HearthCrumb.Core/Models/Order.cs, src/HearthCrumb.Core/Models/OrderQueries.cs and src/HearthCrumb.Core/Models/Checkout.cs; fill it from the seeded `Store` in src/HearthCrumb.Data/Mock/MockCheckoutService.cs and src/HearthCrumb.Data/Mock/MockOrderService.cs
- [ ] T160 [US2] Format every order time with the store's zone (`OrderText.Time(at, timeZoneId)`): Checkout ASAP estimate, confirmation pickup time, status headline, last updated, step times, active-order banner, in src/HearthCrumb/Presentation/Orders/OrderText.cs
- [ ] T161 [US2] Verify with the Uno App MCP: on a device not on Pacific time, with the DevPanel clock at 7:45 AM Seattle, the confirmation and status read "Ready about 8:00 AM", as the MCP UI test in tests/mcp-ui/tests/18-order-time-store-zone.json

**Checkpoint**: O-1 closed; order times match the store clock.

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (1)** → **Foundational (2)** → story phases. Polish after the stories of the current release.
- US1 (Phase 3) blocks US2 (needs real Orders) and US3 (extends Checkout). US4 blocks US5 (reorder from OrderDetail).
  US6 depends on US2 (OrderStatus page). US7 depends on US1 (confirmation prompt) and US2 (OrderStatus target).
  US8 depends on US1, US2 and the PD-08 decision.

### Within each story

Tests first (fail) → Core rules → Mock/Api services → platform seams → Models → Pages → routes/strings/telemetry → Uno App MCP verification.

### Cross-spec dependencies

- **004-cart**: `ICartService` revalidation (CART-FR-011) before T-Checkout model; `ClearAsync` + `AddLineAsync` for reorder (IC-06); Cart cleared after a successful order.
- **003-stores**: `IStoreService` hours/Special Hours/accepting orders/phone; `IPickupStoreService` and `StorePicker` route.
- **002-menu**: Availability / `AvailableFrom` (via Cart revalidation) for slot rules and reorder plans.
- **006-customer-account**: `IAuthService` (Guest/Member), `Profile` pre-fill, `Preferences` notification channels (US-ACCT-06), `SignUp` route accepting `SignUpPrefill` (US-ACCT-01, IC-05).
- **001-home**: consumes `IOrderService.GetLatestOrderAsync` and the reorder flow (US-HOME-03); hosts `ActiveOrderBanner`.
- **Foundation change requests** FCR-01..06 in [plan.md](plan.md#foundation-change-requests) must land before the tasks that cite them.

### Parallel opportunities

- Phase 2: all model files and the four interface files are `[P]`.
- Each story: all test tasks are `[P]`; Api services, strings, and platform seam files are `[P]` with their Mock counterparts.
- WI-ORDER-01b wallet tasks (Google Pay / Apple Pay) run in parallel on different machines.

## Parallel Example: User Story 1

```text
Task: "Write CheckoutRulesTests … in tests/HearthCrumb.Core.Tests/Order/CheckoutRulesTests.cs"
Task: "Write IdempotentSubmitTests … in tests/HearthCrumb.Data.Tests/Order/IdempotentSubmitTests.cs"
Task: "Write UI tests US_ORDER_01_S1… in tests/HearthCrumb.UITests/Order/US_ORDER_01Tests.cs"
# then
Task: "Implement ApiCheckoutService … in src/HearthCrumb.Data/Api/ApiCheckoutService.cs"
Task: "Implement HostedCardPaymentService … in src/HearthCrumb/Infrastructure/Platform/Payments/HostedCardPaymentService.cs"
```

## Implementation Strategy ([backlog](../../sdlc/02-planning/backlog.md))

| Iteration | Scope from this file | Work items |
|---|---|---|
| I1 | Setup, Foundational, US1 card part (WI-ORDER-01a), US2 | WI-ORDER-01a, WI-ORDER-02 |
| I3 | US1 wallet part (WI-ORDER-01b); US-ORDER-01 "done" only now (PD-02) | WI-ORDER-01b |
| I4 | Polish for R1 stories (R1 hardening) | WI-R1-HARDEN |
| I5 | US4, US5, US3 | WI-ORDER-04, WI-ORDER-05, WI-ORDER-03 |
| I7 | US7, US6 | WI-ORDER-07, WI-ORDER-06 |
| I10 | US8 (only if PD-08 resolved) | WI-ORDER-08 |

**MVP**: Phases 1–4 (guest card checkout + tracking) — STOP and validate with quickstart before I3.

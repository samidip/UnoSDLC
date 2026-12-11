# UI Contract: Checkout & Orders (005-order)

**Phase 1 output** for [plan.md](../plan.md). Conventions are from the
[foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions): `<Route>Page` + `<Route>Model`
(`partial record`) in `HearthCrumb.Presentation.Order`; AutomationId = x:Uid = `<Route>.<Element>[.<key>]`;
every data-bound region is a `FeedView` with the shared Progress / Error (retry) / None / Value templates
(`Themes/FeedViewTemplates.xaml`, F028); `OfflineBanner` when offline; Material + Toolkit tokens only;
`Responsive` markup extension / `ResponsiveView` at Compact < 600, Medium 600–1023, Expanded ≥ 1024.
Status is always text + step label, never color alone (NFR-A11Y-04). Touch targets ≥ 44×44.

Routes are registered in `RegisterOrderRoutes` in `src/HearthCrumb/Presentation/Order/OrderRoutes.cs`.
Confirmations (cancel, reorder choices, slot conflict, notification pre-prompt) are **in-page panels**
(`CardContentControl` toggled by an `IState<bool>`), not navigation routes, so they carry AutomationIds.

## Route registration

| Route | View / Model | Map | Data in → out | Nested under |
|---|---|---|---|---|
| `Checkout` | `CheckoutPage` / `CheckoutModel` | `DataViewMap<CheckoutPage, CheckoutModel, Cart>` | `Cart` (004) | `Main` (full page) |
| `OrderConfirmation` | `OrderConfirmationPage` / `OrderConfirmationModel` | `DataViewMap<…, Order>` | `Order` | `Main`; navigated with `-/` qualifier to clear Checkout from back stack |
| `OrderStatus` | `OrderStatusPage` / `OrderStatusModel` | `DataViewMap<…, OrderLink>` | `OrderLink` (orderId or statusToken) | `Main` |
| `Orders` | `OrdersPage` / `OrdersModel` | `ViewMap` | none | region `Orders` of `Main` (tab) |
| `OrderDetail` | `OrderDetailPage` / `OrderDetailModel` | `DataViewMap<…, OrderSummary>` | `OrderSummary` | `Orders` (Expanded: detail pane) |
| `Receipt` | `ReceiptPage` / `ReceiptModel` | `DataViewMap<…, OrderSummary>` | `OrderSummary` | `OrderDetail` |

---

## Checkout (F-07; US-ORDER-01, US-ORDER-03, US-ORDER-08)

- **Model**: `IFeed<CheckoutQuote> Quote` (re-quotes when `PickupTime`/`Fulfillment` change), `IState<PickupTimeKind> PickupTimeKind`,
  `IState<DateOnly> SelectedDate`, `IListFeed<PickupSlot> Slots`, `IState<PickupSlot?> SelectedSlot`,
  `IState<CustomerContact> Contact` (Member pre-fill from 006 `Profile`), `IFeed<IImmutableList<PaymentMethodType>> PaymentMethods`,
  `IState<PaymentMethodType?> SelectedMethod`, `IState<string?> ErrorMessage`, `IFeed<bool> IsOnline`.
  Commands: `PlaceOrder` (disabled while executing; R-02), `Retry`, `ConfirmNewEstimate`, `ChooseAnotherSlot`, `ChangeStore` (→ `StorePicker`, 003).
- **In**: Cart → Checkout (Cart page, 004). On entry: `ICartService` revalidation (CART-FR-011); invalid lines → back to Cart.
- **Out**: success → `OrderConfirmation` (`-/` qualifier); slot conflict → stays with `SlotConflict` panel; offline → `PlaceOrder` disabled + `OfflineNotice`.
- **States**: Quote FeedView: Progress (skeleton), Error (retry), Value. Slots FeedView: None = "No pickup times on this date".
- **Responsive**: Compact = single column (summary collapsible above Place order). Medium/Expanded = 2 columns: form (left) + order summary (right, sticky).

| AutomationId | Element |
|---|---|
| `Checkout.Store` | Pickup Store name + address |
| `Checkout.ChangeStore` | Change Pickup Store |
| `Checkout.Fulfillment.Pickup` / `Checkout.Fulfillment.Delivery` | Fulfillment choice (Delivery hidden until R3 flag) |
| `Checkout.PickupTime.Asap` / `Checkout.PickupTime.Schedule` | Pickup Time choice |
| `Checkout.AsapEstimate` | "Ready about 7:45 AM" |
| `Checkout.EstimateChanged` / `Checkout.EstimateChanged.Confirm` | New-estimate panel + confirm |
| `Checkout.Date.<yyyy-MM-dd>` | Date chip (7 days) |
| `Checkout.Slot.<HHmm>` | Slot button; disabled with reason text when unselectable |
| `Checkout.Slot.<HHmm>.Reason` | "Full" / "Available from 9:00" |
| `Checkout.SlotConflict` / `Checkout.SlotConflict.ChooseAnother` | Slot-filled-at-submit panel |
| `Checkout.Contact.Name` / `.Email` / `.Phone` | Contact inputs |
| `Checkout.Contact.Name.Error` / `.Email.Error` / `.Phone.Error` | Field validation text |
| `Checkout.PaymentMethod.Card` / `.ApplePay` / `.GooglePay` | Method options (only available ones rendered) |
| `Checkout.CardHost` | WebView2 hosting the processor card element |
| `Checkout.Line.<lineId>` | Summary line |
| `Checkout.Subtotal` / `Checkout.Discount` / `Checkout.Tax` / `Checkout.Total` | Totals (no tip, D-12) |
| `Checkout.PlaceOrder` | Primary action |
| `Checkout.Progress` | Submitting indicator |
| `Checkout.Error` / `Checkout.Retry` / `Checkout.ChooseOtherMethod` | Decline reason + recovery |
| `Checkout.OfflineNotice` | Offline explanation (D-09) |
| `Checkout.StoreNotAccepting` | Store stopped accepting panel |
| `Checkout.Delivery.Address1` / `.Address2` / `.City` / `.PostalCode` / `.Check` | Delivery address (R3) |
| `Checkout.Delivery.Fee` / `.Window` / `.Unavailable` / `.UsePickup` | Delivery quote (R3) |

## OrderConfirmation (F-07; US-ORDER-01, US-ORDER-03, US-ORDER-07 S4)

- **Model**: `IFeed<Order> Order`, `IState<string> CorrectedEmail`, `IFeed<bool> ShowNotificationPrompt` (`NotificationPromptRules`), `IFeed<bool> IsGuest`.
  Commands: `TrackOrder` (→ `OrderStatus`), `AddToCalendar` (`ILauncherService` → `/orders/{id}/calendar.ics`), `ResendEmail`, `SaveDetails` (→ `SignUp` (006) with a `SignUpPrefill` built from `CustomerContact` + the guest order link token, IC-05), `AllowNotifications`, `NotNow`.
- **Responsive**: single centered column, max width from Layer 3 tokens at Expanded.

| AutomationId | Element |
|---|---|
| `OrderConfirmation.OrderNumber` | Order Number |
| `OrderConfirmation.Line.<lineId>` | Item line |
| `OrderConfirmation.Total` | Total |
| `OrderConfirmation.PickupTime` | ASAP estimate or scheduled date + slot |
| `OrderConfirmation.StoreAddress` | Store name + address |
| `OrderConfirmation.TrackOrder` | Track order |
| `OrderConfirmation.AddToCalendar` | Scheduled only |
| `OrderConfirmation.Email` / `.EditEmail` / `.ResendEmail` | Email used + correction |
| `OrderConfirmation.SaveDetails` | Guest "Save your details for next time" |
| `OrderConfirmation.NotifyPrompt` / `.NotifyPrompt.Allow` / `.NotifyPrompt.NotNow` | Pre-permission explainer |

## OrderStatus (F-08; US-ORDER-02, US-ORDER-06, US-ORDER-07 S2)

- **Model**: `IFeed<Order> Order => Feed.AsyncEnumerable(ct => orders.ObserveOrderAsync(id, 15s, ct))` (or `GetOrderByLinkAsync` for a token),
  `IFeed<DateTimeOffset> LastUpdated`, `IState<bool> ConfirmingCancel`. Commands: `Cancel`, `ConfirmCancel`, `KeepOrder`, `CallStore` (`ILauncherService` `tel:`), `Refresh`.
- **In**: OrderConfirmation, ActiveOrderBanner, OrderDetail, guest link (WASM URL / App Link), notification tap.
- **States**: Error (unknown/expired link) → "This link is no longer valid" + Retry. Offline → last known status + `OrderStatus.LastUpdated`.
- **Responsive**: Compact = vertical stepper; Expanded = horizontal stepper with details beside.

| AutomationId | Element |
|---|---|
| `OrderStatus.Status` | Current status text |
| `OrderStatus.Step.Received` / `.Preparing` / `.ReadyForPickup` / `.PickedUp` | Labeled steps (state in `AutomationProperties.Name`) |
| `OrderStatus.Step.OutForDelivery` / `.Delivered` | R3 delivery steps |
| `OrderStatus.Cancelled` | Cancelled state text |
| `OrderStatus.OrderNumber` / `.PickupTime` / `.Store` | Details |
| `OrderStatus.PickupInstructions` | Shown at ReadyForPickup |
| `OrderStatus.LastUpdated` | "Updated 7:41 AM" (offline/stale) |
| `OrderStatus.Cancel` | Only when `CanCancel` (Received) |
| `OrderStatus.CancelConfirm` / `.CancelConfirm.Yes` / `.CancelConfirm.No` | Confirmation panel |
| `OrderStatus.CancelRefused` | Refusal explanation |
| `OrderStatus.RefundStatus` | "Refund initiated" / "Refund pending" + support |
| `OrderStatus.CallStore` | Store phone |
| `OrderStatus.Refresh` | Manual refresh |

## Orders (F-09; US-ORDER-04)

- **Model**: `IListFeed<OrderSummary> Orders => ListFeed.AsyncPaginatedByCursor<string?, OrderSummary>(null, GetPage)` (20/page), `IFeed<bool> IsMember`.
  Item click → `OrderDetail` via `uen:Navigation.Request="OrderDetail"` + `Navigation.Data`.
- **States**: None = "No orders yet" + Menu link; Guest → `Orders.SignIn` (→ `SignIn`, 006).
- **Responsive**: Compact = list → page. Expanded = list + `OrderDetail` in a detail region.

| AutomationId | Element |
|---|---|
| `Orders.List` | ListView |
| `Orders.Item.<orderNumber>` | Row: date, store, item summary, total, status text |
| `Orders.LoadingMore` | Incremental loading indicator |
| `Orders.Empty` | Empty state |
| `Orders.SignIn` | Guest prompt |

## OrderDetail (F-09; US-ORDER-04, US-ORDER-05, US-ORDER-06 S2)

- **Model**: `IFeed<Order> Order`, `IState<bool> ChoosingMerge`, `IState<bool> ChoosingStore`, `IFeed<ReorderPlan?> LastReorder`.
  Commands: `OrderAgain`, `ReplaceCart`, `AddToCart`, `UseCurrentStore`, `SwitchStore` (→ `StorePicker`), `OpenReceipt` (→ `Receipt`), `TrackOrder`.

| AutomationId | Element |
|---|---|
| `OrderDetail.OrderNumber` / `.Date` / `.Status` | Header |
| `OrderDetail.Line.<lineId>` | Item, options, note, price |
| `OrderDetail.Subtotal` / `.Tax` / `.Total` | Totals |
| `OrderDetail.PaymentMethod` | "Visa •••• 4242" (type + last 4) |
| `OrderDetail.Pickup` | Store + pickup time |
| `OrderDetail.Receipt` | Open Receipt |
| `OrderDetail.TrackOrder` | Active orders only |
| `OrderDetail.OrderAgain` | Reorder |
| `OrderDetail.ReorderStore` / `.ReorderStore.UseCurrent` / `.ReorderStore.Switch` | Different-store panel |
| `OrderDetail.ReorderMerge` / `.ReorderMerge.Replace` / `.ReorderMerge.Add` | Non-empty Cart panel |
| `OrderDetail.ReorderSummary` / `.ReorderSummary.Unavailable.<menuItemId>` / `.ReorderSummary.OpenCart` | Result: unavailable lines with reason |
| `OrderDetail.CallStore` | Shown instead of cancel when Preparing+ |

## Receipt (F-09; US-ORDER-04 S3)

- **Model**: `IFeed<Receipt> Receipt`. Commands: `Save` (`IShareService.SaveAsync`), `Print` (desktop/WASM only; `ILauncherService` opens PDF), `Share` (`IShareService.ShareUriAsync`).
- **Responsive**: printable single column; Expanded uses fixed document width.

| AutomationId | Element |
|---|---|
| `Receipt.Document` | Rendered receipt |
| `Receipt.Save` / `Receipt.Print` / `Receipt.Share` | Actions (`Print` hidden on Android/iOS) |
| `Receipt.Saved` | "Saved" confirmation |

## ActiveOrderBanner control (F-08; US-ORDER-02 S4, ORDER-FR-008)

Hosted by foundation (F027) in `src/HearthCrumb/Presentation/Controls/ActiveOrderBanner.xaml` on Home and Menu headers.
005 supplies `ActiveOrderBannerModel` (`IFeed<Order?> Active => Feed.AsyncEnumerable(orders.ObserveActiveOrderAsync)`, 60 s poll,
refreshed on `EntityMessage<Order>`). Visible iff `Active` has a value with `IsActive`. Tap → `OrderStatus`.
Text: "Order #A123 · Preparing · ready about 7:45". Collapses to one line at Compact; no color-only state.

| AutomationId | Element |
|---|---|
| `ActiveOrderBanner.Root` | Banner container |
| `ActiveOrderBanner.Status` | Status text |
| `ActiveOrderBanner.Open` | Open OrderStatus |

## Telemetry (constants in `TelemetryEvents.Order.cs`; no payment data, no contact data; consent-gated)

| Event | Properties | Ref |
|---|---|---|
| `order_checkout_started` | storeId, isGuest, cartItemCount | SC-ORDER-001 (start of timer), US-ORDER-01 |
| `order_submit_succeeded` | orderId, isGuest, method, pickupKind, durationMs (start → success) | SC-ORDER-003, SC-ORDER-001 |
| `order_submit_failed` | reasonCode (declined/conflict/network), method | SC-ORDER-003 |
| `order_submit_replayed` | replayed=true | SC-ORDER-002 |
| `order_attempt_reconciled` | state | SC-ORDER-002, NFR-REL-03 |
| `order_wallet_unavailable` | method, platform | US-ORDER-01 S4 |
| `order_details_saved` | (guest accepted Save details) | US-ORDER-01 S8 |
| `order_status_viewed` | orderId, status, source (confirmation/banner/link/notification) | US-ORDER-02 |
| `order_status_updated` | orderId, from, to, estimatedReadyAt, at | SC-ORDER-004 |
| `order_link_opened` | valid | US-ORDER-02 S5 |
| `order_slot_selected` | daysAhead, slotTime | US-ORDER-03 |
| `order_slot_conflicted` | | US-ORDER-03 S5 |
| `order_calendar_added` | | US-ORDER-03 S4 |
| `order_history_viewed` | pagesLoaded | US-ORDER-04 |
| `order_receipt_shared` | action (save/print/share) | US-ORDER-04 S3 |
| `order_reorder_completed` | mode, addedCount, unavailableCount, storeChanged | US-ORDER-05 |
| `order_cancel_succeeded` / `order_cancel_refused` | refundOutcome / reason | US-ORDER-06 |
| `order_notification_opened` | orderId, latencyMs (sentAt → opened) | SC-ORDER-005 |
| `order_notification_prompted` / `order_notification_decided` | granted | US-ORDER-07 S4 |
| `order_delivery_quoted` | eligible | US-ORDER-08 |

SC-ORDER-002 is also monitored from back-office charge records; SC-ORDER-006 is a business metric from POS
data (no app event).

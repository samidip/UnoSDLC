# Data Model: Checkout & Orders (005-order)

**Phase 1 output** for [plan.md](plan.md) · **Date**: 2026-12-07

All records are C# immutable `record`s in `src/HearthCrumb.Core/Models/` (namespace `HearthCrumb.Core.Models`),
named per the [glossary](../../sdlc/01-requirements/glossary.md). Money uses the foundation `Money` record
(`Common.cs`, F012). Times are `DateTimeOffset` from `IClock`, and are **shown in the store's time zone** (`StoreTimeZoneId`, 003 "Time zone" rule; PCR-01). Collections are `IImmutableList<T>`.
Keyed records override equality on their ID so MVUX list diffing works (`uno-mvux-records`).

## Ownership

| Owned here (005) | Referenced (owner) |
|---|---|
| Order, OrderLine, OrderStatus, OrderStatusEvent, PickupTime, PickupSlot, Payment, Receipt, CustomerContact, DeliveryDetails, plus supporting records below | Store, OpeningHours, SpecialHours, GeoPoint: defined in specs/003-stores/data-model.md · Cart, CartLine, PriceSummary, CartRevalidationResult: defined in specs/004-cart/data-model.md · MenuItem, Option, Availability: defined in specs/002-menu/data-model.md · CustomerAccount, Profile, Preferences, SavedPaymentMethod: defined in specs/006-customer-account/data-model.md |

## Enums

| Enum | Values | Notes |
|---|---|---|
| `OrderStatus` | `Received, Preparing, ReadyForPickup, PickedUp, Cancelled` (+ `OutForDelivery, Delivered` in R3, FCR-04, gated PD-08) | Foundation naming convention; ORDER-FR-007 |
| `FulfillmentMethod` | `Pickup, Delivery` | Delivery R3 (D-01, ORDER-FR-018) |
| `PickupTimeKind` | `Asap, Scheduled` | D-04 |
| `PaymentMethodType` | `Card, ApplePay, GooglePay` | D-03, ORDER-FR-004 |
| `PaymentOutcome` | `Authorized, Captured, Declined, Refunded, RefundPending` | Edge case *Refund failure* → `RefundPending` |
| `StatusEventSource` | `System, Store` | Spec key entity |
| `SlotUnavailableReason` | `None, Full, Past, OutsideHours, BeforeItemAvailable, BeyondHorizon` | US-ORDER-03 S2/S3 |
| `AttemptState` | `Pending, Succeeded, Declined, Conflict, InProgress, NotFound` | R-02 reconciliation |
| `CheckoutConflict` | `SlotFull, QuoteChanged, StoreNotAccepting, CartInvalid` | ORDER-FR-001/011, edge cases |
| `ReorderMode` | `Replace, Add` | US-ORDER-05 S3 |

## Owned entities

### Order (`Order.cs`)

| Field | Type | Validation / rule | Ref |
|---|---|---|---|
| `OrderId` | `string` | non-empty; equality key | |
| `OrderNumber` | `string` | e.g. `A123`; shown to staff | glossary |
| `StoreId` | `string` | FK → Store (003) | |
| `StoreName`, `StoreAddress`, `StorePhone` | `string` | snapshot at submit | ORDER-FR-006, US-ORDER-06 S2 |
| `StoreTimeZoneId` | `string` | IANA id, snapshot of `Store.TimeZoneId` at submit; every order time is shown in this zone (`StoreTime.ToStoreLocal`) | STORE-FR-004, SC-STORE-004 (PCR-01) |
| `Customer` | `CustomerContact` | required | ORDER-FR-003 |
| `MemberId` | `string?` | null for Guest | D-02 |
| `Fulfillment` | `FulfillmentMethod` | `Pickup` until R3 | D-01 |
| `PickupTime` | `PickupTime` | required for Pickup | D-04 |
| `Delivery` | `DeliveryDetails?` | required iff `Fulfillment == Delivery` | ORDER-FR-018 |
| `Lines` | `IImmutableList<OrderLine>` | 1..; total quantity ≤ 100 | D-06 |
| `Subtotal`, `Discount`, `Tax`, `Total` | `Money` | `Total = Subtotal − Discount + Tax (+ DeliveryFee)`; no tip field | ORDER-FR-002, ORDER-FR-019 (D-12) |
| `Payment` | `Payment` | required | ORDER-FR-004 |
| `Status` | `OrderStatus` | transitions via `OrderStatusRules` | ORDER-FR-007 |
| `History` | `IImmutableList<OrderStatusEvent>` | ordered by time | |
| `EstimatedReadyAt` | `DateTimeOffset` | ASAP estimate or slot start | SC-ORDER-004 |
| `PickupInstructions` | `string?` | shown when ReadyForPickup | US-ORDER-02 S3 |
| `StatusToken` | `string?` | guest link token (read-only) | ORDER-FR-009 |
| `CreatedAt`, `UpdatedAt` | `DateTimeOffset` | | |
| `CanCancel` | computed | `OrderStatusRules.CanCancel(Status)` | D-07 |
| `IsActive` | computed | not `PickedUp`/`Cancelled`/`Delivered` | ORDER-FR-008 |

### OrderLine (`Order.cs`)

Snapshot at purchase: `LineId`, `MenuItemId`, `ItemName`, `SelectedOptions: IImmutableList<OrderLineOption(Name, PriceDelta)>`,
`Quantity` (1..24, D-06), `Note` (≤ 100 chars, CART-FR-013), `UnitPrice`, `LineTotal` (`Money`).
Created from `CartLine` (004) at submit; never mutated.

### OrderStatusEvent (`OrderStatus.cs`)

`Status: OrderStatus`, `At: DateTimeOffset`, `Source: StatusEventSource`.

### PickupTime (`PickupTime.cs`)

`Kind: PickupTimeKind`, `SlotStart: DateTimeOffset?` (required iff `Scheduled`), `EstimatedAt: DateTimeOffset`
(ASAP estimate or slot start). Factory methods `PickupTime.Asap(estimate)` / `PickupTime.Scheduled(slot)`.

### PickupSlot (`PickupSlot.cs`)

| Field | Type | Rule | Ref |
|---|---|---|---|
| `StoreId` | `string` | | |
| `Start` | `DateTimeOffset` | aligned to :00/:15/:30/:45 | D-04 |
| `End` | `DateTimeOffset` | `Start + 15 min` | D-04 |
| `Capacity`, `Remaining` | `int` | `0 ≤ Remaining ≤ Capacity` | ORDER-FR-010 |
| `IsSelectable` | `bool` | computed by `PickupSlotRules.Evaluate` | ORDER-FR-010 |
| `UnavailableReason` | `SlotUnavailableReason` | `None` iff selectable | US-ORDER-03 S2 |

### Payment (`Payment.cs`)

`PaymentId`, `Method: PaymentMethodType`, `Brand: string?`, `Last4: string?` (exactly 4 digits, cards only),
`Amount: Money`, `Outcome: PaymentOutcome`, `ProcessorReference: string` (opaque),
`Refunds: IImmutableList<Refund(RefundId, Amount, Outcome, At)>`.
**Never** contains PAN, CVC, expiry, or wallet cryptograms (NFR-SEC-01).

Supporting: `PaymentToken(string Token, PaymentMethodType Method, string? Brand, string? Last4)`: single-use,
held in memory only, never persisted or logged (constitution VII). `PaymentRequest(Money Amount, string StoreName, string OrderLabel)`.
`PaymentTokenResult(PaymentToken? Token, bool Cancelled, string? ErrorCode)`.

### Receipt (`Receipt.cs`)

`OrderId`, `OrderNumber`, `IssuedAt`, `StoreName`, `StoreAddress`, `Lines: IImmutableList<OrderLine>`,
`Subtotal`, `Discount`, `Tax`, `Total`, `PaymentMethod: PaymentMethodType`, `Last4: string?`,
`PickupTime: PickupTime`, `DocumentUrl: Uri` (PDF), `ShareUrl: Uri` (signed, short-lived). ORDER-FR-013.

### CustomerContact (`CustomerContact.cs`)

| Field | Type | Validation (`CheckoutRules.ValidateContact`) | Ref |
|---|---|---|---|
| `Name` | `string` | trimmed, 1–80 chars | ORDER-FR-003 |
| `Email` | `string` | RFC 5322 simplified pattern, ≤ 254 | ORDER-FR-003 |
| `MobileNumber` | `string` | US E.164 after normalization (`+1` + 10 digits) (D-11) | ORDER-FR-003 |

Guest contact is used only for this order (D-02). Members: pre-filled from `Profile` (006).

### DeliveryDetails (`DeliveryDetails.cs`, R3, gated PD-08)

`AddressLine1`, `AddressLine2?`, `City`, `PostalCode` (US 5-digit), `ZoneId?`, `Fee: Money?`,
`WindowStart`, `WindowEnd: DateTimeOffset?`, `IsEligible: bool`. ORDER-FR-018.

## Supporting records (`Checkout.cs`, `OrderQueries.cs`)

| Record | Fields | Purpose |
|---|---|---|
| `CheckoutDraft` | `StoreId, CartId, Fulfillment, PickupTime, CustomerContact?, PaymentMethodType?, DeliveryDetails?` | Checkout form state |
| `CheckoutQuote` | `QuoteId, StoreId, StoreTimeZoneId, Lines, Subtotal, Discount, Tax, DeliveryFee?, Total, AsapEstimate, ExpiresAt` | ORDER-FR-002; `StoreTimeZoneId` formats `AsapEstimate` (PCR-01) |
| `OrderSubmission` | `QuoteId, CustomerContact, PickupTime, Fulfillment, DeliveryDetails?, PaymentToken` | Body of `POST /checkout/orders` |
| `CheckoutAttempt` | `IdempotencyKey: Guid, QuoteId, CartHash, CreatedAt, State: AttemptState` | Persisted in `IKeyValueStorage` key `order.pending-attempt` (R-02) |
| `SubmitResult` | `State: AttemptState, Order?, Conflict: CheckoutConflict?, DeclineReason: string?, Replayed: bool, NewQuote: CheckoutQuote?` | ORDER-FR-005/011 |
| `OrderSummary` | `OrderId, OrderNumber, CreatedAt, StoreName, StoreTimeZoneId, ItemSummary, Total, Status` | History rows (US-ORDER-04 S1); dates in the store's zone (PCR-01) |
| `OrderPage` | `Items: IImmutableList<OrderSummary>, NextCursor: string?` | ORDER-FR-012 |
| `CancelResult` | `Cancelled: bool, Order, RefundOutcome: PaymentOutcome?, RefusalReason: string?, StorePhone` | US-ORDER-06 |
| `ReorderPlan` | `StoreId, AvailableLines: IImmutableList<CartLine>, UnavailableLines: IImmutableList<UnavailableLine(ItemName, Reason)>` | ORDER-FR-015 |
| `OrderLink` | `StatusToken?: string, OrderId?: string` | ORDER-FR-009 deep link |
| `PushRegistration` | `DeviceId, Platform, Token, Enabled` | US-ORDER-07 |
| `DeliveryQuote` | `IsEligible, ZoneId?, Fee?, WindowStart?, WindowEnd?, SuggestPickup` | US-ORDER-08 |

## Relationships

```mermaid
erDiagram
  Order ||--|{ OrderLine : contains
  Order ||--|{ OrderStatusEvent : history
  Order ||--|| Payment : "paid by"
  Order ||--|| CustomerContact : "for"
  Order ||--|| PickupTime : "ready at"
  Order |o--o| DeliveryDetails : "R3"
  Order ||--o| Receipt : "renders"
  PickupTime |o--o| PickupSlot : "scheduled in"
  Order }o--|| Store : "Pickup Store (003)"
  OrderLine }o--|| MenuItem : "snapshot of (002)"
  Order }o--o| CustomerAccount : "Member (006)"
```

## OrderStatus state machine (`OrderStatusRules`)

```mermaid
stateDiagram-v2
  [*] --> Received : submit succeeded
  Received --> Preparing : store starts
  Received --> Cancelled : customer cancels (D-07) / store cancels
  Preparing --> ReadyForPickup
  ReadyForPickup --> PickedUp
  Preparing --> OutForDelivery : R3 Delivery only
  OutForDelivery --> Delivered : R3
  PickedUp --> [*]
  Delivered --> [*]
  Cancelled --> [*]
```

- Customer cancellation is allowed **only** from `Received` (ORDER-FR-016, D-07). A store-initiated
  cancel from later states is reflected but not modeled as a customer action.
- `ReadyForPickup` remains if not picked up by close (edge case); the UI shows store contact.
- Backward transitions are invalid; `OrderStatusRules.Apply` ignores stale events (older `At`) so polling
  never moves the UI backward.

## Rule classes (`src/HearthCrumb.Core/Rules/`)

| Class | Members | Enforces | Tests |
|---|---|---|---|
| `PickupSlotRules` | `GenerateSlots(storeHours, specialHours, date)`, `Evaluate(slot, now, cartAvailableFrom[])`, `Horizon(now)` (7 days), `EarliestAsap(now, prepMinutes)` | ORDER-FR-010, D-04, US-ORDER-03 S1–S3 | `tests/HearthCrumb.Core.Tests/Order/PickupSlotRulesTests.cs` |
| `OrderStatusRules` | `CanTransition(from,to)`, `Apply(order, event)`, `CanCancel(status)`, `IsActive(status)`, `Steps(fulfillment)` | ORDER-FR-007/008/016, D-07 | `.../Order/OrderStatusRulesTests.cs` |
| `CheckoutRules` | `ValidateContact(contact)`, `NormalizeMobile(s)`, `BeginAttempt(quote, cartHash, now)`, `NextAttempt(previous, result)` (new key only after terminal decline), `CanSubmit(draft, quote, isOnline)`, `ValidateTotals(quote)` (no tip, D-12) | ORDER-FR-002/003/005/019, D-09 | `.../Order/CheckoutRulesTests.cs` |
| `OrderLinkRules` | `TryParse(Uri, out OrderLink)`, `BuildStatusUri(token)` | ORDER-FR-009 | `.../Order/OrderLinkRulesTests.cs` |
| `NotificationPromptRules` | `CanAsk(hasOrdered, lastDeniedAt, now)` (≥ 30 days) | US-ORDER-07 S4 | `.../Order/NotificationPromptRulesTests.cs` |
| `ReorderRules` | `NeedsStoreChoice(orderStoreId, pickupStoreId)`, `NeedsMergeChoice(cart)` | ORDER-FR-015, US-ORDER-05 S3/S4 | `.../Order/ReorderRulesTests.cs` |
| `DeliveryRules` (R3) | `ValidateAddress(details)` | ORDER-FR-018 | `.../Order/DeliveryRulesTests.cs` |

Every enforcing method carries a `// ORDER-FR-NNN` comment (foundation convention).

## Service interfaces (`src/HearthCrumb.Core/Services/`)

```csharp
public interface ICheckoutService            // 005
{
    Task<CheckoutQuote> GetQuoteAsync(CheckoutDraft draft, CancellationToken ct);                 // POST /checkout/quote
    Task<IImmutableList<PickupSlot>> GetPickupSlotsAsync(string storeId, DateOnly date, CancellationToken ct); // GET /stores/{storeId}/pickup-slots
    Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid idempotencyKey, CancellationToken ct);   // POST /checkout/orders
    Task<SubmitResult> ResolveAttemptAsync(Guid idempotencyKey, CancellationToken ct);           // GET /checkout/attempts/{key}
    Task<DeliveryQuote> GetDeliveryQuoteAsync(string storeId, DeliveryDetails address, CancellationToken ct); // R3
}
public interface IPaymentService             // 005, platform seam
{
    Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct);
    Task<PaymentTokenResult> TokenizeAsync(PaymentMethodType method, PaymentRequest request, CancellationToken ct);
}
public interface IOrderService               // 005
{
    IAsyncEnumerable<Order> ObserveOrderAsync(string orderId, TimeSpan interval, CancellationToken ct);
    Task<Order> GetOrderAsync(string orderId, CancellationToken ct);
    Task<Order> GetOrderByLinkAsync(string statusToken, CancellationToken ct);
    IAsyncEnumerable<Order?> ObserveActiveOrderAsync(CancellationToken ct);                      // banner + Home
    Task<OrderPage> GetOrdersAsync(string? cursor, int limit, CancellationToken ct);
    Task<Order?> GetLatestOrderAsync(CancellationToken ct);                                    // used by 001 US-HOME-03
    Task<CancelResult> CancelAsync(string orderId, CancellationToken ct);
    Task<ReorderPlan> GetReorderPlanAsync(string orderId, string storeId, CancellationToken ct);
    Task<Receipt> GetReceiptAsync(string orderId, CancellationToken ct);
    Task ResendConfirmationAsync(string orderId, string email, CancellationToken ct);
    Task ClaimGuestOrdersAsync(CancellationToken ct);                                          // ORDER-FR-014
    Task RegisterPushDeviceAsync(PushRegistration registration, CancellationToken ct);
}
public interface INotificationService        // 005, platform seam (PD-10)
{
    Task<NotificationPermission> GetPermissionAsync();             // NotGranted, Granted, Denied, Unsupported
    Task<NotificationPermission> RequestPermissionAsync();
    Task<PushRegistration?> RegisterAsync(CancellationToken ct);
    event EventHandler<OrderLink> NotificationOpened;
}
```

Change propagation: `IOrderService` publishes `EntityMessage<Order>` via `IMessenger` on submit, status change
and cancel, so `ActiveOrderBanner`, `Orders` and Home (001) refresh without coupling.

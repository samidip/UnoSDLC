# Data Model: Shopping Cart (004-cart)

**Phase 1 output** · **Date**: 2026-12-07 · **Plan**: [plan.md](plan.md) · **Research**: [research.md](research.md)

All records are immutable C# `record`s in `src/HearthCrumb.Core/Models/` (namespace
`HearthCrumb.Core.Models`), named per the [glossary](../../sdlc/01-requirements/glossary.md).
Collections are `IImmutableList<T>`. Money uses the foundation `Money` record (F012).

## Referenced (not owned here)

| Type | Owner |
|---|---|
| `MenuItem`, `OptionGroup`, `Option`, `Availability` enum, `StoreAvailability` | defined in [specs/002-menu/data-model.md](../002-menu/data-model.md) |
| `PricingRules` (unit price from item + options), `AvailabilityRules` (same-category substitute) | defined in specs/002-menu/data-model.md |
| `Store` (incl. `TaxRate`, see plan.md cross-spec dependencies), `PickupStoreSelection` | defined in [specs/003-stores/data-model.md](../003-stores/data-model.md) |
| `Order` (consumes `Cart` at checkout start) | defined in [specs/005-order/data-model.md](../005-order/data-model.md) |
| `CustomerAccount` (Member identity for the Cart owner) | defined in [specs/006-customer-account/data-model.md](../006-customer-account/data-model.md) |
| `Money` | foundation F012, `src/HearthCrumb.Core/Models/Common.cs` |

## Owned entities

### Cart — `Models/Cart.cs`

| Field | Type | Rules |
|---|---|---|
| `CartId` | `string` | Stable id; device-generated Guid for Guests, server id for Members. MVUX key |
| `Owner` | `CartOwner` | `Guest(DeviceId)` or `Member(MemberId)` (CART-FR-001) |
| `StoreId` | `string` | Exactly one Pickup Store (CART-FR-001, **D-05**). All lines priced for it |
| `Lines` | `IImmutableList<CartLine>` | Ordered by insertion; ≤ `MaxPerCart` total quantity (CART-FR-003, **D-06**) |
| `AppliedPromo` | `PromoCode?` | At most one (CART-FR-014) |
| `Notices` | `IImmutableList<CartNotice>` | Pending customer-facing notices (merge, expiry, price change, conflict, promo removed) |
| `RecentRequestIds` | `IImmutableList<Guid>` | Last 50 add request ids (CART-FR-015) |
| `UpdatedAt` | `DateTimeOffset` | Last change (any line or field); drives 7-day expiry (CART-FR-010) and cart-level LWW |
| `ETag` | `string?` | Server version (Members only) |

Derived (not stored): `ItemCount = Σ Lines.Quantity` (CART-FR-004), `IsEmpty`.

### CartOwner — `Models/Cart.cs`

`abstract record CartOwner; record GuestOwner(string DeviceId) : CartOwner; record MemberOwner(string MemberId) : CartOwner;`

### CartLine — `Models/CartLine.cs`

| Field | Type | Rules |
|---|---|---|
| `LineId` | `Guid` | Stable across edits (US-CART-02 S3). MVUX key |
| `MenuItemId` | `string` | → `MenuItem` (002) |
| `ItemName` | `string` | Snapshot for display/offline |
| `PhotoUrl` | `string?` | Snapshot (US-CART-02 S1) |
| `Options` | `IImmutableList<CartLineOption>` | Chosen options snapshot |
| `Quantity` | `int` | 1..`MaxPerLine` (24) (CART-FR-003). 0 is never stored: it means remove (US-CART-02 S2) |
| `UnitPrice` | `Money` | Price at time of add; updated by revalidation (CART-FR-011/012) |
| `PreviousUnitPrice` | `Money?` | Set when revalidation changed the price; cleared when the notice is dismissed (CART-FR-012) |
| `Note` | `string?` | ≤ 100 chars, trimmed; empty → null (CART-FR-013) |
| `Validation` | `CartLineValidation` | See state below |
| `SuggestedSubstituteId` | `string?` | MenuItemId from 002 `AvailabilityRules` when flagged SoldOut/NotOffered |
| `AvailableFrom` | `TimeOnly?` | When `Validation = AvailableLater` |
| `UpdatedAt` | `DateTimeOffset` | Per-line LWW (CART-FR-008) |

Derived: `ConfigurationKey = MenuItemId + "|" + join(",", Options.OrderBy(OptionId).Select(OptionId))`
(identity for merge, CART-FR-002; note is **not** part of the key), `LinePrice = UnitPrice × Quantity`,
`DisplayKey` (AutomationId suffix: `MenuItemId`, or `MenuItemId-n` when several lines share an item;
computed by `CartRules.DisplayKeys`).

### CartLineOption — `Models/CartLine.cs`

`record CartLineOption(string OptionGroupId, string OptionId, string Name, Money PriceDelta);`

### CartLineValidation (enum) and line state — `Models/CartLine.cs`

| Value | Meaning | In totals | Blocks checkout | Source |
|---|---|---|---|---|
| `Valid` | OK at current store | yes | no | |
| `SoldOut` | Item Sold Out today | no | **yes** | US-CART-04 S1 |
| `NotOffered` | Item not offered at this store | no | **yes** | US-CART-04 S1, S3 |
| `OptionUnavailable` | A chosen option is no longer offered | no | **yes** (fix via Edit) | US-CART-04 S4 |
| `AvailableLater` | Item has an Available From time later than ASAP | yes | no (005 offers scheduled pickup) | Edge Case |
| `Unverified` | Not yet revalidated (offline / just restored) | yes | **yes** until revalidated online | D-09 |

```text
Unverified ──revalidate──▶ Valid | SoldOut | NotOffered | OptionUnavailable | AvailableLater
any flagged ──Edit (ReplaceLine) / store switch / revalidate──▶ re-evaluated
any ──Remove──▶ (deleted; restorable by Undo for 6 s)
```

### PriceSummary — `Models/PriceSummary.cs`

`record PriceSummary(Money Subtotal, Money Discount, Money EstimatedTax, Money EstimatedTotal, int ItemCount, int ExcludedLineCount);`
Computed only by `CartRules.Summarize` (CART-FR-005). Tax = rate of `Store.TaxRate` (research R7).

### PromoCode — `Models/PromoCode.cs`

| Field | Type | Rules |
|---|---|---|
| `Code` | `string` | Uppercase, 3–20 `[A-Z0-9]` |
| `Kind` | `PromoDiscountKind` | `Percent` \| `Amount` |
| `Value` | `decimal` | Percent 1–100 or USD amount |
| `MinimumSubtotal` | `Money?` | Eligibility (US-CART-06 S2 "Minimum order $20") |
| `EligibleMenuItemIds` | `IImmutableList<string>` | Empty = all items |
| `StartsAt` / `EndsAt` | `DateTimeOffset?` | Date window |
| `SingleUsePerMember` | `bool` | Single-use flag |
| `DiscountApplied` | `Money` | Computed on apply/revalidate |

`PromoRejection` enum: `NotFound, Expired, NotYetActive, BelowMinimum, NoEligibleItems, AlreadyUsed, OneCodePerOrder`
(CART-FR-014). `record PromoValidationResult(bool IsValid, PromoCode? Promo, PromoRejection? Reason, Money? MinimumSubtotal);`

### CartRevalidationResult — `Models/CartRevalidationResult.cs`

| Field | Type |
|---|---|
| `Cart` | `Cart` (updated lines, `Validation`, prices) |
| `Trigger` | `RevalidationTrigger { CartOpened, StoreChanged, CheckoutStart, Resumed }` (CART-FR-011) |
| `Changes` | `IImmutableList<CartLineChange>`: `PriceChanged(LineId, Money Old, Money New)`, `Flagged(LineId, CartLineValidation Reason)`, `Cleared(LineId)`, `PromoRemoved(string Code, PromoRejection Reason)` |
| `CheckoutBlockers` | `IImmutableList<CheckoutBlocker>` (`InvalidLines`, `EmptyCart`, `Offline`, `OverLimit`) |
| `CanCheckout` | `bool` = `CheckoutBlockers.Count == 0` |

### Supporting records (owned)

| Record | File | Purpose |
|---|---|---|
| `AddToCartRequest(Guid RequestId, string StoreId, string MenuItemId, string ItemName, string? PhotoUrl, IImmutableList<CartLineOption> Options, int Quantity, Money UnitPrice)` | `Models/CartLine.cs` | Produced by 002 ItemDetail "Add to cart" |
| `CartLimits(int MaxPerLine = 24, int MaxPerCart = 100)` | `Models/Cart.cs` | D-06, configurable (research R10) |
| `CartMutationResult(Cart Cart, CartMutationOutcome Outcome, CartLine? Line)`; `CartMutationOutcome { Added, Merged, Updated, Removed, Restored, Duplicate, LineLimitReached, CartLimitReached, StoreMismatch, NoteTooLong }` | `Models/CartMutationResult.cs` | Explains every rejection (US-CART-01 S4) |
| `CartMergeResult(Cart Cart, int CombinedLines, int AddedLines, IImmutableList<string> CappedItemNames, IImmutableList<string> DroppedItemNames)` | `Models/CartMergeResult.cs` | US-CART-03 S3 summary |
| `CartNotice(Guid NoticeId, CartNoticeKind Kind, IImmutableList<string> Args, DateTimeOffset CreatedAt)`; `CartNoticeKind { Merged, Expired, PriceChanged, StoreChanged, SyncConflict, PromoRemoved, LineLimitReached, CartLimitReached }` | `Models/CartNotice.cs` | Localized via `x:Uid` `Cart.Notice.<Kind>` |
| `PendingCartOperation(Guid OperationId, CartOperationKind Kind, Guid? LineId, CartLine? Payload, DateTimeOffset BaseUpdatedAt)` | `Models/PendingCartOperation.cs` | Offline outbox (research R4) |

## Rule classes (pure, `src/HearthCrumb.Core/Rules/`)

| Class / method | Enforces | Notes |
|---|---|---|
| `CartRules.AddLine(Cart, AddToCartRequest, CartLimits, DateTimeOffset now)` | CART-FR-001, 002, 003, 015 | StoreMismatch; Duplicate RequestId; identical key merges (cap 24); ≤ 100 total |
| `CartRules.SetQuantity(Cart, Guid lineId, int qty, CartLimits, now)` | CART-FR-003, 006 | qty 0 ⇒ remove; >24 or total >100 ⇒ rejected outcome |
| `CartRules.ReplaceLine(Cart, Guid lineId, CartLine edited, CartLimits, now)` | CART-FR-006 | In place; merges with an identical other line |
| `CartRules.RemoveLine` / `RestoreLine(Cart, CartLine, int index, now)` | CART-FR-006 | Undo restores position |
| `CartRules.SetNote(Cart, Guid lineId, string? note, now)` | CART-FR-013 | > 100 chars ⇒ `NoteTooLong` |
| `CartRules.Summarize(Cart, decimal taxRate)` → `PriceSummary` | CART-FR-005 | Excludes flagged lines; half-even rounding |
| `CartRules.ItemCount(Cart)` | CART-FR-004 | |
| `CartRules.Merge(Cart guest, Cart member, CartLimits, now)` → `CartMergeResult` | CART-FR-009 | |
| `CartRules.IsExpired(Cart, now)` (≥ 7 days since `UpdatedAt`) | CART-FR-010 | |
| `CartRules.Revalidate(Cart, StoreAvailability, IReadOnlyDictionary<string, MenuItem>, RevalidationTrigger, now)` → `CartRevalidationResult` | CART-FR-011, 012 | Uses 002 `PricingRules`/`AvailabilityRules` |
| `CartRules.CheckoutBlockers(Cart, bool isOnline)` | CART-FR-011, D-09 | |
| `CartRules.DisplayKeys(Cart)` | constitution V | Stable AutomationId suffixes |
| `CartSyncRules.Reconcile(Cart local, Cart server, IReadOnlyList<PendingCartOperation> pending)` → `(Cart, bool conflicted)` | CART-FR-008 | LWW per line by `UpdatedAt` |
| `PromoRules.Evaluate(PromoCode, Cart, PriceSummary, now)` → `PromoValidationResult`; `PromoRules.Discount(...)` | CART-FR-014 | Also re-run on revalidation (US-CART-06 S3) |

## Messages (CommunityToolkit.Mvvm `IMessenger`, foundation pattern)

| Direction | Message | Sender → Receiver | Effect |
|---|---|---|---|
| Published | `EntityMessage<Cart>(EntityChange.Updated, cart)` | `ICartService` → CartModel, CartBadgeModel, 005 CheckoutModel | Totals, count, blockers refresh |
| Published | `EntityMessage<CartLine>(Created/Updated/Deleted, line)` | `ICartService` → CartModel `IListState<CartLine>` (key `LineId`) | List updates in place |
| Consumed | `EntityMessage<PickupStoreSelection>(Updated)` | 003 `IPickupStoreService` → `ICartService` | Move Cart to new store, `RevalidateAsync(StoreChanged)`, `StoreChanged` notice (US-CART-04 S3) |
| Consumed | `EntityMessage<StoreAvailability>(Updated)` | 002 `IAvailabilityService` → `ICartService` | Re-flag lines while the Cart is visible |
| Direct call (not a message) | `ICartService.MergeOnSignInAsync` / `OnSignedOutAsync` | 006 sign-in/out flow → `ICartService` | US-CART-03 S3, sign-out edge case (research R11) |
| Direct call | `ICartService.RevalidateAsync(CheckoutStart)` | 005 checkout start → `ICartService` | CART-FR-011 gate |

## Persistence keys (`IOfflineCache`, research R2/R4)

| Key | Content |
|---|---|
| `cart/current` | Serialized `Cart` (Guest, or local copy of Member Cart) |
| `cart/outbox` | `IImmutableList<PendingCartOperation>` |
| `cart/limits` | Last `CartLimits` from `/carts/limits` |

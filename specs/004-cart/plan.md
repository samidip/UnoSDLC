# Implementation Plan: Shopping Cart

**Branch**: `004-cart` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md) | **Feature**: F-06 Cart
**Input**: Feature specification from `specs/004-cart/spec.md`
**Builds on**: [Foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding; nothing here redefines it) and foundation tasks F001–F038
**Grounding**: Uno Platform docs MCP (MVUX messaging, list-states, Storage, Responsive extension, Drawer, Navigator for-result); see [research.md](research.md)

## Summary

Customers add configured items to one Cart per Pickup Store, review and edit it (quantity, options,
notes, undo), see subtotal, estimated tax, discount and total, keep it across restarts and devices,
and are warned about sold-out items, option changes and price changes before checkout. Promo codes
arrive in R3.

Technical approach: a local-first `ICartService` (mock + API) is the single source of truth. It
persists through `IOfflineCache`, syncs Member Carts with ETag polling and per-line last-write-wins,
queues offline edits, and broadcasts `EntityMessage<Cart>` / `EntityMessage<CartLine>`. All business
logic (merge, limits, totals, tax, revalidation, expiry, Guest→Member merge, idempotent add, sync
reconciliation, promo eligibility) lives in pure `CartRules`, `CartSyncRules` and `PromoRules` in
`HearthCrumb.Core`, exhaustively unit-tested. UI: `CartPage` (full page on Compact/Medium, side
panel in Menu's `Cart` region on Expanded) and the global `CartBadge`.

### Story → feature → iteration ([backlog](../../sdlc/02-planning/backlog.md))

| Story | Title | Priority | Feature | Release | Iteration | WI |
|---|---|---|---|---|---|---|
| US-CART-01 | Add an item to my cart | P1 | F-06 | R1 | I1 | WI-CART-01 |
| US-CART-02 | Review and edit my cart | P1 | F-06 | R1 | I2 | WI-CART-02 |
| US-CART-03 | Keep my cart between visits and devices | P1 | F-06 | R1 | I2 | WI-CART-03 |
| US-CART-04 | Be warned about sold-out items and price changes | P1 | F-06 | R1 | I2 | WI-CART-04 |
| US-CART-05 | Add a note to an item | P3 | F-06 | R3 | I9 | WI-CART-05 |
| US-CART-06 | Apply a promo code | P3 | F-06 | R3 | I9 | WI-CART-06 |

## Technical Context (feature deltas only)

**Language/Version, Platforms, Testing**: as foundation (C# 14 / .NET 10, Uno 7, 4 TFMs; NUnit + Uno.UITest + Uno App MCP).
**New dependencies**: none. Requires the `Mvvm` UnoFeature for MVUX `messenger.Observe` (see Foundation change requests).
**Storage**: `IOfflineCache` keys `cart/current`, `cart/outbox`, `cart/limits` (research R2/R4/R10).
**Sync**: ETag polling of `/carts/me` every 5 s while foreground + signed in; per-line LWW (research R3).
**Performance Goals**: quantity change → totals updated < 100 ms (pure rules, no network); cross-device change visible ≤ 10 s p95 (SC-CART-003); a 40-item, 10-line cart scrolls smoothly (SC-CART-004).
**Constraints**: D-05 one cart = one store; D-06 24/line, 100/cart (configurable); D-09 edits offline, checkout online only; note ≤ 100 chars; undo ≥ 5 s.
**Scale/Scope**: 1 route (`Cart`), 2 shared controls (`CartBadge`, `CartNoticeHost`), 2 services (`ICartService`, `IPromoService`), 13 endpoints, 24 acceptance scenarios.

## Constitution Check

| Principle | Feature gate | Status |
|---|---|---|
| I. Spec Before Code | Every task, rule method (`// CART-FR-xxx`), AutomationId and telemetry event cites US-CART-0x / CART-FR / SC-CART IDs | ✅ PASS |
| II. One Codebase | No platform code; persistence via Uno Storage, side panel via Responsive extension; every story verified on Desktop, WASM, Android | ✅ PASS |
| III. Design System | Material resources only; Toolkit `NavigationBar`, `Responsive`; WinUI `InfoBar`/`NumberBox` with theme styles; no hex/font sizes | ✅ PASS |
| IV. Grounded, Verified | Uno docs cited in research.md; one Uno App MCP verification task per story phase | ✅ PASS |
| V. Scenarios → Tests | 24 Given/When/Then → 24 `US_CART_0x_Sn_*` UI tests + rule/service unit tests written first; AutomationId on every interactive element | ✅ PASS |
| VI. Accessible | Badge count announced (`LiveSetting`), line flags use text + icon, undo timer pauses on focus, 44×44 steppers, 200% text scaling | ✅ PASS |
| VII. Observable | `cart_*` events mapped to SC-CART-001..004 in contracts/ui-contract.md; no personal data | ✅ PASS |
| VIII. Simplicity | Service + messaging (foundation pattern), no new packages, polling instead of WebSockets | ✅ PASS |

Post-design re-check (after Phase 1): unchanged, all ✅ PASS.

## Project Structure

### Documentation (this feature)

```text
specs/004-cart/
├── plan.md  research.md  data-model.md  quickstart.md  tasks.md
└── contracts/
    ├── cart-api.yaml        # OpenAPI 3.1 fragment (/carts/*, /promos/*)
    └── ui-contract.md       # Cart route + CartBadge, AutomationIds, telemetry
```

### Source code (files added inside foundation folders)

```text
src/HearthCrumb.Core/
├── Models/        Cart.cs (Cart, CartOwner, CartLimits) · CartLine.cs (CartLine, CartLineOption,
│                  CartLineValidation, AddToCartRequest) · PriceSummary.cs · PromoCode.cs (PromoCode,
│                  PromoRejection, PromoValidationResult) · CartRevalidationResult.cs · CartMutationResult.cs ·
│                  CartMergeResult.cs · CartNotice.cs · PendingCartOperation.cs
├── Rules/         CartRules.cs · CartSyncRules.cs · PromoRules.cs
├── Services/      ICartService.cs · IPromoService.cs           # fill F013 stubs
└── Telemetry/     TelemetryEvents.Cart.cs                      # partial class, cart_* constants
src/HearthCrumb.Data/
├── Mock/          MockCartService.cs · MockPromoService.cs · MockCartServer.cs (in-memory Member carts)
│   └── Seed/      carts.json · promos.json
├── Api/           ApiCartService.cs · ApiPromoService.cs · CartSyncLoop.cs   (+ cart-api.yaml merged into openapi.yaml)
└── ServiceCollectionExtensions.cs                              # register Cart services (edit)
src/HearthCrumb/
├── Presentation/Cart/      CartPage.xaml(.cs) · CartModel.cs · CartRoutes.cs · CartLineTemplate.xaml
├── Presentation/Controls/  CartBadge.xaml(.cs) · CartBadgeModel.cs · CartNoticeHost.xaml(.cs)
├── Presentation/Shell/     MainPage.xaml (host CartNoticeHost; edit)
├── Presentation/Dev/       DevPanelPage.xaml (cart actions; edit)
├── Strings/en/Resources.resw                                   # Cart.* / CartBadge.* strings (edit)
└── appsettings.json                                            # Cart:MaxPerLine, Cart:MaxPerCart, Cart:SyncIntervalSeconds (edit)
tests/
├── HearthCrumb.Core.Tests/Cart/   CartRulesAddTests.cs · CartRulesEditTests.cs · CartRulesSummaryTests.cs ·
│                                  CartRulesMergeTests.cs · CartRulesExpiryTests.cs · CartRulesRevalidateTests.cs ·
│                                  CartSyncRulesTests.cs · CartRulesNoteTests.cs · PromoRulesTests.cs
├── HearthCrumb.Data.Tests/Cart/   MockCartServiceTests.cs · MockCartPersistenceTests.cs · MockCartSyncTests.cs ·
│                                  MockCartRevalidationTests.cs · MockPromoServiceTests.cs · CartApiContractTests.cs
└── HearthCrumb.UITests/Cart/      US_CART_01Tests.cs … US_CART_06Tests.cs
```

**Structure decision**: Foundation's three projects; no new folders beyond `Cart/` test subfolders.

## Cross-spec dependencies

| Needs | From | Detail |
|---|---|---|
| `MenuItem`, `Option`, `StoreAvailability`, `PricingRules`, `AvailabilityRules.SuggestSubstitute` | 002 | Used by `CartRules.Revalidate` (US-CART-04) |
| `IMenuService` / `IAvailabilityService` read by store | 002 | Revalidation input; `EntityMessage<StoreAvailability>` |
| `ItemDetail` "Add to cart" builds `AddToCartRequest` (new `RequestId` per open) and calls `ICartService.AddLineAsync`; `ResultDataViewMap<ItemDetailPage, ItemDetailModel, CartLine>` edit mode | 002 | US-CART-01, US-CART-02 S3 |
| Menu page right column `ContentControl` region `Cart`, visible at Expanded | 002 | US-CART-02 S6 |
| `Store.TaxRate` (decimal); `EntityMessage<PickupStoreSelection>` on switch; warn-before-switch UI | 003 | Tax (R7); US-CART-04 S3 |
| Checkout start calls `ICartService.RevalidateAsync(CheckoutStart)`; navigates only if `CanCheckout`; carries `CartLine.Note` into the Order; compares `cartHash` for SC-CART-001 | 005 | CART-FR-011, US-CART-05 S1 |
| Sign-in calls `ICartService.MergeOnSignInAsync`; sign-out calls `OnSignedOutAsync`; Member seed in `members.json` | 006 | US-CART-03 S3 |

## Foundation change requests

| # | Change | Reason |
|---|---|---|
| FCR-CART-1 | Add `Mvvm` to `UnoFeatures` in `src/HearthCrumb/HearthCrumb.csproj` (F002) | MVUX `messenger.Observe` lives in the MVUX messaging package, which needs `MVUX;Mvvm` (docs U1) |
| FCR-CART-2 | Extend `IMockControl` (F014) with `SetPrice(storeId, menuItemId, Money)`, `SetOptionAvailability(storeId, optionId, bool)`, `SimulateRemoteCartChange(memberId, menuItemId, int quantity)`, and expose them in DevPanel as `DevPanel.SetPrice`, `DevPanel.SetOptionAvailability`, `DevPanel.SimulateRemoteCartChange` | Reproduce US-CART-04 S2/S4 and US-CART-03 S2 deterministically (research R12) |
| FCR-CART-3 | `IOfflineCache` (F010) supports a non-evictable flag (`Set(key, value, pinned: true)`) | Cart and outbox are user data, not cache |

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| Offline outbox + per-line LWW reconciliation (`CartSyncRules`) | Spec edge case "Offline" + CART-FR-008 | Blocking edits offline violates the edge case; whole-cart LWW loses concurrent edits |
| `MockCartServer` simulating a remote Member store | Deterministic cross-device scenarios in Mock mode (PD-05) | Mock without a "server" cannot exercise sync, merge or conflicts |

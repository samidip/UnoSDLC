# Research: Shopping Cart (004-cart)

**Phase 0 output** · **Date**: 2026-12-07 · **Plan**: [plan.md](plan.md)

Binding context: [foundation plan](../../sdlc/02-planning/foundation/plan.md) (MVUX, Navigation
Extensions, `EntityMessage<T>` via `IMessenger`, `IOfflineCache`, `IConnectivity`, `IMockControl`,
breakpoints Compact/Medium/Expanded). Every decision below is a feature delta on top of it.
No open clarifications remain.

## Uno Platform sources consulted

| # | Source (official docs) | Used for |
|---|---|---|
| U1 | [MVUX Messaging](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Messaging.html#mvux-integration-with-the-messenger) incl. [`Observe` overloads](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Messaging.html#additional-observe-overloads) and [`Update`](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Messaging.html#update) | R1: service broadcasts, models observe `IState<Cart>` / `IListState<CartLine>` by key. Notes the `Mvvm` UnoFeature requirement |
| U2 | [How to use messaging with MVUX](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Walkthrough/Messaging.howto.html#problem) | R1: "service changes data without holding a reference to the model" pattern |
| U3 | [MVUX list-states: operators (Remove/Update/Add)](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/ListStates.html#remove) | R1, R5: optimistic local list updates and undo |
| U4 | [Uno.Extensions Storage overview](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Storage/StorageOverview.html#storage) (incl. WebAssembly `BrowserCacheLocation`) | R2: Guest Cart persistence on every target incl. WASM |
| U5 | [ResponsiveExtension: ResponsiveLayout](https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/helpers/responsive-extension.html#responsivelayout) and [ResponsiveView how-to](https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls/walkthroughs/ResponsiveView.howto.html#create-responsive-layouts-based-on-window-width-breakpoints) | R6: side panel on Expanded only |
| U6 | [DrawerFlyoutPresenter how-to](https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls/walkthroughs/DrawerFlyoutPresenter.howto.html#change-drawer-size-auto--ratio--fixed) / [Toolkit controls list](https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/controls-styles.html#uno-toolkit-controls) | R6: evaluated and rejected for the persistent panel |
| U7 | [INavigator: navigate for result](https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Navigation/Navigator.html#navigates-to-a-route-and-retrieving-result-data) and [How-To: Select a Value (`ResultDataViewMap`)](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Navigation/HowTo-SelectValue.html#2-navigating-forresult-type) | R9: "Edit" opens ItemDetail with a `CartLine` and returns the edited `CartLine` |

## R1. Cart state: app-wide MVUX `IListState` vs service + messaging

- **Decision**: `ICartService` (singleton, Data layer) is the **single source of truth** for the
  device's Cart. Every mutation goes through it, returns a `CartMutationResult`, and publishes
  `EntityMessage<Cart>` (Updated) and `EntityMessage<CartLine>` (Created/Updated/Deleted) through
  `IMessenger`. `CartModel` exposes `IState<Cart> Cart` and `IListState<CartLine> Lines`;
  `CartBadgeModel` exposes `IState<Cart>`. Each calls `messenger.Observe(state, keySelector)`
  (`c => c.CartId`, `l => l.LineId`) per U1/U2. All derived values (count, PriceSummary,
  checkout-blocked) are `Feed.Select` projections that call `CartRules`.
- **Rationale**: Several surfaces show the same Cart (badge on every header, Cart page, Menu side
  panel, 005 Checkout). A model-owned app-wide list-state would make one page's model a hidden
  dependency of the others. Service + messaging is the foundation's binding pattern and is
  testable without UI.
- **Alternatives**: (a) one app-wide `IListState<CartLine>` registered as a singleton model.
  Rejected: MVUX states are owned by a model instance, and sharing one breaks per-page
  lifetime and FeedView states. (b) Plain `INotifyPropertyChanged` cart singleton. Rejected:
  bypasses MVUX (constitution VIII).

## R2. Local persistence of the Guest Cart (CART-FR-007)

- **Decision**: Persist the device Cart (Guest or Member copy) as JSON through the foundation
  `IOfflineCache` (Uno.Extensions.Storage file storage, U4) under key `cart/current`, and the offline
  outbox under `cart/outbox`. Write after every successful local mutation (debounced 250 ms;
  flushed immediately on app suspend). Both keys are excluded from cache eviction.
- **Rationale**: Uno Storage works on Android, iOS, Desktop, and WebAssembly (browser
  `localStorage` by default, which survives tab close and restart, U4). The Cart holds no
  secrets, so it does not need `IKeyValueStorage`'s Keychain/KeyStore.
- **Alternatives**: SQLite (new dependency, YAGNI for ≤ 100 items); `IKeyValueStorage` (secure
  store intended for tokens; size limits on some platforms); `IWritableOptions` settings (not
  meant for domain data).

## R3. Cross-device sync for Members (CART-FR-008, SC-CART-003, NFR-PLAT-03)

- **Decision**: The Member Cart lives server-side (`/carts/me`). The client is **local-first**:
  mutations apply locally, then are sent as line operations (`POST/PATCH/DELETE /carts/me/lines`)
  carrying `baseUpdatedAt`. Freshness: while the app is in the foreground and signed in, poll
  `GET /carts/me` with `If-None-Match` (ETag) every **5 s**, plus on app resume, on reconnect, and
  on Cart open. A 304 costs one round-trip without body. Two 5 s polls keep p95 under the **10 s**
  target.
- **Conflict policy**: **last-write-wins per line** by server-assigned `CartLine.UpdatedAt`
  (`CartSyncRules.Reconcile`). Cart-level fields (Pickup Store, Promo Code) are LWW on
  `Cart.UpdatedAt`. If reconciliation changes a line the customer edited locally, the Cart gets a
  `CartNotice` of kind `SyncConflict` ("Your cart was updated on another device").
- **Rationale**: Polling with ETags is simple, works on every target incl. WASM, and needs no
  extra back-office infrastructure.
- **Alternatives**: WebSocket/SignalR push (new dependency and server infra; revisit if
  SC-CART-003 misses in Layer 7); whole-cart LWW (loses concurrent edits to different lines);
  CRDT (overkill for one customer).

## R4. Offline edit queue (spec Edge Case "Offline", D-09)

- **Decision**: When `IConnectivity` reports offline or a sync call fails with a transport error,
  the mutation is applied locally and appended to an ordered outbox of `PendingCartOperation`
  (each with an `OperationId` used as the `Idempotency-Key`). On reconnect the outbox is flushed
  in order; the server response is reconciled with R3 rules. Cart editing stays fully usable
  offline; **checkout requires connectivity** (D-09), so `CartRules.CheckoutBlockers` returns
  `Offline` and revalidation is deferred until online.
- **Rationale**: Keeps the Cart responsive and never loses an edit. Idempotency keys make retries
  safe (NFR-REL-03 spirit).
- **Alternatives**: Block edits offline (bad UX, violates the edge case); replay whole cart (loses
  per-line LWW).

## R5. Undo removal UX (CART-FR-006, US-CART-02 S2/S4)

- **Decision**: Removal is immediate (service `RemoveLineAsync`), then a WinUI `InfoBar` docked at
  the bottom of the Cart shows "Removed {item}" with an **Undo** button for **6 s** (≥ 5 s
  requirement; timer pauses while it has keyboard focus or pointer hover, WCAG 2.2.1).
  Undo calls `RestoreLineAsync(line, originalIndex)`. Quantity → 0 first shows a
  `ContentDialog` confirmation (`ShowMessageDialogAsync` via Navigation), then removes with the
  same undo.
- **Rationale**: Standard snackbar pattern; `InfoBar` is a built-in, Material-styled, accessible
  control (no custom control, constitution VIII).
- **Alternatives**: Delayed delete (5 s pending state) complicates sync and totals; confirmation
  dialog only (no undo) fails the requirement.

## R6. Cart side panel on Expanded (US-CART-02 S6, NFR-PLAT-02)

- **Decision**: One `CartPage` + `CartModel`. **Compact and Medium**: route `Cart` opens as a full
  page from `CartBadge`. **Expanded (≥ 1024)**: the Menu page (owned by 002) declares a right-hand
  column `ContentControl` with `uen:Region.Attached="True"` and `uen:Region.Name="Cart"`, visible
  only at Expanded via the Toolkit `Responsive` extension using the foundation `ResponsiveLayout`
  (U5). Navigating to route `Cart` from the Menu resolves to that region (panel), so the
  `CartBadge` behaves the same everywhere; from other tabs at Expanded it opens the full page.
  The panel is 360 effective pixels wide (Layer 3 confirms).
- **Rationale**: Uses the paved road (Responsive extension + navigation regions); no per-platform
  forks; the same page is tested once.
- **Alternatives**: Toolkit `DrawerControl` / `DrawerFlyoutPresenter` (U6): designed for
  swipe-in overlays and bottom sheets, not a persistent side-by-side panel; rejected.
  `NavigationView` pane: already owned by the shell for primary navigation; rejected.
  `ResponsiveView` with two templates: duplicates the Cart UI; rejected.

## R7. Tax estimation (CART-FR-005; spec assumption "Tax is estimated from the Pickup Store's location")

- **Decision**: `CartRules.Summarize(cart, taxRate)` computes `PriceSummary` client-side:
  Subtotal = Σ valid lines' `UnitPrice × Quantity`; Discount from the applied Promo Code;
  EstimatedTax = round-half-even((Subtotal − Discount) × `Store.TaxRate`) using foundation `Money`;
  EstimatedTotal = Subtotal − Discount + EstimatedTax. Flagged lines (SoldOut/NotOffered/
  OptionUnavailable) are excluded. Final tax comes from 005's checkout quote.
- **Rationale**: Immediate totals offline and on every quantity change, no network round-trip.
- **Alternatives**: Server quote per change (latency, offline failure); hard-coded rate (wrong
  per store, D-05).
- **Cross-spec need**: 003's `Store` exposes `TaxRate` (decimal, e.g., 0.0875). Logged in
  plan.md "Cross-spec dependencies".

## R8. Idempotent add (CART-FR-015, Edge Case "Rapid repeated taps")

- **Decision**: Three layers. (1) MVUX commands are disabled while executing, so a second tap
  during an add is ignored. (2) `AddToCartRequest.RequestId` (Guid created when ItemDetail
  opens and renewed after each successful add) is recorded in `Cart.RecentRequestIds` (last 50);
  `CartRules.AddLine` returns `Duplicate` without change for a known id. (3) The API add call
  sends `Idempotency-Key: {RequestId}`.
- **Rationale**: Covers UI double-taps, retries after timeouts, and outbox replay.
- **Alternatives**: Debounce timers only (fragile; doesn't cover network retries).

## R9. Editing a line's options (US-CART-02 S3, US-CART-04 S4)

- **Decision**: `CartModel.EditLine(CartLine line)` calls
  `navigator.NavigateDataForResultAsync<CartLine, CartLine>(this, line)` to the 002 `ItemDetail`
  route (registered by 002 as `ResultDataViewMap<ItemDetailPage, ItemDetailModel, CartLine>`, U7).
  On a result, `ICartService.ReplaceLineAsync(line.LineId, edited)` updates the line **in place**
  (same `LineId`, same position). If the edited configuration equals another existing line, the
  two merge (capped at 24) and the customer is told.
- **Alternatives**: Remove + re-add (loses position and undo semantics).

## R10. Configurable limits (D-06; spec assumption "limits configurable without an app update")

- **Decision**: `CartLimits(MaxPerLine, MaxPerCart)` from `GET /carts/limits`, cached in
  `IOfflineCache`, falling back to `appsettings.json` `Cart:MaxPerLine=24`, `Cart:MaxPerCart=100`.
  `CartRules` take `CartLimits` as a parameter; never hard-code 24/100 outside the defaults.

## R11. Guest ↔ Member transitions (US-CART-03 S3, Edge Case "Signing out")

- **Decision**: 006 calls `ICartService.MergeOnSignInAsync()` after a successful sign-in, and
  `OnSignedOutAsync()` after sign-out. Merge = `CartRules.Merge(guest, member, limits)`:
  identical `ConfigurationKey` lines combine quantities capped at `MaxPerLine`; total capped at
  `MaxPerCart` (overflow lines dropped newest-first and listed); the Pickup Store of the most
  recently updated Cart wins and the merged Cart is revalidated. The `CartMergeResult` becomes a
  `CartNotice` (kind `Merged`) shown by `CartNoticeHost`. Sign-out keeps the Member Cart
  server-side and resets the device to an empty Guest Cart.
- **Alternatives**: Messenger-based trigger on an auth message: rejected because the sign-in flow
  must await the merge before returning the customer "where they started" (US-ACCT-02 S1).

## R12. Two-device verification in Mock mode

- **Decision**: Mock data is per-process, so a desktop + WASM pair cannot share a mock server.
  (a) Single-process check: a new `IMockControl.SimulateRemoteCartChange` (Foundation change
  request) applies a server-side edit with a later `UpdatedAt` to the seeded Member Cart; the
  running app must show it within 10 s. (b) True two-device check: Desktop + WASM in
  `DataMode=Api` against the back-office dev endpoint, signed in as the same Member. Until that
  endpoint exists, (a) is the gate and (b) is recorded as pending in quickstart.md.

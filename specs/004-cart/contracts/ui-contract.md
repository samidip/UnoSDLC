# UI Contract: Cart route + CartBadge control (004-cart)

**Phase 1 output** · **Plan**: [plan.md](../plan.md) · **Conventions**: [foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions)

Feature **F-06**. AutomationId = x:Uid = `<Route>.<Element>[.<key>]`. Every interactive element also
gets `AutomationProperties.Name` from `Strings/en/Resources.resw` (constitution V, VI). No hex
colors or font sizes: Material theme resources only (constitution III).

## 1. Route `Cart`

| Item | Value |
|---|---|
| View / Model | `CartPage.xaml` / `CartModel` (`partial record`) in `HearthCrumb.Presentation.Cart` |
| Registration | `CartRoutes.RegisterCartRoutes(IViewRegistry, IRouteRegistry)` in `Presentation/Cart/CartRoutes.cs`: `new ViewMap<CartPage, CartModel>()`, `new RouteMap("Cart", View: …)` nested under `Main` |
| Data in / out | none → none |
| Dependencies | `ICartService`, `IStoreService` (003, tax rate), `IConnectivity`, `ITelemetry`, `IMessenger`, `INavigator` |

### Model surface (`CartModel`)

| Member | Kind | Purpose |
|---|---|---|
| `Cart` | `IState<Cart>` (observed by `CartId`) | Source for header, notices, promo |
| `Lines` | `IListState<CartLine>` (observed by `LineId`) | Line list |
| `Summary` | `IFeed<PriceSummary>` = `Cart` + store tax rate → `CartRules.Summarize` | Totals (CART-FR-005) |
| `Blockers` | `IFeed<IImmutableList<CheckoutBlocker>>` | Disables Checkout (CART-FR-011) |
| `PromoInput` | `IState<string>` | Promo TextBox (US-CART-06) |
| `PromoError` | `IState<PromoValidationResult?>` | Rejection reason |
| `LastRemoved` | `IState<RemovedLine?>` | Undo bar (6 s) |
| Commands | `Increase(CartLine)`, `Decrease(CartLine)`, `SetQuantity(CartLine,int)`, `EditLine(CartLine)`, `Remove(CartLine)`, `Undo()`, `SetNote(CartLine,string)`, `ApplyPromo()`, `RemovePromo()`, `DismissNotice(CartNotice)`, `UseSubstitute(CartLine)`, `Checkout()`, `BrowseMenu()`, `Retry()` | |

On load: `ICartService.RevalidateAsync(CartOpened)` (CART-FR-011).

### Navigation

| From → To | Trigger | Mechanism |
|---|---|---|
| `CartBadge` → `Cart` | Badge tap | `uen:Navigation.Request="Cart"`; at Expanded inside Menu it resolves to the `Cart` region (side panel) |
| Confirmation "View cart" → `Cart` | Button | `uen:Navigation.Request="Cart"` |
| `Cart` → `ItemDetail` (002) | `EditLine` | `NavigateDataForResultAsync<CartLine, CartLine>`; result → `ReplaceLineAsync` |
| `Cart` → `Menu` (002) | Empty state "Browse menu" | `uen:Navigation.Request="-/Main/Menu"` |
| `Cart` → `Checkout` (005) | `Checkout()` after `RevalidateAsync(CheckoutStart)` with `CanCheckout` | `NavigateDataAsync(this, cart)` |
| `Cart` → back | System back / NavigationBar back (compact) | Navigation Extensions |

### FeedView states (shared templates F028)

| State | Shown when | AutomationId |
|---|---|---|
| Progress | First load / revalidation in flight with no cached Cart | `Cart.Progress` |
| Error | Load fails with no local Cart; retry button | `Cart.Error`, `Cart.Retry` |
| None | Cart empty → `EmptyState` with "Browse menu" (US-CART-02 S5) | `Cart.Empty`, `Cart.BrowseMenu` |
| Value | Lines + summary | `Cart.Lines` |
| Offline | `OfflineBanner` visible; Checkout disabled with reason (D-09) | `Cart.CheckoutBlockedReason` |

### Responsive behavior (foundation breakpoints)

| Breakpoint | Presentation |
|---|---|
| Compact < 600 | Full page; Toolkit `NavigationBar` with back; single column; summary + Checkout pinned at bottom |
| Medium 600–1023 | Full page; lines and summary in 2 columns (`Responsive` extension) |
| Expanded ≥ 1024 | 360 epx side panel in Menu's `Cart` region (US-CART-02 S6); outside Menu, full page with 2 columns |

Text scales to 200% (NFR-A11Y-03): prices and quantities wrap, never truncate. Touch targets ≥ 44×44.

### AutomationIds (`<key>` = `CartLine` DisplayKey, e.g. `latte`, `latte-2`)

| AutomationId | Element | Story |
|---|---|---|
| `Cart.Title` | Page title with item count | US-CART-02 |
| `Cart.Lines` | Lines `ItemsRepeater`/`ListView` | US-CART-02 |
| `Cart.Line.<key>` | Line container | US-CART-02 |
| `Cart.Line.<key>.Photo` | Image (decorative name = item name) | US-CART-02 S1 |
| `Cart.Line.<key>.Name` | Item name | US-CART-02 S1 |
| `Cart.Line.<key>.Options` | Options text | US-CART-02 S1 |
| `Cart.Line.<key>.Quantity` | Quantity `NumberBox` (0–24) | US-CART-02 S2 |
| `Cart.Line.<key>.Decrease` / `.Increase` | Stepper buttons | US-CART-02 S2 |
| `Cart.Line.<key>.Price` | Line price | US-CART-02 S1 |
| `Cart.Line.<key>.Edit` | Edit options | US-CART-02 S3, US-CART-04 S4 |
| `Cart.Line.<key>.Remove` | Remove | US-CART-02 S4 |
| `Cart.Line.<key>.Flag` | Text + icon status (never color alone, NFR-A11Y-04) | US-CART-04 S1, S4 |
| `Cart.Line.<key>.Substitute` | "Try {item}" substitute button | US-CART-04 |
| `Cart.Line.<key>.PriceChanged` | "Price changed from $x to $y" | US-CART-04 S2 |
| `Cart.Line.<key>.AvailableFrom` | "Available from 11:00" | Edge case |
| `Cart.Line.<key>.Note` | Note TextBox, `MaxLength=100` | US-CART-05 |
| `Cart.Line.<key>.NoteCounter` | "n/100" counter | US-CART-05 S2 |
| `Cart.Line.<key>.NoteText` | Saved note under the line | US-CART-05 S1 |
| `Cart.RemoveConfirm` | Qty-0 confirmation dialog; buttons `Cart.RemoveConfirm.Remove`, `Cart.RemoveConfirm.Cancel` | US-CART-02 S2 |
| `Cart.UndoBar` / `Cart.Undo` | `InfoBar` + Undo button (6 s) | US-CART-02 S4 |
| `Cart.LimitMessage` | Limit explanation (24/line, 100/cart) | US-CART-01 S4 |
| `Cart.Notices` | Notices list | US-CART-03/04/06 |
| `Cart.Notice.<Kind>` | Notice (`Merged`, `Expired`, `PriceChanged`, `StoreChanged`, `SyncConflict`, `PromoRemoved`) | |
| `Cart.Notice.<Kind>.Dismiss` | Dismiss | |
| `Cart.PromoCode` / `Cart.PromoApply` | Promo TextBox + Apply | US-CART-06 S1 |
| `Cart.PromoError` | Specific reason | US-CART-06 S2, S4 |
| `Cart.PromoRemove` | Remove applied code | US-CART-06 |
| `Cart.Subtotal` / `Cart.Discount` / `Cart.EstimatedTax` / `Cart.EstimatedTotal` | Summary rows | US-CART-02 S1, US-CART-06 S1 |
| `Cart.Checkout` | Checkout button | US-CART-04 S1 |
| `Cart.CheckoutBlockedReason` | Why checkout is blocked | US-CART-04 S1 |
| `Cart.Progress`, `Cart.Error`, `Cart.Retry`, `Cart.Empty`, `Cart.BrowseMenu` | FeedView states | US-CART-02 S5 |

## 2. Control `CartBadge` (+ `CartNoticeHost`)

| Item | Value |
|---|---|
| View / Model | `Presentation/Controls/CartBadge.xaml` (replaces F023 placeholder) bound to `CartBadgeModel` (`partial record`, registered in DI, provided by `MainModel`) |
| Placement | Global header on every primary screen (CART-FR-004), Shell `MainPage` |
| Behavior | Shows `CartRules.ItemCount`; hidden count at 0; `AutomationProperties.Name` = "Cart, {n} items"; `AutomationProperties.LiveSetting="Polite"` so count changes are announced (US-CART-01 S3) |
| Add confirmation | On `CartMutationOutcome.Added/Merged`, a non-blocking `InfoBar` "Added {item}" with **View cart** (4 s, US-CART-01 S1); on a limit outcome, it shows the limit reason (US-CART-01 S4) |
| `CartNoticeHost` | `Presentation/Controls/CartNoticeHost.xaml` in `MainPage` overlay: shows the newest undisplayed `CartNotice` (merge summary, expiry, sync conflict) app-wide |

| AutomationId | Element |
|---|---|
| `CartBadge.Button` | Badge button (navigates to `Cart`) |
| `CartBadge.Count` | Count text |
| `CartBadge.AddedConfirmation` | Confirmation InfoBar |
| `CartBadge.ViewCart` | "View cart" button |
| `CartBadge.LimitMessage` | Limit reason in confirmation |
| `CartNoticeHost.Notice` | Global notice InfoBar |
| `CartNoticeHost.ViewCart` / `CartNoticeHost.Dismiss` | Actions |

Elements owned by other specs that this feature relies on: `ItemDetail.AddToCart`, `ItemDetail.Quantity`,
`ItemDetail.Save` (002), `StorePicker.Store.<id>` (003), `SignIn.Submit` (006), `DevPanel.<Action>` (foundation F034).

## 3. Telemetry (`TelemetryEvents` constants, consent-aware `ITelemetry`)

No personal data, no prices tied to identity; ids are MenuItemIds and counts.

| Event | Properties | Ref |
|---|---|---|
| `cart_line_added` | menuItemId, quantity, outcome (Added/Merged), itemCount | US-CART-01 |
| `cart_add_duplicate_ignored` | source (command/request/server) | CART-FR-015 |
| `cart_limit_reached` | limit (line/cart) | US-CART-01 S4, D-06 |
| `cart_review_opened` | lineCount, itemCount, cartHash | US-CART-02, SC-CART-001 (005 compares cartHash at submit) |
| `cart_line_quantity_changed` | from, to | US-CART-02 S2 |
| `cart_line_edited` | menuItemId, merged | US-CART-02 S3 |
| `cart_line_removed` / `cart_line_restored` | menuItemId | US-CART-02 S4 |
| `cart_edit_session_completed` | durationMs, lineCount, itemCount | SC-CART-004 |
| `cart_restored` | ownerKind, lineCount | US-CART-03 S1 |
| `cart_sync_applied` | latencyMs (server UpdatedAt → applied) | SC-CART-003, US-CART-03 S2 |
| `cart_sync_conflict` | linesAffected | US-CART-03, edge case Offline |
| `cart_merged` | combinedLines, addedLines, capped, dropped | US-CART-03 S3 |
| `cart_expired_cleared` | ageDays | US-CART-03 S4 |
| `cart_revalidation_completed` | trigger, flaggedCount, priceChangedCount | US-CART-04, CART-FR-011 |
| `cart_checkout_blocked` | reasons, trigger | SC-CART-002 |
| `cart_substitute_used` | fromItemId, toItemId | US-CART-04 S1 |
| `cart_note_saved` | length | US-CART-05 |
| `cart_promo_applied` / `cart_promo_rejected` / `cart_promo_removed` | reason | US-CART-06 |

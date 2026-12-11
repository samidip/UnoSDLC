# Design spec: Order History (Orders, OrderDetail, Receipt)

**Feature**: F-09 · **Specs**: [005-order](../../../specs/005-order/spec.md) (US-ORDER-04, US-ORDER-05), [004-cart](../../../specs/004-cart/spec.md) (reorder → Cart hand-off, IC-06 in [integration-review](../../02-planning/integration-review.md))
**Contract**: [ui-contract.md](../../../specs/005-order/contracts/ui-contract.md) · **Canvas page**: `orders` · **Manifest**: [manifests/orders.json](../canvas/manifests/orders.json)

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: orders). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| OrderDetail | [OrderDetail-Compact.png](../mockups/orders/OrderDetail-Compact.png) | [OrderDetail-Expanded.png](../mockups/orders/OrderDetail-Expanded.png) |
| Orders | [Orders-Compact.png](../mockups/orders/Orders-Compact.png) | [Orders-Expanded.png](../mockups/orders/Orders-Expanded.png) |
| Receipt | [Receipt-Compact.png](../mockups/orders/Receipt-Compact.png) | [Receipt-Expanded.png](../mockups/orders/Receipt-Expanded.png) |
| States | [Orders-States.png](../mockups/orders/Orders-States.png) | |

Seed content: Member Maya Chen, Pickup Store Elm Street (1420 Elm Street, Seattle, WA 98101, (206) 555-0142), Cart holds 2 items.
Orders: #A142 active (Preparing), #A128 (Elm Street, $25.38), #A117 (Pike Place, $12.41), #A103 (Cancelled · Refunded), #A096, #A081. Tax 10.35%.

| Board | Size | Interactive | Stories |
|---|---|---|---|
| Orders-Compact | 390×920 | Tabs switch Active/Past (`setState`). Rows → OrderDetail-Compact. Active order → OrderStatus-Compact | US-ORDER-04 |
| Orders-Expanded | 1280×1040 | Row links | US-ORDER-04, US-ORDER-05 (S1, S2: result with sold-out line) |
| OrderDetail-Compact | 390×1240 | Order again → merge panel (Replace / Add / Cancel) → reorder summary. View receipt → Receipt-Compact | US-ORDER-04 (S2), US-ORDER-05 (S1–S3) |
| OrderDetail-Expanded | 1280×1080 | Switch store → StorePicker-Expanded | US-ORDER-04 (S2), US-ORDER-05 (S4, S2) |
| Receipt-Compact | 390×900 | none | US-ORDER-04 (S3) |
| Receipt-Expanded | 1280×900 | none | US-ORDER-04 (S3) |
| Orders-States | 1680×940 | links | Empty, Guest, Loading, Offline |

## 1. Orders (tab root, route `Orders`)

**Layout**
- Compact: `NavigationBar` title "Orders" (KitTopBar), `ActiveOrderBanner` (while an order is active), Toolkit `TabBar` `TopTabBarStyle` with Active (badge = count) and Past, then the list. Bottom `TabBar` with Orders selected. Past is the default tab when there is history. Active lists active orders as cards with **Track order**.
- Expanded (≥ 1024): list + detail. Left column `flex 1 (min 320)`: banner, tabs, list. Right column `flex 2 (min 480)`: the `OrderDetail` region (surface-container-low panel). Selecting a row navigates the detail region, not the page. Columns wrap below about 840px of content width.
- Uno intent: `ResponsiveView` (Compact template = list only, item click → `OrderDetail` page. Expanded template = `Grid` 1*/2* with a `Region.Name="OrderDetail"` `ContentControl` on the right). Medium follows Expanded with the rail.

**Components**

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Active order banner | composite `ActiveOrderBanner` | F027 control, primary-container `Border` + link | `ActiveOrderBanner.Root` / `.Status` / `.Open` |
| Active / Past tabs | Tabs (primary) | Toolkit `TabBar` · `TopTabBarStyle` | `Orders.Tab.Active` / `Orders.Tab.Past` (new, see Kit requests) |
| History list | List | `ListView` · `ListViewItemStyle` in `FeedView` | `Orders.List` |
| Row: date · store · #number, item summary, status, total | ListItem | `ItemTemplate` (Grid) + status tag | `Orders.Item.<orderNumber>` |
| Status tag | composite (text + icon) | `Border` + `PathIcon` + `TextBlock` | inside row |
| Load more | ProgressIndicator circular | `ProgressRing` (paginated `ListFeed`, 20/page) | `Orders.LoadingMore` |
| Track order (active card) | Button filled (as link) | `Button` · `FilledButtonStyle` | `Orders.Item.A142` → `OrderStatus` |

Status text always pairs with an icon: Picked up (check), Cancelled · Refunded (crossed circle, error-container), Preparing (clock, tertiary-container).

## 2. OrderDetail (route `OrderDetail`)

**Layout**
- Compact: pushed page (back → Orders, tab bar stays). Header (Order Number in `HeadlineSmall`, status tag, placed/picked-up times), pickup card (store, address, pickup time), item lines (qty, name, options, note, line price), `PriceSummary` (subtotal, tax, total, paid with), actions row (Order again tonal, View receipt outlined), then the reorder panels in place, then Call store link.
- Expanded: the detail pane of Orders. Pickup and payment cards sit side by side (wrap), totals right-aligned at max 360px.
- Reorder panels are **in-page panels** (`CardContentControl` toggled by `IState<bool>`), per ui-contract, not `ContentDialog`. They appear directly under the action row and take focus when shown (focus returns to Order again on Cancel).

**Components**

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Order Number / date / status | text + tag | `TextBlock` `HeadlineSmall` / `BodyMedium` | `OrderDetail.OrderNumber` / `.Date` / `.Status` |
| Pickup card | Card filled | `CardContentControl` · `FilledCardContentControlStyle` | `OrderDetail.Pickup` |
| Item line | ListItem | `ItemsRepeater` row | `OrderDetail.Line.<lineId>` |
| Totals | composite `PriceSummary` + Divider | shared control + Toolkit `Divider` | `OrderDetail.Subtotal` / `.Tax` / `.Total` |
| Payment | text | `TextBlock` ("Visa •••• 4242", "Apple Pay") | `OrderDetail.PaymentMethod` |
| Order again | Button tonal | `FilledTonalButtonStyle` | `OrderDetail.OrderAgain` |
| View receipt | Button outlined | `OutlinedButtonStyle` | `OrderDetail.Receipt` |
| Replace or add panel | Dialog-styled panel (28px corners, surface-container-high) | `CardContentControl` | `OrderDetail.ReorderMerge` / `.Replace` / `.Add` / `.Cancel` |
| Different-store panel | same | `CardContentControl` | `OrderDetail.ReorderStore` / `.UseCurrent` / `.Switch` (→ `StorePicker`) |
| Reorder result | composite: available-container card + `AvailabilityTag` (sold out) per line | `CardContentControl` + `ItemsRepeater` | `OrderDetail.ReorderSummary` / `.Unavailable.<menuItemId>` / `.OpenCart` |
| Track order (active orders) | Button filled | `FilledButtonStyle` | `OrderDetail.TrackOrder` (not drawn: active orders open OrderStatus directly) |
| Call store | Button text (`tel:` link) | `TextButtonStyle` + `ILauncherService` | `OrderDetail.CallStore` |

**Reorder flow (US-ORDER-05, IC-06)**: Order again → if the order's store ≠ Pickup Store, `ReorderStore` first (S4) → if the Cart is non-empty, `ReorderMerge` (S3: Replace = `ClearAsync` + `AddLineAsync` per line; Add = `AddLineAsync` per line, identical lines merge per CART-FR-002) → `ReorderSummary` lists added count and each unavailable line with its reason ("Sold out today at Elm Street", "Not offered at Elm Street") (S2) → Open cart. Announce the summary with a polite live region.

## 3. Receipt (route `Receipt`)

**Layout**
- Compact: pushed page (back → OrderDetail). Receipt document fills the width, then Save PDF (outlined) and Share (filled) side by side. Print is hidden on Android/iOS.
- Expanded: document centered at max 560px on the background, action row above it right-aligned (Print, Save PDF, Share), `Receipt.Saved` snackbar under it after saving.
- Document: wordmark, store name/address/phone, Order Number, date, Member name, Pickup Time, lines with option price deltas, subtotal, tax with rate, total, payment (type + last 4). No tip line (D-12). Uses on-surface on surface-container-lowest so it prints legibly.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Receipt document | Card outlined | `CardContentControl` · `OutlinedCardContentControlStyle`, `MaxWidth=560` | `Receipt.Document` |
| Print | Button outlined | `OutlinedButtonStyle`, visible on Desktop/WASM only | `Receipt.Print` |
| Save PDF | Button outlined + Download icon | `OutlinedButtonStyle` | `Receipt.Save` |
| Share | Button filled + Share icon | `FilledButtonStyle` (`IShareService.ShareUriAsync`) | `Receipt.Share` |
| Saved confirmation | Snackbar | snackbar presenter | `Receipt.Saved` |

## 4. States (Orders-States board, FeedView templates F028)

| State | Design | AutomationId |
|---|---|---|
| Empty (Member, no orders) | Receipt illustration, "No orders yet", "When you order ahead, your orders and receipts show up here.", **Browse the menu** → Menu | `Orders.Empty`, `Orders.Empty.BrowseMenu` (new) |
| Guest | "Sign in to see your orders", explains guest orders with the same email are linked (US-ORDER-04 S5), **Sign in** → SignIn, **Create an account** → SignUp, hint to use the email link for a guest order | `Orders.SignIn`, `Orders.CreateAccount` (new) |
| Loading | Tab placeholder + 5 skeleton rows in surface-container-high, `ProgressRing` after 1 s | none |
| Offline | `OfflineBanner` "You're offline. Showing what we saved at 9:41 AM.", cached rows stay, **Order again disabled** with reason "Order again needs a connection to check today's availability." View receipt still works for cached receipts | `Main.OfflineBanner` |
| Error | Shared F028 ErrorState (error-container banner + Retry), not drawn separately | none |
| Screen-specific | Cancelled order row shows "Cancelled · Refunded". Reorder with sold-out / not-offered items. Order from another store | see above |

## 5. Stories covered

| Story | Scenario | Boards |
|---|---|---|
| US-ORDER-04 | S1 list newest first with date, store, items, total, status | Orders-Compact, Orders-Expanded |
| | S2 full detail: items, options, notes, prices, tax, payment type + last 4, pickup | OrderDetail-Compact, both Expanded boards |
| | S3 receipt save / print (desktop) / share | Receipt-Compact, Receipt-Expanded |
| | S4 progressive loading | `Orders.LoadingMore` on Orders boards |
| | S5 guest orders linked on account creation | Orders-States (Guest) |
| US-ORDER-05 | S1 order again into Cart for current Pickup Store | OrderDetail-Compact, Orders-Expanded |
| | S2 unavailable lines listed with reason | OrderDetail-Compact (after choice), Orders-Expanded, OrderDetail-Expanded |
| | S3 replace or add to non-empty Cart | OrderDetail-Compact (interactive panel) |
| | S4 different store: use current or switch | OrderDetail-Expanded |

## 6. Kit requests and open questions

- **Kit**: `ActiveOrderBanner` is drawn inline on Orders boards. A `KitActiveOrderBanner` would keep Home, Menu and Orders identical.
- **New AutomationIds** to add to ui-contract: `Orders.Tab.Active`, `Orders.Tab.Past`, `Orders.Empty.BrowseMenu`, `Orders.CreateAccount`, `OrderDetail.ReorderMerge.Cancel`.
- **Mockup note**: the compact tabs are the real DS `Tabs` with transparent hit targets on top, only so the canvas can switch state. XAML uses `TabBar` selection directly.
- **Open**: when both the different-store and non-empty-Cart conditions apply, the design shows the store panel first, then the merge panel. Confirm with 005 plan.
- **Open**: should the Active tab be the default when an order is active? The design defaults to Past and relies on the banner for the active order.
- **Open**: a scheduled item that is "Available from 11:00 AM" today is added to the Cart (the Cart and Checkout handle the time), not reported as unavailable. Confirm with 004.

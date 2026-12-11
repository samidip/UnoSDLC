# Screens: Checkout & Tracking (group `checkout`)

**Specs**: [005-order](../../../specs/005-order/spec.md) · [004-cart](../../../specs/004-cart/spec.md) (PriceSummary) · **UI contract**: [005 ui-contract](../../../specs/005-order/contracts/ui-contract.md)
**Canvas page**: `checkout` · **Boards**: `Checkout-*`, `OrderConfirmation-*`, `OrderStatus-*`, `Checkout-States` in [canvas/project](../canvas/project/) · **Manifest**: [checkout.json](../canvas/manifests/checkout.json)
**Data shown**: Pickup Store Elm Street (1420 Elm Street, Seattle, WA 98101, (206) 555-0142). Cart: 1× Oat milk latte (Large · Oat milk) $5.60 and 1× Almond croissant $4.75. Subtotal $10.35, tax $1.07, total $11.42. Compact flow: Guest Rosa Alvarez, ASAP, order #A123. Expanded flow: Member Maya Chen, scheduled Fri, Dec 11 · 8:15–8:30 AM, order #A124.

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: checkout). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| Checkout | [Checkout-Compact.png](../mockups/checkout/Checkout-Compact.png) | [Checkout-Expanded.png](../mockups/checkout/Checkout-Expanded.png) |
| OrderConfirmation | [OrderConfirmation-Compact.png](../mockups/checkout/OrderConfirmation-Compact.png) | [OrderConfirmation-Expanded.png](../mockups/checkout/OrderConfirmation-Expanded.png) |
| OrderStatus | [OrderStatus-Compact.png](../mockups/checkout/OrderStatus-Compact.png) | [OrderStatus-Expanded.png](../mockups/checkout/OrderStatus-Expanded.png) |
| States | [Checkout-States.png](../mockups/checkout/Checkout-States.png) | |

**Walking skeleton (interactive)**: Cart → `Checkout-Compact` (Place order / wallet buttons) → `OrderConfirmation-Compact` (Track order) → `OrderStatus-Compact`. The Expanded boards link the same way.

**Pickup Time decision (PD-12)**: on Compact (the R1 build) the **Scheduled** segment is **shown disabled with an explanation** ("Ordering for a later time is coming soon…"), because the `ScheduledPickup` flag is off until US-ORDER-03 (I5). Layer 4 can hide it instead if the PO prefers; the AutomationId stays `Checkout.PickupTime.Schedule`. `Checkout-Expanded` and the slot-full state show the flag **on** (R2), so US-ORDER-03 has its full design.

**Not in this group**: US-ORDER-04 (history, receipt) and US-ORDER-05 (reorder) live on `Orders`, `OrderDetail` and `Receipt` (group `orders`). US-ORDER-08 (delivery) is gated by PD-08 and not drawn; `Checkout.Fulfillment.*` stays hidden.

## Checkout (US-ORDER-01, US-ORDER-03)

**Layout**

| Width | Layout | Uno intent |
|---|---|---|
| Compact (< 600) | Full page, no TabBar. `NavigationBar` "Checkout" with back to Cart; store chip hidden (the store is in the body). One column: Pickup Store card → Pickup Time → Contact details → Payment → Order summary. Fixed footer with Place order (total in the label) and the "charged once" line | `ScrollViewer` + `AutoLayout` (Spacing 24, Padding 16); footer in a `Grid` row `Auto` outside the scroller |
| Medium / Expanded (≥ 600) | 2 columns: form (`3*`, min 480) left, Order summary (`2*`, min 320) right as a sticky surface with lines, PriceSummary and Place order. Columns wrap at narrow width. Contact fields in an auto-fit grid | `ResponsiveView` Wide template: `Grid` (3* / 2*); summary in its own `ScrollViewer`-free column so it stays visible; `{utu:Responsive Narrow=1, Wide=3}` field columns |

**Components**

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Pickup Store card + Change | outlined surface + link | `CardContentControl` `OutlinedCardContentControlStyle` + `TextButtonStyle` (→ `StorePicker`) | `Checkout.Store`, `Checkout.ChangeStore` |
| ASAP / Scheduled | SegmentedButton | Toolkit `TabBar` `SegmentedStyle` | `Checkout.PickupTime.Asap`, `Checkout.PickupTime.Schedule` |
| ASAP estimate | primary-container banner, live | `Border` `PrimaryContainerBrush`, `LiveSetting=Polite` | `Checkout.AsapEstimate` |
| Date chips (7 days) | Chip filter, single | `ChipGroup SelectionMode=Single` `FilterChipStyle` | `Checkout.Date.2026-12-11` … |
| Slot grid | slot tile (radio) with reason text | `ItemsRepeater` `UniformGridLayout` of `RadioButton` restyled; Full = `HCSoldOutContainerBrush` + strikethrough + "Full" text | `Checkout.Slot.0815`, `Checkout.Slot.0715.Reason` |
| Contact: name, email, mobile | TextField outlined (error state) | `TextBox` `OutlinedTextBoxStyle` + `InputExtensions` (AutoFocusNext; InputScope EmailSmtpAddress / TelephoneNumber) | `Checkout.Contact.Name` / `.Email` / `.Phone` (+ `.Error`) |
| Apple Pay / Google Pay | wallet buttons (inverse / outlined pill) | platform wallet button via `IPaymentService` (only when available) | `Checkout.PaymentMethod.ApplePay`, `.GooglePay` |
| Card | selected outlined surface + hosted card element | `CardContentControl` + `WebView2` | `Checkout.PaymentMethod.Card`, `Checkout.CardHost` |
| Order summary lines | label/value rows | `ItemsRepeater` | `Checkout.Line.<lineId>` |
| PriceSummary | composite (004) | `PriceSummary` control | `Checkout.Subtotal`, `Checkout.Tax`, `Checkout.Total` (`Checkout.Discount` when a promo applies; no tip, D-12) |
| Place order | Button filled, 56 tall | `FilledButtonStyle` bound to `PlaceOrder` (disabled while executing) | `Checkout.PlaceOrder` |

**States**

| State | Design | AutomationId |
|---|---|---|
| Loading quote | FeedView skeleton (store card, estimate, summary blocks) | `Checkout.Progress` |
| Validation | Field error text under the field, Place order stays enabled and focuses the first invalid field (Expanded board: mobile number) | `Checkout.Contact.Phone.Error` |
| Payment declined | Error-container banner with plain reason, card field outlined in error, wallet + "Use a different card", "Try again · $11.42". Cart kept | `Checkout.Error`, `Checkout.Retry`, `Checkout.ChooseOtherMethod` |
| Slot filled at submit | Low-stock-container panel "8:15 AM just filled up… You haven't been charged", slot grid with Full tiles, primary "Use 8:30 AM and place order" | `Checkout.SlotConflict`, `Checkout.SlotConflict.ChooseAnother` |
| Store stops accepting | Same panel pattern in error-container: reason from store ("Oven maintenance: back tomorrow") + Change store. Not drawn separately | `Checkout.StoreNotAccepting` |
| ASAP estimate jumps | primary-container panel "New estimate: ready about 8:05 AM" + Confirm before payment. Not drawn separately | `Checkout.EstimateChanged`, `.Confirm` |
| Submitting | Form dimmed and inert, footer shows ring + "Placing your order" and the charged-once line | `Checkout.Progress` |
| Offline (D-09) | OfflineBanner, "Checkout needs a connection" notice, cached summary, Place order disabled with reason | `Checkout.OfflineNotice` |

## OrderConfirmation (US-ORDER-01 S5, S8; US-ORDER-03 S4; US-ORDER-07 S4)

**Layout**: Compact = one column, no TabBar, back stack cleared (`-/`): success mark, Order Number (Display Small), Pickup Time + Pickup Store rows, Track order, notification pre-prompt, items + total paid, email used with Fix / Resend, Guest "Save your details" card, Back to Home. Expanded = centered column `MaxWidth=720` inside the shell: hero row with the Order Number right-aligned, Pickup Time and Store cards side by side (auto-fit, wrap), Track order + Back to Menu, pre-prompt as a single row. `{utu:Responsive}` on `MaxWidth` and the hero orientation.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Order Number | Display Small text | `TextBlock` `DisplaySmall` | `OrderConfirmation.OrderNumber` |
| Pickup Time (ASAP or slot) | row / card | `TextBlock` | `OrderConfirmation.PickupTime` |
| Add to calendar (scheduled only) | Button text | `TextButtonStyle` | `OrderConfirmation.AddToCalendar` |
| Store + address | row / card | `TextBlock` | `OrderConfirmation.StoreAddress` |
| Track order | Button filled | `FilledButtonStyle` → `OrderStatus` | `OrderConfirmation.TrackOrder` |
| Notification pre-prompt | primary-container panel, Not now (text) + Allow (filled) | `CardContentControl` toggled by `ShowNotificationPrompt` | `OrderConfirmation.NotifyPrompt`, `.Allow`, `.NotNow` |
| Lines, total | rows + Divider | `ItemsRepeater` + Toolkit `Divider` | `OrderConfirmation.Line.<lineId>`, `OrderConfirmation.Total` |
| Email + correction | text + 2 text buttons | `TextBlock`, `TextButtonStyle` | `OrderConfirmation.Email`, `.EditEmail`, `.ResendEmail` |
| Save your details (Guest only, IC-05) | secondary-container card + outlined button | `CardContentControl` + `OutlinedButtonStyle` → `SignUp` with `SignUpPrefill` | `OrderConfirmation.SaveDetails` |

**States**: Loading = skeleton of hero + rows. Error (order fetch) = ErrorState + Retry; the Order Number is cached from the submit response so it always shows. Offline = OfflineBanner; Resend and Allow disabled.

## OrderStatus (US-ORDER-02, US-ORDER-06, US-ORDER-07 S2)

**Layout**: Compact = status banner (primary container: status, estimate, "Updates automatically · Updated 7:34 AM", Refresh), **vertical** OrderProgress, details card (Order Number, store, items + total), cancel area, TabBar (Orders). Expanded = status hero with **horizontal** 4-step OrderProgress, then 2 columns: pickup instructions + order (left, `3*`), store card with hours tag and Call store (right, `2*`), wrapping at narrow width.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Current status | Headline text, live | `TextBlock` `HeadlineSmall/Large`, `LiveSetting=Polite` | `OrderStatus.Status` |
| OrderProgress steps | composite: numbered circle + label + state text ("Done · 7:36 AM", "Now", "Not yet") | `OrderProgress` control (`ItemsRepeater`, `StackLayout` Vertical / Horizontal via `Responsive`) | `OrderStatus.Step.Received` / `.Preparing` / `.ReadyForPickup` / `.PickedUp` |
| Last updated + Refresh | text + IconButton | `TextBlock` + `IconButtonStyle` | `OrderStatus.LastUpdated`, `OrderStatus.Refresh` |
| Order Number, Pickup Time, Store | rows | `TextBlock` | `OrderStatus.OrderNumber`, `.PickupTime`, `.Store` |
| Pickup instructions (Ready only) | tertiary-container panel | `Border` `TertiaryContainerBrush` | `OrderStatus.PickupInstructions` |
| Cancel (Received only) | Button outlined "Cancel order", replaced by the confirm panel when tapped (board shows the panel open) | `OutlinedButtonStyle` + `CardContentControl` toggled by `ConfirmingCancel` | `OrderStatus.Cancel`, `OrderStatus.CancelConfirm`, `.Yes`, `.No` |
| Call store (Preparing+) | Button tonal with phone glyph | `FilledTonalButtonStyle` → `tel:` | `OrderStatus.CallStore` |

**States**

| State | Design | AutomationId |
|---|---|---|
| Received | Compact board: step 1 "Now", cancel confirm panel with full refund amount and card | `OrderStatus.CancelConfirm` |
| Ready for pickup | Expanded board: check icon + "Ready for pickup", instructions panel, no cancel, Call store | `OrderStatus.PickupInstructions` |
| Cancel refused | Error-container panel "We started preparing it, so it can't be cancelled now" + Call store | `OrderStatus.CancelRefused` |
| Cancelled / refund | Status "Cancelled" (text), refund line "Refund initiated" or "Refund pending · contact support" | `OrderStatus.Cancelled`, `OrderStatus.RefundStatus` |
| Loading | Skeleton banner + 4 step placeholders | — |
| Error (bad guest link) | ErrorState "This link is no longer valid" + Retry | — |
| Offline | OfflineBanner; last known status with "Updated 7:41 AM" | `OrderStatus.LastUpdated` |

Motion: the progress bar animates between steps only when Reduce Motion is off.

## Stories covered

| Story | Boards (scenarios) |
|---|---|
| US-ORDER-01 | Checkout-Compact (S1, S2 guest, S4 methods), Checkout-Expanded (S1, S3 member pre-fill, S2 validation), OrderConfirmation-Compact (S5, S8), OrderConfirmation-Expanded (S5), Checkout-States (S6 declined, S7 submitting, offline edge) |
| US-ORDER-02 | OrderStatus-Compact (S1, S2 live), OrderStatus-Expanded (S1, S3 ready instructions) |
| US-ORDER-03 | Checkout-Expanded (S1 dates + 15-min slots, S2 full shown), OrderConfirmation-Expanded (S4 date + calendar), Checkout-States (S5 slot filled) |
| US-ORDER-06 | OrderStatus-Compact (S1 confirm + refund), OrderStatus-Expanded (S2 no cancel, store phone) |
| US-ORDER-07 | OrderConfirmation-Compact / -Expanded (S4 pre-prompt), OrderStatus-Expanded (S2 landing page from the notification) |

## Kit requests and open questions

- **Kit**: no `KitOfflineBanner`; drawn inline (inverse surface + wifi-off glyph). An `OrderProgress` kit board would keep the stepper consistent with the `ActiveOrderBanner` on Home.
- **AutomationId request**: `Checkout.SignIn` ("Sign in instead" link for Guests) is used on Checkout-Compact but is not in the 005 ui-contract. Add it or drop the link.
- **PD-12**: confirm "disabled with explanation" vs hidden for the Scheduled segment in R1.
- **Wallet buttons**: drawn as neutral pills with text; Layer 4 must use the platform-provided Apple Pay / Google Pay buttons to meet brand rules. Only the available ones render.
- **US-ORDER-07 S3** (email/SMS fallback) has no in-app UI here; preferences live in `Settings` (group `profile`).
- Tax line reads "Tax (Seattle 10.35%)": confirm the rate label with 003 `TaxRate`.

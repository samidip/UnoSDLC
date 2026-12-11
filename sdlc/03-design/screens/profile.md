# Screens: Profile & Settings (group `profile`)

**Specs**: [006-customer-account](../../../specs/006-customer-account/spec.md) · [002-menu](../../../specs/002-menu/spec.md) (US-MENU-07) · **UI contract**: [006 ui-contract](../../../specs/006-customer-account/contracts/ui-contract.md)
**Canvas page**: `profile` · **Boards**: `Profile-*`, `Settings-*`, `PaymentMethods-*`, `Favorites-*`, `Profile-States` in [canvas/project](../canvas/project/) · **Manifest**: [profile.json](../canvas/manifests/profile.json)
**Member shown**: Maya Chen, Pickup Store Elm Street, Cart 2 items.

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: profile). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| Favorites | [Favorites-Compact.png](../mockups/profile/Favorites-Compact.png) | [Favorites-Expanded.png](../mockups/profile/Favorites-Expanded.png) |
| PaymentMethods | [PaymentMethods-Compact.png](../mockups/profile/PaymentMethods-Compact.png) | [PaymentMethods-Expanded.png](../mockups/profile/PaymentMethods-Expanded.png) |
| Profile | [Profile-Compact.png](../mockups/profile/Profile-Compact.png) | [Profile-Expanded.png](../mockups/profile/Profile-Expanded.png) |
| Settings | [Settings-Compact.png](../mockups/profile/Settings-Compact.png) | [Settings-Expanded.png](../mockups/profile/Settings-Expanded.png) |
| States | [Profile-States.png](../mockups/profile/Profile-States.png) | |

## Shared layout: Account detail pane (Profile, Settings, PaymentMethods)

| Width | Layout | Uno intent |
|---|---|---|
| Compact (< 600) | Full page pushed from the `Account` tab. `NavigationBar` with back to Account, TabBar visible (Account active). Store chip hidden on these pages; the Cart badge stays | Own route (`Profile`, `Settings`, `PaymentMethods`) navigated in the Account region |
| Medium (600–1023) | Same as Compact, inside the rail shell | as Compact |
| Expanded (≥ 1024) | `Account` hub: section list (320, Avatar + name + email, rows Profile, Favorites, Rewards, Payment methods, Notifications & privacy, Privacy & data, Sign out) on the left, the screen's content in the `AccountDetail` region on the right as a 12px outlined surface. Selected row uses the secondary-container pill. Columns wrap at phone width | `ResponsiveView` Wide template: `Grid` (320 / *) + `ContentControl` `Region.Name="AccountDetail"` (research R-09). Inside the pane, `AutoLayout`/`Grid` with `{utu:Responsive Narrow=1 column, Wide=2 columns}` |

The hub list on these boards is drawn inline. Its AutomationIds are `Account.Section.*`, `Account.Header.Name`, `Account.Header.Email`, `Account.SignOut`, `Account.Detail` (the pane).

## Profile (US-ACCT-04)

**Layout**. Compact: avatar header, "Contact details" (Name, Phone, Email read-only + Change), pending-email banner, Divider, Preferred Pickup Store row (opens StorePicker for a `Store` result), Dietary preferences `ChipGroup`, full-width Save. Expanded: title + Save in the header row, fields in an auto-fit 2-column grid, Store and Dietary side by side, `Profile.Saved` snackbar.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Name, Phone | TextField outlined | `TextBox` `OutlinedTextBoxStyle` (Phone `InputScope=TelephoneNumber`) | `Profile.Name`, `Profile.Phone` (+ `.Error`) |
| Email + Change | TextField disabled + Button text | `TextBox IsReadOnly` + `TextButtonStyle` | `Profile.Email`, `Profile.Email.Change` |
| Pending email banner | primary-container banner | `Border` `PrimaryContainerBrush` + icon + `TextBlock` | `Profile.PendingEmail` |
| Preferred Pickup Store | tappable row (≥ 64) | `Button` row → `NavigateForResultAsync<Store>("StorePicker")` | `Profile.PreferredStore`, `Profile.PreferredStore.Change` |
| Dietary chips | Chip filter, multi | Toolkit `ChipGroup SelectionMode=Multiple` `FilterChipStyle` | `Profile.Dietary.vegan` … `.nut-free` |
| Save | Button filled | `FilledButtonStyle` (progress ring while saving) | `Profile.Save` |
| Saved toast | Snackbar | snackbar presenter | `Profile.Saved` |
| Queued note | secondary-container note | `Border` + `TextBlock` | `Profile.Queued` |

**States**: Loading = FeedView skeleton of the fields. Error (save failed) = error-container banner, input kept, field-level `Profile.Phone.Error` "Enter a 10-digit US phone number", button reads "Retry save" (States board). Offline = `OfflineBanner`, cached values editable, edit queued with `Profile.Queued`, email change disabled with reason (States board). Pending email = banner S2.
**Stories**: US-ACCT-04 S1 (name/phone, saved toast), S2 (pending email banner, old address notified), S3 (dietary chips, Menu pre-filters), S4 (preferred store "default on new devices").

## Settings (US-ACCT-06, PD-13)

**Layout**. Compact: three groups on surface-container-low cards: Order updates (Push, Email, SMS; on), Offers and news (Push, Email; off), Privacy (Share usage analytics, on, always visible + Privacy policy link), then Appearance (Light / Dark / System). Each row is a 64px `ToggleSwitch` row whose whole surface toggles. Expanded: in the detail pane, Notifications left column, Privacy + Appearance right column (auto-fit, wraps).

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Order update toggles | Switch | `ToggleSwitch` (row `Header` + state text) | `Settings.OrderUpdates.Push`, `.Email`, `.Sms` |
| Marketing toggles | Switch | `ToggleSwitch` | `Settings.Marketing.Push`, `Settings.Marketing.Email` |
| Analytics consent | Switch, default on | `ToggleSwitch` bound to `IAnalyticsConsent` | `Settings.Analytics` |
| Privacy policy | external link row | `HyperlinkButton` | `Settings.PrivacyPolicy` |
| Theme | SegmentedButton | Toolkit `TabBar` `SegmentedStyle` → `SystemThemeHelper.SetApplicationTheme` | `Settings.Theme` (new, see questions) |
| Sync note / Guest note | body-small text | `TextBlock` | `Settings.Synced` (new) / `Settings.GuestNote` "Saved on this device" |

**States**: Value only. Guest: same screen without the hub, `Settings.GuestNote` replaces the sync note. A failed sync reverts the switch and shows a snackbar "Couldn't update. Try again." Offline: changes apply locally and sync later.
**Stories**: US-ACCT-06 S1 (separate order-update and marketing toggles, order on / marketing off), S2 (analytics toggle, stops immediately, syncs), S3 (Guest note). PD-13: analytics defaults on and is always visible.

## PaymentMethods (US-ACCT-07)

**Layout**. Compact: processor note (lock icon), Saved cards list (brand badge, "Visa •••• 4242", expiry, `Default` / `Expired` tag with icon and text, Set as default and Remove text buttons), outlined "Add a card", then the hosted-entry placeholder with "Save for next time" checked. Expanded: Add in the header row; Saved cards and Add a card in two auto-fit columns; inline remove confirmation on the Mastercard row.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Card row | filled surface | `ListView` item template (`CardContentControl` filled) | `PaymentMethods.Item.<id>` |
| Default tag / Expired tag | tag (text + icon) | `Border` primary-container / error-container | `.Item.<id>.Default`, `.Item.<id>.Expired` |
| Set as default / Remove | Button text | `TextButtonStyle` | `.Item.<id>.SetDefault`, `.Item.<id>.Remove` |
| Remove confirm | Dialog (inline on board) | `ContentDialog` via `ShowMessageDialogAsync` "Remove Mastercard •••• 5100?" | `PaymentMethods.Remove.Confirm` |
| Add a card | Button outlined | `OutlinedButtonStyle` → `IPaymentService` processor sheet | `PaymentMethods.Add` |
| Hosted card form | placeholder | processor-hosted view (no card data in app, NFR-SEC-01) | n/a |
| Save for next time | Checkbox, checked | `CheckBox` | (processor sheet) |

**States**: Loading = 3 skeleton rows. Empty = "No saved cards" + Add (States board, `PaymentMethods.Empty`). Error = error banner + Retry. Offline = list from cache, Add / Set default / Remove disabled with "Needs a connection".
**Stories**: US-ACCT-07 S1 (processor note, hosted form, Save for next time, brand/last 4/expiry only), S2 (Default tag, Set as default), S3 (remove confirm "disappears on all your devices"), S4 (Expired tag, "Not pre-selected at checkout").

## Favorites (US-ACCT-05, US-MENU-07)

**Layout**. Compact: single-column list, each row 88px photo, name, price, `AvailabilityTag`, heart toggle (filled, removes), and the action: "Add" (direct add, no required options), "Choose options" (opens ItemDetail), disabled Add (Sold out / Available from 11:00 AM), or "Remove" (No longer available). Sold-out and no-longer-available rows dim to 60% and keep their text. Removing shows an Undo snackbar. Expanded: page (not the hub) with heading, count and "Browse the menu"; adaptive grid of ProductCards (auto-fill, min 220 → 4 columns at 1280), heart on the photo corner.

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Favorite card | ProductCard composite | `ItemsRepeater` + `UniformGridLayout` (Expanded) / `ListView` (Compact), `CardContentControl` filled | `Favorites.Item.<menuItemId>` |
| Availability | AvailabilityTag | `HC*ContainerBrush` + icon + text | `.Item.<id>.Availability` / `.Item.<id>.NoLongerAvailable` |
| Add / Choose options | Button tonal / link | `FilledTonalButtonStyle`; `CanAddDirectly` decides add vs navigate to `ItemDetail` | `.Item.<id>.Add` |
| Heart (remove) | IconButton toggle, selected | `IconToggleButtonStyle` | `.Item.<id>.Remove` |
| Remove (no longer offered) | Button text / outlined | `TextButtonStyle` | `.Item.<id>.Remove` |
| Undo snackbar | Snackbar | snackbar presenter | (new: `Favorites.Undo`) |
| Empty | EmptyState | foundation `EmptyState` | `Favorites.Empty`, `Favorites.Empty.BrowseMenu` |

**States**: Loading = skeleton cards. Empty = heart illustration, "No favorites yet", explains the heart on Menu/ItemDetail, "Browse the menu" (States board). Error = error banner + Retry. Offline = cached list, `OfflineBanner`, Add disabled with "Availability may be out of date".
**Stories**: US-ACCT-05 S1 (photo, name, price, availability at Elm Street), S2 (Add direct vs Choose options), S3 (Pumpkin Pecan Loaf "No longer available" + Remove), S4 (empty state). US-MENU-07 S1 (heart toggle changes state immediately, synced; the Menu/ItemDetail side is on the menu group's boards).

## States board (`Profile-States.dc.html`)

Favorites empty · PaymentMethods empty (no saved cards) · Profile save failed (error, input kept) · Profile offline (cached, edit queued).

## Kit requests and open questions

1. **Kit request**: an `AccountHubList` kit (the Expanded hub list with `active` prop). It is drawn inline in three boards here and in the auth group's Account board.
2. **Kit request**: `AvailabilityTag` and `EmptyState` kits; both are inline markup here and in Menu/Home boards.
3. **Contract gap (Layer 2)**: `Settings.Theme` (Light/Dark/System), `Settings.Synced` and `Favorites.Undo` are not in the 006 ui-contract, and US-ACCT-06 doesn't mention theme. Add them or drop theme from R2.
4. **Open question**: US-ACCT-06 S1 lists SMS for order updates only; marketing SMS is shown as absent (data model fixes `Sms=false`). Confirm.
5. **Open question**: Should favorites "Available from 11:00 AM" allow scheduling (PD-12) instead of a disabled Add? Drawn disabled per the contract ("Add disabled unless Orderable").
6. **Open question**: SMS order updates need a phone number; if Phone is empty, should the SMS toggle be disabled with "Add a phone number in Profile"?

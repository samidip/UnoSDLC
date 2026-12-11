# Screens: Home & Cart (F-03 · specs/001-home, F-06 · specs/004-cart)

**Boards**: canvas page `home-cart`, as listed in [manifests/home-cart.json](../canvas/manifests/home-cart.json) · **Routes**: `Home`, `Cart` · **Contracts**: [001 ui-contract](../../../specs/001-home/contracts/ui-contract.md), [004 ui-contract](../../../specs/004-cart/contracts/ui-contract.md)
Mock scene: Mon, Dec 7, 2026. Maya Chen (Member, 85 points) has Elm Street as her Pickup Store (tax 10.25%, a placeholder until 003 seeds `TaxRate`). Home-Compact is 8:00 AM with order A123 baking. Home-Expanded is 7:40 PM with the store closed. Cart-Expanded is just after Maya switched to Pike Place.

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: home-cart). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| Cart | [Cart-Compact.png](../mockups/home-cart/Cart-Compact.png) | [Cart-Expanded.png](../mockups/home-cart/Cart-Expanded.png) |
| Home | [Home-Compact.png](../mockups/home-cart/Home-Compact.png) | [Home-Expanded.png](../mockups/home-cart/Home-Expanded.png) |
| States | [HomeCart-States.png](../mockups/home-cart/HomeCart-States.png) | |

## Home

### Layout
| Width | Layout (Toolkit `Responsive`) |
|---|---|
| Compact < 600 | Tab root. `KitTopBar` (wordmark + StoreChip + CartBadge), then a single column: ActiveOrderBanner → Greeting + Rewards → Store card + full-width Start order → Your last order → Fresh today (2-up grid) → Announcements → TabBar |
| Medium 600–1023 | One column, max width 840. Store card and Last order share a row. Featured grid has 3 columns |
| Expanded ≥ 1024 | `NavigationView` shell. Two columns in a wrapping `Grid`: left `1*` (Greeting, Store card, Last order), right `2*` (Featured `UniformGridLayout` with up to 4 columns (auto-fill min 160), Announcements 2-up). Max width 1200, gutter 32. Columns stack below 900 epx |

### Components
| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Active order banner | Primary-container banner link | `ActiveOrderBanner` (F027) | (F027 owns the ID) → `OrderStatus` |
| Greeting | Headline text | `TextBlock` HeadlineMedium (Fraunces) | `Home.Greeting` |
| Rewards snapshot | Rewards-container button + ProgressIndicator linear | `Button` (custom template, `HCRewardsContainerBrush`) + `ProgressBar` | `Home.Rewards`, `.Points`, `.Progress` |
| Sign in prompt (Guest) | Text button with star | `TextButtonStyle` | `Home.SignInPrompt` |
| Store card | Filled surface card | `CardContentControl` `FilledCardContentControlStyle` | `Home.StoreSection` |
| Store name | Text button + chevron | `Button` `TextButtonStyle` (TitleLarge) | `Home.Store` |
| Open/Closed | AvailabilityTag (check "Open until 7:00 PM" / minus "Closed") | `AvailabilityTag` | `Home.Store.Status` |
| ASAP estimate / next opening | Body text + clock icon | `TextBlock` BodyMedium | `Home.Store.Estimate`, `Home.Store.NextOpening` |
| Start order / Schedule pickup / Choose a store | Filled button (full width compact) | `Button` `FilledButtonStyle` | `Home.StartOrder` |
| Choose-store prompt | Primary-container card + filled button | `CardContentControl` + `FilledButtonStyle` | `Home.ChooseStorePrompt` |
| Last order card | Outlined card + tonal button | `CardContentControl` `OutlinedCardContentControlStyle`, `FilledTonalButtonStyle` | `Home.LastOrder`, `.Date`, `.Summary`, `.Total`, `.OrderAgain` |
| Featured tile | ProductCard (photo, name, price, AvailabilityTag) | `ProductCard` in `ItemsRepeater` + `UniformGridLayout` | `Home.Featured.Item.<id>` (+ `.Image/.Name/.Price/.Availability`) |
| See menu | Text button | `TextButtonStyle` | (none in contract, see open questions) |
| Announcement | Tertiary-container card + IconButton Close / primary-container linked card | `CardContentControl` + `IconButtonStyle` | `Home.Announcement.<id>`, `.Title`, `.Body`, `.Dismiss` |
| Offline banner | Inverse surface banner | `OfflineBanner` (F027) | `Home.OfflineBanner` |

### States
| State | Board | Notes |
|---|---|---|
| Open store, ASAP | Home-Compact | "Open until 7:00 PM", "Ready in ~10 min", Start order → Menu |
| Store closed | Home-Expanded | "Closed" tag, "Opens tomorrow at 7:00 AM", button reads "Schedule pickup" (US-HOME-02 S4) |
| No Pickup Store (Guest) | States, row 2 frame 1 | Chain-wide tiles with no price or availability, ChooseStorePrompt, Start order reads "Choose a store", sign-in prompt instead of greeting (US-HOME-01 S3, US-HOME-02 S3, US-HOME-05 S3). No last-order card (US-HOME-03 S3) |
| Sold out / later today | Home-Compact, Home-Expanded | Butter croissant: "Sold out" tag, dimmed 60%, never orderable. Sourdough loaf: "Available from 11:00 AM" |
| Loading | States, row 1 frame 1 | Skeleton blocks + `ProgressRing`, one per section |
| Section error | States, row 2 frame 2 | Featured `ErrorState` + Retry (`Home.Featured.Retry`). Store card and Start order keep working (HOME-FR-010) |
| Offline | States, row 1 frame 2 | "You're offline. Showing what we saved at 9:41 AM." Cached tiles. Start order becomes "Browse saved menu", with the note "Checkout needs a connection" (D-09) |

### Stories covered
US-HOME-01 S1–S4 (featured grid, sold out, chain-wide, tile → ItemDetail) · US-HOME-02 S1–S5 · US-HOME-03 S1–S3 · US-HOME-04 S1–S3 (dismiss, linked card) · US-HOME-05 S1–S3.

## Cart

### Layout
| Width | Layout |
|---|---|
| Compact < 600 | Pushed page. `KitTopBar` "Your cart" + back (store chip hidden so the title fits; the store shows as an outlined chip in the content header). Scrolling column: header (count + sync line + store) → notices → lines → promo → "Add more items". **PriceSummary + Checkout pinned in a footer** above the TabBar (`active=none`) |
| Medium 600–1023 | Full page with 2 columns: lines `2*`, summary `1*` |
| Expanded ≥ 1024 | Inside Menu: a **side panel in the `Cart` region** (drawn at 400, contract says 360 epx; `Grid` column `Auto`, MinWidth 320) next to the menu grid. Header with Close, notices, compact line rows, promo, summary, Checkout at the bottom. Outside Menu: full page, 2 columns |

### Components
| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Title + count | Headline text, live region | `TextBlock` HeadlineSmall, `LiveSetting=Polite` | `Cart.Title` |
| Sync line | Body small + sync icon | `TextBlock` BodySmall | (new: `Cart.SyncStatus`, see open questions) |
| Notice (Merged / StoreChanged / Expired) | Secondary-container card + IconButton Close | `InfoBar`-style `Border` + `IconButtonStyle` | `Cart.Notice.<Kind>`, `.Dismiss` |
| Line | Surface-container-low row: photo, name, options, price | `ListView` + `ListViewItemStyle` (`ItemsRepeater` ok) | `Cart.Line.<key>` (+ `.Photo/.Name/.Options/.Price`) |
| Quantity stepper | QuantityStepper (secondary container, 48×48 buttons) | `QuantityStepper` (2× `IconButtonStyle` + value, LiveSetting) | `.Decrease`, `.Quantity`, `.Increase` |
| Edit / Choose milk | Text button | `TextButtonStyle` | `.Edit` |
| Remove | IconButton Delete / outlined button on flagged rows | `IconButtonStyle` / `OutlinedButtonStyle` | `.Remove` |
| Flag (sold out, option unavailable) | AvailabilityTag sold-out + dimmed row | `AvailabilityTag` | `.Flag` |
| Price changed | AvailabilityTag low-stock + info icon | `AvailabilityTag` | `.PriceChanged` |
| Available from | AvailabilityTag neutral + clock | `AvailabilityTag` | `.AvailableFrom` |
| Substitute | Tonal button "Try Almond croissant" | `FilledTonalButtonStyle` | `.Substitute` |
| Note | TextField with counter "12/100" | `TextBox` `OutlinedTextBoxStyle`, `MaxLength=100` | `.Note`, `.NoteCounter`, `.NoteText` |
| Remove confirm (qty 0) | Dialog | `ContentDialog` via `ShowMessageDialogAsync` | `Cart.RemoveConfirm(.Remove/.Cancel)` |
| Undo | Snackbar (inverse) | Toolkit snackbar / `InfoBar` 6 s | `Cart.UndoBar`, `Cart.Undo` |
| Line limit | Body small under stepper (at 24) | `TextBlock` | `Cart.LimitMessage` |
| Promo | TextField + outlined Apply / applied row + IconButton Close | `OutlinedTextBoxStyle`, `OutlinedButtonStyle` | `Cart.PromoCode`, `Cart.PromoApply`, `Cart.PromoRemove`, `Cart.PromoError` |
| Summary | PriceSummary + Divider | `PriceSummary` | `Cart.Subtotal`, `Cart.Discount`, `Cart.EstimatedTax`, `Cart.EstimatedTotal` |
| Checkout | Filled button (disabled with reason when blocked) | `FilledButtonStyle` | `Cart.Checkout`, `Cart.CheckoutBlockedReason` |
| Added confirmation | Snackbar "Added 2 Cinnamon rolls to your cart · View cart" | `CartBadge` InfoBar | `CartBadge.AddedConfirmation`, `CartBadge.ViewCart` |

### States
| State | Board | Notes |
|---|---|---|
| Merge on sign-in | Cart-Compact | "We merged your carts" summary, dismissible (US-CART-03 S3) |
| Cross-device sync | Cart-Compact, Cart-Expanded | "Synced across your devices · 9:41 AM" / "last change on your phone at 9:41 AM" (US-CART-03 S2) |
| Sold out → blocked | Cart-Compact (interactive) | Line excluded from totals, Checkout disabled with the reason. "Try Almond croissant" merges into the Almond line (qty 3). Remove also unblocks. Then Checkout links to Checkout-Compact |
| Price changed | Cart-Compact, Cart-Expanded | "Price changed from $4.50 to $4.75" / "$5.60 to $5.85" (Pike Place drinks +$0.25) |
| Store change revalidation | Cart-Expanded | StoreChanged summary (1 price changed, 1 option unavailable, 2 unchanged). Option-unavailable line offers "Choose milk" (US-CART-04 S3, S4) |
| Available from 11:00 | Cart-Expanded | Sourdough loaf flagged "Available from 11:00 AM · schedule pickup" (edge case) |
| Qty 0 / undo / limit | Cart-Compact (interactive) | The latte stepper updates the line, totals and badge live. Below 1 it shows the remove confirmation, then the Undo bar. At 24 it shows the limit message |
| Empty | States, row 1 frame 3 | "Your cart is empty" + Browse menu (US-CART-02 S5) |
| Error | States, row 1 frame 4 | Error-container card + Retry, no codes |
| Offline | States, row 2 frame 3 | Lines editable. Checkout disabled: "Checkout needs a connection…" |
| Expired (7 days) | States, row 2 frame 4 | `Cart.Notice.Expired` + Browse menu (US-CART-03 S4) |

### Stories covered
US-CART-01 S1 (snackbar), S3 (badge count, live), S4 (line limit) · US-CART-02 S1–S6 · US-CART-03 S2–S4 (S1 restore is invisible and covered by the persisted board content) · US-CART-04 S1–S4 · US-CART-05 S1–S2 (note + counter) · US-CART-06 S1 (applied WELCOME10 on compact; entry field on expanded).

## Kit requests and open questions
- **Kit**: an `OfflineBanner` kit board (built inline twice here), and a `QuantityStepper` kit board so other groups (ItemDetail) draw the same composite.
- **Kit**: `KitTopBar` needs a `store-placeholder` (Guest "Choose a store" style). The States board passes `store="Choose a store"` for now.
- **Contract gaps (001)**: no AutomationId for the "See menu" link (suggest `Home.Featured.SeeMenu`) or for the ActiveOrderBanner on Home (F027).
- **Contract gaps (004)**: no ID for the sync line (suggest `Cart.SyncStatus`), the panel Close button (suggest `Cart.Close`), or "Add more items" (suggest `Cart.AddMore`). The `Cart.Notice.<Kind>` enum has no `OptionUnavailable`. The StoreChanged summary covers it.
- **Data**: Elm Street and Pike Place `TaxRate` are not seeded yet. The mockups use 10.25% (Seattle). The Cinnamon roll ($4.25), Almond croissant ($4.75), Butter croissant ($3.75) and Sourdough loaf ($9.00) prices are placeholders until `menu.json` exists.
- **Question**: on Expanded, does the side panel replace the 360 epx contract width with ~400? The board uses 400 (min 320) per the design brief. Please confirm one value.
- **Question**: the offline Home keeps "Start order" active (cached menu, per the spec) and relabels it "Browse saved menu". Confirm the label with Layer 1.

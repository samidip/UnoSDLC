# Screens: Stores (F-02 · specs/003-stores)

**Boards**: canvas page `stores`, as listed in [manifests/stores.json](../canvas/manifests/stores.json) · **Routes**: `StorePicker`, `StoreDetail` · **Contract**: [ui-contract.md](../../../specs/003-stores/contracts/ui-contract.md)
Mock scene: Fri, Dec 18, 2026, 2:35 PM store time. Maya has Elm Street as her Pickup Store and 2 items in her Cart.

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: stores). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| StoreDetail | [StoreDetail-Compact.png](../mockups/stores/StoreDetail-Compact.png) | [StoreDetail-Expanded.png](../mockups/stores/StoreDetail-Expanded.png) |
| StorePicker | [StorePicker-Compact.png](../mockups/stores/StorePicker-Compact.png) | [StorePicker-Expanded.png](../mockups/stores/StorePicker-Expanded.png) |
| States | [Stores-States.png](../mockups/stores/Stores-States.png) | |

## StorePicker

### Layout
| Width | Layout (Toolkit `Responsive`) |
|---|---|
| Compact < 600 | Pushed page with no TabBar. `NavigationBar` "Choose a Pickup Store" + back. Search box, then a row with the "Use my location" chip and the List/Map toggle, then the results note and the list (radio rows). A sticky footer holds "Order from here", or the inline switch warning while a different store is selected. Map mode swaps the list for the full-width map with a summary card |
| Medium 600–1023 | Same as compact, with a 2-column grid for the list |
| Expanded ≥ 1024 | `NavigationView` shell. Search row across the top. **List column (~400 px, `*` with MaxWidth 440) + map (fills the rest)** in a wrapping two-column `Grid`. The toggle is hidden. The selected store's switch warning sits inline under its row. The map summary card floats over the map |

### Components
| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Header | KitTopBar (title, back) | Toolkit `NavigationBar` | `StorePicker.Title` |
| Search | TextField (leading Search icon) | `TextBox` `OutlinedTextBoxStyle` + `InputExtensions.ReturnType=Search` | `StorePicker.SearchBox`, `StorePicker.SearchButton` |
| Use my location | Chip assist (LocationOn) | Toolkit `Chip` `AssistChipStyle` | `StorePicker.UseLocationLink` |
| List/Map toggle | Segmented (2 radios) | Toolkit `TabBar` `SegmentedStyle` | `StorePicker.ViewToggle(.List/.Map)` |
| Results note | Text | `TextBlock` BodyMedium | `StorePicker.ResultsNote` |
| Store row | Radio row: name, "Your store" badge, distance, address, status tag, ASAP estimate, Details chevron (+ Show on map when the map is visible) | `ListView` (`SelectionMode=Single`) + `ListViewItemStyle`. Row = `Grid`, status = `AvailabilityTag` | `StorePicker.Store.<id>` + `.Name/.Address/.Distance/.Status/.Selected/.NotAccepting/.Details/.ShowOnMap` |
| Order from here | Filled pill | `Button` `FilledButtonStyle` | `StorePicker.Store.<id>.OrderFromHere` |
| Switch warning | Inline card (`hc-low-stock-container`, warning icon) | `Border` with `HCLowStockContainerBrush` + `FilledButtonStyle` / `OutlinedButtonStyle` | `StorePicker.SwitchWarning(.Confirm/.Cancel)` |
| Map (spike, PD-09) | Token placeholder: grid, water, roads, SVG pins, user dot | `StoreMap` (spike outcome) | `StorePicker.Map` |
| Map summary | Card: name, status, distance, Details, Order from here, Close | `CardContentControl` `OutlinedCardContentControlStyle` | `StorePicker.MapSummary(.Name/.Status/.Distance/.Details/.OrderFromHere/.Close)` |
| See all / show more | Text button | `TextButtonStyle` | `StorePicker.SeeAll` |
| Pre-prompt | Card + Filled + Text buttons | `CardContentControl` filled | `StorePicker.LocationPrompt(.UseLocation/.SearchInstead)` |
| Location services off | Card + Outlined button | `CardContentControl` outlined | `StorePicker.LocationHelp(.OpenSettings)` |

### States
| State | Board | Notes |
|---|---|---|
| Open / Closing soon / Closed / Not accepting | All StorePicker boards | `AvailabilityTag`: available (check) "Open until 6pm"; low-stock (clock) "Closing soon · 3pm" (university-district); sold-out (x) "Closed · Opens 6am Sat" (west-seattle). For queen-anne, the reason shows in error text and selection is blocked (`aria-disabled`, grey radio ring) |
| Store change confirmation | Compact (pick Pike Place) · Expanded (static) | "Switch to Pike Place?" with "Keep Elm Street" / "Switch store". Shown only when the Cart is non-empty |
| Loading | States 1 | Skeleton rows in `HCSurfaceContainerHigh` + `ProgressRing` (`StorePicker.Loading`) |
| Pre-prompt / services off | States 2 | Explains location before the OS prompt (FR-002) |
| Denied → manual search | States 3 | No prompt, no UseLocationLink. "98101" → "Showing stores near Seattle, WA 98101" |
| No stores found | States 4 | "No stores near Spokane" + all stores A to Z. For the `None` FeedView case, the copy is "No stores available right now" (`StorePicker.Empty`) |
| Error | States 5 | Error container, keeps the query, Retry (`StorePicker.Error`, `.Retry`) |
| Offline | States 6 | `OfflineBanner` "You're offline. Showing what we saved at 9:41 AM." Cached list with distances from the last known location. "Order from here" disabled with a reason |

## StoreDetail

### Layout
| Width | Layout |
|---|---|
| Compact | Pushed page, no TabBar. Photo, name + status + ASAP estimate, Directions (tonal), an address/phone card (the phone row is a call action), Holiday hours (primary container, **above** the weekly hours), 7-day hours starting today (today highlighted with a "Today" label), amenity chips, and a sticky "Make this my pickup store" footer with a note about the cart check |
| Expanded | Drawn as a **right-hand detail pane next to the store list** (list `*` max 360, pane `2*`, wraps on narrow widths). Inside the pane: header row (name, status, primary action), then two columns: photo + address + Directions + phone + amenities on the left, holiday hours + week on the right. With no dialer on desktop, the phone shows "Copy number" and a "Copied" live status |

### Components
| Element | DS component | Uno | AutomationId |
|---|---|---|---|
| Photo | KitPhoto (store) | `Image` with themed placeholder | `StoreDetail.Photo` |
| Name / status | Headline + `AvailabilityTag` | `TextBlock` HeadlineSmall/Medium | `StoreDetail.Name`, `StoreDetail.Status` |
| Address | Text + pin icon | `TextBlock` | `StoreDetail.Address` |
| Directions | Button tonal (DirectionsWalk) | `FilledTonalButtonStyle` → `Launcher` | `StoreDetail.Directions` |
| Phone | Call row (`tel:`) / text + Copy number | `HyperlinkButton` or `TextBlock` + `TextButtonStyle` | `StoreDetail.Phone`, `StoreDetail.CopyPhone`, `StoreDetail.PhoneCopied` |
| Holiday hours | Primary-container card | `Border` `PrimaryContainerBrush` + `ItemsRepeater` | `StoreDetail.SpecialHours`, `.SpecialHours.2026-12-24`, `.2026-12-25` |
| Week | Rows, today in secondary-container + "Today" pill | `ItemsRepeater` | `StoreDetail.Hours`, `StoreDetail.Hours.<day>` |
| Amenities | Outlined tags with icons | Toolkit `Chip` (non-interactive) | `StoreDetail.Amenity.<key>` |
| Make this my pickup store | Filled pill | `FilledButtonStyle` | `StoreDetail.OrderFromHere` (`StoreDetail.NotAccepting` when blocked) |

States: loading/error follow the StorePicker pattern (`StoreDetail.Error`, `StoreDetail.Retry`). The OfflineBanner shows when the catalog is cached. A store that is not accepting orders shows the reason and disables the primary action.

## Stories covered
| Story | Compact | Expanded | Scenarios shown |
|---|---|---|---|
| US-STORE-01 (P1) | StorePicker-Compact, States 1–2 | StorePicker-Expanded | S1 nearest-first list with distance and status; S2 pre-prompt; S3 denied → manual (States 3); S4 Closing soon |
| US-STORE-02 (P1) | StorePicker-Compact (interactive select + switch warning), StoreDetail-Compact | StorePicker-Expanded, StoreDetail-Expanded | S1 Order from here; S3 switch warning; S4 queen-anne blocked with reason |
| US-STORE-03 (P1) | States 3–4, compact search box | StorePicker-Expanded search row | S1 ZIP search; S2 no matches → A to Z; S3 See all / show more |
| US-STORE-04 (P2) | StoreDetail-Compact | StoreDetail-Expanded | S1 address, phone, 7-day hours with today, amenities, photo; S2 holiday hours on top; S3 Directions; S4 call (compact) / copy (expanded) |
| US-STORE-05 (P2) | StorePicker-Compact (Map toggle → map + summary) | StorePicker-Expanded (side by side) | S1 markers, S2 summary card, S3 side by side, S4 the list stays as the accessible equivalent |

## Kit requests and open questions
- **Copy conflict**: the brief asked for "Order from here" and "Make this my pickup store". `spec.md` (US-STORE-02 S1) and the ui-contract say "Order from here". The boards use the brief's copy and the contract's AutomationIds. Layer 1/4 should pick one string for `Resources.resw`.
- **Mock content**: street addresses, phone numbers, ASAP minutes, and west-seattle closing at 2pm on Fridays are design assumptions. The seed data has no addresses yet. Layer 4 should align `stores.json` or treat these as illustrative.
- **Flow**: StoreDetail "Make this my pickup store" links straight to Home on the canvas. In the app it returns `Store` to StorePicker, which runs `ChooseStore` (the switch warning applies).
- **Offline selection**: offline, the boards disable store choice. The spec doesn't say whether choosing a cached store offline is allowed. Needs a PM decision.
- **States board** has 6 frames (2460 wide) rather than the 4-frame/1680 standard, to cover the pre-prompt and denied-manual states the group brief asked for.
- **Kit**: no shared `AvailabilityTag` / store row kit. Built inline here. A `KitStoreRow` would keep Home/Checkout store cards consistent.
- Map is a token placeholder pending spike PD-09 (MapControl is Android/iOS only).

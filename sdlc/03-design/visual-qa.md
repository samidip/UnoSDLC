# Visual QA: Mockups v1.0

**Owner**: Designer (Layer 3) · **Date**: 2026-12-07 · **Input**: the 49 screen PNGs in [mockups/](mockups/), exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi)

`validate-design.mjs` checks structure: tags, holes, coverage. It can't see the rendered page. This pass is the
first look at the **rendered** boards. Three reviewers read every exported PNG, and this file consolidates what they found.

## Result

| Verdict | Boards |
|---|---|
| OK | 4 (ItemDetail-Compact, OrderConfirmation-Expanded, Receipt-Expanded, OrderStatus-Compact) |
| Minor (polish) | 34 |
| Needs fix | 11 (Menu-Compact, Menu-Expanded, Stores-States, Checkout-Compact, OrderConfirmation-Compact, OrderDetail-Compact, Account-Expanded, PrivacyData-Expanded, Auth-States, Profile-Expanded, Profile-States) |

Nothing is structurally broken. There are no blank components, no missing icons, and no unstyled controls. Most defects trace to **seven
root causes**. Each one is fixed once, in the kit, the brief or the data, rather than board by board.

Every finding below is filed as an issue in [issues/](issues/README.md) (DI-01…DI-20).

## Root causes (fix once)

| # | Root cause | Symptoms | Fix | Boards |
|---|---|---|---|---|
| RC-1 | **The compact top bar doesn't fit 390.** The wordmark, store chip and cart add up to more than 390 | Cart icon clipped. Titles cut to "Order #A1…", "Privacy and…", "Store det…", "Choose a Pi…" | `KitTopBar`: on pushed pages (title or back) hide the store chip. Shrink the wordmark to 20px. Cap the chip at 150 | every Compact board |
| RC-2 | **The DS `TextField` doesn't stretch.** `style="width:100%"` on the `x-import` sizes the slot, not the field | Fields end at ~75% of the column. The password eye floats outside its field. "Change" overflows the Email field | Brief + boards: put the field inside a full-width wrapper and use the component's width styling, or set the field's own width. Re-check on one board before rolling it out | SignIn, SignUp, ResetPassword, Profile, Checkout, StorePicker, all Auth states |
| RC-3 | **States boards have no outer margin**, and the board width doesn't match the frame count | The first frame touches x=0. The last frame is cut at the right edge (Stores-States loses the whole Offline frame) | Brief: 40px board padding, `w = n×390 + (n−1)×40 + 80` | all 7 States boards |
| RC-4 | **Board height was guessed, not fitted** | 150–800px of empty space at the bottom. Content ends above the tab bar | Fit each board's `h` to its content | ~15 boards |
| RC-5 | **No shared scenario data.** Each designer invented member, order and stock details | Phone 555-0142 vs 0148. Vegetarian vs Gluten-Free. 2 vs 3 saved cards. Order #A142 vs #A123. Ready in ~10 vs ~15 min. Cinnamon roll "Only 3 left" vs Available. Tax $1.07 vs $1.06 at 10.25% | One `reference/scenario.md` fixture (member, store, cart, active order, stock), which every board uses. Also feeds CR-05 seed data | home-cart, menu, orders, auth, profile |
| RC-6 | **The account side menu was drawn three times** | Three designs; "Notifications and privacy" vs "& privacy"; Rewards item shown only sometimes | New kit component `KitAccountNav` (DD-09's AccountHubList) with an `active` prop | Account, Profile, Settings, PaymentMethods, PrivacyData Expanded |
| RC-7 | **Short labels wrap** | "Available from 11:00 / AM", "7:45 / AM", "(206) 555- / 0142", "Christmas / Eve" | `white-space: nowrap` on chips, times, phone numbers and time ranges. Brief rule | Home, Menu, Favorites, Orders, Receipt, StoreDetail |

## Individual high-severity defects

| Board | Defect | Fix |
|---|---|---|
| OrderConfirmation-Compact | Headline "…Your order is in." wraps, and "in." overlaps the Order Number label | Let the headline height grow. Remove the fixed height |
| PrivacyData-Expanded | The modal scrim covers only the detail pane. The side menu and top bar look usable | Scrim the whole window |
| Menu-Expanded | Cart thumbnails: uneven widths, captions crammed into tiny tiles, glyphs clipped | Fixed 56px square thumbnail with glyph only (a `KitPhoto` `compact` variant) |
| Menu-Compact | A rendered scrollbar overlaps the category chips. The search placeholder is cut off | Hide the scrollbar. Placeholder "Search menu" |
| Checkout × 3 | Scheduled pickup disabled on Compact (R1) but working on Expanded and States (R2), with no label saying so | Per DD-07: add a visible "R2 · ScheduledPickup on" tag to the R2 boards' titles and frames, or make all R1 |

## Medium polish (selected)

- **Checkout-Compact**: the sticky Place order bar covers the summary card's bottom. Add bottom padding equal to the bar's height.
- **Orders / OrderDetail-Expanded**, **OrderDetail-Expanded**: a tonal button and an outlined button side by side have different heights. Use one button height everywhere.
- **Compact vs Expanded show different scenarios** (Home: open vs closed; ItemDetail: Latte vs Sourdough; OrderDetail: #A128 vs #A117; SignUp: plain vs prefilled). Either show the same scenario at both sizes, or put the scenario in the board title (they mostly are). Decision: **same scenario on both, variants go to States boards**.
- **Designer notes rendered as UI**: Account-Expanded ("…open in this pane…") and ResetPassword-Expanded ("AFTER SEND…"). Move them to canvas sticky notes.
- **StorePicker-Expanded**: the search field and button have different heights, and the map popup hides the Kirkland pin.
- **ItemDetail-Expanded**: the photo column ends halfway down the dialog. **StoreDetail-Expanded**: holiday-hours wrapping.
- **HomeCart-States**: the offline cart badge says 2 but the cart holds 4.
- **Menu-States**: the error frame's Retry button is red with no icon. Every other board uses the brown pill with a refresh icon.
- **Settings**: a stray divider under the last row of each group. **Favorites**: the action row breaks when a chip is wide.

The full per-board lists are in the three review reports this file was built from. Every item above names the board it applies to.

## What this teaches the factory

Static lint (`validate-design.mjs`) caught 0 of these, because they only show up when the board is rendered. Two process changes:

1. **Render in the loop.** Each designer agent exports or screenshots its own boards and fixes them before handoff. A visual check costs a few seconds per board and is far cheaper than this round trip.
2. **Fixtures before fan-out.** Give the parallel agents one scenario file (RC-5), the same way Layer 2 learned to pin cross-spec seams before planning in parallel.

## Next: mockups v1.1

1. Kit fixes: RC-1 (`KitTopBar`) and RC-6 (`KitAccountNav`). Add `reference/scenario.md` (RC-5). Update the brief for RC-2, RC-3 and RC-7.
2. Fix the 11 needs-fix boards and the high and medium items above, and fit every board's height (RC-4).
3. Republish the canvas. Re-export the PNGs into `mockups/`, keeping the same file names so the spec links still work.

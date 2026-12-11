# Design Review: Seven Designers, One App

**Owner**: Designer (Layer 3) · **Date**: 2026-12-07 · **Inputs**: [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi), `canvas/manifests/*.json`, [screens/](screens/)

Seven designer agents drew the 21 R1/R2 screens in parallel. They shared the [authoring brief](reference/canvas-authoring.md),
the shell kit and the tokens. This review does for design what the [integration review](../02-planning/integration-review.md)
did for planning: it collects what each designer had to assume, decides what is in the Designer's remit, and sends the rest
upstream as change requests.

## Result

| Check | Result |
|---|---|
| `validate-design.mjs` | **PASS**: 49 boards · 21/21 screens with Compact + Expanded · 32/32 P1/P2 R1–R2 stories shown · 0 errors |
| Token contrast | 56/56 pairs at WCAG AA or better (lowest 5.90:1 light, 5.04:1 dark) |
| Security scan of agent output | No network calls besides Google Fonts, no `fetch`/`innerHTML`/`eval`/storage, 3 script tags per board (support, bundle, logic) |
| Clickable prototype | Home → Menu → ItemDetail → Cart → Checkout → OrderConfirmation → OrderStatus, plus StorePicker, SignIn → Account → Profile/Settings/Favorites |
| Visual check | **Not yet done.** The boards were linted, not rendered. A human pass on the canvas is the first acceptance step (see "Next") |

## Designer decisions (DD)

| ID | Decision | Why |
|---|---|---|
| DD-01 | **Menu on Compact is a 2-up product grid**, not the single-column list in the 002 ui-contract | Product photos sell bakery items, and 2-up keeps names and prices legible at 390. → CR-01 |
| DD-02 | **Cart side panel (Expanded) is 360 wide** (the 004 contract value), min 320. The board draws 400 for legibility | The contract wins. Layer 4 uses `Responsive` widths |
| DD-03 | **ItemDetail on Compact hides the tab bar**. A sticky quantity + Add to cart bar owns the bottom edge | It is a focused task (like Checkout and Auth). Two bottom bars would crowd the main action |
| DD-04 | **StorePicker's primary action reads "Order from here"** (the spec and contract copy), not the brief's "Pick up here" | Spec copy wins. Applied to the boards and `screens/stores.md` |
| DD-05 | **Reorder choices (replace or add; different store) are in-page panels**, not dialogs | The 005 ui-contract names them as panels with AutomationIds |
| DD-06 | **Offline Menu still allows Add to cart, rechecked at checkout** (the 002 spec). Offline *Checkout* is disabled | The spec wins over the brief's generic "disable ordering offline" pattern. design-system.md §3 is clarified to match |
| DD-07 | **Scheduled pickup in R1 is shown disabled with an explanation**, not hidden (PD-12). Boards tagged R2 show it enabled | Discoverability: users learn the feature exists, and the R1 behavior is honest |
| DD-08 | **Analytics consent is on by default and always visible** in Settings (PD-13). Marketing consent is off by default | As PM-decided. Legal sign-off is still open |
| DD-09 | **Bakery composites become app controls, not more kit boards**: AvailabilityTag, ProductCard, QuantityStepper, PriceSummary, OrderProgress, StoreRow, AccountHubList, OfflineBanner, EmptyState, ActiveOrderBanner | Six agents asked for these as kit components. They are already specified in [design-system.md](design-system.md#hearth--crumb-composites-layer-4-builds-these-as-usercontrols-in-presentationcontrols). Layer 4 builds each once as a `UserControl`. Kit v2 on the canvas mirrors them if mockups are iterated |

## Change requests to Layers 1–2

| CR | To | Request | Raised by |
|---|---|---|---|
| CR-01 | 002 ui-contract | Compact Menu layout: list → 2-up grid (DD-01) | menu |
| CR-02 | ui-contracts | Add AutomationIds that the boards needed: `Home.Featured.SeeMenu`, `Cart.SyncStatus`, `Cart.Close`, `Cart.AddMore`, `Checkout.SignIn`, `Orders.Tab.Active`, `Orders.Tab.Past`, `Orders.Empty.BrowseMenu`, `Orders.CreateAccount`, `OrderDetail.ReorderMerge.Cancel`, `Account.Section.Orders`, `Settings.Theme`, `Settings.Synced`, `Favorites.Undo`, `Menu.ItemAlternative.<id>` (in place of reusing `ItemDetail.AlternativeItem.<id>`) | all groups |
| CR-03 | 006 spec | The theme choice (Light/Dark/System) was drawn in Settings but isn't in US-ACCT-06. Add a scenario or drop it from R2 | profile |
| CR-04 | 001 / F027 | The active-order banner has no AutomationId. Define `ActiveOrderBanner.Open` in the foundation | home-cart |
| CR-05 | 002/003 data-model seeds | Seed the values the designers had to invent: store addresses, phones, hours and `TaxRate` (boards use 10.25% vs 10.35%, so pick one); prices for Butter croissant, Almond croissant, Cinnamon roll, Sourdough loaf | stores, home-cart, checkout |
| CR-06 | 004 spec | The cart notice list has no kind for "selected option unavailable at the new store" (for example almond milk). The boards show it in the store-change summary | home-cart |

## Open questions for PM / BA

| # | Question | Default if unanswered |
|---|---|---|
| Q1 | Offline: may a user change their Pickup Store? | No (disabled with a reason), as drawn |
| Q2 | Orders tab: default to *Active* while an order is in progress? | Past, plus the active-order banner, as drawn |
| Q3 | Reorder: are "Available from…" items added to the Cart or reported as unavailable? | Added (the cart revalidates at checkout) |
| Q4 | Marketing messages by SMS? Disable the SMS toggles when there is no phone number? | No marketing SMS. SMS toggles disabled without a phone |
| Q5 | Sign-out confirmation, unverified-email banner, ItemDetail sold-out and item-removed states: specified in screens/*.md but not drawn. Draw them in a mockup v1.1? | Layer 4 builds from the screen specs |
| Q6 | Copy to confirm: "Browse saved menu" (offline Home), the cart-merge snackbar wording, the "Tax (Seattle 10.35%)" label | As drawn, after CR-05 |

## Lessons for the factory

- **The brief is the contract for parallel designers.** One authoring brief, one kit and one token file produced 49 boards with no structural lint errors. The divergences came from places where the brief and a spec disagreed (DD-04, DD-06). The fix is the same as Layer 2's: when the downstream brief is written, read the ui-contracts and quote them, not paraphrase them.
- **Design flushes out missing seed data.** Drawing real screens forced every invented address and price into the open (CR-05). That's cheaper to fix now than in Layer 5 snapshot tests.
- **A rate-limit pause didn't lose work.** Every agent wrote file by file, so a mid-run API limit only paused the fan-out. The agents resumed where they stopped.

## Next

1. **Human visual pass on the canvas.** Open each page, play the prototype from Home, and leave comments on the boards. This is the Layer 3 human gate.
2. PM and BA answer Q1–Q6 and accept or decline CR-01…CR-06. They then run `validate-specs.mjs` and `validate-plan.mjs`.
3. Layer 4 copies `generated/*.xaml` into `src/HearthCrumb/Themes/` (foundation F026) and builds the DD-09 composites first.

# Layer 4: Development

> **Software-factory stage**: Create · **Role**: Developer · **Status**: ⏳ In progress: I0 foundation ✅ · I1 walking skeleton ✅ · I2 store, options, cart ✅

The Developer turns specs, plans and mockups into a running Uno Platform app. One codebase and one XAML tree
serve Android, iOS, WebAssembly and Desktop (Windows, macOS, Linux). App source lives in [`/src`](../../src) and tests in [`/tests`](../../tests).
This folder holds the Developer's own artifacts: the agent brief, the gate script, run screenshots and the dev log.

## Inputs → outputs

| Input (Layers 1–3) | Output (this layer) |
|---|---|
| [Constitution](../../.specify/memory/constitution.md), [foundation plan](../02-planning/foundation/plan.md) + [tasks](../02-planning/foundation/tasks.md) F001–F048 | `HearthCrumb.sln`: `src/HearthCrumb` (Uno single project), `src/HearthCrumb.Core` (rules, models, interfaces), `src/HearthCrumb.Data` (mock + API services), `tests/*` |
| `specs/NNN/plan.md`, `data-model.md`, `contracts/`, `tasks.md` | Pages + MVUX models per area, services, rules with unit tests named `US_<AREA>_NN_S<n>_…` |
| [Design tokens](../03-design/tokens/hearth-crumb.tokens.json) → `sdlc/03-design/generated/*.xaml` | `src/HearthCrumb/Themes/` (copied verbatim; the gate fails on drift) + `Assets/Fonts/Fraunces.ttf` (SIL OFL) |
| [Screen specs](../03-design/screens/), [mockups](../03-design/mockups/), [design issues](../03-design/issues/README.md) | XAML that matches the mockups, without copying their known defects |
| | [reference/agent-brief.md](reference/agent-brief.md): the contract every developer agent works from |
| | [change-requests.md](change-requests.md): what building the app showed the plans got wrong (DCR-01…), answered by the owning layer |
| | [scripts/validate-dev.mjs](scripts/validate-dev.mjs): the Layer 4 gate → `trace.json` (the *Code* column of the [traceability matrix](../01-requirements/traceability.md)) |
| | [screenshots/](screenshots/): the running app, captured by the Uno App MCP at each breakpoint |

## How the layer runs

1. **Foundation first, by one agent** (I0, F001–F048). The `unoapp` template (`-preset recommended`, MVUX, regions navigation, Toolkit, Material)
   was generated, then reshaped into the foundation plan's structure: responsive shell, theme from Layer 3, Core/Data libraries, DI hooks,
   MockControl + DevPanel, shared controls, FeedView templates, tests.
2. **Pin the seams before fanning out.** One agent transcribed every cross-area type (Core models, enums, messages, full service interfaces,
   rule signatures, telemetry constants) and the **one shared seed scenario** (stores, menu, availability) from the data models. Same lesson as
   Layer 2 (pin cross-spec seams) and Layer 3 (RC-5: fixtures before fan-out).
3. **Fan out per area.** One agent per spec area builds its stories in parallel, confined to its folders by the
   [agent brief](reference/agent-brief.md). Shared files are avoided by design: partial classes and partial-method hooks
   (`MainModel.<Area>.cs`, `ServiceCollectionExtensions.<Area>.cs`, `AppServices.<Area>.cs`, `MockControl.<Area>.cs`, `TelemetryEvents.<Area>.cs`,
   `<Area>Routes.cs`), parallel-safe builds with `--artifacts-path`, and the Edit tool's stale-write check for the one shared string table.
4. **Integrate and verify in the running app.** The integrator merges, builds, runs the gate, then drives the app with the **Uno App MCP**:
   tap by AutomationId, assert with `uno_app_find_elements`, resize across Compact / Medium / Expanded, and screenshot.
   Hot Reload is the intended fix loop; in I1 it could not apply edits in this solution (see "Toolchain findings"), so fixes were verified
   with `uno_app_restart`. Uno Platform Studio (Hot Design) is on in Debug for the human pass.

### How the agents ground themselves in Uno Platform

| Need | Source |
|---|---|
| Patterns (MVUX feeds/states/commands, regions navigation, Toolkit controls, Material styles) | `uno-platform-studio:*` **skills**, loaded before writing that kind of code (for example `uno-navigation-responsive-shell` for the shell) |
| API details and edge cases | **Uno docs MCP** (`uno_platform_docs_search` → `uno_platform_docs_fetch`), for example the Toolkit `ResponsiveLayout` resolution rules |
| Did it actually work? | **Uno App MCP** on the running Desktop app: `uno_app_start`, `uno_app_hot_reload_status`, `uno_app_find_elements`, `uno_app_element_peer_action`, `uno_app_resize`, `uno_app_get_screenshot` |

## Iteration 0: foundation ✅

| Check | Result |
|---|---|
| Builds | Desktop ✅ · WebAssembly ✅ · Android ✅ · iOS ⚠ blocked by the build machine (.NET for iOS 26.0 needs Xcode 26.0; Xcode 27.2 is installed) |
| Unit tests | Core 12/12 · Data 10/10 (Money, LocalizedText, MockControl, MockClock, DataMode switch, seed loading) |
| UI tests | `ShellSmokeTests` (4) + `UiTestBase` compile; Layer 5 runs them on WebAssembly/Android |
| Running app (Uno App MCP) | Launch → Main/Home · 4 tabs switch · StoreChip pushes StorePicker, back returns · 7 taps on Account version open the DevPanel · SetNow/SetOffline/Reset reflected in `DevPanel.Status` |
| Breakpoints | Compact 390 TabBar · Medium 800 rail · Expanded 1280 pane 240 with wordmark ([screenshots](screenshots/)) |
| Gate | `validate-dev.mjs`: 0 errors |

| Compact (390) | Medium (800) | Expanded (1280) |
|---|---|---|
| ![Compact](screenshots/i0-shell-compact.png) | ![Medium](screenshots/i0-shell-medium.png) | ![Expanded](screenshots/i0-shell-expanded.png) |

### What running the app caught that the build didn't

| # | Symptom in the running app | Cause | Fix |
|---|---|---|---|
| 1 | Window stuck on the splash; App MCP requests timed out | DI cycle in Mock mode: `IClock` → `MockClock` → `MockControl` → `IOfflineCache` → `OfflineCache` → `IClock` | `MockControl` resolves the cache lazily. A Data test now builds the container with `ValidateOnBuild` |
| 2 | Bottom TabBar never appeared at startup | A `VisualState` with no trigger is never applied, so `Compact` setters never ran | `AdaptiveTrigger MinWindowWidth="0"` on Compact |
| 3 | Store chip showed no text | Uno addresses dotted `.resw` names (`StoreChip.NoStore`) as `StoreChip/NoStore` | `Presentation/Controls/Strings.cs` helper |
| 4 | Cart icon invisible | Material `IconButtonStyle` takes the icon as content, not `ControlExtensions.Icon` | Icon as content (written into the brief) |
| 5 | Wordmark trimmed to "He…" at 390, the same defect as design issue RC-1 / DI-01 | Wordmark + chip + cart don't fit | Compact wordmark 20 px, brand-first header columns, chip name trims |
| 6 | WebAssembly build failed (IL2026) | Reflection JSON in the trimmed WASM build | `HearthCrumb.Core`/`.Data` kept whole in `LinkerConfig.xml`, suppression with justification |

## Iteration 1: walking skeleton ✅

Pick a store → browse the menu → item detail → add to cart → checkout as a guest → confirmation → track the order, at every breakpoint.

| Wave | Agents (in parallel) | Stories |
|---|---|---|
| 1. Seams | 1 agent: Core models, enums, messages, service interfaces, rule stubs, telemetry constants, shared seed scenario | n/a |
| 2. Areas | 4 agents, one per spec: 003 Stores · 002 Menu · 004 Cart · 005 Order | US-STORE-03, US-STORE-02, US-MENU-01, US-MENU-02, US-CART-01, US-ORDER-01, US-ORDER-02 |
| 3. Integration | 1 integrator: merge, gates, security scan, then the running-app walk below | n/a |

| Check | Result |
|---|---|
| Stories | 7/7 I1 stories **Built** (code + unit tests per scenario), see [trace.json](trace.json) and the [traceability matrix](../01-requirements/traceability.md) |
| Unit tests | Core 147/147 · Data 80/80 |
| Gates | dev ✅ 0 errors (5 warnings: Order classes that already mention later stories US-ORDER-03/04/06/07/08) · requirements ✅ · planning ✅ · design ✅ |
| Running app (Uno App MCP, Desktop) | The full journey at Compact 390 and Expanded 1280: StoreChip → search "98101" → Elm Street → Pastries → Almond croissant → Add to cart → "Added 1 × Almond croissant to your cart · View cart" → Cart (tax 10.25 %) → Checkout (Rosa Alvarez, guest, card) → `#A143` → Track order; `order-ready` / `order-advance-status` scenarios move the status |

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| Store picker | ![](screenshots/i1-storepicker-compact.png) | |
| Menu | ![](screenshots/i1-menu-pastries-compact.png) | ![](screenshots/i1-menu-expanded.png) |
| Item detail + add confirmation | ![](screenshots/i1-added-confirmation-compact.png) | ![](screenshots/i1-itemdetail-expanded.png) |
| Cart | ![](screenshots/i1-cart-compact.png) | ![](screenshots/i1-cart-expanded.png) |
| Checkout | ![](screenshots/i1-checkout-compact.png) | ![](screenshots/i1-checkout-expanded.png) |
| Confirmation | ![](screenshots/i1-confirmation-compact.png) | ![](screenshots/i1-confirmation-expanded.png) |
| Order status | ![](screenshots/i1-orderstatus-ready-compact.png) | ![](screenshots/i1-orderstatus-expanded.png) |

### What running the app caught that the build and 227 unit tests didn't

| # | Symptom in the running app | Cause | Fix |
|---|---|---|---|
| 7 | Store picker showed `StoreStatus.OpenUntil.Format` and every other `*.Format` key | Uno stores `A.B.C` resw names as `A/B.C` (first dot only); the helper tried the last dot | `Strings.Get` tries each single-dot split |
| 8 | Every store "Closed" after freezing the DevPanel clock at 7:45 | The clock froze in the device's zone (ET), so 7:45 ET was 4:45 in Seattle | DevPanel freezes in the scenario store's zone and shows the UTC offset |
| 9 | Tapping a category chip highlighted it but the grid stayed on Breads (also from the Expanded list) | MVUX proxy for `IState<Category>` never equals the selector's `Category` items; two-way binding failed silently | `[Value]` on `SelectedCategory` (DV-08) |
| 10 | Screen readers and keyboards couldn't open a menu item; the App MCP reported "no Invoke pattern" | Tap handled by the repeater; the card had no peer | `ProductCard` gets `Command`, Enter/Space and an Invoke peer (DV-10) |
| 11 | The store chip was announced as a toggle and stayed "checked" | Toolkit `Chip` is a `ToggleButton` | `ActionChip`: Button role, Invoke pattern, never checked (DV-09) |
| 12 | "Add to cart" on item detail added the line (telemetry `cart_line_added`) but showed nothing (US-CART-01 S1) | The confirmation lived in the header CartBadge, which is not in the tree on pushed pages | In-page `CartAddedConfirmation` with the same model and AutomationIds (DV-11) |
| 13 | That confirmation was unreadable over the page | InfoBar background is translucent | Opaque surface + outline (both confirmation hosts) |
| 14 | Order status headline clipped to "Re" at 390 | Headline shared a row with the "Updated · refresh" column | Label + refresh on one row, headline full width |
| 15 | Pickup Store card missing at Expanded | `Width="{utu:Responsive Wide=2*}"` gives the column 0 width | `Auto` column sized by the card (DV-12) |
| 16 | Cart line, checkout and order cards narrower than the page, centered | Card style centers by default | `HorizontalAlignment="Stretch"` on all cards |

### Toolchain findings (to report to Uno Platform)

| Finding | Effect | Workaround |
|---|---|---|
| Hot Reload of any C# file fails: the MVUX generator emits `?.`/`??` on the `Money` struct in the Hot Reload compile (`HearthCrumb.Models.Money.Bindings.g.cs`, CS0023/CS0019); the full build is clean | No C# Hot Reload in this solution | `uno_app_restart` after each fix |
| Most XAML edits come back as `UNOHR0001` (rude edit, NullReferenceException in the compiler) | Same | Same |
| The mock clock and in-memory order backend reset on every restart | DevPanel state has to be set again after each restart | Use `ApplyScenarioAsync` from UI tests (Layer 5) instead of manual DevPanel steps |

## Iteration 2: find a store, choose options, keep the cart ✅

Find the nearest store → choose a Latte's size and milk → see live availability → review and edit the cart, with sold-out and price-change
warnings → keep the cart across visits and devices. Plus the I1 open items on the same screens (O-1 to O-5, O-7).

| Agent (in parallel) | Scope |
|---|---|
| 003 Stores | US-STORE-01 nearest stores, with a location pre-prompt and a mock location so it runs on Desktop |
| 002 Menu | US-MENU-03 options and live price, US-MENU-04 live availability, O-2 keep the category, O-3 AutomationIds on the chips |
| 004 Cart | US-CART-02 edit and undo, US-CART-04 sold-out and price-change warnings, US-CART-03 keep and merge the cart, O-4, O-5 side panel |
| 005 Order | O-1 order times on the store's clock ([DCR-01](change-requests.md#dcr-01-orders-need-the-stores-time-zone) → PCR-01, tasks T157–T161) |
| Integrator | merge, gates, 14 new MCP UI tests, the fixes below |

| Check | Result |
|---|---|
| Stories | 13/13 I1 + I2 stories **Built**: US-STORE-01, US-MENU-03, US-MENU-04, US-CART-02, US-CART-03, US-CART-04 added |
| Open items closed | O-1, O-2, O-3, O-4, O-5, O-7 (see [Open items](#open-items-after-i2)) |
| Unit tests | Core 236/236 · Data 119/119 |
| MCP UI tests | 31/31, twice in a row on the same app instance (about 2 min per run) |
| Gates | dev ✅ 0 errors (7 warnings: US-CART-05/06 and US-ORDER-03/04/06/07/08 are mentioned in code ahead of their iteration) · requirements ✅ · planning ✅ · design ✅ |

| Screen | Screenshot | Screenshot |
|---|---|---|
| Store picker | ![](screenshots/i2-storepicker-near-me-compact.png) nearest first | ![](screenshots/i2-storepicker-location-prompt-compact.png) location pre-prompt |
| Item detail | ![](screenshots/i2-itemdetail-options-compact.png) Large oat Latte ×2, live total | ![](screenshots/i2-itemdetail-addon-limit-compact.png) add-on limit |
| Menu | ![](screenshots/i2-menu-sold-out-alternative-compact.png) sold out with an alternative | ![](screenshots/i2-menu-live-sellout-compact.png) sells out while open |
| Cart | ![](screenshots/i2-cart-undo-compact.png) removed, with Undo | ![](screenshots/i2-cart-sold-out-compact.png) sold-out line blocks checkout |
| Cart | ![](screenshots/i2-cart-price-changed-compact.png) price changed | ![](screenshots/i2-cart-merged-compact.png) carts merged on sign-in |
| Order status | ![](screenshots/i2-orderstatus-store-time-compact.png) "Ready about 8:00 AM" on the store's clock | |

Expanded menu with the cart side panel (O-5):

![](screenshots/i2-menu-cart-panel-expanded.png)

### What the MCP UI tests and the running app caught that the build and unit tests didn't

| # | Symptom | Cause | Fix |
|---|---|---|---|
| 17 | Cart showed "Uno.Extensions.Reactive…StateImpl" and Checkout did nothing | Two ViewMaps on `CartModel`; navigation injected the raw model, not the generated ViewModel | `ViewMap<CartPage, CartViewModel>` (DV-13) |
| 18 | After a pushed page, the Account page stayed visible under the Menu tab; menu tests had been passing against a hidden menu | The Expanded cart panel was a default nested route under the Menu tab region | Panel hosts itself in MenuPage (DV-14); test setup now fails if another tab page is visible |
| 19 | Six tests couldn't find DevPanel scenario buttons | The scenario list was a virtualized `ItemsRepeater` | `ItemsControl` |
| 20 | A quick − then + on item detail lost a step | Read-then-write on the quantity state | `Quantity.UpdateAsync(…)` |
| 21 | Blank menu after a store change | Category selection and items were separate feeds racing on the refresh | `MenuModel` keeps the choice in its own state and combines it with the data |
| 22 | A live sell-out didn't redraw the card; the chip lost its highlight | Card keys didn't change with status; the selector re-bound to a new list | Status in the card key (DV-15); category list reused when unchanged |
| 23 | Tapping the selected category chip unchecked it; the first fix (a `ChipGroup` subclass) rendered no chips at all | Toolkit has no cancelable uncheck | `CategoryChips.KeepSelection` re-checks the chip (DV-16) |
| 24 | The sign-in merge test passed once, then saw Latte ×5 instead of ×3 | Device reset didn't restore the mock server's saved member carts | `ResetCart()` reseeds them |
| 25 | Item detail footer showed "Total $1…" at 390 | The total shared a row with the stepper and the button (~38 px) | Total on its own line above them |
| 26 | Cart "Available from 11:00 AM · schedule pick…" cut off | Text in a horizontal `StackPanel` never wraps | `Grid` with a `*` text column |

Toolchain findings from I1 still apply: no C# or XAML Hot Reload in this solution, so every fix was checked after a restart.

## Developer decisions (DV)

| ID | Decision | Why |
|---|---|---|
| DV-01 | Presentation namespaces for areas whose name is also a record use the plural: `Presentation.Carts`, `Presentation.Orders` | `HearthCrumb.Presentation.Cart` would shadow the `Cart` record inside every Presentation namespace |
| DV-02 | Each area's routes register into an `AppRoutes` collector (`Regions` under `Main`, `Pages` as siblings of `Main`) | Six specs never edit `App.xaml.cs`; pushed pages cover the shell on Compact, so they carry no store chip (RC-1) |
| DV-03 | Shared files become partials or partial-method hooks per area (see step 3) | Parallel agents can't collide on one file |
| DV-04 | The I0 startup pipeline runs in `initialNavigate` and is fail-safe | A failing `IStartupTask` must never leave the customer on the splash (NFR-REL-02) |
| DV-05 | Only the `en` string table ships until Layer 5's localization pass; the template's es/fr/pt-BR files were removed | Untranslated copies would drift; NFR-L10N-01 needs localizable, not translated, at R1 |
| DV-06 | `ISecureStorage` uses Uno `IKeyValueStorage` for now (secure on iOS/Android). Desktop OS secret store and WASM in-memory tokens are 006's work | No credentials exist before 006; the NFR-SEC-02 gap is recorded in the class |
| DV-07 | Seam records mark keys with `[property: Key]` and keep value equality | A key-only `Equals` would hide value changes from MVUX |
| DV-08 | An `IState<record>` bound to a selector's `SelectedItem` is marked `[Value]` | The default de-normalized proxy breaks selection silently (caught #9) |
| DV-09 | Chips used as actions are `ActionChip` (Button role, Invoke, never checked) | A `ToggleButton` announces the wrong role (caught #11) |
| DV-10 | Tappable cards own their command and expose an Invoke peer; the repeater no longer handles taps | Keyboard, screen readers and UI tests open items the same way (caught #10) |
| DV-11 | Pushed pages host their own add confirmation (`CartAddedConfirmation`) with the contract's `CartBadge.*` AutomationIds; the root navigator is kept for controls whose region has none | Pushed pages are siblings of Main (DV-02) and have no header (caught #12) |
| DV-12 | Responsive column widths use `Auto` columns sized by content, not `{utu:Responsive}` star values | The markup extension cannot produce star `GridLength`s (caught #15) |
| DV-13 | Routes map pages to the generated bindable ViewModel (`ViewMap<CartPage, CartViewModel>`), one map per model | Navigation otherwise injects the raw model (caught #17) |
| DV-14 | A panel inside a tab page (the Expanded cart panel) is a self-hosting control, not a nested route under the tab region | A default nested route there broke the Visibility navigator (caught #18) |
| DV-15 | List item keys include every field whose change must redraw the item (`MenuItemCard.CardKey`) | MVUX reuses items with an unchanged key (caught #22) |
| DV-16 | The category `ChipGroup` stays `SingleOrNone` with a `KeepSelection` behavior; the model treats selector writes as requests | `Single` re-selects the first chip on refresh (O-2); subclassing broke rendering (caught #23) |
| DV-17 | Location on Desktop comes from a mock location service with DevPanel scenarios; the device geolocator is used on Android, iOS and WebAssembly | US-STORE-01 has to be demonstrable and testable on Desktop |

## Open items after I2

Closed in I2: O-1 (store time zone, PCR-01), O-2 (category kept), O-3 (IDs on chips), O-4 (confirmation row), O-5 (cart side panel), O-7 (item options).

| # | Item | Owner / when |
|---|---|---|
| O-6 | `Api` data mode: services are empty in every area | Layer 6 |
| O-8 | Low-stock wording "Only a few left" vs the mockup's "Only 3 left" | Design issue for Layer 3 |
| O-9 | ItemDetail at Expanded is a centered full page; confirm against the Expanded board in [screens/menu.md](../03-design/screens/menu.md) | Design check |
| O-10 | iOS build blocked by the build machine's Xcode version | Environment |
| O-11 | C# and XAML Hot Reload unavailable in this solution (toolchain findings) | Uno Platform feedback |
| O-12 | Store time-zone conversion not yet checked on WebAssembly (T005: time-zone data in the browser runtime) | Layer 5 |
| O-13 | Android and WebAssembly not rebuilt in I2; the location code is platform-specific | Before Layer 5 |
| O-14 | Store picker list rows don't follow the mockup's radio-row layout yet | 003, I3 |
| O-15 | Cart gaps: focus after the Undo timer ends, `cart_edit_session_completed` not sent, CartBadge at Expanded opens the full Cart page instead of the side panel, a mock price change isn't shown on the Menu | 004, I3 |

## MCP UI tests

[tests/mcp-ui/](../../tests/mcp-ui/README.md) holds 31 small end-to-end tests for the screens built so far: 17 from I1 and 14 from I2.

- Shell (Compact tabs, Expanded navigation)
- StorePicker (search, choose, not accepting orders, nearest first, location pre-prompt)
- Menu (chips, Expanded list, availability, live sell-out, category kept after a store change)
- ItemDetail (quantity, options and live price, add-on limit)
- Cart (add, empty, edit and undo, edit options, sold out, price changed, sign-in merge, Expanded side panel)
- Checkout and OrderConfirmation
- OrderStatus (active, ready, advancing, Expanded, times on the store's clock)

Each test is a JSON file of steps keyed by AutomationId. A Node runner sends them to the running desktop app through the Uno App MCP, the same tools the agents use while developing. Every test starts from a known world through the DevPanel: reset device, clock at 7:45 AM Seattle, then any scenarios and store it needs. Setup also checks that only the expected tab page is visible. Each test takes screenshots and links its stories, requirement IDs and design mockup.

```bash
node tests/mcp-ui/runner/run.mjs                      # all tests (starts the app if it isn't running)
node tests/mcp-ui/runner/run.mjs checkout-place-order # one test
node tests/mcp-ui/runner/run.mjs --screen Cart        # one screen
node tests/mcp-ui/runner/serve.mjs                    # dashboard at http://localhost:4517: run all, failed or one, with mockups and screenshots
```

Status on 2026-12-09: 31/31 passing, about 2 minutes per run, twice in a row on the same app instance. Most of the I2 integration catches (#17–#26) came from these tests.

The ItemDetail − button stays enabled at quantity 1 and clamps. The Expanded canvas draws it disabled, but the Compact spec only says "clamps", so this is a design question rather than a defect.

These tests don't replace the Uno.UITest suite in `tests/HearthCrumb.UITests`, which Layer 5 runs.

## Run the gate

```bash
node sdlc/04-development/scripts/validate-dev.mjs           # conventions + theme drift + shell regions → trace.json
node sdlc/04-development/scripts/validate-dev.mjs --build   # + dotnet build (desktop) + Core/Data unit tests (pass counts)
node sdlc/01-requirements/scripts/validate-specs.mjs        # merges trace.json into the traceability matrix
```

Run the app: open `HearthCrumb.sln` in your IDE with the Uno Platform extension (Uno Platform Studio), or let an agent start it with the Uno App MCP
(`uno_app_start`, project `src/HearthCrumb/HearthCrumb.csproj`, `net10.0-desktop`). Debug builds use `DataMode: Mock`. Open the DevPanel with seven taps on the version label in Account.

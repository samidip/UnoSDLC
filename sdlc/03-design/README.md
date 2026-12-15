# Layer 3: Design

> **Software-factory stage**: Design · **Role**: Designer · **Status**: ✅ Gate passed (2026-12-07): 49 boards · 21/21 screens × 2 breakpoints · 32/32 P1/P2 stories · 0 errors. Human visual pass pending

The Designer turns the PM's screen inventory into a **design system** and **page mockups** that
developers can build exactly. The mockups aren't a separate design language for engineers to translate:
they are drawn with the **same Uno Material components and tokens** the XAML will use. That makes the
designer-to-developer handoff a lookup table, not an interpretation.

**Mockups**: [Hearth & Crumb: App Mockups](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (Claude Design canvas, one page per area; the editable source) · PNG snapshots in [mockups/](mockups/)

## Inputs → outputs

| Input (from Layers 1–2) | Output (this layer) |
|---|---|
| [Constitution](../../.specify/memory/constitution.md) III (Uno Material is the contract), VI (WCAG 2.2 AA) | [design-system.md](design-system.md): brand, foundations, component → Uno style map, state patterns, a11y rules |
| Brand intent in the [product brief](../01-requirements/product-brief.md) | [tokens/hearth-crumb.tokens.json](tokens/hearth-crumb.tokens.json): the single source for color, type, shape and spacing |
| | [generated/](generated/): `ColorPaletteOverride.xaml`, `MaterialFontsOverride.xaml`, `HearthCrumbBrushes.xaml` (for Layer 4), `hearth-crumb.css` (for the canvas), [contrast-report.md](generated/contrast-report.md) |
| [Feature map](../02-planning/feature-map.md) screen and route inventory, PD-03 information architecture | Canvas mockups: a Compact (390) and an Expanded (1280) board for every R1/R2 screen, plus a states board per area ([canvas/project/](canvas/project/)) |
| Spec scenarios, `contracts/ui-contract.md` AutomationIds | [screens/](screens/): a per-area handoff spec (layout, component → Uno control → AutomationId, states, stories) |
| | [mockups/](mockups/): PNG exports of every board, one folder per canvas page (`<Screen>-Compact.png`, `<Screen>-Expanded.png`, `<Area>-States.png`), linked from each screen spec |
| | [design-review.md](design-review.md): designer decisions, change requests, open questions |
| | [visual-qa.md](visual-qa.md): review of the rendered PNGs: 7 root causes, the needs-fix boards, the v1.1 plan |
| | [issues/](issues/README.md): open design issues DI-01…DI-20, one file each |
| | `trace.json`: fills the *Screen* column of the [traceability matrix](../01-requirements/traceability.md) |

## How the layer ran

1. **Pick the base, don't invent one.** The org already publishes an **Uno Material Design System** in Claude Design, whose components map 1:1 to Uno Material styles (`FilledButtonStyle`, `OutlinedTextBoxStyle`, Toolkit `Chip`, `CardContentControl`…). Hearth & Crumb is a brand layer on top of it.
2. **Tokens as code.** One JSON file holds the brand. `build-tokens.mjs` generates the Uno XAML overrides *and* the CSS that re-skins the canvas, so the mockups and the app can't drift apart. The same script is the **contrast gate**: 56 light/dark pairs at or above WCAG AA, or the build fails.
3. **Shell kit first.** The Designer drew the shared shell once (`KitTopBar` with the Pickup Store chip and Cart badge, `KitTabBar`, `KitSideNav`, `KitPhoto`) and a Foundations board, then installed the design system on the canvas.
4. **Fan out.** Seven designer agents worked in parallel, one per area, against a shared [authoring brief](reference/canvas-authoring.md). Each wrote its boards, a manifest, and a handoff spec. The walking-skeleton boards are linked into a **clickable prototype** (Home → Menu → Item → Cart → Checkout → Confirmation → Tracking).
5. **Gate and publish.** `validate-design.mjs` lints every board, checks screen and story coverage, lays the boards out on the canvas, and writes `trace.json`. Then the canvas is published.

## Results

| Page on the canvas | Screens | Boards |
|---|---|---|
| Foundations | Brand, color, type, availability, components, shell kit | 5 |
| Home & Cart | Home, Cart | 5 |
| Menu & Item | Menu, ItemDetail | 5 |
| Stores | StorePicker, StoreDetail | 5 |
| Checkout & Tracking | Checkout, OrderConfirmation, OrderStatus | 7 |
| Order History | Orders, OrderDetail, Receipt | 7 |
| Sign in & Account | SignIn, SignUp, ResetPassword, Account, PrivacyData | 11 |
| Profile & Settings | Profile, Settings, PaymentMethods, Favorites | 9 |

The [design review](design-review.md) records 9 designer decisions (DD-01…09), 6 change requests to Layers 1–2 (CR-01…06),
and 6 open questions for the PM and BA, collected from the seven designers' handoff specs.

## Handoff to Layer 4 (Development)

| Developer needs | Where |
|---|---|
| Theme resources | Copy `generated/*.xaml` to `src/HearthCrumb/Themes/`, and set the palette on `SimpleToolkitTheme` in App.xaml (the default), and the palette and fonts on `MaterialToolkitTheme` in `DesignSystemSwitcher` (the Settings toggle) (replaces foundation F026's placeholder). Add `Assets/Fonts/Fraunces.ttf` |
| What each element is in XAML | [design-system.md §2](design-system.md#2-components-canvas--uno) and the component tables in [screens/](screens/) |
| AutomationIds | `data-automation-id` on the mockup elements = `AutomationProperties.AutomationId` in XAML = the selectors in Layer 5 UI tests |
| Responsive behavior | Each screen spec's Layout section, written as Toolkit `Responsive` / `VisualStateManager` intent at the 600 / 1024 breakpoints |
| States | The states boards on the canvas, plus [design-system.md §3](design-system.md#3-state-patterns), become the `FeedView` templates (F028) |

**Collaborate**: the canvas is the shared surface for this layer. PMs and developers comment directly on
boards. In Layer 4, Uno Platform Studio (Hot Design) takes over as the shared surface, on the running app.

## Run the gate

```bash
node sdlc/03-design/scripts/build-tokens.mjs        # tokens → XAML + CSS + contrast report (fails below AA)
node sdlc/03-design/scripts/validate-design.mjs     # boards lint + screen/story coverage → canvas.json + trace.json
node sdlc/01-requirements/scripts/validate-specs.mjs # merges trace.json into the traceability matrix
```

# Canvas authoring brief (for mockup agents)

All Hearth & Crumb mockups live on **one Claude Design canvas**, "Hearth & Crumb: App Mockups". Its
local source is `sdlc/03-design/canvas/project/`, and the Designer publishes that folder. Mockup
agents **write files locally only**. They never publish, and never read or edit files that belong to another agent.

## Files you may write

- `sdlc/03-design/canvas/project/<Screen>-Compact.dc.html` and `<Screen>-Expanded.dc.html` for each screen you own. `<Screen>` is the route name from the [feature map](../../02-planning/feature-map.md#screen--route-inventory-handoff-to-layer-3-design) (`ItemDetail`, `OrderStatus`…).
- `sdlc/03-design/canvas/project/<Group>-States.dc.html`: one board showing the loading, empty, error and offline states of your group's main data screens.
- `sdlc/03-design/canvas/manifests/<group>.json`: the board list (format below).
- `sdlc/03-design/screens/<group>.md`: the design spec for Layer 4 (format below).

Don't edit `Kit*.dc.html`, `brand/`, `Main.dc.html` or any `canvas.json`. If the kit is missing something, build it inline and note it in your spec's "Kit requests".

## Every artboard: the exact skeleton

Copy the `<head>` and `<helmet>` **exactly** from `sdlc/03-design/canvas/project/KitTopBar.dc.html`.
That means the `support.js` line, eleven design-system stylesheets in order, `brand/hearth-crumb.css`,
the bundle script, and the Google Fonts link for Fraunces and Roboto. Then:

```html
<body>
<x-dc>
<helmet>… copied …</helmet>
<div style="…root…">
  … markup …
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":390,"height":844}}'>
class Component extends DCLogic {
  renderVals() { return { yes: true, no: false }; }
}
</script>
</body>
</html>
```

Rules that fail silently if broken:

- Close every non-void element and quote every attribute. Never self-close `<dc-import>` or `<x-import>`.
- `{{ hole }}` is a dotted lookup into `renderVals()` only. Never write an expression (`{{ a + b }}` or `{{ !x }}` fail). Compute values in `renderVals()`.
- Classic JS only: `class Component extends DCLogic`, no imports. Never build UI from script (`innerHTML` and similar).
- `data-props` is single-quoted JSON. Inside it, write `&amp;` for `&` and `&#39;` for `'`.
- `<sc-for list="{{ items }}" as="it" hint-placeholder-count="3">` and `<sc-if value="{{ cond }}" hint-placeholder-val="{{ true }}">`. Always include the hint attributes.
- No emoji, no lorem ipsum, no `<iframe>`, and no network calls except the font link. No fake device status bars.
- Use inline `style="…"` for layout and look. `<helmet><style>` is only for `body{margin:0}` and link colors, which are already in the copied helmet.

## Tokens, never raw values

Colors come only from CSS variables, which are already overridden with the Hearth & Crumb palette:
`var(--color-primary)`, `--color-on-primary`, `--color-primary-container`, `--color-on-primary-container`,
`--color-secondary(-container)`, `--color-tertiary(-container)`, `--color-error(-container)` and their `--color-on-*`,
`--color-background`, `--color-on-background`, `--color-surface`, `--color-on-surface`, `--color-surface-variant`,
`--color-on-surface-variant`, `--color-outline`, `--color-outline-variant`,
`--color-surface-container-lowest|low|(none)|high|highest`, `--color-surface-inverse`, `--color-on-surface-inverse`.
Brand extensions: `--hc-available-container` / `--hc-on-available-container`, `--hc-low-stock-container` / `--hc-on-low-stock-container`,
`--hc-sold-out-container` / `--hc-on-sold-out-container`, `--hc-rewards-container` / `--hc-on-rewards-container`.

Type: use `font: var(--<role>)` with the Material 3 roles `--display-large|medium|small`,
`--headline-large|medium|small` (Fraunces serif), `--title-large|medium|small`, `--body-large|medium|small`,
and `--label-large|medium|small` (Roboto). Set `font-family: var(--font-family)` on the root.
Spacing is on a 4px grid (4, 8, 12, 16, 24, 32, 48). Corners: 12px for cards, 8px for chips and fields, 28px for sheets and dialogs, 999px for pills.

Pair each background only with its own `on-` color, for example `on-primary-container` on `primary-container`. That keeps every text pair at or above 4.5:1, as checked by `build-tokens.mjs`.

## The shell kit (import, don't redraw)

| Kit file | Use | Props (kebab-case on `dc-import`) |
|---|---|---|
| `KitTopBar` | Global header with Pickup Store chip and Cart badge (PD-03). On a tab root with no title it shows the wordmark | `title`, `back="{{ yes }}"`, `back-href`, `store` (store name, default "Elm Street"), `show-store="{{ no }}"`, `cart-count="{{ cartCount }}"`, `cart-href`, `store-href` |
| `KitTabBar` | Compact bottom TabBar: Home, Menu, Orders, Account | `active` = home\|menu\|orders\|account\|none |
| `KitSideNav` | Expanded NavigationView pane, 240px | `active` |
| `KitPhoto` | Warm photo placeholder with a glyph and caption (there are no real photos) | `kind` bread\|pastry\|cake\|coffee\|store, `label` ("Photo: cinnamon morning bun"), `height="{{ h }}"`, `radius="{{ r }}"` |

```html
<dc-import name="KitTopBar" title="Your cart" back="{{ yes }}" back-href="Menu-Compact.dc.html" cart-count="{{ cartCount }}" hint-size="390px,64px"></dc-import>
<dc-import name="KitTabBar" active="menu" hint-size="390px,80px"></dc-import>
<dc-import name="KitPhoto" kind="pastry" label="Photo: almond croissant" height="{{ h120 }}" hint-size="100%,120px"></dc-import>
```

Kit links point at `Home-Compact`, `Menu-Compact`, `Orders-Compact`, `Account-Compact`, `Cart-Compact` and `StorePicker-Compact`
(and their `-Expanded` versions from `KitSideNav`). Those boards exist once every agent is done.
For expanded boards, pass `cart-href="Cart-Expanded.dc.html"`, `store-href="StorePicker-Expanded.dc.html"` and `back-href="…-Expanded.dc.html"`.

## Design-system components (mount, don't redraw)

See [ds-components.md](ds-components.md) for every prop. Mount **real** components for buttons, icon buttons,
chips, text fields, cards, lists, dividers, switches, checkboxes, radios, segmented buttons, progress, snackbars, badges,
tabs and dialogs:

```html
<x-import component-from-global-scope="DesignSystem_0f59e7.Button" variant="filled" full-width="{{ yes }}">Add to cart · $4.75</x-import>
```

**One exception, links between boards.** In an interactive flow, a control that moves to another board must be an
`<a href="X.dc.html">`, because a button inside a link swallows the click. Style that `<a>` as a Material button with tokens:

```html
<a href="Checkout-Compact.dc.html" style="display: flex; align-items: center; justify-content: center; gap: 8px; height: 48px; padding: 0 24px; border-radius: 999px; background: var(--color-primary); color: var(--color-on-primary); font: var(--label-large); text-decoration: none">Go to checkout</a>
```

Use the same shape with `background: var(--color-secondary-container); color: var(--color-on-secondary-container)` for tonal, and
`border: 1px solid var(--color-outline); color: var(--color-primary)` for outlined. Tappable list rows that navigate are `<a>` rows of at least 56px.

## Board shapes

**Compact (phone, < 600 wide)**: fixed width 390. The root is
`width: 390px; height: <H>px; display: flex; flex-direction: column; overflow: hidden; background: var(--color-background); color: var(--color-on-background); font-family: var(--font-family)`.
Children, in order: `KitTopBar`, then a content `<main style="flex: 1 1 auto; overflow: hidden; …">`, then
`KitTabBar` on tab roots and their pushed pages. Flows like Checkout and Auth hide the tab bar. `H` is 844 for a single screen.
If the screen scrolls, make `H` taller (up to 1600) so the whole scroll content shows, and keep the tab bar at the bottom.
`$preview` must equal 390×H.

**Expanded (desktop/web, ≥ 1024)**: a fluid PAGE drawn at 1280 wide. The root is
`min-height: 100vh; display: flex; flex-wrap: wrap; background: var(--color-background); color: var(--color-on-background); font-family: var(--font-family)`.
Its children are `<div style="flex: 0 0 240px; background: var(--color-surface-container-low)"><dc-import name="KitSideNav" active="…" hint-size="240px,360px"></dc-import></div>`
and `<div style="flex: 999 1 560px; min-width: 0; display: flex; flex-direction: column">`, which holds the `KitTopBar` (with `title`) and then the content.
Constrain the content to `max-width: 1200px` and pad it with `var(--page-gutter-expanded)` (32px). Use flex or grid with `%`/`fr`, never fixed px widths for columns.
It must still work at phone width: let columns wrap. Use the layout the feature map gives for the screen (side panel, 2-column, list + detail, centered card…).
`$preview` is 1280×H, where H is the drawn height (usually 900–1400).

## Content

- Use real data from the specs: item names, prices, allergens and stores from `specs/*/data-model.md` seed sections and `specs/*/spec.md` scenarios.
  The default signed-in member is **Maya Chen**, the default store is **Elm Street**, and the cart holds 2 items unless the scenario says otherwise.
- Use glossary terms in visible copy and names: Pickup Store, Cart, Order, Pickup Time, Member, and so on.
- Availability always uses **text plus an icon or shape**, never color alone (NFR-A11Y-04): "Sold out", "Only 3 left", "Available from 2:00 PM".
- Prices are USD with 2 decimals. Times use the 12-hour clock. Dates read like "Tue, Mar 9".
- Every icon-only control has `aria-label`. Inputs have visible labels. Touch targets are at least 44×44 (48 is preferred).
- Put `data-automation-id="<Route>.<Element>"` on interactive markup elements (`<a>`, `<button>`, wrapper `<div>`s around mounted components), using the IDs from `specs/<area>/contracts/ui-contract.md`. This is the designer-to-developer handshake. Layer 4 reuses the same IDs as `AutomationProperties.AutomationId`.

## Interactivity

Compact boards of the **walking skeleton** (Home → Menu → ItemDetail → Cart → Checkout → OrderConfirmation → OrderStatus,
plus StorePicker and SignIn) are clickable: link them with `<a href>` and mark them `"interactive": true` in your manifest.
Local state (a chip toggle, a quantity stepper) may use `state`/`setState` and handlers from `renderVals()`
(`onClick="{{ inc }}"`). A flow whose state must be shared stays as separate boards with links. That is fine for mockups.

## States board (`<Group>-States.dc.html`)

A fixed board, `width: 4×390 + 3×40 = 1680`, holding four 390×844 phone frames in a row (each frame a `div` with a 1px `--color-outline-variant` border and 24px corner radius).
The frames show **Loading** (skeleton blocks in `--color-surface-container-high`, plus the DS `ProgressIndicator`), **Empty** (illustrative inline SVG, a headline, one line, a primary action),
**Error** (error-container banner, plain-language message, Retry button), and **Offline** (banner "You're offline. Showing what we saved at 9:41 AM.", stale content, disabled ordering actions).
Each frame has a caption above it (`--label-large`) naming the screen and the state. Take the exact copy from the spec's edge cases where it exists.

## Manifest (`sdlc/03-design/canvas/manifests/<group>.json`)

```json
{
  "group": "home-cart",
  "page": "home-cart",
  "boards": [
    { "file": "Home-Compact.dc.html", "screen": "Home", "breakpoint": "compact", "w": 390, "h": 1240, "title": "Home · Compact", "interactive": true, "stories": ["US-HOME-01", "US-HOME-02"] },
    { "file": "Home-Expanded.dc.html", "screen": "Home", "breakpoint": "expanded", "w": 1280, "h": 1100, "title": "Home · Expanded", "fill": true, "stories": ["US-HOME-01"] },
    { "file": "HomeCart-States.dc.html", "screen": "States", "breakpoint": "compact", "w": 1680, "h": 900, "title": "Home & Cart · States", "stories": [] }
  ]
}
```

`stories` lists every `US-<AREA>-NN` that the board visibly satisfies. The gate checks that every P1/P2 story appears on at least one compact and one expanded board.

## Spec for Layer 4 (`sdlc/03-design/screens/<group>.md`)

For each screen, write:
1. **Layout**: compact and expanded descriptions, with the breakpoint behavior written as Uno `Responsive` / `VisualStateManager` intent.
2. **Components**: a table of element → DS component → Uno control/style key (from [design-system.md](../design-system.md)) → AutomationId.
3. **States**: loading, empty, error, offline, and any screen-specific state (sold out, store closed, payment declined…).
4. **Stories covered**, with scenario references.
5. **Kit requests and open questions.**

Keep it short and tabular. It is a handoff, not an essay.

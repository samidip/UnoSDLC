# DI-05: No shared scenario data: boards contradict each other

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | Designer (fixture) + all groups |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Account-Expanded](../mockups/auth/Account-Expanded.png) · canvas board `Account-Expanded.dc.html`
- [Profile-Compact](../mockups/profile/Profile-Compact.png) · canvas board `Profile-Compact.dc.html`
- [Orders-Compact](../mockups/orders/Orders-Compact.png) · canvas board `Orders-Compact.dc.html`
- [Menu-Expanded](../mockups/menu/Menu-Expanded.png) · canvas board `Menu-Expanded.dc.html`
- [Home-Compact](../mockups/home-cart/Home-Compact.png) · canvas board `Home-Compact.dc.html`

## Problem

Each designer made up their own details, and the boards disagree:
- Maya's phone: 555-0142 vs 555-0148
- Dietary preference: Vegetarian vs Gluten-Free
- Saved cards: 2 vs 3
- Active order: #A142 vs #A123/#A124, numbered out of date order
- Elm Street ready time: ~10 vs ~15 min
- Cinnamon roll: "Only 3 left" vs Available
- Menu-Expanded tax: $1.07, but 10.25% of $10.35 is $1.06

## Fix

Write `reference/scenario.md`, one fixture covering member, store, cart, active order, stock and tax rate. Make every board use it. Feed the seed values into CR-05.

## Notes

Related: CR-05 in design-review.md.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

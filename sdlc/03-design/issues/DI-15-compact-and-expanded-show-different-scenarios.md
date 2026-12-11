# DI-15: Compact and Expanded show different scenarios

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | home-cart, menu, orders, auth |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Home-Expanded](../mockups/home-cart/Home-Expanded.png) · canvas board `Home-Expanded.dc.html`
- [ItemDetail-Expanded](../mockups/menu/ItemDetail-Expanded.png) · canvas board `ItemDetail-Expanded.dc.html`
- [OrderDetail-Expanded](../mockups/orders/OrderDetail-Expanded.png) · canvas board `OrderDetail-Expanded.dc.html`
- [SignUp-Expanded](../mockups/auth/SignUp-Expanded.png) · canvas board `SignUp-Expanded.dc.html`

## Problem

The pairs show different situations, so their layouts can't be compared: Home open vs closed, ItemDetail Latte vs Sourdough, OrderDetail #A128 vs #A117, SignUp plain vs prefilled.

## Fix

Show the same scenario on both breakpoints. Move the variants to the States boards.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

# DI-04: Board heights guessed, not fitted to content

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | All groups |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [OrderDetail-Compact](../mockups/orders/OrderDetail-Compact.png) · canvas board `OrderDetail-Compact.dc.html`
- [ResetPassword-Compact](../mockups/auth/ResetPassword-Compact.png) · canvas board `ResetPassword-Compact.dc.html`
- [SignUp-Compact](../mockups/auth/SignUp-Compact.png) · canvas board `SignUp-Compact.dc.html`
- [Home-Expanded](../mockups/home-cart/Home-Expanded.png) · canvas board `Home-Expanded.dc.html`
- [OrderStatus-Expanded](../mockups/checkout/OrderStatus-Expanded.png) · canvas board `OrderStatus-Expanded.dc.html`

## Problem

Many boards have 150–800px of empty space at the bottom, or content that ends well above the tab bar.

## Fix

Fit each board's `h` and `$preview` to its content, then re-run `validate-design.mjs`.

## Notes

About 15 boards.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

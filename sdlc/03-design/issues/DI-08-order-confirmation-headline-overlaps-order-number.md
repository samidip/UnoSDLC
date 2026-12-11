# DI-08: Order confirmation headline overlaps order number

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | checkout |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [OrderConfirmation-Compact](../mockups/checkout/OrderConfirmation-Compact.png) · canvas board `OrderConfirmation-Compact.dc.html`

## Problem

"Thanks, Rosa. Your order is in." wraps, and "in." lands on top of the Order Number label.

## Fix

Remove the fixed height and negative margin so the headline can grow, or shorten the copy.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

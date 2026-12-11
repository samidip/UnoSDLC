# DI-14: Adjacent buttons have different heights

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | orders |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Orders-Expanded](../mockups/orders/Orders-Expanded.png) · canvas board `Orders-Expanded.dc.html`
- [OrderDetail-Expanded](../mockups/orders/OrderDetail-Expanded.png) · canvas board `OrderDetail-Expanded.dc.html`

## Problem

"Order again" (tonal) is taller than "View receipt" (outlined). "Use Elm Street" is taller than "Switch to Pike Place".

## Fix

Use one button size for paired actions, and align the buttons to each other.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

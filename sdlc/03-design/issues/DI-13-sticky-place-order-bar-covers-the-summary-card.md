# DI-13: Sticky Place order bar covers the summary card

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | checkout |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Checkout-Compact](../mockups/checkout/Checkout-Compact.png) · canvas board `Checkout-Compact.dc.html`

## Problem

The Total row touches the sticky bar, and the card's bottom padding and corners are hidden.

## Fix

Add bottom padding to the scroll area equal to the bar's height. Make the contact fields full width (DI-02).

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

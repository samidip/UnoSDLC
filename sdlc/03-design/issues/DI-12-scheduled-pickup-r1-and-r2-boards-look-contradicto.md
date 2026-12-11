# DI-12: Scheduled pickup: R1 and R2 boards look contradictory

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

- [Checkout-Compact](../mockups/checkout/Checkout-Compact.png) · canvas board `Checkout-Compact.dc.html`
- [Checkout-Expanded](../mockups/checkout/Checkout-Expanded.png) · canvas board `Checkout-Expanded.dc.html`
- [Checkout-States](../mockups/checkout/Checkout-States.png) · canvas board `Checkout-States.dc.html`

## Problem

Scheduled pickup is disabled on Compact (R1, PD-12) but works on Expanded and States (R2). Nothing on the boards says they show different releases.

## Fix

Per DD-07, add a visible "R2 · ScheduledPickup on" tag to the R2 boards, or draw all three as R1.

## Notes

Decision: DD-07.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

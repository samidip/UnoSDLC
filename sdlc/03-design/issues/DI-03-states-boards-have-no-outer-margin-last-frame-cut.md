# DI-03: States boards have no outer margin; last frame cut off

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | Authoring brief + States boards |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Stores-States](../mockups/stores/Stores-States.png) · canvas board `Stores-States.dc.html`
- [Checkout-States](../mockups/checkout/Checkout-States.png) · canvas board `Checkout-States.dc.html`
- [Orders-States](../mockups/orders/Orders-States.png) · canvas board `Orders-States.dc.html`
- [Auth-States](../mockups/auth/Auth-States.png) · canvas board `Auth-States.dc.html`
- [Profile-States](../mockups/profile/Profile-States.png) · canvas board `Profile-States.dc.html`

## Problem

The first frame sits at x=0, and the last frame's border is cut at the right edge. On Stores-States the whole Offline frame is lost.

## Fix

Change the brief rule to 40px board padding and `w = n×390 + (n−1)×40 + 80`. Re-fit all 7 States boards.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

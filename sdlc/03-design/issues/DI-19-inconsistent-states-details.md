# DI-19: Inconsistent states details

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | home-cart, menu |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [HomeCart-States](../mockups/home-cart/HomeCart-States.png) · canvas board `HomeCart-States.dc.html`
- [Menu-States](../mockups/menu/Menu-States.png) · canvas board `Menu-States.dc.html`

## Problem

HomeCart-States: the offline cart badge says 2 but the cart holds 4. Menu-States: the error Retry button is red with no icon; every other board uses the brown pill with a refresh icon.

## Fix

Make the badge count items. Use the standard Retry button.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

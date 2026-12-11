# DI-01: Compact top bar overflows 390px: cart clipped, titles truncated

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | KitTopBar |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [KitTopBar](../mockups/foundations/KitTopBar.png) · canvas board `KitTopBar.dc.html`
- [OrderDetail-Compact](../mockups/orders/OrderDetail-Compact.png) · canvas board `OrderDetail-Compact.dc.html`
- [PrivacyData-Compact](../mockups/auth/PrivacyData-Compact.png) · canvas board `PrivacyData-Compact.dc.html`
- [StoreDetail-Compact](../mockups/stores/StoreDetail-Compact.png) · canvas board `StoreDetail-Compact.dc.html`
- [Stores-States](../mockups/stores/Stores-States.png) · canvas board `Stores-States.dc.html`

## Problem

The wordmark, store chip and cart button are wider than 390px together. The cart icon is clipped on every phone board, and pushed-page titles are cut until they lose meaning ("Order #A1…", "Privacy and…", "Store det…", "Choose a Pi…").

## Fix

- In `KitTopBar`, hide the store chip on pushed pages (when `title` or `back` is set).
- Shrink the wordmark to 20px and cap the chip at 150px.
- Let the title shrink before the actions do.

## Notes

Affects every Compact board.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

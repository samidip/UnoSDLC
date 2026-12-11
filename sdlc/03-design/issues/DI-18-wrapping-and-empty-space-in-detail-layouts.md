# DI-18: Wrapping and empty space in detail layouts

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | menu, stores |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [ItemDetail-Expanded](../mockups/menu/ItemDetail-Expanded.png) · canvas board `ItemDetail-Expanded.dc.html`
- [StoreDetail-Expanded](../mockups/stores/StoreDetail-Expanded.png) · canvas board `StoreDetail-Expanded.dc.html`

## Problem

ItemDetail-Expanded: the photo column ends halfway down the dialog. StoreDetail-Expanded: the holiday-hours card and the Dec 24 row wrap badly.

## Fix

Stretch the photo or move the description into that column. Widen the hours card and stop time ranges wrapping (DI-07).

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

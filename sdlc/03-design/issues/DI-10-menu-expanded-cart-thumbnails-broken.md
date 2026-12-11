# DI-10: Menu-Expanded cart thumbnails broken

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | menu |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Menu-Expanded](../mockups/menu/Menu-Expanded.png) · canvas board `Menu-Expanded.dc.html`

## Problem

In the Your cart panel the thumbnails have uneven widths, the captions fill the tiny tiles, and the glyphs are clipped.

## Fix

Add a `compact` variant to `KitPhoto`: a fixed 56px square with the glyph only and no caption.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

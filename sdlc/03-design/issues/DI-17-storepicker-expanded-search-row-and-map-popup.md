# DI-17: StorePicker-Expanded search row and map popup

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | stores |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [StorePicker-Expanded](../mockups/stores/StorePicker-Expanded.png) · canvas board `StorePicker-Expanded.dc.html`

## Problem

The narrow search field leaves a large gap, and Search and "Use my location" have different heights. The Pike Place popup covers the Kirkland pin.

## Fix

Make the search field flexible and give the controls one height. Offset the popup or the pin.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

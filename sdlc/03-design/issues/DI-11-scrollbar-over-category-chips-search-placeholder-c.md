# DI-11: Scrollbar over category chips; search placeholder cut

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

- [Menu-Compact](../mockups/menu/Menu-Compact.png) · canvas board `Menu-Compact.dc.html`
- [Menu-Expanded](../mockups/menu/Menu-Expanded.png) · canvas board `Menu-Expanded.dc.html`

## Problem

A rendered scrollbar overlaps the bottom of the category chips. The search placeholder is cut to "Search by name or" (Compact) and "Search the menu (press" (Expanded).

## Fix

Hide the chip row's scrollbar. Change the placeholder to "Search menu".

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

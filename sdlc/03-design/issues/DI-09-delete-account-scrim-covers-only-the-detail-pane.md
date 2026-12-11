# DI-09: Delete-account scrim covers only the detail pane

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | auth |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [PrivacyData-Expanded](../mockups/auth/PrivacyData-Expanded.png) · canvas board `PrivacyData-Expanded.dc.html`

## Problem

The modal scrim covers only the right pane. The side menu, left column and top bar stay bright and look usable.

## Fix

Make the scrim cover the whole window.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

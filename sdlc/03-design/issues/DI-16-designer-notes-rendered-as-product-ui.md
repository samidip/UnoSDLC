# DI-16: Designer notes rendered as product UI

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | auth |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Account-Expanded](../mockups/auth/Account-Expanded.png) · canvas board `Account-Expanded.dc.html`
- [ResetPassword-Expanded](../mockups/auth/ResetPassword-Expanded.png) · canvas board `ResetPassword-Expanded.dc.html`

## Problem

Annotations appear as page content: "…open in this pane. The full Profile form is on the Profile boards." and "AFTER SEND: SAME MESSAGE FOR EVERY EMAIL".

## Fix

Remove them from the boards and add them as canvas sticky notes.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

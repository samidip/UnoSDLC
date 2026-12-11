# DI-20: Profile, Favorites, Settings polish

| Field | Value |
|---|---|
| Status | Open |
| Severity | Low |
| Type | Defect |
| Layer | 3 · Design (mockups v1.0) |
| Owner | profile |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Profile-Compact](../mockups/profile/Profile-Compact.png) · canvas board `Profile-Compact.dc.html`
- [Favorites-Compact](../mockups/profile/Favorites-Compact.png) · canvas board `Favorites-Compact.dc.html`
- [Settings-Compact](../mockups/profile/Settings-Compact.png) · canvas board `Settings-Compact.dc.html`
- [PaymentMethods-Compact](../mockups/profile/PaymentMethods-Compact.png) · canvas board `PaymentMethods-Compact.dc.html`

## Problem

- Profile: "Save changes" sits on the tab bar.
- Favorites: the action row breaks when a chip is wide.
- Settings: a stray divider under the last row of each group.
- PaymentMethods: the "Add a card" button shows alongside the open form.

## Fix

- Profile: add a bottom margin.
- Favorites: use a fixed action row.
- Settings: drop the last divider.
- PaymentMethods: hide the button while the form is open.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

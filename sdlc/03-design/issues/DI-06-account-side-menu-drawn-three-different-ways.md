# DI-06: Account side menu drawn three different ways

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | Kit (new KitAccountNav) |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Account-Expanded](../mockups/auth/Account-Expanded.png) · canvas board `Account-Expanded.dc.html`
- [PrivacyData-Expanded](../mockups/auth/PrivacyData-Expanded.png) · canvas board `PrivacyData-Expanded.dc.html`
- [Settings-Expanded](../mockups/profile/Settings-Expanded.png) · canvas board `Settings-Expanded.dc.html`
- [Profile-Expanded](../mockups/profile/Profile-Expanded.png) · canvas board `Profile-Expanded.dc.html`
- [PaymentMethods-Expanded](../mockups/profile/PaymentMethods-Expanded.png) · canvas board `PaymentMethods-Expanded.dc.html`

## Problem

The account menu comes in three designs: with icons and subtitles, a filled panel with chevrons, or plain labels. Labels disagree ("Notifications and privacy" vs "Notifications & privacy"), and Rewards appears on only some.

## Fix

Add a `KitAccountNav` with an `active` prop (DD-09 AccountHubList), with labels from the 006 ui-contract. Replace the inline copies with it.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

# DI-02: DS TextField does not stretch to its column

| Field | Value |
|---|---|
| Status | Open |
| Severity | High |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | Authoring brief + boards |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [SignIn-Compact](../mockups/auth/SignIn-Compact.png) · canvas board `SignIn-Compact.dc.html`
- [SignUp-Compact](../mockups/auth/SignUp-Compact.png) · canvas board `SignUp-Compact.dc.html`
- [Profile-Expanded](../mockups/profile/Profile-Expanded.png) · canvas board `Profile-Expanded.dc.html`
- [Checkout-Compact](../mockups/checkout/Checkout-Compact.png) · canvas board `Checkout-Compact.dc.html`
- [StorePicker-Compact](../mockups/stores/StorePicker-Compact.png) · canvas board `StorePicker-Compact.dc.html`

## Problem

`style="width:100%"` on the `x-import` sizes only the slot, not the field. Fields end at about 75% of the column. The password eye floats outside its field, and the "Change" button overflows the Email field on Profile-Expanded.

## Fix

1. Find how the DS TextField takes a width: wrapper, prop, or the field root.
2. Prove the fix on one board.
3. Write the rule into `reference/canvas-authoring.md`.
4. Apply it to every board with fields.

## Notes

Seen on SignIn, SignUp, ResetPassword, Profile, PrivacyData, Checkout, StorePicker and every Auth states frame.

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

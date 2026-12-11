# DI-07: Short labels wrap mid-value

| Field | Value |
|---|---|
| Status | Open |
| Severity | Medium |
| Type | Root cause |
| Layer | 3 · Design (mockups v1.0) |
| Owner | Authoring brief + boards |
| Found by | Visual QA, 2026-12-07 ([visual-qa.md](../visual-qa.md)) |
| Target | Mockups v1.1 |

## Boards

- [Home-Compact](../mockups/home-cart/Home-Compact.png) · canvas board `Home-Compact.dc.html`
- [Menu-Compact](../mockups/menu/Menu-Compact.png) · canvas board `Menu-Compact.dc.html`
- [Receipt-Compact](../mockups/orders/Receipt-Compact.png) · canvas board `Receipt-Compact.dc.html`
- [OrderDetail-Compact](../mockups/orders/OrderDetail-Compact.png) · canvas board `OrderDetail-Compact.dc.html`
- [StoreDetail-Expanded](../mockups/stores/StoreDetail-Expanded.png) · canvas board `StoreDetail-Expanded.dc.html`

## Problem

Values break across lines: "Available from 11:00 / AM", "7:45 / AM", "(206) 555- / 0142", "Christmas / Eve", "7am – / 2pm".

## Fix

Add a brief rule: `white-space: nowrap` on chips, times, phone numbers and time ranges. Shorten chip copy where needed ("From 11:00 AM").

## Done when

- The fix is applied to the canvas source in `canvas/project/` and the canvas is republished.
- `node sdlc/03-design/scripts/validate-design.mjs` reports 0 errors.
- The PNGs are re-exported under the same names, and a visual check of the boards listed above passes.

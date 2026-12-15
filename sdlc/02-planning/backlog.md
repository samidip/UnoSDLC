# Product Backlog

**Owner**: Product Manager · **Date**: 2026-12-07

This is the ranked, release-assigned list of work items. **This table is the source of truth for
release, iteration, and feature.** `scripts/validate-plan.mjs` reads it and contributes the
*Feature (L2)* and *Release* columns to the [traceability matrix](../01-requirements/traceability.md).

- **Size**: S ≈ 1–2 days · M ≈ 3–5 days · L ≈ 1–2 weeks (agent-assisted estimates, recalibrated after I1).
- **Tasks**: the Spec Kit task list that implements the item, plus the story label inside it.
- One row per story. US-ORDER-01 is split into two work items (PD-02), so it appears twice.
- **Status**: ✅ Done when the item is built, unit-tested and verified in the running app (Layer 4 gate reports the story *Built*), with the iteration it shipped in. Blank = not done. Updated 2026-12-15.

| Rank | WI | Story | Title | Feature | Release | Iter | Size | Depends on | Tasks | Status |
|---|---|---|---|---|---|---|---|---|---|---|
| 0 | WI-FND | (enabler) | App foundation: solution, shell, services, mocks, conventions | F-01, F-14 | R1 | I0 | L | none | [foundation/tasks.md](foundation/tasks.md) | ✅ Done (I0) |
| 1 | WI-STORE-03 | US-STORE-03 | Find a store without sharing location | F-02 | R1 | I1 | M | WI-FND | [003 US3](../../specs/003-stores/tasks.md) | ✅ Done (I1) |
| 2 | WI-STORE-02 | US-STORE-02 | Choose my Pickup Store | F-02 | R1 | I1 | M | WI-STORE-03 | [003 US2](../../specs/003-stores/tasks.md) | ✅ Done (I1) |
| 3 | WI-MENU-01 | US-MENU-01 | Browse the menu by category | F-04 | R1 | I1 | M | WI-STORE-02 | [002 US1](../../specs/002-menu/tasks.md) | ✅ Done (I1) |
| 4 | WI-MENU-02 | US-MENU-02 | View item details and allergens | F-05 | R1 | I1 | M | WI-MENU-01 | [002 US2](../../specs/002-menu/tasks.md) | ✅ Done (I1) |
| 5 | WI-CART-01 | US-CART-01 | Add an item to my cart | F-06 | R1 | I1 | M | WI-MENU-02 | [004 US1](../../specs/004-cart/tasks.md) | ✅ Done (I1) |
| 6 | WI-ORDER-01a | US-ORDER-01 | Checkout for ASAP pickup: guest + card | F-07 | R1 | I1 | L | WI-CART-01 | [005 US1](../../specs/005-order/tasks.md) | ✅ Done (I1) |
| 7 | WI-ORDER-02 | US-ORDER-02 | Track my order status | F-08 | R1 | I1 | M | WI-ORDER-01a | [005 US2](../../specs/005-order/tasks.md) | ✅ Done (I1) |
| 8 | WI-STORE-01 | US-STORE-01 | Find stores near me | F-02 | R1 | I2 | M | WI-STORE-02 | [003 US1](../../specs/003-stores/tasks.md) | ✅ Done (I2) |
| 9 | WI-MENU-03 | US-MENU-03 | Choose options and see the price update | F-05 | R1 | I2 | M | WI-MENU-02 | [002 US3](../../specs/002-menu/tasks.md) | ✅ Done (I2) |
| 10 | WI-MENU-04 | US-MENU-04 | See what's available at my store right now | F-04 | R1 | I2 | M | WI-MENU-01 | [002 US4](../../specs/002-menu/tasks.md) | ✅ Done (I2) |
| 11 | WI-CART-02 | US-CART-02 | Review and edit my cart | F-06 | R1 | I2 | M | WI-CART-01 | [004 US2](../../specs/004-cart/tasks.md) | ✅ Done (I2) |
| 12 | WI-CART-04 | US-CART-04 | Be warned about sold-out items and price changes | F-06 | R1 | I2 | M | WI-MENU-04 | [004 US4](../../specs/004-cart/tasks.md) | ✅ Done (I2) |
| 13 | WI-CART-03 | US-CART-03 | Keep my cart between visits and devices | F-06 | R1 | I2 | M | WI-CART-02 | [004 US3](../../specs/004-cart/tasks.md) | ✅ Done (I2) |
| 14 | WI-ACCT-01 | US-ACCT-01 | Create an account | F-10 | R1 | I3 | M | WI-FND | [006 US1](../../specs/006-customer-account/tasks.md) | ✅ Done (I3): Mock mode; Uno Authentication wiring and Api services pending |
| 15 | WI-ACCT-02 | US-ACCT-02 | Sign in, stay signed in, sign out, reset password | F-10 | R1 | I3 | M | WI-ACCT-01 | [006 US2](../../specs/006-customer-account/tasks.md) |  |
| 16 | WI-ACCT-03 | US-ACCT-03 | Delete my account and export my data | F-11 | R1 | I3 | M | WI-ACCT-02 | [006 US3](../../specs/006-customer-account/tasks.md) |  |
| 17 | WI-HOME-01 | US-HOME-01 | See what's fresh today at my store | F-03 | R1 | I3 | M | WI-MENU-04 | [001 US1](../../specs/001-home/tasks.md) | ✅ Done (I3): Mock mode; Api content service pending |
| 18 | WI-HOME-02 | US-HOME-02 | Start an order in one step | F-03 | R1 | I3 | S | WI-HOME-01 | [001 US2](../../specs/001-home/tasks.md) | ✅ Done (I3): Mock mode; "Schedule pickup" opens the Menu, scheduled checkout comes with WI-ORDER-03 |
| 19 | WI-ORDER-01b | US-ORDER-01 | Checkout: Apple Pay & Google Pay | F-07 | R1 | I3 | M | WI-ORDER-01a | [005 US1](../../specs/005-order/tasks.md) | ✅ Done (I3): wallets in Mock mode; native PassKit/Google Pay (T045–T047) pending |
| — | WI-R1-HARDEN | (enabler) | R1 hardening: full platform matrix, a11y audit, perf, store submission | n/a | R1 | I4 | L | all R1 | Layers 5–6 |  |
| 20 | WI-ORDER-04 | US-ORDER-04 | View order history and receipts | F-09 | R2 | I5 | M | WI-ACCT-02 | [005 US4](../../specs/005-order/tasks.md) |  |
| 21 | WI-ORDER-05 | US-ORDER-05 | Reorder a past order | F-09 | R2 | I5 | S | WI-ORDER-04 | [005 US5](../../specs/005-order/tasks.md) |  |
| 22 | WI-HOME-03 | US-HOME-03 | Reorder my usual from Home | F-03 | R2 | I5 | S | WI-ORDER-05 | [001 US3](../../specs/001-home/tasks.md) |  |
| 23 | WI-ORDER-03 | US-ORDER-03 | Schedule pickup for later | F-07 | R2 | I5 | L | WI-ORDER-01a | [005 US3](../../specs/005-order/tasks.md) |  |
| 24 | WI-STORE-04 | US-STORE-04 | View store details and hours | F-02 | R2 | I5 | S | WI-STORE-02 | [003 US4](../../specs/003-stores/tasks.md) |  |
| 25 | WI-ACCT-04 | US-ACCT-04 | Manage my profile and preferences | F-11 | R2 | I6 | M | WI-ACCT-02 | [006 US4](../../specs/006-customer-account/tasks.md) |  |
| 26 | WI-MENU-07 | US-MENU-07 | Mark an item as a favorite | F-12 | R2 | I6 | S | WI-ACCT-02 | [002 US7](../../specs/002-menu/tasks.md) |  |
| 27 | WI-ACCT-05 | US-ACCT-05 | See my favorites | F-12 | R2 | I6 | S | WI-MENU-07 | [006 US5](../../specs/006-customer-account/tasks.md) |  |
| 28 | WI-MENU-06 | US-MENU-06 | Filter by dietary needs | F-04 | R2 | I6 | M | WI-ACCT-04 | [002 US6](../../specs/002-menu/tasks.md) |  |
| 29 | WI-MENU-05 | US-MENU-05 | Search the menu | F-04 | R2 | I6 | S | WI-MENU-01 | [002 US5](../../specs/002-menu/tasks.md) |  |
| 30 | WI-ACCT-06 | US-ACCT-06 | Control notifications and privacy | F-11 | R2 | I7 | M | WI-ACCT-02 | [006 US6](../../specs/006-customer-account/tasks.md) | ✅ Done early (I3): Settings screen, device-stored; account sync waits for WI-ACCT-02 |
| 31 | WI-ORDER-07 | US-ORDER-07 | Get notified when my order is ready | F-08 | R2 | I7 | L | WI-ACCT-06 | [005 US7](../../specs/005-order/tasks.md) |  |
| 32 | WI-ORDER-06 | US-ORDER-06 | Cancel an order before preparation | F-08 | R2 | I7 | S | WI-ORDER-02 | [005 US6](../../specs/005-order/tasks.md) |  |
| 33 | WI-ACCT-07 | US-ACCT-07 | Save payment methods | F-11 | R2 | I7 | M | WI-ORDER-01b | [006 US7](../../specs/006-customer-account/tasks.md) |  |
| 34 | WI-STORE-05 | US-STORE-05 | Browse stores on a map | F-02 | R2 | I7 | M | spike (PD-09) | [003 US5](../../specs/003-stores/tasks.md) |  |
| — | WI-R2-HARDEN | (enabler) | R2 hardening | n/a | R2 | I8 | L | all R2 | Layers 5–6 |  |
| 35 | WI-ACCT-08 | US-ACCT-08 | Earn and redeem loyalty rewards | F-13 | R3 | I9 | L | WI-ACCT-02 | [006 US8](../../specs/006-customer-account/tasks.md) |  |
| 36 | WI-HOME-05 | US-HOME-05 | Personalized greeting and rewards snapshot | F-03 | R3 | I9 | S | WI-ACCT-08 | [001 US5](../../specs/001-home/tasks.md) |  |
| 37 | WI-CART-06 | US-CART-06 | Apply a promo code | F-06 | R3 | I9 | M | WI-CART-02 | [004 US6](../../specs/004-cart/tasks.md) |  |
| 38 | WI-CART-05 | US-CART-05 | Add a note to an item | F-06 | R3 | I9 | S | WI-CART-02 | [004 US5](../../specs/004-cart/tasks.md) |  |
| 39 | WI-HOME-04 | US-HOME-04 | See bakery announcements | F-03 | R3 | I9 | S | WI-HOME-01 | [001 US4](../../specs/001-home/tasks.md) |  |
| 40 | WI-ORDER-08 | US-ORDER-08 | Local delivery *(gated: PD-08)* | F-07 | R3 | I10 | L | partner decision | [005 US8](../../specs/005-order/tasks.md) |  |
| — | WI-R3-HARDEN | (enabler) | R3 hardening | n/a | R3 | I11 | L | all R3 | Layers 5–6 |  |

# Release & Iteration Plan

**Owner**: Product Manager · **Date**: 2026-12-07 · **Cadence**: 2-week iterations with a human demo gate (PD-07)

The dates are a plan, not a commitment. They are recalibrated after I1, once real agent-assisted
velocity is known. The [backlog](backlog.md) is the source of truth for scope. This page is the
time view of it.

```mermaid
gantt
  title Hearth & Crumb: R1 → R3
  dateFormat YYYY-MM-DD
  axisFormat %b %d
  section Foundation
  I0 Foundation (WI-FND)                 :i0, 2027-01-04, 12d
  section R1 · Skip the line
  I1 Walking skeleton                    :i1, 2027-01-18, 12d
  I2 Stores · Menu · Cart complete       :i2, 2027-02-01, 12d
  I3 Accounts · Home · Wallets           :i3, 2027-02-15, 12d
  I4 R1 hardening                        :crit, i4, 2027-03-01, 12d
  R1 store submission                    :milestone, r1, 2027-03-12, 0d
  section R2 · Come back often
  I5 History · Reorder · Schedule        :i5, 2027-03-15, 12d
  I6 Profile · Favorites · Search/Filter :i6, 2027-03-29, 12d
  I7 Notifications · Cancel · Map        :i7, 2027-04-12, 12d
  I8 R2 hardening                        :crit, i8, 2027-04-26, 12d
  R2 store submission                    :milestone, r2, 2027-05-07, 0d
  section R3 · Delight & grow
  I9 Loyalty · Promo · Notes · Announce  :i9, 2027-05-10, 12d
  I10 Delivery (gated PD-08)             :i10, 2027-05-24, 12d
  I11 R3 hardening                       :crit, i11, 2027-06-07, 12d
  R3 store submission                    :milestone, r3, 2027-06-18, 0d
```

## Iterations

| Iter | Dates (2027) | Goal (demo statement) | Work items |
|---|---|---|---|
| **I0** | Jan 4–15 | "The empty app runs on every target with a responsive shell, mock data, and DevPanel." | WI-FND ([foundation tasks](foundation/tasks.md)) |
| **I1** | Jan 18–29 | "A guest picks a store, browses, adds a croissant, pays by card, and watches it become Ready." (walking skeleton) | STORE-03, STORE-02, MENU-01, MENU-02, CART-01, ORDER-01a, ORDER-02 |
| **I2** | Feb 1–12 | "The menu is real: options, live availability, nearby stores, an editable cart that survives restarts and store switches." | STORE-01, MENU-03, MENU-04, CART-02, CART-04, CART-03 |
| **I3** | Feb 15–26 | "Members sign up, sign in on two devices, and can delete their data. Home shows what's fresh. Wallet pay works." | ACCT-01, ACCT-02, ACCT-03, HOME-01, HOME-02, ORDER-01b |
| **I4** | Mar 1–12 | **R1 hardening**: full matrix (iOS, Windows, Linux added), WCAG audit, perf budgets, store submission | WI-R1-HARDEN |
| **I5** | Mar 15–26 | "Regulars see history, reorder from Home, schedule Friday pickup, and check holiday hours." + map spike (PD-09) | ORDER-04, ORDER-05, HOME-03, ORDER-03, STORE-04 |
| **I6** | Mar 29–Apr 9 | "Rosa sets gluten-free once and the menu respects it. Favorites everywhere. Search works." | ACCT-04, MENU-07, ACCT-05, MENU-06, MENU-05 |
| **I7** | Apr 12–23 | "Ready notifications reach you. Cancel early. Save a card. Find stores on a map." | ACCT-06, ORDER-07, ORDER-06, ACCT-07, STORE-05 |
| **I8** | Apr 26–May 7 | **R2 hardening** | WI-R2-HARDEN |
| **I9** | May 10–21 | "Points, rewards, promo codes, item notes, and announcements." | ACCT-08, HOME-05, CART-06, CART-05, HOME-04 |
| **I10** | May 24–Jun 4 | "Delivery to your door." (only if the PD-08 partner decision is made) | ORDER-08 |
| **I11** | Jun 7–18 | **R3 hardening** | WI-R3-HARDEN |

## Platform verification per iteration (PD-06)

| | Desktop (Skia, macOS dev host) | WebAssembly | Android | iOS | Windows | Linux |
|---|---|---|---|---|---|---|
| Feature iterations (I1–I3, I5–I7, I9–I10) | ✅ | ✅ | ✅ | smoke only | smoke only | smoke only |
| Hardening iterations (I4, I8, I11) | ✅ full | ✅ full | ✅ full | ✅ full | ✅ full | ✅ full |

## Release exit criteria

| Release | Must be true to ship |
|---|---|
| **R1** | All 18 P1 stories done. SC-ORDER-002 (no double charge) proven by tests. Account deletion is live (NFR-COMP-01). WCAG 2.2 AA audit passed. Signed packages for all 6 platforms. D-13 signed off by Legal |
| **R2** | All 15 R2 stories done. Push on iOS and Android, with email/SMS fallback verified. Map works on every target (or the accessible list fallback ships, per spike outcome) |
| **R3** | All R3 stories done except ORDER-08 if PD-08 is still open. Loyalty rules match D-10 in tests |

## Definition of Done (every work item)

1. Every acceptance scenario for the story has a passing automated test (constitution V).
2. A Uno App MCP verification passed on Desktop, WebAssembly, and Android, with compact and expanded screenshots attached (constitution IV).
3. No hard-coded colors or font sizes. Every interactive element has an AutomationId and accessible name (III, V, VI).
4. Strings are localized (`x:Uid`). The story's telemetry event is emitted (VII).
5. The traceability row is updated by each layer's script.
6. The work item is demoed and accepted at the iteration gate.

## Top delivery risks

| Risk | Likelihood | Mitigation |
|---|---|---|
| Back-office API isn't ready for live integration | High | Mock-first (PD-05); contracts in `specs/*/contracts/` agreed early; integration track per area |
| Payment wallet integration per platform takes longer than expected | Medium | Card-first split (PD-02); wallets in I3 with I4 buffer |
| Map has no cross-platform control | Medium | Spike in I5 (PD-09); accessible list is the required fallback anyway |
| Store review rejection delays R1 | Medium | Submit in I4 with deletion, privacy labels, and Sign in with Apple ready |
| Agent velocity estimate is wrong | Medium | Recalibrate after I1; scope cuts come from P2/P3 only |

# Requirements Decision Log

**Owner**: Business Analyst · **Date**: 2026-12-04

Spec Kit allows at most three `[NEEDS CLARIFICATION]` markers per spec, and the quality gate
requires zero before planning starts. Rather than block on open questions, the BA made a
documented, reversible default for each one. Stakeholders can overturn any of them. If they do,
update the affected spec(s) and re-run `/speckit-clarify` on them.

| ID | Question | Decision | Rationale | Affects | Status |
|---|---|---|---|---|---|
| D-01 | Pickup only, or delivery too? | **Pickup in R1/R2; local delivery in R3** (P3 stories) | Pickup solves the core line problem with no logistics dependency | 005-order | Proposed default |
| D-02 | Must customers sign in to order? | **No. Guest checkout is allowed.** An account unlocks history across devices, favorites, saved payment, and loyalty. A "save your details" prompt appears after a guest order. | Forced sign-up is the #1 drop-off cause in food ordering; supports Alex (P-4) | 004, 005, 006 | Proposed default |
| D-03 | Payment methods? | **Card, Apple Pay, Google Pay, via a PCI-compliant processor.** No pay-at-pickup in R1. | Prepaid orders cut no-shows and food waste | 005 | Proposed default |
| D-04 | How far ahead can customers schedule? | **ASAP or 15-minute slots up to 7 days ahead**, within store hours, with per-slot capacity | Covers Daniel's (P-2) event orders without bake-planning complexity | 005 | Proposed default |
| D-05 | Is the menu the same everywhere? | **No. Availability and price are per store.** One cart = one store. | Each store bakes on site; prices can differ by location | 002, 003, 004 | Confirmed by business context |
| D-06 | Order size limits? | **Max 24 per Cart Line, 100 items per Order** | Larger orders are catering (out of scope) | 004, 005 | Proposed default |
| D-07 | When can an order be cancelled? | **Self-service cancellation with full refund while status is Received**; after that, contact the store | Once preparation starts, food may be wasted | 005 | Proposed default |
| D-08 | Sign-in methods? | **Email + password, Sign in with Apple, Sign in with Google** | Familiar on all platforms; Apple requires its option when other social sign-in exists | 006 | Proposed default |
| D-09 | Offline behavior? | **Browse the last-loaded menu, stores, and orders offline (marked as possibly out of date); checkout requires connectivity** | Commuters lose signal; ordering offline would mislead on availability | All | Proposed default |
| D-10 | Loyalty model? | **1 point per $1; rewards at 50/100/200 points; points expire after 12 months of inactivity** (R3) | Simple and easy to explain; can be tuned later | 006 | Proposed default |
| D-11 | Languages and region? | **US-English, USD, one country at launch**; all text must be localizable | Single-metro chain; avoids rework if Spanish is added | All | Proposed default |
| D-12 | Tipping? | **Not offered** | Counter service; can revisit | 005 | Proposed default |
| D-13 | Personal data retention after account deletion? | **Profile deleted within 30 days; order records kept, anonymized, for 7 years for tax purposes** | Meets privacy and tax obligations | 006 | Needs Legal sign-off |

## How decisions flow downstream

- **PM (Layer 2)** uses D-01, D-04, and D-10 to confirm release slicing.
- **Design (Layer 3)** uses D-02 and D-09 to design guest and offline states.
- **Dev (Layer 4)** encodes D-05 and D-06 as validation rules with tests.
- **Operate (Layer 7)** watches telemetry for evidence that a default was wrong (e.g., high
  drop-off at sign-in would challenge D-02).

# Code review: US-MENU-01 — Browse the menu by category

**Date:** 2026-12-10  
**Work item:** WI-MENU-01  
**Disposition:** Incomplete — the finding remains open and cross-platform evidence is incomplete.

## Scope

Reviewed the current Menu model, category and availability rules, view and story tests against
US-MENU-01 and MENU-FR-001/002/009/010. This is a current-workspace review, not a historical diff:
no Git repository or baseline is available. The [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10)
records the shared evidence.

## Finding

### Medium — Live availability can make a category permanently disappear

**Location:** [MenuModel.cs:105](../../src/HearthCrumb/Presentation/Menu/MenuModel.cs#L105),
[MenuModel.cs:155](../../src/HearthCrumb/Presentation/Menu/MenuModel.cs#L155),
[MenuModel.cs:277](../../src/HearthCrumb/Presentation/Menu/MenuModel.cs#L277)  
**References:** US-MENU-01 S1/S2, MENU-FR-001/009/010

Visible categories are calculated only during menu load, whereas cards use live availability.
If every item in a category is initially Not Offered, the category is omitted. When an item later
becomes offered, the live snapshot updates but the category stays absent, making the item
unreachable until a menu reload. Conversely a category can remain selectable with no visible
items. Recompute visibility from the effective live snapshot while preserving selection when
possible; test both directions without reopening the menu.

## Evidence and limits

- Reviewed category ordering, selection, card construction and live availability paths, plus
  story-tagged test source and the Menu UI contract and design handoff.
- The targeted test runs across all five reviewed stories passed: 31 Core and 24 Data tests.
  Commands and historical Desktop UI evidence are in the [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10).
- No running-app or UI suite was executed in this review. Mobile, Web, screen-reader, 200% text
  scaling and performance requirements remain unverified. No complete security assessment was
  performed.

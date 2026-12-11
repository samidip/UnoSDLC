# Code review: US-MENU-02 — View item details and allergens

**Date:** 2026-12-10  
**Work item:** WI-MENU-02  
**Disposition:** Incomplete — findings remain open and accessibility evidence is incomplete.

## Scope

Reviewed the current ItemDetail model and view, shared allergen control and story tests against
US-MENU-02, MENU-FR-003/004, NFR-COMP-02 and SC-MENU-001. This is a current-workspace review, not
a historical diff: no Git repository or baseline is available. The [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10)
records the shared evidence.

## Findings

### Medium — “No major allergens declared” omits the may-contain-only case

**Location:** [AllergenList.xaml.cs:39](../../src/HearthCrumb/Presentation/Controls/AllergenList.xaml.cs#L39)  
**References:** US-MENU-02 S3, MENU-FR-003/004, NFR-COMP-02

When an item has no declared `Allergens` but has `MayContain` entries, the control hides “No
major allergens declared” because it requires both lists to be empty. The may-contain warning
and disclaimer still show, so this is not a missing cross-contact warning, but it does not meet
the no-declared-allergens scenario. Show the no-declared message independently, retain the
warning and disclaimer, and add a UI test for this combination.

### Medium — Allergen-view telemetry is reported before visibility is known

**Location:** [ItemDetailModel.cs:282](../../src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs#L282),
[tasks.md:97](../../specs/002-menu/tasks.md#L97)  
**References:** US-MENU-02, SC-MENU-001, NFR-OBS-01

Loading detail immediately records `menu_allergens_viewed` with `aboveFold = true` without a
viewport or visibility check. Long content, text scaling, a small viewport, or leaving before the
control renders can make that claim false, biasing the success signal. Measure rendered
viewport/visibility or report an unknown value, and test visible and off-screen cases.
SC-MENU-001 also requires a usability study; this event alone cannot establish it.

## Evidence and limits

- Reviewed the allergen display, disclaimer, detail layout, telemetry and story test source. The
  [screen-reader-order test](../../tests/HearthCrumb.UITests/Menu/US_MENU_02Tests.cs#L46) checks
  element Y coordinates, not screen-reader traversal.
- The targeted test runs across all five reviewed stories passed: 31 Core and 24 Data tests.
  Commands and historical Desktop UI evidence are in the [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10).
- No running-app or UI suite was executed in this review. Mobile, Web, screen-reader traversal,
  200% text scaling and usability-study results remain unverified. No complete security assessment
  was performed.

# Code review: US-STORE-03 — Find a store without sharing location

**Date:** 2026-12-10  
**Work item:** WI-STORE-03  
**Disposition:** Incomplete — the finding remains open and cross-platform evidence is incomplete.

## Scope

Reviewed the current StorePicker search flow, search rules, mock store service and story tests
against US-STORE-03 and STORE-FR-003/011. This is a current-workspace review, not a historical
diff: no Git repository or baseline is available. The [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10)
records the shared evidence.

## Finding

### Medium — Some store ZIPs produce a false “no stores near” result

**Location:** [MockStoreService.cs:34](../../src/HearthCrumb.Data/Mock/MockStoreService.cs#L34),
[stores.json:450](../../src/HearthCrumb.Data/Mock/Seed/stores.json#L450),
[stores.json:960](../../src/HearthCrumb.Data/Mock/Seed/stores.json#L960)  
**References:** US-STORE-03 S1/S2, STORE-FR-003

Online mock search resolves a place through `places.json`; otherwise it searches store names, not
addresses. Queen Anne ZIP `98109` and Tacoma Proctor ZIP `98407` are missing from that table, so
either exact ZIP produces `NoMatches` and the misleading full-list fallback despite a store in
that ZIP. Offline matching does check postal codes. Populate the missing geocodes and/or fall back
to matching cached addresses when geocoding misses, and cover both ZIPs in service tests.

## Evidence and limits

- Reviewed search implementation, contracts and story-tagged Core, Data and UI test source.
  A local Node comparison confirmed the two seeded ZIPs are absent from the place table.
- The targeted test runs across all five reviewed stories passed: 31 Core and 24 Data tests.
  Commands and historical Desktop UI evidence are in the [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10).
- No running-app or UI suite was executed in this review. Mobile, Web, accessibility and performance
  requirements remain unverified. Scoped review did not establish a security vulnerability or
  constitute a complete security assessment.

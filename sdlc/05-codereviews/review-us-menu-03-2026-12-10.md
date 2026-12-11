# Code review: US-MENU-03 — Options and pricing

**Date:** 2026-12-10  
**Work item:** WI-MENU-03  
**Disposition:** Incomplete — a concurrency risk and runtime evidence require follow-up.

## Scope

Reviewed option defaults and constraints, selection updates, pricing and add/edit integration
against MENU-FR-005/006/007 and US-MENU-03, plus story-tagged rule tests.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### Medium — Overlapping option changes can overwrite one another

**Location:** [ItemDetailModel.cs:145](../../src/HearthCrumb/Presentation/Menu/ItemDetailModel.cs#L145)  
**References:** US-MENU-03 S2/S3, MENU-FR-005/006

Each toggle reads the current selections, computes a replacement, then writes that replacement
without using the current value supplied to `UpdateAsync`. If two invocations overlap after
reading the same snapshot, the later write loses the first selection and its price modifier.
Move the toggle computation into an atomic update, retaining the correct limit result, or
otherwise serialize it. Add a controlled overlapping-command test and verify rapid selection in
the running UI. This depends on overlapping command execution; the UI command scheduling was
not verified in this review.

## Evidence and limits

Inspected selection rules, option views, command and pricing integration and existing story test
source. Shared targeted runs passed 123 Core and 48 Data tests across eight stories. No running
app, rapid-input, accessibility or cross-platform verification was performed.

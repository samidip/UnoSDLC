# Code review: US-CART-02 — Review and edit Cart

**Date:** 2026-12-10  
**Work item:** WI-CART-02  
**Disposition:** Incomplete — finding remains open and runtime evidence is missing.

## Scope

Reviewed Cart edit, remove/undo, totals and ItemDetail return integration against CART-FR-003/006
and US-CART-02, including relevant Core/Data story tests.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### Medium — Editing or undoing into a full matching line silently drops units

**Location:** [CartRules.cs:155](../../src/HearthCrumb.Core/Rules/CartRules.cs#L155),
[CartRules.cs:198](../../src/HearthCrumb.Core/Rules/CartRules.cs#L198),
[CartModel.cs:242](../../src/HearthCrumb/Presentation/Carts/CartModel.cs#L242)  
**References:** US-CART-02 S3/S4, CART-FR-003/006

When an edit produces an existing configuration, the sum is capped at the line limit and the
original line is removed; the outcome is `Merged`, not a limit error. For example, merging
20 and 10 units at the 24-unit limit silently leaves 24. Undo into an identical line uses the
same cap, so it can also restore fewer units than removed. Reject or explicitly explain the
partial merge and preserve the remainder, and test both edit and undo near the limit.

## Evidence and limits

Examined mutation rules, result handling and edit/undo integration and story test source.
Shared targeted runs passed 123 Core and 48 Data tests across eight stories. No running-app,
desktop side-panel, accessibility or cross-platform checks were executed.

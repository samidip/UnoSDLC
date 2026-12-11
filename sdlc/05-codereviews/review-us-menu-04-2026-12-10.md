# Code review: US-MENU-04 — Store availability

**Date:** 2026-12-10  
**Work item:** WI-MENU-04  
**Disposition:** Changes requested.

## Scope

Reviewed availability evaluation, add gating, Cart revalidation and the checkout integration
against MENU-FR-009/010/011/012, CART-FR-011 and SC-MENU-002. Scheduled pickup is a later
work item; this review does not require implementing it now.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### High — A Cart item that becomes available later can be bought for ASAP

**Location:** [CartRules.cs:358](../../src/HearthCrumb.Core/Rules/CartRules.cs#L358),
[CartRules.cs:416](../../src/HearthCrumb.Core/Rules/CartRules.cs#L416),
[MockOrderBackOffice.cs:64](../../src/HearthCrumb.Data/Mock/MockOrderBackOffice.cs#L64)  
**References:** US-MENU-04 S3, MENU-FR-012, CART-FR-011

An item can be added while available and later change to Available From a future time.
Revalidation marks it `AvailableLater`, but checkout blockers omit that state and the mock
quote includes it. Checkout offers only ASAP and the mock submit checks the store, not the
line's availability time, so payment can succeed for an item not yet available. Until scheduled
pickup exists, block such checkout with an explanation; later require a compatible slot. Test a
valid Cart becoming Available From before checkout, including the mock submit.

### Medium — Live category visibility can remain stale

The existing [US-MENU-01 review](review-us-menu-01-2026-12-10.md) records the related issue:
category item visibility is not recomputed from live availability updates. This also affects
US-MENU-04 S4/S5; it is not counted as a separate defect here.

## Evidence and limits

Examined add decisions, refresh-related rules, Cart validation and quote/submit paths and story
tests. Shared targeted runs passed 123 Core and 48 Data tests across eight stories. The ASAP
sequence is established by source tracing; runtime inventory transitions and platforms were not
tested.

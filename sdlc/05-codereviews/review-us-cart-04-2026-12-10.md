# Code review: US-CART-04 — Revalidate Cart

**Date:** 2026-12-10  
**Work item:** WI-CART-04  
**Disposition:** Changes requested.

## Scope

Reviewed availability, option and price revalidation, blockers, substitute handling and checkout
integration against CART-FR-011/012 and US-CART-04, including relevant story tests.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### High — A failed online revalidation permits stale lines through checkout

**Location:** [MockCartService.cs:247](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L247),
[MockCartService.cs:650](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L650)  
**References:** US-CART-04 S1/S2/S4, CART-FR-011/012

Menu or availability request failures are caught and converted to null, after which blockers
are calculated from the old Cart. When connectivity still says online, formerly valid lines can
pass checkout despite a sold-out item, unavailable option or price change. Return a visible
failure or mark the lines unverified and block checkout until a fresh check succeeds; test
individual menu and availability failures with previously valid lines. This is the same defect
reported in [US-ORDER-01](review-us-order-01-2026-12-10.md).

### High — Available-later lines are not blocked for ASAP

The [US-MENU-04 review](review-us-menu-04-2026-12-10.md) traces how a line that becomes
`AvailableLater` passes Cart blockers and is included in an ASAP quote. Block it until a valid
pickup time can be selected; this is the same cross-story defect, not an additional count.

### Medium — Substitute can bypass required option selection

**Location:** [CartModel.cs:169](../../src/HearthCrumb/Presentation/Carts/CartModel.cs#L169),
[CartRules.cs:405](../../src/HearthCrumb.Core/Rules/CartRules.cs#L405)  
**References:** US-CART-04 S1, MENU-FR-005/007, CART-FR-011

The substitute action adds only available defaults, without checking that every required group
has enough selections. A suggested item with a required group lacking an available default can
therefore be added without a required choice; revalidation only checks options present, so the
empty group still passes. Route incomplete substitutes through ItemDetail or validate all group
constraints before replacement and during revalidation; test missing and unavailable defaults.

## Evidence and limits

Examined revalidation, substitute, blockers and checkout paths and story tests. Shared targeted
runs passed 123 Core and 48 Data tests across eight stories. Failure and substitute scenarios
were source-traced, not reproduced in a running app; platform and accessibility checks remain
open.

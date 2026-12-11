# Code review: US-CART-01 — Add an item to my cart

**Date:** 2026-12-10  
**Work item:** WI-CART-01  
**Disposition:** Incomplete — findings remain open and cross-platform evidence is incomplete.

## Scope

Reviewed the current add-to-Cart flow, Cart rules and mock service, badge, ItemDetail and story
tests against US-CART-01, CART-FR-001/002/003/004/015 and the directly related price-change
contract. This is a current-workspace review, not a historical diff: no Git repository or
baseline is available. The [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10)
records the shared evidence.

## Findings

### Medium — Adding an identical item silently reprices existing Cart units

**Location:** [CartRules.cs:59](../../src/HearthCrumb.Core/Rules/CartRules.cs#L59)  
**References:** US-CART-01 S2, CART-FR-002/012, SC-CART-001

When an existing configuration is added at a different current unit price, the merge replaces
the price on the whole existing line without recording the old price or a price-change notice.
For example, one unit at $4.50 followed by one at $4.75 becomes two at $4.75 without the first
unit's change being explained; later revalidation sees the already-updated price. Preserve and
surface the previous price/change in the same way as Cart revalidation, and test adding after a
price change as well as an unchanged-price merge.

### Medium — The Cart indicator disappears on ItemDetail

**Location:** [MainPage.xaml:150](../../src/HearthCrumb/Presentation/Shell/MainPage.xaml#L150),
[ItemDetailPage.xaml:88](../../src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml#L88),
[ItemDetailPage.xaml:503](../../src/HearthCrumb/Presentation/Menu/ItemDetailPage.xaml#L503)  
**References:** US-CART-01 S3, CART-FR-004

The global badge is hosted inside Main, but ItemDetail is a pushed sibling page with only a back
command and a temporary add confirmation. The customer cannot see or hear the total Cart count
while navigating ItemDetail, including after the confirmation disappears. The existing badge
accessibility test checks Home only. Add a persistent, accessible Cart indicator to the
appropriate pushed navigation surface and test its count after add and dismissal.

## Evidence and limits

- Reviewed add request construction, duplicate handling, merge and limit rules, confirmation and
  badge paths, and story-tagged Core, Data and UI test source.
- The targeted test runs across all five reviewed stories passed: 31 Core and 24 Data tests.
  Commands and historical Desktop UI evidence are in the [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10).
- No running-app or UI suite was executed in this review. Mobile, Web, accessibility and
  rapid-tap behavior remain unverified. This was not a payment or complete security assessment.

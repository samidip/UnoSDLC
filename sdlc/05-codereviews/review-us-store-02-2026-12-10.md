# Code review: US-STORE-02 — Choose my Pickup Store

**Date:** 2026-12-10  
**Work item:** WI-STORE-02  
**Disposition:** Changes requested — three High findings remain open.

## Scope

Reviewed the current StorePicker selection flow, Pickup Store and Cart services, and story tests
against US-STORE-02, STORE-FR-005/006/007 and CART-FR-011. This is a current-workspace review, not
a historical diff: no Git repository or baseline is available. The [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10)
records the shared evidence.

## Findings

### High — A Cart read failure silently bypasses the store-switch warning

**Location:** [StorePickerModel.cs:155](../../src/HearthCrumb/Presentation/Stores/StorePickerModel.cs#L155),
[StorePickerModel.cs:366](../../src/HearthCrumb/Presentation/Stores/StorePickerModel.cs#L366)  
**References:** US-STORE-02 S3, STORE-FR-007, NFR-REL-02

If `GetCartAsync` fails, `CartSizeAsync` catches the exception and reports zero lines. Choosing a
different store then commits without warning, even if the existing Cart is nonempty; a missing
Cart service has the same result. Surface a recoverable error and prevent switching until Cart
state is known; test a failed Cart read with an existing nonempty Cart.

### High — A store switch can complete without moving or revalidating the Cart

**Location:** [MockCartService.cs:83](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L83),
[MockCartService.cs:750](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L750)  
**References:** US-STORE-02 S3, STORE-FR-007, CART-FR-011, NFR-REL-02

The Cart handler starts an unawaited task when PickupStoreService publishes a change. Selection
can return before the Cart is moved and revalidated; if either operation fails, the exception is
swallowed with no retry or error notification. A failed move leaves the Cart at the old store;
a failure after the move can leave old prices and availability at the new store. Coordinate the
transition, expose failures, and retry or block until consistent. Test delayed and failed
move/revalidation, not just eventual success.

### High — Store selectability is checked against a stale row

**Location:** [PickupStoreService.cs:73](../../src/HearthCrumb.Data/Shared/PickupStoreService.cs#L73),
[StorePickerModel.cs:333](../../src/HearthCrumb/Presentation/Stores/StorePickerModel.cs#L333)  
**References:** US-STORE-02 S4, STORE-FR-006

The service checks the picker-supplied `Store`, not current store data. If a store stops accepting
orders or is deactivated while the picker or switch confirmation is open, its previously loaded
selectable object can still be persisted. Fetch and validate current state at commit, show the
reason when selection fails, and test a change between display and confirmation.

## Evidence and limits

- Reviewed the selection, persistence, switch-warning and Cart revalidation paths and story tests.
  The [UI restart test](../../tests/HearthCrumb.UITests/Stores/US_STORE_02Tests.cs#L27) does not
  actually restart the app; its switch test does not itself populate and assert a revalidated Cart.
- The targeted test runs across all five reviewed stories passed: 31 Core and 24 Data tests.
  Commands and historical Desktop UI evidence are in the [review guide](README.md#shared-evidence-first-five-story-reviews-2026-12-10).
- No running-app or UI suite was executed in this review. Mobile, Web and accessibility behavior
  remain unverified. Member Pickup Store sync is scheduled with the account story in the plan;
  it was not treated as an I1 defect. No complete security assessment was performed.

# Code review: US-ORDER-01 — Guest card checkout

**Date:** 2026-12-10  
**Work item:** WI-ORDER-01a  
**Disposition:** Changes requested.

## Scope

Reviewed current guest/card ASAP checkout, quote and mock submission, pending-attempt recovery,
confirmation, and associated Core and Data tests against ORDER-FR-001/002/003/004/005/006,
NFR-SEC-01 and NFR-REL-03. Wallets and scheduled pickup belong to later slices and were not
reviewed as omissions. See [shared evidence](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### High — A successful payment can lose its recovery key before the Cart is cleared

**Location:** [CheckoutModel.cs:228](../../src/HearthCrumb/Presentation/Orders/CheckoutModel.cs#L228),
[PendingAttemptReconciler.cs:38](../../src/HearthCrumb/Presentation/Orders/PendingAttemptReconciler.cs#L38)  
**References:** ORDER-FR-005, NFR-REL-03

After a successful response, checkout deletes the persisted attempt and clears the in-memory key
before clearing the Cart. If the app is terminated, cancellation occurs, or Cart persistence
fails between those operations, the paid Cart remains but startup no longer has the key needed
to reconcile it. A customer retry can start a new attempt and create another mock order/charge.
Keep durable recovery information until Cart clearing has succeeded; make the completion
sequence restart-safe and test failure or termination at each boundary, including the mock
charge count.

### High — A changed Cart replaces an unresolved payment attempt

**Location:** [CheckoutModel.cs:107](../../src/HearthCrumb/Presentation/Orders/CheckoutModel.cs#L107)  
**References:** ORDER-FR-005, NFR-REL-03

If submission succeeds but its response and immediate resolution are both unavailable, the
pending attempt remains. A customer can leave checkout, change the Cart and try again: the
different hash causes a fresh key to overwrite the unresolved key without first resolving it.
The earlier order may already be paid and the new submission can create a second order. Resolve
or explicitly preserve and reconcile every uncertain attempt independently before allowing a new
one; test a lost response followed by a Cart edit and recovery.

### High — A failed inventory refresh is treated as successful revalidation

**Location:** [MockCartService.cs:247](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L247),
[MockCartService.cs:666](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L666),
[CheckoutModel.cs:160](../../src/HearthCrumb/Presentation/Orders/CheckoutModel.cs#L160)  
**References:** ORDER-FR-001, CART-FR-011, SC-MENU-002

If the menu or availability request fails while connectivity still reports online, the mock Cart
service swallows the error and returns blockers based on old line states. Previously valid lines
remain eligible for a quote and payment although no current inventory or price was checked.
Surface the failure and block payment until revalidation succeeds; test an online availability
service failure with a stale valid line. See also the
[US-CART-04 review](review-us-cart-04-2026-12-10.md).

## Evidence and limits

Read checkout state, idempotency ledger and recovery, payment token boundary, quote and
confirmation paths, and story tests. The [shared test runs](README.md#shared-evidence-remaining-built-stories-2026-12-10)
passed 123 Core and 48 Data tests across eight stories. Failure sequences above are source-based,
not runtime reproductions; production payment integration and platforms were not verified.

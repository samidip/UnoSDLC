# Code review: US-CART-03 — Persist and sync Cart

**Date:** 2026-12-10  
**Work item:** WI-CART-03  
**Disposition:** Changes requested.

## Scope

Reviewed local Cart persistence, outbox, mock server reconciliation, sign-in merge and expiry
against CART-FR-007/008/009/010 and US-CART-03. The current server is an in-process mock;
real multi-device delivery is not established by these tests.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### High — A stale offline removal deletes a newer remote edit

**Location:** [MockCartService.cs:598](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L598),
[MockCartServer.cs:99](../../src/HearthCrumb.Data/Mock/MockCartServer.cs#L99)  
**References:** CART-FR-008, US-CART-03 S2

A device removes a line offline while another device updates that same line. The queued removal
contains the line's base timestamp, but the mock server's remove branch ignores it and deletes
the newer server line unconditionally. The remote edit disappears rather than being reconciled
under the server's documented last-write-wins conflict policy. Check the base version on remove,
return a rejection for newer server state and reconcile it; test both orderings of remote update
and offline removal.

### Medium — A crash between Cart and outbox writes loses a member edit

**Location:** [MockCartService.cs:571](../../src/HearthCrumb.Data/Mock/MockCartService.cs#L571)  
**References:** CART-FR-007/008, US-CART-03 S1/S2

The updated Cart is persisted before its outbox operations. If the process stops after the Cart
write and before the outbox write, the local edit survives but has no operation to send. On
restart it can remain local or be overwritten by server reconciliation. Persist Cart and outbox
atomically, or recover unsent changes from durable versioned state; test restart at that write
boundary.

## Evidence and limits

Examined persistence, diff/flush, server conflict handling, merge, expiry and story test source.
Shared targeted runs passed 123 Core and 48 Data tests across eight stories. No process-kill,
real backend, multi-device, or cross-platform run was performed.

# Developer change requests (Layer 4 → Layers 1–2)

When building the app shows that a plan or data model can't meet its spec, the Developer raises a
change request here instead of editing another layer's files. The owning layer answers in its own
folder and links back.

| ID | To | Raised | Status |
|---|---|---|---|
| [DCR-01](#dcr-01-orders-need-the-stores-time-zone) | Layer 2 (005 Order data model, order API) | 2026-12-09, from open item O-1 | ✅ Accepted by Layer 2 → [PCR-01](../02-planning/integration-review.md#pcr-01-orders-carry-the-stores-time-zone-dcr-01) · ✅ Built in I2, verified by MCP UI test `order-time-store-zone` |

## DCR-01: Orders need the store's time zone

**Spec rule.** "Store hours are always shown in the store's local time" (003 Edge cases, STORE-FR-004).
SC-STORE-004 requires correct status "across time zones", and 003 says the app "must not assume" that
all stores share one zone. Pickup and ready times are store times: the customer needs the time on the
bakery's clock, not on the phone's.

**What the app does in I1.** Every order time goes through one helper,
`src/HearthCrumb/Presentation/Orders/OrderText.cs` → `at.ToLocalTime()`, which uses the **device's**
time zone. This affects:

- Checkout's ASAP estimate (`Checkout.AsapEstimate`);
- the confirmation's pickup time (`OrderConfirmation.PickupTime`);
- the status page's "Ready about…", "Updated…" and per-step times (`OrderStatus.PickupTime`, `OrderStatus.LastUpdated`);
- the active-order banner.

**Evidence.** The build machine is on US Eastern time and the seed stores are on US Pacific time. With
the DevPanel clock frozen at 7:45 AM Seattle, the confirmation shows "Ready about 11:00 AM": that is
8:00 AM at the store, shown in Eastern time. Every Seattle order is three hours off.

**Why the app can't fix it alone.** `Order` (005 data-model) snapshots the store's name, address and phone
at submit, but not its time zone. The status page, the banner and later order history (US-ORDER-04)
load an `Order` with no `Store` to hand. Looking the store up again would be wrong: it costs another
request, fails offline, and breaks if the store is later changed or removed.

**Proposal.**

1. Add `StoreTimeZoneId: string` (IANA, snapshot at submit) to `Order` and `OrderSummary`, and to the
   `Order` and `OrderSummary` schemas in `order-api.yaml`.
2. Add `StoreTimeZoneId` to `CheckoutQuote`, so Checkout formats the ASAP estimate from the quote alone.
3. Add one Core rule, `StoreTime.ToStoreLocal(DateTimeOffset at, string timeZoneId)`, reusing
   `StoreHoursRules`' zone lookup. Unit-test it across two zones and a daylight-saving change.
4. Replace `OrderText.Time(at)` with `OrderText.Time(at, timeZoneId)`.

**Impact.**

- Core: two models and one rule.
- Data: the mock fills the field from the seeded `Store`.
- UI: the four call sites above.
- Tests:
  - unit tests for the rule;
  - an MCP UI test that freezes the clock at 7:45 AM Seattle and expects "Ready about 8:00 AM";
  - existing order tests that construct `Order`.

No user-facing spec text changes: this makes the app meet a rule it already has.

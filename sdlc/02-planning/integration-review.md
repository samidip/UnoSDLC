# Integration Review: Six Plans, One App

**Owner**: Tech Lead (Layer 2) · **Date**: 2026-12-07 · **Inputs**: `specs/*/plan.md`, `tasks.md`, `data-model.md`, `contracts/`

Six planning agents planned the six specs **in parallel**. Each worked from the same
[foundation plan](foundation/plan.md), but each had to *assume* what its neighbors would provide.
This review is the "Collaborate" layer in action: it compares those assumptions, settles the
conflicts, and folds the change requests back into the foundation. Every planner can work alone
**because** someone reconciles the seams afterwards. This review is that reconciliation.

## Result

| Check | Result |
|---|---|
| Per-spec planning gate (`validate-plan.mjs --spec …`) | 6/6 pass |
| Cross-spec seam conflicts found | 6, all resolved (IC-01…IC-06) |
| Foundation change requests raised | 27 across the six plans, consolidated into 11 changes → **foundation v1.1** (tasks F039–F048) |
| Release-slicing gaps found | 1 → [PD-12](pm-decisions.md) |
| Security gap found | 1: unencrypted token storage on Skia Desktop → `ISecureStorage` (F043) |
| Product decisions surfaced | 2 → [PD-13](pm-decisions.md) (analytics consent default), [PD-14](pm-decisions.md) (sync dev endpoint) |

## Seam conflicts (IC = integration conflict)

| ID | Seam | Conflict | Resolution | Edited |
|---|---|---|---|---|
| IC-01 | Pickup Store change notification | 002 observed `EntityMessage<Store>`. 003 publishes `EntityMessage<PickupStoreSelection>` plus `PickupStoreChangedMessage` | **MVUX models observe `EntityMessage<PickupStoreSelection>`**. Services that need the before/after transition (004 revalidation) use `PickupStoreChangedMessage` | 002 plan, tasks |
| IC-02 | Sign-in → Cart merge | 006 signaled sign-in only by `EntityMessage<Member>`. 004 expected an awaited `MergeOnSignInAsync()` so the merge summary is ready when sign-in returns (US-CART-03 S3) | **`IAuthService` awaits `ICartService.MergeOnSignInAsync()` / `OnSignedOutAsync()`, then publishes `EntityMessage<Member>`** for everyone else (003 preferred store, 002 dietary filters) | 006 plan, tasks |
| IC-03 | Estimated tax | 004 computes tax from `Store.TaxRate`, which 003's `Store` didn't define | Added `TaxRate` to 003's `Store` and its OpenAPI schema | 003 data-model, stores-api.yaml |
| IC-04 | Seed data | 002 used store id `harbor-point`, which isn't in 003's 12-store seed | Use `pike-place` | 002 data-model, tasks |
| IC-05 | Guest → "Save your details" | 005 navigated to `SignUp` with `CustomerContact`. 006's route takes `SignUpPrefill` (contact + guest order link token) | 005 builds a `SignUpPrefill` from `CustomerContact` plus the link token | 005 ui-contract, tasks |
| IC-06 | Reorder → Cart | 005 needed "replace/add lines", which 004's `ICartService` doesn't have | No new API: Replace = `ClearAsync` + `AddLineAsync` per line; Add = `AddLineAsync` per line (identical lines merge per CART-FR-002) | 005 tasks |

**Checked and consistent**: favorites API (`ToggleAsync`/`IsFavoriteAsync`), loyalty summary
for Home, `Store.AsapEstimateMinutes`, UI test file naming (`<Area>/US_<AREA>_NNTests.cs`), and
the ItemDetail → Cart hand-off (`AddLineAsync`).

## Foundation change requests → foundation v1.1

| Change | Requested by | Foundation task |
|---|---|---|
| Add `Mvvm` UnoFeature (CommunityToolkit `IMessenger` for MVUX messaging) | 004 | F002 (amended) |
| Add `AuthenticationOidc` UnoFeature | 006 | F002 (amended) |
| All service and seam **interfaces** live in Core; platform **implementations** in `Infrastructure/Platform` (the foundation contradicted itself) | 003, 005 | F032 (amended) |
| `IMockControl`, `TelemetryEvents`, `PricingRules` become **partial per area**, so specs don't collide in one file | 002, 005, 006 | F039–F041 |
| Cross-cutting mock controls: `FailNextRequest`, `SetLatency`, `ResetDeviceState`, `SignInAs`, `ApplyScenario` | 001, 002 | F039 |
| `IOfflineCache` never auto-evicts; `Cached<T>` reads with last-updated | 001, 003, 004 | F042 |
| **`ISecureStorage`**: Skia Desktop's default key-value store is an unencrypted file (NFR-SEC-02) | 006 | F043 |
| `ILauncherService` / `IShareService` members defined | 003, 005 | F044 |
| `IStartupTask` pipeline in `ShellModel` (launch time, session restore, checkout reconciliation, deep links) | 001, 005, 006 | F045 |
| `Data/Shared/` and `Infrastructure/Authentication/` folders | 003, 006 | F043, F046 |
| Shared `UiTestBase` (each spec had started its own base class) | review finding | F047 |
| DevPanel sections per area | 002, 003, 006 | F048 |

Area-specific mock controls (`SetAvailability`, `SetLocation`, `SimulateRemoteCartChange`,
`FailNextPayment(declineCode)`, …) stay in their owning spec, in that area's partial `MockControl`
file.

## Change requests from development (PCR = planning change request)

Raised by Layer 4 while building; answered here so the plans stay the single source.

| ID | From | Decision | Edited |
|---|---|---|---|
| PCR-01 | [DCR-01](../04-development/change-requests.md#dcr-01-orders-need-the-stores-time-zone) (open item O-1) | ✅ Accepted 2026-12-09 for I2 | 005 data-model, order-api.yaml, tasks T157–T161 |

### PCR-01: Orders carry the store's time zone (DCR-01)

**Problem.** 003 says store times are always shown in the store's local time and that the app must not
assume one zone. 005's `Order` snapshots the store's name, address and phone but not its zone. The
status page, the active-order banner and order history only have the `Order`, so they fell back to the
device's zone. A Seattle order showed "11:00 AM" on an Eastern-time device instead of "8:00 AM".

**Decision.** Snapshot the zone with the rest of the store details, the same way as `StoreName`:

- `StoreTimeZoneId` (IANA) on `Order`, `OrderSummary` and `CheckoutQuote`, required in `order-api.yaml`;
- one Core rule, `StoreTime.ToStoreLocal`, that every order time goes through.

**Rejected.**

- Looking up the `Store` when showing an order: an extra request, fails offline, and breaks for a
  store that has since been changed or removed.
- Sending pre-formatted local strings from the server: breaks localisation and the client-side
  "since 10:45 AM" step times.

**Seams checked.**

- 003 `Store.TimeZoneId` already exists (IANA, validated by `FindSystemTimeZoneById`).
- 001 Home's active-order banner reads `Order`, so it gets the zone for free.
- No spec text changes: this makes the plan meet STORE-FR-004 / SC-STORE-004.

**Lesson.** Add "time zone" to the snapshot checklist for any record that outlives its source: an
`Order` must be readable without its `Store`.

## Open items carried into Layers 3–4

| Item | Owner | Due |
|---|---|---|
| Payment processor confirmation (005 research recommends a processor; Finance to confirm) | Finance + PM | before I1 |
| Spike: hosted card entry in WebView2 on Desktop and WASM; Google/Apple Pay native | Dev (005) | I1 |
| Spike: Sign in with Apple via web flow on iOS (App Store guideline 4.8), WASM password-manager autofill, Desktop secret store library | Dev (006) | I3 |
| Spike: map (PD-09), with exit criteria in 003 research | Dev (003) | I5 |
| Geolocation unavailable on Skia Desktop (Windows/Linux): StorePicker opens in manual search there (by design, STORE-FR-003) | none (accepted) | n/a |
| Store time zones on WASM (`InvariantTimezone` off) must be verified in the running app | Dev (003) | I1 |
| Legal sign-off: D-13 retention, PD-13 analytics default | Legal | before R1 |

## Lesson for the factory

Planning in parallel against a shared foundation took about 12 minutes of wall-clock time for
six full plan sets (~650 tasks). Every conflict above came from a **boundary the foundation
hadn't pinned down** (message types, cross-spec method shapes, seed IDs). Future iterations
should add a "seams" section to the foundation *before* fanning out: a short table of every
cross-spec message and call. This review should then find fewer conflicts.

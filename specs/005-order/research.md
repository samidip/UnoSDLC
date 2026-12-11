# Research: Checkout & Orders (005-order)

**Phase 0 output** for [plan.md](plan.md) · **Date**: 2026-12-07
**Grounding**: Uno Platform docs MCP (8 searches, pages listed per decision). Claims about third-party
SDKs that the Uno docs cannot verify are marked **to confirm in I1 spike** (a 2-day spike at the start
of I1, owned by the WI-ORDER-01a developer, with results appended here).

Binding context: [foundation plan](../../sdlc/02-planning/foundation/plan.md) (platform seams, data mode,
navigation), constitution "Payments: third-party processor with tokenization", NFR-SEC-01, NFR-REL-03,
D-03, D-07, D-09, PD-02, PD-10.

---

## R-01 Payment processor and tokenization per platform

**Decision**: Use **Stripe** as the tokenizing processor (finance confirmation of fees and merchant
account is required before I1 ends; the `IPaymentService` seam keeps the processor swappable without
touching checkout logic). The app only ever holds a single-use **payment token** (`PaymentToken`) plus
display data (method type, brand, last 4). Raw card numbers never enter app memory (NFR-SEC-01).

| Target | Card | Wallet | Mechanism |
|---|---|---|---|
| Android | Hosted card page in `WebView2` | Google Pay (native Google Pay API, gateway tokenization `stripe`) | `GooglePayPaymentService` (`#if __ANDROID__`) |
| iOS | Hosted card page in `WebView2` | Apple Pay (PassKit `PKPaymentAuthorizationController`) | `ApplePayPaymentService` (`#if __IOS__`) |
| Desktop (Win/macOS/Linux, Skia) | Hosted card page in `WebView2` | none | `HostedCardPaymentService` |
| WebAssembly | Hosted card page in `WebView2` (rendered as an `<iframe>`) | Google Pay inside the Stripe Payment Element on supporting browsers | `HostedCardPaymentService` |

- **Hosted card page**: a small page on our domain (`https://pay.hearthcrumb.example/card`) that mounts the
  Stripe Payment Element, creates a `PaymentMethod`, and posts only `{ token, brand, last4 }` back to the
  host. The host receives it via `WebView2.WebMessageReceived`. One card UI on every target means one
  PCI scope (SAQ A) and one set of UI tests.
- Uno's `WebView2` is available on all targets; on Skia Desktop Windows it is backed by the Edge WebView2
  runtime, and on WebAssembly it is a native `<iframe>`, so iframe security rules (CSP `frame-ancestors`,
  `allow="payment"`) apply. Source: <https://platform.uno/docs/articles/controls/WebView.html>
  (sections *WebAssembly support*, *Customizing the WebView2 environment (Windows)*).
- `WebMessageReceived` from a cross-origin iframe on WebAssembly, and WebView2 on Linux desktop:
  **to confirm in I1 spike**. Fallback if not: on WebAssembly mount the Payment Element in a DOM
  overlay through `JSImport` interop; on Linux open the hosted page in the system browser with a
  return URL (`ILauncherService`) and complete via outcome reconciliation (R-02).
- Google Pay native binding (`Xamarin.GooglePlayServices.Wallet`) on net10.0-android and PassKit on
  net10.0-ios (bound in .NET for iOS): **to confirm in I1 spike**. Wallet work lands in WI-ORDER-01b (I3, PD-02).
- Wallet availability is detected at runtime (`IPaymentService.GetAvailableMethodsAsync`) so S4's
  "on supported devices/browsers" is data, not platform checks in pages.
- In `DataMode=Mock`, `MockPaymentService` returns deterministic test tokens (`tok_mock_visa_4242`,
  `tok_mock_applepay`, `tok_mock_googlepay`) and the mock back-office honors `IMockControl.FailNextPayment`.

**Rationale**: Stripe offers a single processor for card, Apple Pay and Google Pay, an embeddable web
element usable from WebView2/iframe, and native idempotency keys on charge creation (R-02). It
satisfies D-03 and the constitution's tokenization rule with the smallest PCI scope.

**Alternatives considered**: Adyen (strong, heavier onboarding for a 12-store chain); Braintree (Drop-in
UI has no WebView-friendly path for desktop); Square (strong in-store POS fit but weaker web element
for embedded WebViews). Native card forms per platform rejected: 4× UI and larger PCI scope.

---

## R-02 Idempotent submit and outcome reconciliation (NFR-REL-03, ORDER-FR-005)

**Decision**: Client-generated idempotency key per **checkout attempt**, persisted before any network call.

1. When the customer taps Place order, `CheckoutRules.BeginAttempt` creates a `CheckoutAttempt`
   (`IdempotencyKey = Guid.NewGuid()` v4, quote ID, cart hash, created-at) and the model stores it in
   `IKeyValueStorage` (`order.pending-attempt`).
2. `IPaymentService.TokenizeAsync` obtains a single-use `PaymentToken` (no charge happens at tokenization).
3. `ICheckoutService.SubmitAsync(submission, idempotencyKey)` → `POST /checkout/orders` with header
   `Idempotency-Key`. The back-office, in this order: re-checks store acceptance (ORDER-FR-001), slot
   capacity (ORDER-FR-011), quote total (edge case *ASAP estimate jumps*); only then charges using the same
   key with the processor. Replays with the same key return the **original** result (`200` + `Idempotent-Replayed: true`).
4. Outcomes: `201` Order created → clear pending attempt; `402` declined → attempt is terminal, the next
   tap starts a **new** key (a new token is needed anyway); `409` slot full / quote changed / store closed
   → no charge, the same key may be reused after the customer resolves the conflict because no charge exists;
   network error / timeout / app killed → **unknown**.
5. Unknown outcome: on Checkout re-entry or app start, `ShellModel` startup hook calls
   `ICheckoutService.ResolveAttemptAsync(key)` → `GET /checkout/attempts/{key}`:
   `Succeeded` (navigate to OrderConfirmation), `Declined`, `InProgress` (poll every 2 s up to 30 s),
   `NotFound` (never reached the back-office: safe to resubmit with the same key).
6. UI: the `PlaceOrder` MVUX command is disabled while executing (MVUX async commands report
   `CanExecute=false` during execution), and a re-entrancy guard in the model ignores a second invocation.
   The key, not the UI, is the guarantee.

**Rationale**: Idempotency keys are the processor-native and back-office-native way to make retries safe;
persisting the key before tokenization covers the *App closed during payment* edge case.

**Alternatives considered**: Server-generated order IDs requested up front (adds a round-trip and still
needs a key for the create call); UI-only debounce (does not survive connection loss); two-phase
authorize-then-capture without a key (still double-authorizes on retry).

---

## R-03 Live status updates ≤ 30 s (ORDER-FR-007)

**Decision**: **Polling** `GET /orders/{orderId}/status` every **15 s** while OrderStatus is visible and
every **60 s** for the ActiveOrderBanner, with `ETag`/`If-None-Match` (`304` when unchanged); pause when the
app is backgrounded; refresh immediately on resume, on push receipt (R-04), and on pull-to-refresh.
`IOrderService.ObserveOrderAsync(orderId)` returns `IAsyncEnumerable<Order>`; the model exposes it as
`Feed.AsyncEnumerable(...)`, and `FeedView` renders it with a `Refresh` command.
Sources: <https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Walkthrough/PushListFeed.howto.html>
(async enumerable → feed), <https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/FeedView.html#refresh>.
Offline (D-09): the last known `Order` is cached via `IOfflineCache` and shown with "last updated".

**Rationale**: 15 s polling meets the 30 s bound with margin, works identically on all four targets and
behind any proxy, and needs nothing new from the back-office beyond a GET. The `IAsyncEnumerable` seam
allows swapping to a push transport later without touching models.

**Alternatives considered**: Server-Sent Events (good fit, but back-office readiness unknown and mobile
backgrounding kills the connection anyway); WebSocket/SignalR (new dependency, constitution VIII);
push-only (no guarantee when notifications are denied).

---

## R-04 "Ready" push per platform + email/SMS fallback (US-ORDER-07, PD-10)

**Decision**: `INotificationService` platform seam (PD-10, foundation Complexity Tracking):

| Target | Channel | Notes |
|---|---|---|
| Android | FCM (`Xamarin.Firebase.Messaging`), Android 13+ `POST_NOTIFICATIONS` runtime permission | to confirm in I1 spike (binding on net10.0-android) |
| iOS | APNs via `UNUserNotificationCenter` + `aps-environment` entitlement | native .NET for iOS APIs |
| WebAssembly | Web Push (service worker `push-sw.js`, VAPID) where the browser supports it | to confirm in I1 spike (service worker coexistence with the Uno bootstrapper) |
| Desktop | No remote push; while the app runs, the 15–60 s poll raises an in-app notice; the back-office sends email/SMS | fallback per ORDER-FR-017 |

- The back-office sends the push (and the email/SMS fallback) when status becomes `ReadyForPickup`;
  it decides fallback from the device registration (`PUT /orders/push-devices/{deviceId}`) and the
  customer's notification channel preferences (owned by 006, US-ACCT-06). The app never sends email/SMS.
- Payload: `{ orderId, orderNumber, storeName }` only, no personal data.
- Permission pre-prompt (S4): shown on OrderConfirmation after the **first** order; a denial is stored
  with a timestamp in `IKeyValueStorage`; `CheckoutRules`-sibling `NotificationPromptRules.CanAsk(lastDeniedAt, now)`
  enforces "never more than once per 30 days" (unit-tested in Core).
- Tap → app launches → `OrderStatus` for that order (R-05).

**Rationale**: No single cross-platform push channel exists (PD-10); isolating it behind one interface
satisfies constitution II. Email/SMS fallback is a back-office concern per the spec assumptions.

**Alternatives considered**: A third-party push aggregator (new dependency, still needs per-platform
setup); local notifications driven by polling only (fails when the app is not running).

---

## R-05 Guest status link and notification deep links (ORDER-FR-009, US-ORDER-02 S5, US-ORDER-07 S2)

**Decision**: One canonical link `https://app.hearthcrumb.example/order-status?t={statusToken}` where
`statusToken` is an opaque, unguessable back-office token (≥128 bits) scoped to one order, read-only.

- **WebAssembly**: deep-linking is on by default in `unoapp` templates (`WasmShellWebAppBasePath=/`), so
  the path reaches the app; hosting needs a navigation fallback to `index.html`.
  Source: <https://platform.uno/docs/articles/external/uno.wasm.bootstrap/doc/features-deep-linking.html>,
  <https://platform.uno/docs/articles/guides/azure-static-webapps.html#configuring-deep-linking-with-fallback-routes>.
  At startup `OrderLinkHandler` parses the URL and navigates to `OrderStatus` with `OrderLink`.
- **Android / iOS**: App Links / Universal Links for the same HTTPS URL, plus custom scheme
  `hearthcrumb://order-status?t=` delivered through `AppInstance` protocol activation (cold start and
  running). Source: <https://platform.uno/docs/articles/features/protocol-activation.html>.
- **Desktop (Skia)**: protocol activation is "not yet" delivered (same source), so on desktop the email
  link opens in the browser and runs the WebAssembly app: still "on any device without sign-in".
- Notification taps carry `orderId`; the platform service hands it to `OrderLinkHandler`, which navigates to
  `OrderStatus` (Member) or uses the stored guest token.
- Parsing and validation of links lives in `OrderLinkRules` (Core, unit-tested).

**Rationale**: One HTTPS link works in every email client and device; the WASM app is the universal fallback.

**Alternatives considered**: Sign-in-required status (violates ORDER-FR-009); order number + email lookup
form (more friction, enumeration risk).

---

## R-06 Receipt generation, save, print, share (ORDER-FR-013)

**Decision**: The back-office renders the Receipt: `GET /orders/{orderId}/receipt` returns JSON (rendered
on the `Receipt` page) or `application/pdf` (the document). The app does not generate PDFs.

| Action | Android / iOS | Desktop | WebAssembly |
|---|---|---|---|
| Save | `FileSavePicker` with PDF bytes | `FileSavePicker` | browser download |
| Print | not offered (spec: desktop/Web) | open PDF with default viewer via `ILauncherService` | open PDF in new tab (browser print) |
| Share | `DataTransferManager` share sheet with a signed receipt **URI** + text summary | `DataTransferManager` where supported, else copy link | `DataTransferManager` (Web Share) |

- Uno's `DataTransferManager` shares **Text and Uri** on Android, iOS, macOS and WASM but **not File**,
  and `IsSupported()` must be checked. So sharing uses a short-lived signed receipt URL
  (`receiptUrl` in the Receipt payload). Source:
  <https://platform.uno/docs/articles/features/windows-applicationmodel-datatransfer.html#sharing-content>.
- `FileSavePicker` behavior per target: **to confirm in I1 spike** (assumed browser download on WASM).
- All three actions go through the foundation `IShareService` seam (Foundation change request FCR-03).

**Rationale**: Server rendering keeps tax/legal receipt formatting in one place and identical on every target.

**Alternatives considered**: Client-side PDF library (new dependency, per-platform font issues); sharing
a file attachment (unsupported by `DataTransferManager` on Uno targets today).

---

## R-07 Calendar entry for scheduled pickup (US-ORDER-03 S4)

**Decision**: The back-office serves `GET /orders/{orderId}/calendar.ics` (RFC 5545 `VEVENT`, slot
start/end, store address, order number). "Add to calendar" opens it through `ILauncherService`
(`Launcher.LaunchUriAsync`), and the OS hands `.ics` to the calendar app. Uno documents
`LaunchUriAsync` for iOS, Android, WASM and macOS. Source:
<https://platform.uno/docs/articles/features/windows-system.html#launchuriasync>. Windows/Linux desktop
behavior: **to confirm in I1 spike**. Fallback: save the `.ics` via `IShareService.SaveAsync`.

**Rationale**: No calendar permission, no platform calendar APIs, one code path.

**Alternatives considered**: Native EventKit / CalendarContract (permissions + two platform seams for a P2
convenience); Google Calendar web URL (excludes Apple/Outlook users).

---

## R-08 Order history pagination (ORDER-FR-012, US-ORDER-04 S4)

**Decision**: Cursor pagination: `GET /orders?cursor={c}&limit=20` returns `{ items, nextCursor }`
newest first. The `OrdersModel` exposes
`IListFeed<OrderSummary> Orders => ListFeed.AsyncPaginatedByCursor<string?, OrderSummary>(firstPage: null, GetPage)`;
bound to a `ListView`, incremental loading (`ISupportIncrementalLoading`) triggers the next page on scroll.
Sources: <https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Reactive/listfeed.html#paginatedasync>,
<https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Pagination.html#keyset-pagination-with-a-cursor>.
Offline (D-09, NFR-REL-01): the first page is cached via `IOfflineCache` and shown with "last updated".

**Rationale**: Cursor (keyset) pagination is stable when new orders arrive while scrolling; the MVUX
operator is the paved road (constitution VIII).

**Alternatives considered**: Offset paging (duplicates/skips when an order is placed mid-scroll);
load-all (violates NFR-PERF-02 for heavy users).

---

## R-09 Pickup slots, scheduling and capacity (ORDER-FR-010/011, D-04)

**Decision**: The back-office is the authority for capacity: `GET /stores/{storeId}/pickup-slots?date=`
returns every 15-minute slot for that date with `capacity` and `remaining`. The client computes
**selectability** with `PickupSlotRules` (Core) from store hours incl. Special Hours (store data owned by
003), the 7-day horizon from `IClock`, slot remaining > 0, lead time for ASAP, and every Cart Line's
`AvailableFrom` time (002 availability via the Cart revalidation result, 004). Full slots are returned
with `IsSelectable=false` and a reason (`Full`, `BeforeItemAvailable`, `Past`) so they are shown, not hidden
(US-ORDER-03 S2). Capacity is re-checked at submit (R-02 step 3).

**Rationale**: Pure rules are exhaustively testable without UI (foundation testing strategy) and the same
code powers mocks and the live client.

**Alternatives considered**: Server-only selectability (no offline explanation, harder to unit-test reasons).

---

## R-10 Reorder into the Cart (ORDER-FR-015)

**Decision**: `POST /orders/{orderId}/reorder` with the current Pickup Store returns a `ReorderPlan`
(`availableLines`, `unavailableLines` with reason). The app writes `availableLines` into the Cart through
`ICartService` (owned by 004) using **Replace** or **Add** chosen by the customer (S3). The order's
original store vs the current Pickup Store is compared client-side (S4) before calling.

**Rationale**: Availability is per store (D-05); the back-office knows current prices; the Cart stays
owned by 004.

**Alternatives considered**: Client-side reconstruction from the order snapshot (stale prices, duplicates
002/004 logic).

---

## R-11 Delivery (US-ORDER-08, gated by PD-08)

**Decision**: Model only the contract shape now: `POST /checkout/delivery-quote` (address → eligible, zone,
fee, window) and `FulfillmentMethod.Delivery`. All delivery tasks are gated by PD-08 (partner decision)
and scheduled no earlier than I10. Address entry uses plain text fields (no geocoding dependency) until
the partner decision names a zone/geocoding provider.

**Rationale**: YAGNI (constitution VIII) while keeping the contract forward-compatible.

**Alternatives considered**: Building a zone map now (no logistics partner exists).

---

## Uno Platform docs consulted

1. <https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Reactive/listfeed.html#paginatedasync>
2. <https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Advanced/Pagination.html>
3. <https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/Walkthrough/PushListFeed.howto.html>
4. <https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Mvux/FeedView.html#refresh>
5. <https://platform.uno/docs/articles/controls/WebView.html>
6. <https://platform.uno/docs/articles/external/uno.wasm.bootstrap/doc/features-deep-linking.html>
7. <https://platform.uno/docs/articles/guides/azure-static-webapps.html>
8. <https://platform.uno/docs/articles/features/protocol-activation.html>
9. <https://platform.uno/docs/articles/features/windows-applicationmodel-datatransfer.html>
10. <https://platform.uno/docs/articles/features/windows-system.html#launchuriasync>

## I1 spike checklist (to confirm in I1 spike)

- [ ] WebView2 `WebMessageReceived` from the hosted card page on Android, iOS, Desktop (Win/macOS/Linux), WASM iframe
- [ ] Google Pay API binding on net10.0-android; PassKit Apple Pay on net10.0-ios with Stripe token exchange
- [ ] FCM binding on net10.0-android; Web Push service worker alongside the Uno WASM bootstrapper
- [ ] `FileSavePicker` and `Launcher.LaunchUriAsync` (`.ics`, PDF) on Windows/Linux desktop and WASM

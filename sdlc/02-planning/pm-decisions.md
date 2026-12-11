# PM Decision Log

**Owner**: Product Manager · **Date**: 2026-12-07

These are product and delivery decisions. Requirements decisions (`D-NN`) remain in
[Layer 1](../01-requirements/decisions.md). The PM plans on the assumption that every
"Proposed default" D-decision holds. If one is overturned, the affected rows in the
[backlog](backlog.md) are re-planned.

| ID | Decision | Rationale | Impacts |
|---|---|---|---|
| PD-01 | **Accept the BA release slicing with one change**: move US-MENU-07 (favorite toggle) from R3 to R2 so it ships with US-ACCT-05 (Favorites list), per the BA's recommendation. | A favorites list you can't add to has no value | Backlog, F-12 |
| PD-02 | **Split US-ORDER-01 into two work items**: WI-ORDER-01a (guest + card) in I1, WI-ORDER-01b (Apple Pay / Google Pay) in I3. The story is "done" only when both ship, before R1. | Wallets need platform-specific integration. Card checkout proves the end-to-end loop first | Backlog, 005 tasks |
| PD-03 | **Information architecture**: 4 top-level sections (Home, Menu, Orders, Account). Pickup Store and Cart are global header actions. One responsive shell: TabBar on compact, NavigationView on expanded. | Matches the 3–5 tab guideline on mobile and the sidebar convention on desktop, from one codebase (constitution II) | Feature map, Layer 3 |
| PD-04 | **Iteration 0 builds the shared [foundation](foundation/plan.md) before any feature work**. All six feature plans depend on it. | Avoids six features each inventing their own shell, services, and conventions | All tasks |
| PD-05 | **Mock-first data**: every feature is built and tested against in-app mock services that implement the back-office contracts (`specs/*/contracts/*-api.yaml`). Live API integration is a parallel track, switched by configuration. | The back-office API isn't ready yet. Deterministic mocks enable agent-driven UI verification on every platform, including WebAssembly | Foundation, Layer 5 |
| PD-06 | **Per-iteration platform check**: Desktop (Skia), WebAssembly, and Android every iteration. iOS, Windows, and Linux at each release-hardening iteration. | Satisfies constitution II ("one mobile, one desktop, Web") every iteration, with full coverage before release | Release plan, Layer 5 |
| PD-07 | **2-week iterations with a human demo gate at the end of each.** Agents implement and verify. Humans accept. | Agents speed delivery up. The gate keeps judgment with people | Release plan |
| PD-08 | **US-ORDER-08 (delivery) is gated**: not scheduled until a delivery-partner decision is made (see the 005 spec assumption). Placeholder iteration I10. | No logistics capability exists yet | Backlog |
| PD-09 | **Spike before US-STORE-05 (map)**: Uno's built-in `MapControl` supports Android and iOS only, so map rendering on desktop and Web needs a cross-platform approach. Time-boxed 2-day spike in I5; story in I7. | De-risks a platform gap before committing (constitution II) | 003 research, backlog |
| PD-10 | **Push notifications (US-ORDER-07) accepted as platform-specific code** behind `INotificationService` (APNs, FCM, Windows, Web Push), with email/SMS fallback. Logged in the foundation plan's Complexity Tracking. | No single cross-platform push channel exists | Foundation, 005 |
| PD-11 | **Release hardening iterations** (I4, I8, I11) add no new stories. They cover the full platform matrix, the accessibility audit, performance, and store submission. | Quality gates need dedicated capacity | Release plan |
| PD-12 | **Scheduled-pickup entry points ship behind a `ScheduledPickup` feature flag, off until US-ORDER-03 (I5).** In R1, US-HOME-02 scenario 4 (closed store) and US-MENU-04 scenario 3 (Available From item) show the next opening or available-from time with an explanation instead of a schedule offer. Full acceptance of those two scenarios moves to R2/I5. | Found in the [integration review](integration-review.md). Pulling US-ORDER-03 (size L) into R1 would put the R1 date at risk | 001, 002, 005 tasks; release plan |
| PD-13 | **Analytics consent defaults to on (opt-out), with the toggle always visible (US-ACCT-06), for the US-only launch (D-11). Legal must confirm before R1**, alongside D-13. Marketing consent stays off by default per the spec. | The spec doesn't set an analytics default. US privacy law generally allows opt-out for first-party analytics. Must be revisited before any non-US launch | 006, foundation `IAnalyticsConsent` |
| PD-14 | **A back-office dev endpoint for Carts is needed by I2** to verify cross-device sync for real (US-CART-03 scenario 2). Until then, Mock mode simulates a remote change (`SimulateRemoteCartChange`), and the true two-device check is tracked as pending. | Mock data lives in each app process, so two running apps can't share it | 004 quickstart, risk register |

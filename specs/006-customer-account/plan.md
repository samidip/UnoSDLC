# Implementation Plan: Customer Account

**Branch**: `006-customer-account` | **Area**: ACCT | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)
**Input**: [spec.md](spec.md), [foundation plan](../../sdlc/02-planning/foundation/plan.md) (binding),
[feature map](../../sdlc/02-planning/feature-map.md), [backlog](../../sdlc/02-planning/backlog.md),
[constitution](../../.specify/memory/constitution.md)
**Artifacts**: [research.md](research.md) · [data-model.md](data-model.md) · [contracts/account-api.yaml](contracts/account-api.yaml) · [contracts/ui-contract.md](contracts/ui-contract.md) · [quickstart.md](quickstart.md) · [tasks.md](tasks.md)

## Summary

Optional Member accounts for Hearth & Crumb (D-02): sign-up and sign-in with email + password, Apple,
or Google (D-08); a 90-day session in secure storage; password reset; in-app export and deletion
(NFR-COMP-01, D-13); profile and preferences that drive Menu filters and the default Pickup Store;
Favorites; notification and analytics consent; saved processor-token cards; and Loyalty (D-10, R3).

**Technical approach** (see [research.md](research.md)): Uno.Extensions.Authentication with two
named providers. `"Password"` is an `AddCustom` backed by `IIdentityService` (Mock/Api). `"Social"` is an
`AddOidc` against the identity service with `idp_hint=apple|google`, which uses Uno's
WebAuthenticationBroker on Android/iOS/WASM and the loopback broker on Desktop. Tokens live only in the
auth token cache over `IKeyValueStorage`. Session restore follows the documented "User login requested"
flow in `ShellModel`. Member-only routes go through `MemberGuard` + `SignIn` as a `ResultDataViewMap`
returning `Member`. Changes propagate with foundation `EntityMessage<T>` (sign-in drives 004's Cart merge).
Business rules live in `src/HearthCrumb/Core/Rules` with exhaustive NUnit tests.

## Story → feature → iteration (from the backlog)

| Story | Title | Feature | WI | Release | Iter | Priority |
|---|---|---|---|---|---|---|
| US-ACCT-01 | Create an account | F-10 Sign-in & Identity | WI-ACCT-01 | R1 | I3 | P1 |
| US-ACCT-02 | Sign in, stay signed in, sign out, reset | F-10 | WI-ACCT-02 | R1 | I3 | P1 |
| US-ACCT-03 | Delete account & export data | F-11 Account & Settings | WI-ACCT-03 | R1 | I3 | P1 (**must ship with US-ACCT-01**, NFR-COMP-01) |
| US-ACCT-04 | Profile & preferences | F-11 | WI-ACCT-04 | R2 | I6 | P2 |
| US-ACCT-05 | See my favorites | F-12 Favorites (list only; toggle is 002 US-MENU-07) | WI-ACCT-05 | R2 | I6 | P2 |
| US-ACCT-06 | Notifications & privacy | F-11 | WI-ACCT-06 | R2 | I7 | P2 |
| US-ACCT-07 | Save payment methods | F-11 | WI-ACCT-07 | R2 | I7 | P2 |
| US-ACCT-08 | Loyalty rewards | F-13 Rewards | WI-ACCT-08 | R3 | I9 | P3 |

## Technical Context (feature deltas only; everything else per the foundation plan)

**Language/Version**: unchanged (C# 14 / .NET 10, Uno Platform 7.x).
**Primary Dependencies**: adds UnoFeature `AuthenticationOidc` (**FCR-1**; one-line justification: the
documented way to get Apple/Google via WebAuthenticationBroker on all four targets without platform code).
Uses `Authentication`, `Storage`, `Navigation`, `MVUX`, `Toolkit` (`InputExtensions`, `ResponsiveView`,
`CardContentControl`, `ChipGroup`) already in the foundation.
**Storage**: tokens in the auth token cache over `IKeyValueStorage` (KeyStore/Keychain; WASM `SessionStorage`;
Desktop needs **FCR-4**). Device-level Preferences (Guest) in `IKeyValueStorage`. Profile and Favorites are cached
in `IOfflineCache` and cleared on sign-out (ACCT-FR-008).
**Testing**: Core rule fixtures in `tests/HearthCrumb.Core.Tests/Account/`, mock service fixtures in
`tests/HearthCrumb.Data.Tests/Account/`, UI tests in `tests/HearthCrumb.UITests/Account/US_ACCT_0N Tests.cs`
(34 scenario tests), plus Uno App MCP verification per story.
**Target Platform**: unchanged. Platform files touched: `Platforms/Android` (broker callback activity),
`Platforms/iOS` (Keychain entitlement, URL scheme), `Platforms/WebAssembly` (same-origin redirect page).
**Performance Goals**: SC-ACCT-003: email sign-up < 60 s and social < 20 s for 90% of customers; sign-in
navigation back ≤ 300 ms after token receipt (NFR-PERF-02).
**Constraints**: NFR-SEC-01/02/04, NFR-COMP-01, NFR-OBS-03; ACCT-FR-007 (no email enumeration); points
credited ≤ 5 min after Picked Up.
**Scale/Scope**: 10 routes (3 R1 auth + Account + PrivacyData in R1; 4 in R2; Rewards in R3), 4 owned
services + `IIdentityService`, 9 rule classes, 9 owned entities.

## Constitution Check

*GATE: passed before Phase 0 research; re-checked after Phase 1 design.*

| Principle | Feature-specific evidence | Status |
|---|---|---|
| I. Spec Before Code | Every task, rule (`// ACCT-FR-xxx`), route, telemetry event, and test name traces to US-ACCT-01..08 / ACCT-FR-001..015 / SC-ACCT-001..005 | ✅ PASS |
| II. One Codebase | One Uno project. Social sign-in uses Uno's broker abstraction on every target. Platform specifics are limited to head config (Android activity, iOS entitlement) and the Desktop secure-store seam (FCR-4), all in Complexity Tracking | ✅ PASS |
| III. Design System | Auth card = Toolkit `CardContentControl`; Account master-detail = `ResponsiveView`; dietary chips = `ChipGroup`; strength meter / tier progress = themed `ProgressBar` + text; no hex/font sizes | ✅ PASS |
| IV. Grounded, Verified | 10 Uno doc pages cited in research.md. Each story phase ends with an Uno App MCP task on Desktop, WASM, Android with compact + expanded screenshots | ✅ PASS |
| V. Scenarios → Tests | 34 Given/When/Then scenarios → 34 UI tests `US_ACCT_0N_S<n>_*`. Every rule class has a fixture written before code. AutomationId list in ui-contract.md | ✅ PASS |
| VI. Accessible | Password strength, availability, Default/Expired, and tier progress are shown as text, never color alone. Keyboard Enter flow + autofill (US-ACCT-02 S6). 44×44 targets. 200% text verified in Polish | ✅ PASS |
| VII. Observable & Privacy | `acct_*` events mapped to SC-ACCT-001..005. Consent wired into foundation `ITelemetry` via `IAnalyticsConsent` (FCR-3). No PII or card data in events. Secure-storage self-check | ✅ PASS |
| VIII. Simplicity | Uno Authentication + Navigation results instead of a custom auth stack. Email links resolved on hosted pages (no deep links in R1). Reuses `EntityMessage<T>`. One new UnoFeature, justified | ✅ PASS |

## Project Structure

### Documentation (this feature)

```text
specs/006-customer-account/
├── spec.md · plan.md · research.md · data-model.md · quickstart.md · tasks.md
└── contracts/
    ├── account-api.yaml        # OpenAPI 3.1 fragment: /auth/*, /account/*, /favorites/*, /loyalty/*
    └── ui-contract.md          # routes, states, AutomationIds, telemetry
```

### Source Code (files added inside foundation folders only)

```text
src/HearthCrumb/Core/
├── Models/        Member.cs, CustomerAccount.cs (AccountStatus, AuthIdentity, AuthProvider), Profile.cs,
│                  Preferences.cs (ChannelSet), Favorite.cs (FavoriteEntry, FavoriteState), Loyalty.cs
│                  (LoyaltyAccount, LoyaltyTransaction, Reward, AppliedReward), SavedPaymentMethod.cs,
│                  DataRequest.cs, AuthRequests.cs, AccountIds.cs
├── Rules/         PasswordRules.cs, SignUpRules.cs, SignInThrottleRules.cs, SessionRules.cs, ProfileRules.cs,
│                  FavoriteRules.cs, PaymentMethodRules.cs, DataRetentionRules.cs, LoyaltyRules.cs
├── Services/      IAuthService.cs, IIdentityService.cs (FCR-2), IAccountService.cs, IFavoritesService.cs,
│                  ILoyaltyService.cs
└── Telemetry/     TelemetryEvents.cs (+ acct_* constants), IAnalyticsConsent.cs (FCR-3)
src/HearthCrumb/Data/
├── Mock/          MockIdentityService.cs, MockAccountService.cs, MockFavoritesService.cs, MockLoyaltyService.cs,
│                  MockAccountStore.cs, MockOutbox.cs, MockAccountControl.cs (IAccountMockControl, FCR-5)
│   └── Seed/      members.json
├── Api/           ApiIdentityService.cs, ApiAccountService.cs, ApiFavoritesService.cs, ApiLoyaltyService.cs,
│                  openapi.yaml (+ 006 paths)
└── ServiceCollectionExtensions.cs (+ account registrations)
src/HearthCrumb/
├── Infrastructure/Authentication/   AuthService.cs, AuthenticationSetup.cs, MemberGuard.cs (FCR-6 folder)
├── Infrastructure/Telemetry/        AnalyticsConsentStore.cs
├── Infrastructure/Platform/         IWebSessionPersistence.cs (+ WASM impl), SecureKeyValueStorage (FCR-4, foundation-owned)
├── Presentation/Account/            AccountRoutes.cs, AccountPage/Model, SignInPage/Model, SignUpPage/Model,
│                                    ResetPasswordPage/Model, PrivacyDataPage/Model, ProfilePage/Model,
│                                    SettingsPage/Model, PaymentMethodsPage/Model, FavoritesPage/Model,
│                                    RewardsPage/Model, EmailVerificationBanner.xaml
├── Presentation/Shell/ShellModel.cs (session restore call)
├── Presentation/Dev/DevPanelPage.xaml (+ Account section, FCR-5)
├── Platforms/Android/WebAuthenticationBrokerCallbackActivity.cs · Platforms/iOS/Entitlements.plist, Info.plist
│   · Platforms/WebAssembly/wwwroot/authentication-callback.html
├── Strings/en/Resources.resw (+ Account x:Uid strings)
└── appsettings.json (+ Auth section, BrowserCacheLocation)
tests/
├── HearthCrumb.Core.Tests/Account/  PasswordRulesTests.cs, SignUpRulesTests.cs, SignInThrottleRulesTests.cs,
│                                    SessionRulesTests.cs, ProfileRulesTests.cs, FavoriteRulesTests.cs,
│                                    PaymentMethodRulesTests.cs, DataRetentionRulesTests.cs, LoyaltyRulesTests.cs,
│                                    PreferencesDefaultsTests.cs
├── HearthCrumb.Data.Tests/Account/  Mock*ServiceTests.cs (per service/story), AccountApiContractTests.cs
└── HearthCrumb.UITests/Account/     US_ACCT_01Tests.cs … US_ACCT_08Tests.cs
```

**Structure decision**: Follows the foundation's three-project layout. Rules are in Core (no Uno). Mock/Api
services are in Data. `AuthService` sits in the app project because it wraps Uno's `IAuthenticationService`,
which Core cannot reference.

## Cross-spec dependencies

| Spec | We need from them | They need from us |
|---|---|---|
| 001 Home | nothing | `ILoyaltyService.GetSummaryAsync`, `EntityMessage<Member>` for greeting (US-HOME-05, I9) |
| 002 Menu | `MenuItem`, `DietaryTag`, `IMenuService`, `IAvailabilityService`, `ItemDetail` route | `IFavoritesService.ToggleAsync` (US-MENU-07, I6), `Profile.DietaryPreferences` + `EntityMessage<Profile>` (US-MENU-06), `MemberGuard` for the heart |
| 003 Stores | `StoreId`, `StorePicker` result route, `IPickupStoreService` | `Member.PreferredStoreId` on `EntityMessage<Member>(Created)`: set Pickup Store if none on device (US-ACCT-04 S4) |
| 004 Cart | `ICartService.AddLineAsync` (Favorites "Add") | Awaited `ICartService.MergeOnSignInAsync()` / `OnSignedOutAsync()` called by `IAuthService` **before** publishing `EntityMessage<Member>` (US-CART-03, IC-02) |
| 005 Order | `CustomerContact` + guest order link token → `SignUpPrefill`; `OrderStatus`, `EntityMessage<Order>`; `IOrderService` active-order query; `IPaymentService` tokenize sheet; `order_save_details_shown`, `is_member` on `order_submit_succeeded` | `SignUp` route with `SignUpPrefill` (ORDER-FR-014); saved cards + `GetCheckoutPaymentDefaultAsync` (US-ACCT-07); `ILoyaltyService.ApplyRewardAsync` (US-ACCT-08 S3); Preferences channels (US-ORDER-07); `MemberGuard` for session-expired re-auth mid-checkout |

## Foundation change requests

Raised against [foundation/plan.md](../../sdlc/02-planning/foundation/plan.md). 006 does not edit foundation
files until the PM accepts them. Task references are in tasks.md Phase 1.

| ID | Change | Why | Impact |
|---|---|---|---|
| FCR-1 | Add `AuthenticationOidc` to `UnoFeatures` (F002) | Apple/Google via `AddOidc` + WebAuthenticationBroker / Desktop loopback broker (research R-01) | csproj only |
| FCR-2 | Add `IIdentityService` (owner 006) to the Services table, with `MockIdentityService` / `ApiIdentityService` | The Uno custom provider needs a credential backend separate from the app-facing `IAuthService` | Core/Services |
| FCR-3 | Add `IAnalyticsConsent` to `Core/Telemetry`. `LoggingTelemetry` (F031) reads it and drops non-essential events when not granted | NFR-OBS-03, US-ACCT-06 S2; the foundation said "consent-aware" without naming the source | F011, F031 |
| FCR-4 | Desktop secure `IKeyValueStorage` seam (`Infrastructure/Platform/SecureKeyValueStorage`: DPAPI / macOS Keychain / libsecret) registered on `net10.0-desktop`. Also correct the foundation Storage line: Uno docs state Skia Desktop's default is an **unencrypted** `ApplicationData` file, and WASM defaults to `localStorage` | NFR-SEC-02, SC-ACCT-005 (research R-02) | Platform seams table; Complexity Tracking |
| FCR-5 | Add `IAccountMockControl` (VerifyEmail, OpenResetLink, CompleteDataRequests, ExpireSession, CreditPoints, SetLoyaltyLastActivity, Outbox) and a DevPanel "Account" section `DevPanel.Account.<Action>` | Deterministic reproduction of US-ACCT-01..08 scenarios by the Uno App MCP | F014, F034 |
| FCR-6 | Allow `src/HearthCrumb/Infrastructure/Authentication/` folder | Home for `AuthService` (wraps Uno `IAuthenticationService`), `AuthenticationSetup`, `MemberGuard` | Project Structure |
| FCR-7 | `appsettings.json`: `KeyValueStorageConfiguration:BrowserCacheLocation = SessionStorage` | Tokens are not kept on shared computers unless "Keep me signed in" is chosen (spec edge case) | F020 |

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| Two auth providers (`Password` custom + `Social` OIDC) | In-app sign-up UX (consent, strength, throttle) plus Apple/Google on 4 targets | OIDC-only moves sign-up UX to hosted pages and needs a fake IdP for Mock mode |
| Sign in with Apple / Google per platform: Android callback activity + custom scheme; iOS URL scheme + Keychain entitlement; WASM same-origin callback page; Desktop loopback (Uno-provided) | Required by Uno's WebAuthenticationBroker on each head (U4, U5) | No single redirect mechanism works everywhere. Native Apple SDK on iOS is held in reserve pending the I3 spike (App Store 4.8) |
| Desktop secure storage seam (FCR-4) | Uno's Skia Desktop default key-value store is unencrypted (NFR-SEC-02) | Leaving tokens in a plain file violates SC-ACCT-005 |
| `IWebSessionPersistence` (WASM only) | "Keep me signed in" opt-in on Web while the default store is SessionStorage | A host-wide LocalStorage default would keep tokens on shared computers |
| WASM autofill fallback (hosted sign-in link) if the I3 spike shows Skia-rendered inputs are invisible to password managers | US-ACCT-02 S6 | Dropping autofill fails the scenario |

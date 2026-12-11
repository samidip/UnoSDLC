# Research: Customer Account (006, ACCT)

**Date**: 2026-12-07 · **Plan**: [plan.md](plan.md) · **Spec**: [spec.md](spec.md)
**Grounding**: Uno Platform docs MCP (8 searches, pages fetched where noted). Claims about Apple,
Google, browsers, or OS password managers that the Uno docs do not cover are marked
**to confirm in I3 spike** (a 2-day spike at the start of I3, before WI-ACCT-01).

Uno docs consulted:

| # | Page | Used for |
|---|---|---|
| U1 | [Authentication overview](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Authentication/AuthenticationOverview.html) (fetched) | `IAuthenticationService`, multiple named providers, Custom/Oidc/Web providers, "User login requested" workflow, HTTP handlers |
| U2 | [How-To: Get Started with Authentication](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Authentication/HowTo-Authentication.html) (fetched) | `AddCustom` Login/Refresh/Logout callbacks, `RefreshAsync` at Shell start, Keychain entitlement tip |
| U3 | [How-To: OIDC Authentication](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Authentication/HowTo-OidcAuthentication.html#skia-desktop-windows-macos-linux) | `AddOidc`, `AuthenticationOidc` UnoFeature, Skia Desktop loopback broker, scopes |
| U4 | [Web Authentication Broker](https://platform.uno/docs/articles/features/web-authentication-broker.html#usage-on-android) | Android callback activity + custom scheme, iOS/WASM behavior |
| U5 | [OpenID Connect guide – limitations](https://platform.uno/docs/articles/guides/open-id-connect.html#limitations) | WASM redirect must be same origin |
| U6 | [Storage overview – key-value storage](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Storage/StorageOverview.html#key-value-storage) (fetched) | Default `IKeyValueStorage` per platform; WASM `BrowserCacheLocation` |
| U7 | [Upgrading Extensions – Storage](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/UpdatingExtensions.html#storage) | Uno 7 Android/iOS Skia heads use KeyStore/Keychain; `IsEncrypted` |
| U8 | [Navigation qualifiers](https://platform.uno/docs/articles/external/uno.extensions/doc/Reference/Navigation/Qualifiers.html) and [Clear back stack](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Navigation/Walkthrough/AdvancedPageNavigation.html#clear-back-stack-when-navigating) | `-/` clears back stack after sign-out and deletion |
| U9 | [Toolkit InputExtensions how-to](https://platform.uno/docs/articles/external/uno.toolkit.ui/doc/helpers/walkthroughs/input-extensions.howto.html#example-complete-login-form-with-inputextensions) | `AutoFocusNext`, `ReturnType`, Enter submits on password field |
| U10 | [Cookies how-to](https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Walkthrough/Cookies.howto.html) | `UseAuthentication(..., configureAuthorization:)`; we use the default Bearer `HeaderHandler` |

---

## R-01 Authentication provider: email + password, Apple, Google on all targets

**Decision**: Register **two named providers** with `host.UseAuthentication(...)` (U1: "multiple
providers … the user selects which registered provider … by supplying the `provider` argument"):

1. **`"Password"`: `AddCustom<IIdentityService>`**. The Login callback receives the credentials
   dictionary (`email`, `password`, or a `signUp` payload) and calls `IIdentityService`
   (`MockIdentityService` / `ApiIdentityService` → `POST /auth/signin`, `/auth/signup`). It returns
   `AccessToken`, `RefreshToken`, `MemberId`. The Refresh callback calls `POST /auth/refresh`, and
   Logout calls `POST /auth/signout` (U2).
2. **`"Social"`**: in `DataMode=Api`, **`AddOidc`** against the identity service's OIDC endpoint, passing
   `idp_hint=apple|google` as an extra authorize parameter. The identity service federates to Apple
   and Google and returns the Hearth & Crumb tokens. In `DataMode=Mock` it is a second
   `AddCustom` named `"Social"` that returns a seeded Apple/Google identity with no browser.

Core never references Uno. `IAuthService` (Core) is implemented by `AuthService` in
`src/HearthCrumb/Infrastructure/Authentication/`, which wraps `IAuthenticationService` and
publishes `EntityMessage<Member>`.

**Rationale**:
- The spec needs an in-app sign-up form (strength meter, separate consent boxes, duplicate-email
  message, throttle message: US-ACCT-01 S1/S4/S5, US-ACCT-02 S4). A hosted OIDC login page would
  move that UX to the identity service and make it hard to test with `IMockControl`.
- Apple/Google via the OIDC provider reuses Uno's per-platform broker: `WebAuthenticationBroker` on
  Android/iOS/WASM (U4), and on Skia Desktop `AddOidc()` registers `DesktopWebAuthenticationBrokerProvider`
  (system browser + loopback listener) (U3). We write no per-platform OAuth code.
- The spec assumption "identity management is provided by an identity service" holds: the app
  only exchanges credentials for tokens.

**Alternatives considered**:
- *OIDC only (hosted login for email + password too)*: rejected. Password managers work well, but the
  sign-up rules, consent, and throttle UX move out of the app, and Mock mode would need a fake IdP.
- *`AddWeb` (WebAuthenticationProvider)*: rejected. Same hosted-page drawbacks, and no PKCE/OIDC refresh
  handling out of the box.
- *Native SDKs (ASAuthorizationController, Google Credential Manager) per platform*: rejected for R1.
  Four implementations behind a seam. **To confirm in I3 spike**: whether App Store review accepts
  web-based Sign in with Apple inside the iOS app (guideline 4.8). If it doesn't, add an iOS-only
  `IAppleSignIn` seam under `Infrastructure/Platform/` that posts the Apple identity token to
  `POST /auth/signin/apple`. The contract already includes that endpoint.

## R-02 Token storage per platform

**Decision**: Tokens live only in the authentication token cache, which writes through the default
`IKeyValueStorage` (U6). Per platform:

| Platform | Default store (U6) | Action |
|---|---|---|
| Android | KeyStore | none (Uno 7 uses KeyStore for Skia heads too, U7) |
| iOS | Keychain | Add the `keychain-access-groups` entitlement to `Platforms/iOS/Entitlements.plist` (U2 tip) |
| WebAssembly | browser storage, `localStorage` by default | Set `KeyValueStorageConfiguration:BrowserCacheLocation` = `SessionStorage` (cleared when the tab closes). This implements the "Keep me signed in is opt-in on Web" edge case. When the Member opts in, `AuthService` persists only the refresh token through `IWebSessionPersistence` (localStorage) |
| Desktop (Skia) | **`ApplicationData` settings, unencrypted file** (U6) | Does **not** meet NFR-SEC-02. Raise **FCR-1**: a foundation `SecureKeyValueStorage` seam for Desktop (Windows DPAPI/Credential Locker, macOS Keychain, Linux libsecret), registered as the default `IKeyValueStorage` on `net10.0-desktop`. The library choice is **to confirm in I3 spike** |

No profile data, password, or card data is ever written to key-value storage. A startup check
reads `IKeyValueStorage.IsEncrypted` (reported truthfully since Extensions 7.4, U7). If it is
`false` on any target other than WASM, the check emits `acct_secure_storage_unavailable` and
`SC-ACCT-005` alerts.

**Alternatives**: SQLite + own encryption (rejected: key management problem); memory-only tokens
(rejected: breaks ACCT-FR-006's 90-day sign-in).

## R-03 Session restore at Shell startup

**Decision**: Follow U1 "User login requested": `ShellModel` (foundation F021) calls
`IAuthService.RestoreSessionAsync()` → `IAuthenticationService.RefreshAsync()`. True means publish
`EntityMessage<Member>(Created)`. False means stay Guest. Either way, navigate to `Main` (the app never forces login, D-02).
`SessionRules.IsExpired(lastActivity, now)` (90 days, ACCT-FR-006) runs first. An expired session
is logged out locally without a network call. `LastActivity` is updated on each app resume and
authenticated request. The server's sliding refresh-token lifetime (90 days) is authoritative.

**Alternatives**: forcing login on launch (rejected: D-02 guest checkout).

## R-04 Navigation guards for Member-only routes

**Decision**: Uno Navigation has no declarative route guard. U1 describes the pattern: when a user
navigates to a protected part, navigate to the login page and return afterwards. Implementation:
- `SignIn` is registered as `ResultDataViewMap<SignInPage, SignInModel, SignInRequest, Member>`.
  `MemberGuard.EnsureMemberAsync(INavigator)` calls
  `NavigateRouteForResultAsync<Member>("SignIn")` when the session is Guest. On success the caller
  proceeds. `SignInModel` returns with `NavigateBackWithResultAsync(member)`, so the customer "reaches
  where they started" (US-ACCT-02 S1).
- Member-only routes (`PrivacyData`, `Profile`, `PaymentMethods`, `Favorites`, `Rewards`) call the guard
  from the `Account` hub commands. `Settings` is Guest-accessible (US-ACCT-06 S3).
- Sign-out, deletion, and `IAuthenticationService.LoggedOut` (refresh failure) navigate with the `-/`
  qualifier to `-/Main/Account` to clear the back stack (U8), so Back can never reveal Member data.

**Alternatives**: hiding tabs per auth state (rejected: Account must be reachable by Guests);
`DependsOn` route chains (rejected: they model the back stack, not authorization).

## R-05 Email verification and password-reset links

**Decision**: Links in emails open **identity-service-hosted web pages** that complete verification
or the reset (single-use token, 1-hour expiry, ACCT-FR-005), then show "Return to the app". The app
re-reads `Member.IsEmailVerified` on resume and on `Account` hub refresh. **No deep links in R1.**

**Rationale**: works identically on all four targets with zero platform code (constitution II and VIII). App
links/universal links need per-platform manifests, associated-domain entitlements, and WASM routing
for a flow that happens once per account. In Mock mode, links go to `MockOutbox`. The DevPanel
`DevPanel.Account.VerifyEmail` and `DevPanel.Account.OpenResetLink` actions complete them.

**Alternatives**: Android App Links + iOS Universal Links + desktop protocol handler (deferred:
revisit if Layer 7 telemetry shows verification drop-off).

## R-06 Password managers, autofill, and keyboard flow (US-ACCT-02 S6)

**Decision**: Use Toolkit `InputExtensions` (U9): `AutoFocusNext="True"` with `ReturnType="Next"` on email,
`ReturnType="Go"` on password, and Enter on password invokes `SignIn`. Set `InputScope="EmailSmtpAddress"`.
Name the fields consistently (`SignIn.Email`, `SignIn.Password`).
**To confirm in I3 spike**: (a) whether Uno's WASM Skia renderer exposes `TextBox`/`PasswordBox`
to the browser as HTML `<input autocomplete="username|current-password">` elements so browser password
managers detect them, and (b) desktop OS password manager behavior (1Password/Bitwarden use
accessibility APIs). Fallback if (a) fails: accept browser autofill only through OIDC hosted pages
for WASM ("Sign in with browser" link). This is logged in Complexity Tracking.

## R-07 Data export delivery (US-ACCT-03 S1)

**Decision**: `POST /account/data-requests {type: export}` creates a `DataRequest(Requested)`. The
back-office builds a **JSON** file (profile, preferences, favorites, loyalty, orders) within
72 hours, sets `Ready` with a signed `downloadUrl` valid for 7 days, and emails the Member.
`PrivacyData` shows the request status, and "Download" opens the URL through the foundation
`ILauncherService` (browser on all targets; WASM opens a new tab). The app stores nothing.
Mock: `MockAccountControl.CompleteDataRequests()` moves requests to `Ready` with a `data:` URL.

**Alternatives**: in-app file generation (rejected: the app does not hold order history for all
devices); `IShareService` save (rejected for R1: platform differences; the launcher is uniform).

## R-08 Consent-gated telemetry (US-ACCT-06, NFR-OBS-03)

**Decision**: Foundation `LoggingTelemetry` (F031) already "honors the analytics consent flag". 006
supplies the flag. **FCR-3**: add `IAnalyticsConsent { bool IsGranted { get; } event Changed; }` to
`src/HearthCrumb.Core/Telemetry/`. `LoggingTelemetry` drops non-essential events when not granted.
006 implements `AnalyticsConsentStore` (device `IKeyValueStorage`, so it works for Guests), and
`SettingsModel` updates it immediately (US-ACCT-06 S2). For Members, `IAccountService.UpdatePreferencesAsync`
syncs it. On sign-in, the more restrictive of device and account values wins.
Default is **granted** for the US-only launch (D-11), with the toggle always available. A region
expansion must revisit this. Crash/error reports (NFR-OBS-02) are essential and not gated.

## R-09 Account master-detail on expanded widths

**Decision**: `AccountPage` uses the Toolkit **`ResponsiveView`** with two templates (foundation
breakpoints):
- *Narrow/Normal* (< 1024): a section list. Items navigate to full pages (`Profile`, `Settings`, …).
- *Wide* (≥ 1024): the section list (left, 320 px) plus a `ContentControl` region
  (`uen:Region.Attached="True"`, `uen:Region.Name="AccountDetail"`). Items navigate to
  `./AccountDetail/<Route>` (content swap, no back stack: skill `uno-navigation-contentcontrol`).

Only one template is instantiated, so AutomationIds stay unique. Auth screens (`SignIn`, `SignUp`,
`ResetPassword`) are a single `CardContentControl` with `MaxWidth` from the `Responsive` extension
(fill on compact, centered 480 px card on expanded).

**Alternatives**: `Navigation.Request` bound to a `Responsive` value (unverified: whether the markup
extension applies to that attached property; **to confirm in I3 spike**); a NavigationView inside
Account (rejected: the shell already uses NavigationView on expanded widths).

## R-10 Sign-in/out change propagation

**Decision**: Use the foundation's `EntityMessage<T>` through `IMessenger`. There is no new pattern.
- `EntityMessage<Member>(Created)` on sign-in and session restore. 004 merges the Guest Cart into the Member Cart (US-CART-03). 003 applies `Member.PreferredStoreId` when no Pickup Store is set on this device (US-ACCT-04 S4). 002 loads dietary preferences.
- `EntityMessage<Member>(Deleted)` on sign-out and deletion. Listeners drop Member-scoped state (ACCT-FR-008).
- `EntityMessage<Profile>(Updated)`, `EntityMessage<Preferences>(Updated)`, `EntityMessage<Favorite>(Created|Deleted)`,
  `EntityMessage<SavedPaymentMethod>(…)`, `EntityMessage<LoyaltyAccount>(Updated)`.

## R-11 Throttling and enumeration resistance (ACCT-FR-007)

**Decision**: The server is authoritative. `SignInThrottleRules` (5 failures / 15 min → blocked until
the window clears) is used by `MockIdentityService` and by `SignInModel` to render the countdown and
the reset offer. Error responses never distinguish "unknown email" from "wrong password". Password
reset always returns `202` with the same body. Sign-up with an existing email returns
`409 email_unavailable` with no account details. The UI offers Sign in / Reset (spec US-ACCT-01 S4).

## R-12 Offline profile and favorites (edge case)

**Decision**: `ApiAccountService` and `ApiFavoritesService` cache last-read values in `IOfflineCache` (foundation).
Edits made offline are queued (`PendingAccountEdit` in the cache) and replayed on reconnect. Conflicts resolve
by the most recent `UpdatedAt` (spec edge case). The cache is personal data, so sign-out clears it (ACCT-FR-008).

---
description: "Task list: 006 Customer Account (ACCT)"
---

# Tasks: Customer Account

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md),
[contracts/account-api.yaml](contracts/account-api.yaml), [contracts/ui-contract.md](contracts/ui-contract.md), [quickstart.md](quickstart.md)
**Prerequisites**: Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md)); foundation change requests FCR-1..7 (plan.md) accepted.

**Tests**: mandatory (constitution V). Within each story, write the test tasks first and confirm they FAIL before implementing.
UI test names follow `US_ACCT_0N_S<n>_<Behavior>`, one per Given/When/Then scenario (34 total).

## Format: `[ID] [P?] [Story] Description`
- **[P]**: parallelizable (different files, no incomplete dependencies)
- **[USn]**: story n of spec.md (US1 = US-ACCT-01 … US8 = US-ACCT-08)

---

## Phase 1: Setup (feature-specific)

**Purpose**: apply the accepted foundation change requests and configuration. Prerequisite: Foundation F001–F038 complete.

- [ ] T001 Add `AuthenticationOidc` to `UnoFeatures` (FCR-1) in src/HearthCrumb/HearthCrumb.csproj
- [ ] T002 [P] Add `Auth` section (`Social:Authority`, `ClientId`, `Scopes: openid profile email offline_access`, per-platform `RedirectUri`) and `KeyValueStorageConfiguration:BrowserCacheLocation = SessionStorage` (FCR-7) in src/HearthCrumb/appsettings.json
- [ ] T003 [P] Merge the paths and schemas from specs/006-customer-account/contracts/account-api.yaml into src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client with src/HearthCrumb.Data/Api/generate.sh
- [ ] T004 [P] Add all `acct_*` event constants from contracts/ui-contract.md, each with its SC/story ref comment, to src/HearthCrumb.Core/Telemetry/TelemetryEvents.cs
- [ ] T005 [P] Add `IAnalyticsConsent` (IsGranted, Changed) (FCR-3) in src/HearthCrumb.Core/Telemetry/IAnalyticsConsent.cs, and make `LoggingTelemetry` drop non-essential events when not granted in src/HearthCrumb/Infrastructure/Telemetry/LoggingTelemetry.cs
- [ ] T006 [P] Add Android `WebAuthenticationBrokerCallbackActivity` (inherits `WebAuthenticationBrokerActivityBase`, custom scheme `hearthcrumb`) in src/HearthCrumb/Platforms/Android/WebAuthenticationBrokerCallbackActivity.cs
- [ ] T007 [P] Add `keychain-access-groups` entitlement and the `hearthcrumb` URL scheme in src/HearthCrumb/Platforms/iOS/Entitlements.plist and src/HearthCrumb/Platforms/iOS/Info.plist
- [ ] T008 [P] Add the same-origin OIDC callback page for WebAssembly in src/HearthCrumb/Platforms/WebAssembly/wwwroot/authentication-callback.html
- [ ] T009 Register the Desktop secure `IKeyValueStorage` seam delivered by the foundation for FCR-4, and add the startup `IsEncrypted` self-check emitting `acct_secure_storage_unavailable` (SC-ACCT-005), in src/HearthCrumb/Infrastructure/Authentication/AuthenticationSetup.cs

---

## Phase 2: Foundational (blocking prerequisites)

**Purpose**: models, service signatures, auth wiring, mocks and seed. ⚠️ No story work starts until this is done.

- [ ] T010 [P] Create strongly typed ids `MemberId`, `DataRequestId`, `RewardId` in src/HearthCrumb.Core/Models/AccountIds.cs
- [ ] T011 [P] Create `Member` record per data-model.md in src/HearthCrumb.Core/Models/Member.cs
- [ ] T012 [P] Create `CustomerAccount`, `AccountStatus`, `AuthIdentity`, `AuthProvider` in src/HearthCrumb.Core/Models/CustomerAccount.cs
- [ ] T013 [P] Create `Profile` (DietaryPreferences uses 002 `DietaryTag`, PreferredStoreId uses 003 `StoreId`) in src/HearthCrumb.Core/Models/Profile.cs
- [ ] T014 [P] Create `Preferences`, `ChannelSet`, and `Preferences.Default` (order updates on, marketing off) in src/HearthCrumb.Core/Models/Preferences.cs
- [ ] T015 [P] Create `Favorite`, `FavoriteEntry`, `FavoriteState` in src/HearthCrumb.Core/Models/Favorite.cs
- [ ] T016 [P] Create `LoyaltyAccount`, `LoyaltyTransaction`, `LoyaltyTransactionKind`, `Reward`, `RewardKind`, `AppliedReward` in src/HearthCrumb.Core/Models/Loyalty.cs
- [ ] T017 [P] Create `SavedPaymentMethod` and `CardBrand` (no card-number field, NFR-SEC-01) in src/HearthCrumb.Core/Models/SavedPaymentMethod.cs
- [ ] T018 [P] Create `DataRequest`, `DataRequestKind`, `DataRequestStatus` in src/HearthCrumb.Core/Models/DataRequest.cs
- [ ] T019 [P] Create `SignUpRequest`, `SignUpPrefill`, `SignInRequest`, `AuthResult`, `PasswordStrength`, `ReauthToken` in src/HearthCrumb.Core/Models/AuthRequests.cs
- [ ] T020 [P] Declare `IAuthService` signatures per data-model.md in src/HearthCrumb.Core/Services/IAuthService.cs
- [ ] T021 [P] Declare `IIdentityService` (FCR-2) signatures in src/HearthCrumb.Core/Services/IIdentityService.cs
- [ ] T022 [P] Declare `IAccountService` signatures in src/HearthCrumb.Core/Services/IAccountService.cs
- [ ] T023 [P] Declare `IFavoritesService` signatures in src/HearthCrumb.Core/Services/IFavoritesService.cs
- [ ] T024 [P] Declare `ILoyaltyService` signatures in src/HearthCrumb.Core/Services/ILoyaltyService.cs
- [ ] T025 Create the seed members Rosa, Daniel, Maya and the social identities exactly as in quickstart.md §2 in src/HearthCrumb.Data/Mock/Seed/members.json
- [ ] T026 Implement `MockAccountStore` (in-memory accounts, credentials, sessions, favorites, loyalty, cards, data requests; loads members.json via `SeedLoader`; uses `IClock`) in src/HearthCrumb.Data/Mock/MockAccountStore.cs
- [ ] T027 [P] Implement `MockOutbox` (captures verification, reset, email-change, and export-ready emails with tokens) in src/HearthCrumb.Data/Mock/MockOutbox.cs
- [ ] T028 Implement `IAccountMockControl` + `MockAccountControl` (VerifyEmail, OpenResetLink, CompleteDataRequests, ExpireSession, CreditPoints, SetLoyaltyLastActivity, Outbox) (FCR-5) in src/HearthCrumb.Data/Mock/MockAccountControl.cs
- [ ] T029 Add the DevPanel "Account" section with buttons `DevPanel.Account.<Action>` bound to `IAccountMockControl` in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml
- [ ] T030 [P] Write `MockFavoritesService` tests (toggle add/remove idempotent, newest first, publishes `EntityMessage<Favorite>`, Member-only) in tests/HearthCrumb.Data.Tests/Account/MockFavoritesServiceTests.cs
- [ ] T031 Implement `MockFavoritesService` and `ApiFavoritesService` (`/favorites/*`, `IOfflineCache` read cache) so 002 US-MENU-07 can toggle in I6, in src/HearthCrumb.Data/Mock/MockFavoritesService.cs and src/HearthCrumb.Data/Api/ApiFavoritesService.cs
- [ ] T032 Register Identity/Account/Favorites/Loyalty Mock* or Api* implementations by `DataMode` in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T033 Implement `AuthenticationSetup.UseHearthCrumbAuthentication(host)`: `AddCustom<IIdentityService>` named "Password" (Login/Refresh/Logout callbacks → tokens + MemberId), and "Social" = `AddOidc` (Api mode, `idp_hint`) or `AddCustom` (Mock mode). Call it from src/HearthCrumb/App.xaml.cs. File: src/HearthCrumb/Infrastructure/Authentication/AuthenticationSetup.cs
- [ ] T034 Implement `AuthService : IAuthService` wrapping `IAuthenticationService` (LoginAsync with provider name, Logout, `LoggedOut` → publish `EntityMessage<Member>(Deleted)` and navigate `-/Main/Account`) and publishing `EntityMessage<Member>(Created)` on success, in src/HearthCrumb/Infrastructure/Authentication/AuthService.cs
- [ ] T035 Implement `MemberGuard.EnsureMemberAsync(INavigator)` using `NavigateRouteForResultAsync<Member>("SignIn")` (research R-04) in src/HearthCrumb/Infrastructure/Authentication/MemberGuard.cs
- [ ] T036 Implement `AccountPage` + `AccountModel`: `ResponsiveView` with a Narrow section list and Wide list + `AccountDetail` ContentControl region, Guest/Member sections, `EmailVerificationBanner`, `Account.SignOut`, AutomationIds per ui-contract.md, in src/HearthCrumb/Presentation/Account/AccountPage.xaml and src/HearthCrumb/Presentation/Account/AccountModel.cs
- [ ] T037 Fill `RegisterAccountRoutes` with the `Account` route and the nested `AccountDetail` region route; later stories append their routes, in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T038 [P] Add x:Uid strings for the Account hub and DevPanel Account section in src/HearthCrumb/Strings/en/Resources.resw

**Checkpoint**: the app runs with an Account tab (Guest view), mock members are loaded, and the DevPanel Account section works.

---

## Phase 3: User Story 1 - Create an account (Priority: P1) US-ACCT-01

**Goal**: email + password, Apple, or Google sign-up, including after a guest order (F-10, WI-ACCT-01, I3).
**Independent Test**: quickstart.md §5 US-ACCT-01. **Ships together with US-ACCT-03** (NFR-COMP-01).

### Tests for User Story 1 ⚠️ write first

- [ ] T039 [P] [US1] `PasswordRules` tests: < 10 chars TooShort, > 128 rejected, strength boundaries (classes, lengths 14/18), password equal to email rejected, in tests/HearthCrumb.Core.Tests/Account/PasswordRulesTests.cs
- [ ] T040 [P] [US1] `SignUpRules` tests: name/email/password/terms required, marketing default false and independent of terms, in tests/HearthCrumb.Core.Tests/Account/SignUpRulesTests.cs
- [ ] T041 [P] [US1] `MockIdentityService` sign-up tests: verification email in outbox, duplicate email → `EmailUnavailable` without details, social creates an identity with `HasPassword=false`, `GuestOrderLinkToken` links the order, in tests/HearthCrumb.Data.Tests/Account/MockIdentityServiceSignUpTests.cs
- [ ] T042 [P] [US1] UI tests `US_ACCT_01_S1_EmailSignUpRequiresFieldsAndSendsVerification`, `US_ACCT_01_S2_AppleOrGoogleCreatesPasswordlessAccount`, `US_ACCT_01_S3_GuestSaveDetailsPrefillsAndLinksOrder`, `US_ACCT_01_S4_RegisteredEmailOffersSignInOrReset`, `US_ACCT_01_S5_MarketingConsentUncheckedAndSeparate` in tests/HearthCrumb.UITests/Account/US_ACCT_01Tests.cs

### Implementation for User Story 1

- [ ] T043 [P] [US1] Implement `PasswordRules` (`// ACCT-FR-001`) in src/HearthCrumb.Core/Rules/PasswordRules.cs
- [ ] T044 [P] [US1] Implement `SignUpRules` (`// ACCT-FR-001`, `// ACCT-FR-004`) in src/HearthCrumb.Core/Rules/SignUpRules.cs
- [ ] T045 [US1] Implement `MockIdentityService.SignUpAsync` / `SignInWithProviderAsync` (create account, verification email to `MockOutbox`, link guest order via token, `// ACCT-FR-002`, `// ACCT-FR-003`) in src/HearthCrumb.Data/Mock/MockIdentityService.cs
- [ ] T046 [P] [US1] Implement `ApiIdentityService` sign-up (`POST /auth/signup`, `/auth/signin/{provider}`, 409 → `EmailUnavailable`) in src/HearthCrumb.Data/Api/ApiIdentityService.cs
- [ ] T047 [US1] Add `SignUpAsync` / `SignUpWithProviderAsync` to `AuthService` (signs in on success, publishes `EntityMessage<Member>(Created)`) in src/HearthCrumb/Infrastructure/Authentication/AuthService.cs
- [ ] T048 [US1] Implement `SignUpModel` (IState fields from `SignUpPrefill`, `PasswordStrength` feed, `CanSubmit`, Submit/Apple/Google commands, `EmailUnavailable` state, telemetry `acct_signup_started`/`acct_signup_completed` {method, source, duration_ms}/`acct_signup_failed`) in src/HearthCrumb/Presentation/Account/SignUpModel.cs
- [ ] T049 [US1] Build `SignUpPage` auth card (CardContentControl, Responsive MaxWidth, InputExtensions, strength text + bar, separate terms/marketing CheckBoxes, `SignUp.EmailUnavailable` panel, `SignUp.CheckEmail`, all AutomationIds + x:Uid from ui-contract.md) in src/HearthCrumb/Presentation/Account/SignUpPage.xaml
- [ ] T050 [P] [US1] Implement `EmailVerificationBanner` (reminder + `Account.VerifyBanner.Resend` → `ResendVerificationAsync`) in src/HearthCrumb/Presentation/Account/EmailVerificationBanner.xaml
- [ ] T051 [US1] Register `DataViewMap<SignUpPage, SignUpModel, SignUpPrefill>` as route `SignUp` (entry for 005 "Save your details") in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T052 [P] [US1] Add SignUp x:Uid strings (labels, errors, consent text, strength labels) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T053 [US1] Verify US-ACCT-01 S1–S5 and the Independent Test with the Uno App MCP (uno_app_start, find by AutomationId, interact, screenshots compact + expanded) on Desktop, WebAssembly and Android, per quickstart.md, for src/HearthCrumb/Presentation/Account/SignUpPage.xaml

**Checkpoint**: Guests can create accounts by every method. US1 is demoable together with US2/US3 at the end of I3.

---

## Phase 4: User Story 2 - Sign in, stay signed in, sign out, reset password (Priority: P1) US-ACCT-02

**Goal**: sign-in on any device, 90-day session, sign-out wipe, reset, throttle (F-10, WI-ACCT-02, I3).
**Independent Test**: quickstart.md §5 US-ACCT-02.

### Tests for User Story 2 ⚠️ write first

- [ ] T054 [P] [US2] `SignInThrottleRules` tests: 4 failures allowed, 5th failure blocks for the rest of the 15-min window, window slides, success resets, in tests/HearthCrumb.Core.Tests/Account/SignInThrottleRulesTests.cs
- [ ] T055 [P] [US2] `SessionRules` tests: 89 d 23 h valid, 90 d expired, Web persists only when keepSignedIn, in tests/HearthCrumb.Core.Tests/Account/SessionRulesTests.cs
- [ ] T056 [P] [US2] `MockIdentityService` sign-in tests: generic invalid-credentials result, throttle after 5 in 15 min, refresh fails after `ExpireSession`, reset response identical for unknown email, reset token single-use and 1-hour expiry, in tests/HearthCrumb.Data.Tests/Account/MockIdentityServiceSignInTests.cs
- [ ] T057 [P] [US2] UI tests `US_ACCT_02_S1_SignInReturnsToOriginAndMergesCart`, `US_ACCT_02_S2_SessionSurvivesRestart`, `US_ACCT_02_S3_ResetLinkSameResponseSingleUse`, `US_ACCT_02_S4_FiveFailuresThrottleAndOfferReset`, `US_ACCT_02_S5_SignOutRemovesPersonalDataAndReturnsToGuest`, `US_ACCT_02_S6_KeyboardEnterAdvancesAndSubmits` in tests/HearthCrumb.UITests/Account/US_ACCT_02Tests.cs

### Implementation for User Story 2

- [ ] T058 [P] [US2] Implement `SignInThrottleRules` (`// ACCT-FR-007`) in src/HearthCrumb.Core/Rules/SignInThrottleRules.cs
- [ ] T059 [P] [US2] Implement `SessionRules` (`// ACCT-FR-006`) in src/HearthCrumb.Core/Rules/SessionRules.cs
- [ ] T060 [US2] Implement `MockIdentityService` SignIn/Refresh/SignOut/RequestPasswordReset (`// ACCT-FR-005`, `// ACCT-FR-007`) in src/HearthCrumb.Data/Mock/MockIdentityService.cs
- [ ] T061 [P] [US2] Implement `ApiIdentityService` signin/refresh/signout/password-reset (429 + Retry-After → `Throttled`) in src/HearthCrumb.Data/Api/ApiIdentityService.cs
- [ ] T062 [US2] Add `SignInAsync`, `SignInWithProviderAsync`, `RestoreSessionAsync` (SessionRules check, then `RefreshAsync`), and `SignOutAsync` (logout, await 004 `ICartService.OnSignedOutAsync()`, clear `IOfflineCache` Member keys, publish `EntityMessage<Member>(Deleted)`; sign-in paths await `ICartService.MergeOnSignInAsync()` before publishing `EntityMessage<Member>(Created)` per IC-02, `// ACCT-FR-008`) to src/HearthCrumb/Infrastructure/Authentication/AuthService.cs
- [ ] T063 [P] [US2] Implement `IWebSessionPersistence` (WASM localStorage refresh token only when "Keep me signed in"; no-op elsewhere) in src/HearthCrumb/Infrastructure/Platform/WebSessionPersistence.cs
- [ ] T064 [US2] Call `IAuthService.RestoreSessionAsync()` before navigating to Main (research R-03) in src/HearthCrumb/Presentation/Shell/ShellModel.cs
- [ ] T065 [US2] Implement `SignInModel` (Email/Password/KeepSignedIn states, Submit returns `Member` via `NavigateBackWithResultAsync`, throttle countdown, telemetry `acct_signin_succeeded`/`acct_signin_failed`/`acct_signin_throttled`) in src/HearthCrumb/Presentation/Account/SignInModel.cs
- [ ] T066 [US2] Build `SignInPage` auth card (InputExtensions `AutoFocusNext`/`ReturnType`, Enter submits, `SignIn.KeepSignedIn` WASM-only, Apple/Google buttons, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/SignInPage.xaml
- [ ] T067 [P] [US2] Implement `ResetPasswordModel` + `ResetPasswordPage` (same `ResetPassword.Sent` message for any email, telemetry `acct_password_reset_requested`) in src/HearthCrumb/Presentation/Account/ResetPasswordPage.xaml and src/HearthCrumb/Presentation/Account/ResetPasswordModel.cs
- [ ] T068 [US2] Add the sign-out command with confirmation (`Account.SignOut.Confirm`, navigate `-/Main/Account`, telemetry `acct_signout_completed`) in src/HearthCrumb/Presentation/Account/AccountModel.cs
- [ ] T069 [US2] Register `ResultDataViewMap<SignInPage, SignInModel, SignInRequest, Member>` (`SignIn`) and `ResetPassword` routes in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T070 [P] [US2] Add SignIn/ResetPassword x:Uid strings (generic error, throttle message with reset offer) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T071 [US2] Verify US-ACCT-02 S1–S6 with the Uno App MCP (restart for S2, keyboard Enter on Desktop/WASM for S6, Cart merge with 004) on Desktop, WebAssembly and Android, compact + expanded screenshots, for src/HearthCrumb/Presentation/Account/SignInPage.xaml

**Checkpoint**: full identity lifecycle works; 004 Cart merge is triggered by `EntityMessage<Member>(Created)`.

---

## Phase 5: User Story 3 - Delete my account and export my data (Priority: P1) US-ACCT-03

**Goal**: in-app export and deletion with re-auth and D-13 retention (F-11, WI-ACCT-03, I3). **Must ship with US-ACCT-01.**
**Independent Test**: quickstart.md §5 US-ACCT-03.

### Tests for User Story 3 ⚠️ write first

- [ ] T072 [P] [US3] `DataRetentionRules` tests: export due +72 h, personal data delete-by +30 days, order retention 7 years anonymized, `IsActiveOrder` true for Received/Preparing/ReadyForPickup and false for PickedUp/Cancelled, in tests/HearthCrumb.Core.Tests/Account/DataRetentionRulesTests.cs
- [ ] T073 [P] [US3] `MockAccountService` data-request tests: export Requested→Ready with download link, deletion rejects missing/expired `ReauthToken`, deletion with an active order → WaitingForActiveOrder → Scheduled when the order completes, confirmed deletion revokes all sessions and forfeits points, orders anonymized, in tests/HearthCrumb.Data.Tests/Account/MockAccountServiceDataRequestTests.cs
- [ ] T074 [P] [US3] UI tests `US_ACCT_03_S1_DownloadMyDataDeliversExportLink`, `US_ACCT_03_S2_DeleteExplainsConsequencesAndRequiresReauth`, `US_ACCT_03_S3_ConfirmedDeletionSignsOutAndBlocksSignIn`, `US_ACCT_03_S4_ActiveOrderDefersDeletion` in tests/HearthCrumb.UITests/Account/US_ACCT_03Tests.cs

### Implementation for User Story 3

- [ ] T075 [P] [US3] Implement `DataRetentionRules` (`// ACCT-FR-009`, `// ACCT-FR-010`, D-13) in src/HearthCrumb.Core/Rules/DataRetentionRules.cs
- [ ] T076 [US3] Implement `MockAccountService` RequestExport/RequestDeletion/GetDataRequests (active-order check via 005 `IOrderService`, `EntityMessage<Order>` unblocks, anonymize orders in mock) in src/HearthCrumb.Data/Mock/MockAccountService.cs
- [ ] T077 [P] [US3] Implement `ApiAccountService` data requests (`/account/data-requests`) in src/HearthCrumb.Data/Api/ApiAccountService.cs
- [ ] T078 [US3] Add `ReauthenticateAsync` (password or provider) to `AuthService`; on confirmed deletion run local sign-out and navigate `-/Main/Account`, in src/HearthCrumb/Infrastructure/Authentication/AuthService.cs
- [ ] T079 [US3] Implement `PrivacyDataModel` (DataRequests feed, Export command, Download via `ILauncherService`, delete flow states Consequences→Reauth→Confirm→Waiting/Done, telemetry `acct_data_export_requested`/`acct_data_export_downloaded`/`acct_deletion_requested`/`acct_deletion_confirmed`) in src/HearthCrumb/Presentation/Account/PrivacyDataModel.cs
- [ ] T080 [US3] Build `PrivacyDataPage` (FeedView, consequences text including forfeited points and D-13 retention, re-auth fields, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/PrivacyDataPage.xaml
- [ ] T081 [US3] Register the `PrivacyData` route (page + `AccountDetail` nested) and guard it with `MemberGuard` from the hub in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T082 [P] [US3] Add PrivacyData x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T083 [US3] Verify US-ACCT-03 S1–S4 with the Uno App MCP (DevPanel CompleteDataRequests, Daniel's active order) on Desktop, WebAssembly and Android, compact + expanded (detail pane) screenshots, for src/HearthCrumb/Presentation/Account/PrivacyDataPage.xaml

**Checkpoint**: R1 account scope (US1–US3) complete; satisfies the NFR-COMP-01 store requirement for I4 hardening.

---

## Phase 6: User Story 4 - Manage my profile and preferences (Priority: P2) US-ACCT-04

**Goal**: edit name, phone, email, preferred store, dietary preferences, synced across devices (F-11, WI-ACCT-04, I6).
**Independent Test**: quickstart.md §5 US-ACCT-04.

### Tests for User Story 4 ⚠️ write first

- [ ] T084 [P] [US4] `ProfileRules` tests: name 1–80, email validity, US phone normalization to E.164, `ApplyEmailChange` sets PendingEmail only, in tests/HearthCrumb.Core.Tests/Account/ProfileRulesTests.cs
- [ ] T085 [P] [US4] `MockAccountService` profile tests: update publishes `EntityMessage<Profile>(Updated)`, email change emails new + notifies old and replaces only after VerifyEmail, unverified Member cannot change email, offline edit queue last-write-wins by UpdatedAt, in tests/HearthCrumb.Data.Tests/Account/MockAccountServiceProfileTests.cs
- [ ] T086 [P] [US4] UI tests `US_ACCT_04_S1_NameAndPhoneSaveAndPrefillCheckout`, `US_ACCT_04_S2_EmailChangeRequiresVerification`, `US_ACCT_04_S3_DietaryPreferencesPreapplyMenuFilters`, `US_ACCT_04_S4_PreferredStoreDefaultsOnNewDevice` in tests/HearthCrumb.UITests/Account/US_ACCT_04Tests.cs

### Implementation for User Story 4

- [ ] T087 [P] [US4] Implement `ProfileRules` (`// ACCT-FR-011`, `// ACCT-FR-002`) in src/HearthCrumb.Core/Rules/ProfileRules.cs
- [ ] T088 [US4] Implement `MockAccountService` GetProfile/UpdateProfile/ChangeEmail (publish `EntityMessage<Profile>`) in src/HearthCrumb.Data/Mock/MockAccountService.cs
- [ ] T089 [P] [US4] Implement `ApiAccountService` profile + email-change with `IOfflineCache` read cache and queued offline edits (research R-12) in src/HearthCrumb.Data/Api/ApiAccountService.cs
- [ ] T090 [US4] Populate `Member.PreferredStoreId` on sign-in so 003 can set the default Pickup Store (US-ACCT-04 S4), in src/HearthCrumb/Infrastructure/Authentication/AuthService.cs
- [ ] T091 [US4] Implement `ProfileModel` (Profile feed → editable states, Save, ChangeEmail, preferred store via 003 `StorePicker` result navigation, dietary multi-select, telemetry `acct_profile_updated`/`acct_email_change_requested`) in src/HearthCrumb/Presentation/Account/ProfileModel.cs
- [ ] T092 [US4] Build `ProfilePage` (FeedView, ChipGroup `Profile.Dietary.<tag>` with text labels, PendingEmail notice, Queued notice, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/ProfilePage.xaml
- [ ] T093 [US4] Register the `Profile` route (page + `AccountDetail` nested, Member-guarded) in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T094 [P] [US4] Add Profile x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T095 [US4] Verify US-ACCT-04 S1–S4 with the Uno App MCP (Menu filter from 002, StoreChip from 003, second device on WASM) on Desktop, WebAssembly and Android, compact + expanded, for src/HearthCrumb/Presentation/Account/ProfilePage.xaml

---

## Phase 7: User Story 5 - See my favorites (Priority: P2) US-ACCT-05

**Goal**: Favorites list with current Availability at the Pickup Store (F-12 list; toggle is 002 US-MENU-07) (WI-ACCT-05, I6).
**Independent Test**: quickstart.md §5 US-ACCT-05.

### Tests for User Story 5 ⚠️ write first

- [ ] T096 [P] [US5] `FavoriteRules` tests: Classify → Orderable (Available/LowStock), Unavailable (SoldOut/NotOffered/AvailableFrom), NoLongerOffered (menu item missing); `CanAddDirectly` false with required Option Groups, in tests/HearthCrumb.Core.Tests/Account/FavoriteRulesTests.cs
- [ ] T097 [P] [US5] `MockFavoritesService` listing tests: remove of a no-longer-offered item, list for a Member with none is empty, in tests/HearthCrumb.Data.Tests/Account/MockFavoritesServiceListTests.cs
- [ ] T098 [P] [US5] UI tests `US_ACCT_05_S1_FavoritesShowPhotoNamePriceAvailability`, `US_ACCT_05_S2_AddOpensOptionsOrAddsDirectly`, `US_ACCT_05_S3_NoLongerOfferedMarkedAndRemovable`, `US_ACCT_05_S4_EmptyStateExplainsHowToAdd` in tests/HearthCrumb.UITests/Account/US_ACCT_05Tests.cs

### Implementation for User Story 5

- [ ] T099 [P] [US5] Implement `FavoriteRules` (`// ACCT-FR-012`) in src/HearthCrumb.Core/Rules/FavoriteRules.cs
- [ ] T100 [US5] Implement `FavoritesModel` (ListFeed combining `IFavoritesService`, 002 `IMenuService` + `IAvailabilityService`, 003 `IPickupStoreService`; refresh on `EntityMessage<Favorite>` and Pickup Store change; Add → 004 `ICartService.AddLineAsync` or navigate `ItemDetail` with `MenuItem`; Remove; telemetry `acct_favorites_viewed`/`acct_favorite_added_to_cart`/`acct_favorite_removed`) in src/HearthCrumb/Presentation/Account/FavoritesModel.cs
- [ ] T101 [US5] Build `FavoritesPage` (FeedView with `Favorites.Empty` None template, ItemsRepeater with Responsive layout list/2-col/grid, Availability chip as text + icon, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/FavoritesPage.xaml
- [ ] T102 [US5] Register the `Favorites` route (Member-guarded) in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T103 [P] [US5] Add Favorites x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T104 [US5] Verify US-ACCT-05 S1–S4 with the Uno App MCP (DevPanel SetAvailability sold out, Rosa's `retired-rye-loaf`, Maya empty) on Desktop, WebAssembly and Android, compact + expanded grid, for src/HearthCrumb/Presentation/Account/FavoritesPage.xaml

---

## Phase 8: User Story 6 - Control notifications and privacy (Priority: P2) US-ACCT-06

**Goal**: notification channels per category and analytics consent, for Guests and Members (F-11, WI-ACCT-06, I7).
**Independent Test**: quickstart.md §5 US-ACCT-06.

### Tests for User Story 6 ⚠️ write first

- [ ] T105 [P] [US6] Preferences defaults tests (order updates all on, marketing all off, marketing SMS absent, MarketingConsentAt set only on grant) in tests/HearthCrumb.Core.Tests/Account/PreferencesDefaultsTests.cs
- [ ] T106 [P] [US6] `MockAccountService` preferences tests: update publishes `EntityMessage<Preferences>`, syncs across sessions of the same Member, sign-in merge picks the more restrictive analytics consent, in tests/HearthCrumb.Data.Tests/Account/MockAccountServicePreferencesTests.cs
- [ ] T107 [P] [US6] UI tests `US_ACCT_06_S1_SeparateTogglesWithDefaults`, `US_ACCT_06_S2_AnalyticsOffStopsEventsAndSyncs`, `US_ACCT_06_S3_GuestPreferencesStoredOnDevice` in tests/HearthCrumb.UITests/Account/US_ACCT_06Tests.cs

### Implementation for User Story 6

- [ ] T108 [US6] Implement `MockAccountService` GetPreferences/UpdatePreferences (`// ACCT-FR-014`) in src/HearthCrumb.Data/Mock/MockAccountService.cs
- [ ] T109 [P] [US6] Implement `ApiAccountService` preferences (`/account/preferences`) in src/HearthCrumb.Data/Api/ApiAccountService.cs
- [ ] T110 [P] [US6] Implement `AnalyticsConsentStore : IAnalyticsConsent` (device `IKeyValueStorage`, immediate Changed event, NFR-OBS-03) and register it, in src/HearthCrumb/Infrastructure/Telemetry/AnalyticsConsentStore.cs
- [ ] T111 [US6] Implement `SettingsModel` (device Preferences for Guests, `IAccountService` sync for Members, updates `AnalyticsConsentStore` immediately, telemetry `acct_preferences_updated`, `acct_analytics_consent_granted` on grant only) in src/HearthCrumb/Presentation/Account/SettingsModel.cs
- [ ] T112 [US6] Build `SettingsPage` (grouped ToggleSwitches with text headers, `Settings.GuestNote`, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/SettingsPage.xaml
- [ ] T113 [US6] Register the `Settings` route (Guest + Member, page + `AccountDetail` nested) in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T114 [P] [US6] Add Settings x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T115 [US6] Verify US-ACCT-06 S1–S3 with the Uno App MCP (log shows events stop after the analytics toggle; Guest restart keeps settings) on Desktop, WebAssembly and Android, compact + expanded, for src/HearthCrumb/Presentation/Account/SettingsPage.xaml

---

## Phase 9: User Story 7 - Save payment methods (Priority: P2) US-ACCT-07

**Goal**: save processor-token cards, choose a default, remove everywhere (F-11, WI-ACCT-07, I7; after 005 WI-ORDER-01b).
**Independent Test**: quickstart.md §5 US-ACCT-07.

### Tests for User Story 7 ⚠️ write first

- [ ] T116 [P] [US7] `PaymentMethodRules` tests: expired after the last day of the expiry month, `CheckoutDefault` returns the default unless expired, else none; single default invariant, in tests/HearthCrumb.Core.Tests/Account/PaymentMethodRulesTests.cs
- [ ] T117 [P] [US7] `MockAccountService` payment-method tests: save stores only token ref/brand/last4/expiry, SetDefault clears the other default, Remove publishes `EntityMessage<SavedPaymentMethod>(Deleted)`, `GetCheckoutPaymentDefaultAsync` skips expired, in tests/HearthCrumb.Data.Tests/Account/MockAccountServicePaymentMethodTests.cs
- [ ] T118 [P] [US7] UI tests `US_ACCT_07_S1_SavedCardShowsBrandLast4ExpiryOnly`, `US_ACCT_07_S2_DefaultCardPreselectedAtCheckout`, `US_ACCT_07_S3_RemovedCardDisappearsEverywhere`, `US_ACCT_07_S4_ExpiredCardFlaggedNotPreselected` in tests/HearthCrumb.UITests/Account/US_ACCT_07Tests.cs

### Implementation for User Story 7

- [ ] T119 [P] [US7] Implement `PaymentMethodRules` (`// ACCT-FR-015`) in src/HearthCrumb.Core/Rules/PaymentMethodRules.cs
- [ ] T120 [US7] Implement `MockAccountService` saved payment methods + `GetCheckoutPaymentDefaultAsync` for 005 checkout in src/HearthCrumb.Data/Mock/MockAccountService.cs
- [ ] T121 [P] [US7] Implement `ApiAccountService` payment methods (`/account/payment-methods*`) in src/HearthCrumb.Data/Api/ApiAccountService.cs
- [ ] T122 [US7] Implement `PaymentMethodsModel` (ListFeed, Add via 005 `IPaymentService` tokenize sheet with "Save for next time", SetDefault, Remove with confirm, telemetry `acct_payment_method_saved`/`acct_payment_method_default_set`/`acct_payment_method_removed`) in src/HearthCrumb/Presentation/Account/PaymentMethodsModel.cs
- [ ] T123 [US7] Build `PaymentMethodsPage` (FeedView, rows with brand + "•••• last4" + expiry, `Default`/`Expired` text chips, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/PaymentMethodsPage.xaml
- [ ] T124 [US7] Register the `PaymentMethods` route (Member-guarded, page + `AccountDetail` nested) in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T125 [P] [US7] Add PaymentMethods x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T126 [US7] Verify US-ACCT-07 S1–S4 with the Uno App MCP (Daniel's cards, processor test sheet, Checkout preselection with 005) on Desktop, WebAssembly and Android, compact + expanded, for src/HearthCrumb/Presentation/Account/PaymentMethodsPage.xaml

---

## Phase 10: User Story 8 - Earn and redeem loyalty rewards (Priority: P3) US-ACCT-08

**Goal**: points per D-10, Rewards screen, redemption at checkout, expiry warning (F-13, WI-ACCT-08, I9).
**Independent Test**: quickstart.md §5 US-ACCT-08.

### Tests for User Story 8 ⚠️ write first

- [ ] T127 [P] [US8] `LoyaltyRules` exhaustive tests: `PointsFor` floors whole dollars pre-tax after discounts ($25.40 → 25, $0.99 → 0, discounts applied first); `NextTier`/progress at 0, 49, 50, 99, 100, 199, 200, 350; `CanRedeem` (balance, verified email); `ExpiresOn` +12 months; `ShouldWarnExpiry` at exactly 30 days and 31 days before; earn/redeem resets activity; cancel restores, in tests/HearthCrumb.Core.Tests/Account/LoyaltyRulesTests.cs
- [ ] T128 [P] [US8] `MockLoyaltyService` tests: `EntityMessage<Order>` PickedUp credits points (≤ 5 min by `MockClock`), ApplyReward reserves without deducting, deduction on order placed, Cancelled restores, expiry job creates an Expire transaction, in tests/HearthCrumb.Data.Tests/Account/MockLoyaltyServiceTests.cs
- [ ] T129 [P] [US8] UI tests `US_ACCT_08_S1_PickedUpOrderCreditsPoints`, `US_ACCT_08_S2_RewardsShowsBalanceProgressRewardsHistoryExpiry`, `US_ACCT_08_S3_RewardDeductedOnPlaceRestoredOnCancel`, `US_ACCT_08_S4_ExpiryWarnedThirtyDaysAhead` in tests/HearthCrumb.UITests/Account/US_ACCT_08Tests.cs

### Implementation for User Story 8

- [ ] T130 [P] [US8] Implement `LoyaltyRules` (`// ACCT-FR-013`, D-10) in src/HearthCrumb.Core/Rules/LoyaltyRules.cs
- [ ] T131 [US8] Implement `MockLoyaltyService` (subscribe to 005 `EntityMessage<Order>`, credit/restore/expire, ApplyReward/ReleaseReward, `GetSummaryAsync` for 001, publish `EntityMessage<LoyaltyAccount>`) in src/HearthCrumb.Data/Mock/MockLoyaltyService.cs
- [ ] T132 [P] [US8] Implement `ApiLoyaltyService` (`/loyalty`, `/loyalty/rewards`, `/loyalty/redemptions`) in src/HearthCrumb.Data/Api/ApiLoyaltyService.cs
- [ ] T133 [US8] Implement `RewardsModel` (LoyaltyAccount + rewards feeds, progress text, expiry warning, verify-required state, telemetry `acct_rewards_viewed`) in src/HearthCrumb/Presentation/Account/RewardsModel.cs
- [ ] T134 [US8] Build `RewardsPage` (balance, ProgressBar + "x of y points" text, rewards list with status text, history, `Rewards.ExpiryWarning` card, AutomationIds + x:Uid) in src/HearthCrumb/Presentation/Account/RewardsPage.xaml
- [ ] T135 [US8] Register the `Rewards` route (Member-guarded) and show the `Account.Section.Rewards` entry in src/HearthCrumb/Presentation/Account/AccountRoutes.cs
- [ ] T136 [P] [US8] Add Rewards x:Uid strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T137 [US8] Verify US-ACCT-08 S1–S4 with the Uno App MCP (Rosa 140 pts, DevPanel AdvanceOrderStatus and SetNow, checkout redemption with 005) on Desktop, WebAssembly and Android, compact + expanded, for src/HearthCrumb/Presentation/Account/RewardsPage.xaml

---

## Phase 11: Polish & Cross-Cutting Concerns

- [ ] T138 [P] API contract tests for every operation in account-api.yaml against the Kiota client and mock responses in tests/HearthCrumb.Data.Tests/Account/AccountApiContractTests.cs
- [ ] T139 [P] Secure-storage audit test (SC-ACCT-005): no token, password, or card value is written outside the auth token cache, by scanning `IKeyValueStorage` and `IOfflineCache` keys after sign-in/sign-out, in tests/HearthCrumb.Data.Tests/Account/SecureStorageAuditTests.cs
- [ ] T140 Session expired mid-checkout edge case: `MemberGuard` re-auth keeps Cart and checkout inputs (with 005), verified in src/HearthCrumb/Infrastructure/Authentication/MemberGuard.cs
- [ ] T141 [P] Accessibility pass on all Account pages: `AutomationProperties.Name`, keyboard order, 44×44 targets, 200% text, light/dark contrast, in src/HearthCrumb/Presentation/Account/
- [ ] T142 [P] Confirm the I3 spike outcomes (Apple 4.8, WASM autofill, desktop secure storage library, Responsive on `Navigation.Request`) and record results in specs/006-customer-account/research.md
- [ ] T143 Run quickstart.md end to end on Desktop, WebAssembly and Android and update specs/006-customer-account/quickstart.md with any drift

---

## Dependencies & Execution Order

### Phase dependencies
- **Setup (Phase 1)** depends on Foundation F001–F038 and accepted FCR-1..7.
- **Foundational (Phase 2)** depends on Setup and blocks every story.
- **US1 → US2 → US3** (I3) are sequential in the backlog (WI-ACCT-01 → 02 → 03). US1's `SignUp.EmailUnavailable` links to US2's `SignIn`/`ResetPassword`. US3 needs US2's re-auth/sign-out. **US1 must not be released without US3** (NFR-COMP-01).
- **US4, US6, US7, US8** depend on US2 (Member session). **US5** depends on Phase 2 favorites services and 002 US-MENU-07.
- **Polish** after the stories in scope for the release.

### Cross-spec dependencies (explicit)
- **004 Cart**: US2 S1 needs 004 consuming `EntityMessage<Member>(Created)` for the Guest→Member merge (US-CART-03, I2).
- **005 Order**: US1 S3 needs 005's "Save your details" passing `SignUpPrefill` + link token (ORDER-FR-014). US3 S4 needs `IOrderService` active-order query. US7 needs `IPaymentService` and checkout consuming `GetCheckoutPaymentDefaultAsync` (WI-ORDER-01b). US8 needs `EntityMessage<Order>` and checkout calling `ILoyaltyService.ApplyRewardAsync`. 005 emits `order_save_details_shown` and `is_member`.
- **002 Menu**: US-MENU-07 (I6) calls `IFavoritesService.ToggleAsync` + `MemberGuard` (delivered in Phase 2). US-MENU-06 consumes `Profile.DietaryPreferences`. US5 uses `IMenuService`, `IAvailabilityService`, `ItemDetail`.
- **003 Stores**: US4 uses the `StorePicker` result route. 003 applies `Member.PreferredStoreId` on sign-in.
- **001 Home**: US-HOME-05 (I9) consumes `ILoyaltyService.GetSummaryAsync`.

### Within each story
Tests (fail first) → rules → mock service → API service → model → page → route → strings → Uno App MCP verification.

## Parallel Examples

```bash
# Phase 2: all models and interfaces in parallel
Task: "Create Member record in src/HearthCrumb.Core/Models/Member.cs"
Task: "Create Profile in src/HearthCrumb.Core/Models/Profile.cs"
Task: "Declare IAccountService in src/HearthCrumb.Core/Services/IAccountService.cs"

# US1 tests together
Task: "PasswordRules tests in tests/HearthCrumb.Core.Tests/Account/PasswordRulesTests.cs"
Task: "SignUpRules tests in tests/HearthCrumb.Core.Tests/Account/SignUpRulesTests.cs"
Task: "MockIdentityService sign-up tests in tests/HearthCrumb.Data.Tests/Account/MockIdentityServiceSignUpTests.cs"
Task: "UI tests in tests/HearthCrumb.UITests/Account/US_ACCT_01Tests.cs"

# US8 rules and API in parallel
Task: "Implement LoyaltyRules in src/HearthCrumb.Core/Rules/LoyaltyRules.cs"
Task: "Implement ApiLoyaltyService in src/HearthCrumb.Data/Api/ApiLoyaltyService.cs"
```

## Implementation Strategy (backlog iterations)

1. **I3 (R1)**: I3 spike (research "to confirm" items) → Phase 1 + Phase 2 → US1 → US2 → US3. Demo gate: create, sign in on a second device, export and delete. R1 store submission in I4 requires US3.
2. **I6 (R2)**: US4 (unblocks 002 US-MENU-06) and US5 (after 002 US-MENU-07; favorites services already exist from Phase 2).
3. **I7 (R2)**: US6 (unblocks 005 US-ORDER-07 channels) and US7 (after 005 WI-ORDER-01b).
4. **I9 (R3)**: US8 (unblocks 001 US-HOME-05).
5. Polish tasks run in each hardening iteration (I4, I8, I11) for the stories shipped so far.

## Notes
- Every rule method carries `// ACCT-FR-xxx`. Every UI element carries an AutomationId + x:Uid from contracts/ui-contract.md.
- Never log email, name, phone, or card data. Never store a card number (NFR-SEC-01).
- Out of scope (spec edge case "later"): linking an Apple "Hide my email" identity to an existing account from settings.

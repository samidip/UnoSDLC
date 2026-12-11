# UI Contract: Customer Account (006, ACCT)

**Conventions**: [foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions). Each route is
`<Route>Page.xaml` + `<Route>Model.cs` (`partial record`) in `src/HearthCrumb/Presentation/Account/`,
registered in `Presentation/Account/AccountRoutes.cs`. `x:Uid` = AutomationId. Every interactive element
has an `AutomationProperties.AutomationId` and `AutomationProperties.Name`. Every data-bound screen uses
`FeedView` with Progress / Error (retry) / None / Value templates (foundation `FeedViewTemplates.xaml`).
`OfflineBanner` shows on Profile, Favorites, Rewards when offline (R-12).

**Layout families**
- **Auth card** (`SignIn`, `SignUp`, `ResetPassword`): `CardContentControl` with `MaxWidth="{utu:Responsive Narrow=Infinity, Wide=480}"`, centered at Expanded and full width at Compact. Primary button is full width.
- **Account detail** (`PrivacyData`, `Profile`, `Settings`, `PaymentMethods`): full page at Compact/Medium. At Expanded they render inside the `Account` hub's `AccountDetail` region (research R-09).
- **Standalone** (`Favorites`, `Rewards`): full page. Favorites is a grid at Expanded.

## Route summary

| Route | Map | Data in → result | Auth | Nav in | Nav out | Release |
|---|---|---|---|---|---|---|
| `Account` | `ViewMap<AccountPage, AccountModel>` (Main region `Account`) | none | Guest + Member (different sections) | Account tab | all routes below; `DevPanel` (Debug) | R1 |
| `SignIn` | `ResultDataViewMap<SignInPage, SignInModel, SignInRequest, Member>` | `SignInRequest` → `Member` | Guest | Account, `MemberGuard`, Checkout (005), Favorite toggle (002) | back with result; `SignUp`; `ResetPassword` | R1 |
| `SignUp` | `DataViewMap<SignUpPage, SignUpModel, SignUpPrefill>` | optional `SignUpPrefill` (005 "Save your details") | Guest | Account, SignIn, OrderConfirmation (005) | back with `Member` / `-/Main/Account`; `SignIn`; `ResetPassword` | R1 |
| `ResetPassword` | `ViewMap<ResetPasswordPage, ResetPasswordModel>` | optional email | Guest | SignIn, SignUp | back | R1 |
| `PrivacyData` | `ViewMap` (also nested `./AccountDetail/PrivacyData`) | none | Member | Account | `-/Main/Account` after deletion | R1 |
| `Profile` | `ViewMap` (nested in AccountDetail) | none | Member | Account | `StorePicker` (003, result `Store`) | R2 |
| `Settings` | `ViewMap` (nested in AccountDetail) | none | Guest + Member | Account | back | R2 |
| `PaymentMethods` | `ViewMap` (nested in AccountDetail) | none | Member | Account | processor sheet via `IPaymentService` (005) | R2 |
| `Favorites` | `ViewMap<FavoritesPage, FavoritesModel>` | none | Member | Account, Home (001) | `ItemDetail` (002, `MenuItem`) | R2 |
| `Rewards` | `ViewMap<RewardsPage, RewardsModel>` | none | Member | Account, Home snapshot (001) | back | R3 |

## Account (hub, F-11)
- **States**: Guest view shows `Account.SignIn`, `Account.SignUp`, `Account.Section.Settings`, and the version label. Member view shows the header (name, email, unverified banner) and sections `Profile, Favorites, Rewards (R3), PaymentMethods, Settings, PrivacyData`, plus `Account.SignOut`. FeedView on `Member`.
- **Responsive**: `ResponsiveView` Narrow = section list. Wide = list (320) + `ContentControl` region `AccountDetail` (default: Profile for Members, Settings for Guests).
- **AutomationIds**: `Account.SignIn`, `Account.SignUp`, `Account.Header.Name`, `Account.Header.Email`, `Account.VerifyBanner`, `Account.VerifyBanner.Resend`, `Account.Section.Profile`, `Account.Section.Favorites`, `Account.Section.Rewards`, `Account.Section.PaymentMethods`, `Account.Section.Settings`, `Account.Section.PrivacyData`, `Account.SignOut`, `Account.SignOut.Confirm`, `Account.Detail`, `Account.Version` (DevPanel entry, F035).
- **Telemetry**: `acct_signout_completed` (US-ACCT-02), `acct_verification_resent` (ACCT-FR-002).

## SignIn (F-10, US-ACCT-02)
- **States**: form (Value). `Signing in` shows a progress ring on `SignIn.Submit`, with fields disabled. Error: generic "Email or password is incorrect" (`SignIn.Error`). Throttled: `SignIn.Throttled` message with a countdown and the `SignIn.Throttled.Reset` link.
- **Keyboard/autofill**: `SignIn.Email` (`InputScope=EmailSmtpAddress`, `ReturnType=Next`, `AutoFocusNext=True`), `SignIn.Password` (`ReturnType=Go`, Enter → Submit). `SignIn.KeepSignedIn` is visible on WebAssembly only (opt-in, R-02).
- **AutomationIds**: `SignIn.Email`, `SignIn.Password`, `SignIn.KeepSignedIn`, `SignIn.Submit`, `SignIn.Apple`, `SignIn.Google`, `SignIn.ForgotPassword`, `SignIn.CreateAccount`, `SignIn.Error`, `SignIn.Throttled`, `SignIn.Throttled.Reset`.
- **Telemetry**: `acct_signin_succeeded` {method} (SC-ACCT-001 denominator), `acct_signin_failed` {reason: invalid|network} , `acct_signin_throttled` (ACCT-FR-007).

## SignUp (F-10, US-ACCT-01)
- **States**: method choice + email form. `Creating` shows progress. `SignUp.EmailUnavailable` panel offers `SignUp.EmailUnavailable.SignIn` / `.Reset`, with no other details. Success → `SignUp.CheckEmail` confirmation (email method), then back with `Member`.
- **Validation**: inline per field (`SignUp.<Field>.Error`). `SignUp.Submit` is enabled only when `SignUpRules.Validate` passes. Strength meter `SignUp.PasswordStrength` shows text plus a bar (never color alone, constitution VI).
- **Prefill** (ACCT-FR-003): name and email from `SignUpPrefill`. `SignUp.LinkedOrderNote` shows "Your order will be saved to this account".
- **AutomationIds**: `SignUp.Apple`, `SignUp.Google`, `SignUp.Name`, `SignUp.Email`, `SignUp.Password`, `SignUp.PasswordStrength`, `SignUp.AcceptTerms`, `SignUp.TermsLink`, `SignUp.MarketingConsent`, `SignUp.Submit`, `SignUp.Name.Error`, `SignUp.Email.Error`, `SignUp.Password.Error`, `SignUp.AcceptTerms.Error`, `SignUp.EmailUnavailable`, `SignUp.EmailUnavailable.SignIn`, `SignUp.EmailUnavailable.Reset`, `SignUp.LinkedOrderNote`, `SignUp.CheckEmail`, `SignUp.CheckEmail.Done`, `SignUp.SignIn`.
- **Telemetry**: `acct_signup_started` {method, source: account|guest_order}, `acct_signup_completed` {method, source, duration_ms} (SC-ACCT-003, SC-ACCT-002 numerator with source=guest_order), `acct_signup_failed` {reason}.

## ResetPassword (F-10, US-ACCT-02 S3)
- **States**: email form → `ResetPassword.Sent` (the same message for any email).
- **AutomationIds**: `ResetPassword.Email`, `ResetPassword.Submit`, `ResetPassword.Sent`, `ResetPassword.BackToSignIn`.
- **Telemetry**: `acct_password_reset_requested`.

## PrivacyData (F-11, US-ACCT-03)
- **States**: FeedView over `DataRequest` list. None = no requests. Export row shows status text (`Requested`, `Processing`, `Ready – download until <date>`). Deletion flow: `PrivacyData.Delete` → consequences dialog (points, history, saved payments forfeited, retention per D-13) → re-auth (`PrivacyData.Reauth.Password` or provider button) → `PrivacyData.Delete.Confirm`. If an active order exists, `PrivacyData.Delete.Waiting` explains that deletion completes after the order.
- **AutomationIds**: `PrivacyData.Export`, `PrivacyData.Export.Status`, `PrivacyData.Export.Download`, `PrivacyData.Delete`, `PrivacyData.Delete.Consequences`, `PrivacyData.Delete.Continue`, `PrivacyData.Delete.Cancel`, `PrivacyData.Reauth.Password`, `PrivacyData.Reauth.Apple`, `PrivacyData.Reauth.Google`, `PrivacyData.Reauth.Error`, `PrivacyData.Delete.Confirm`, `PrivacyData.Delete.Waiting`, `PrivacyData.Delete.Done`.
- **Telemetry**: `acct_data_export_requested`, `acct_data_export_downloaded`, `acct_deletion_requested`, `acct_deletion_confirmed` {waiting_for_order} (SC-ACCT-004).

## Profile (F-11, US-ACCT-04)
- **States**: FeedView `Profile`. Save shows progress. Saved shows a toast `Profile.Saved`. Pending email shows `Profile.PendingEmail` "Verify <new> to finish". Offline: edits queued, `Profile.Queued` note.
- **AutomationIds**: `Profile.Name`, `Profile.Phone`, `Profile.Email`, `Profile.Email.Change`, `Profile.PendingEmail`, `Profile.PreferredStore`, `Profile.PreferredStore.Change`, `Profile.Dietary.<tag>` (vegan, vegetarian, gluten-free, dairy-free, nut-free; ChipGroup multi-select), `Profile.Save`, `Profile.Saved`, `Profile.Queued`, `Profile.Name.Error`, `Profile.Phone.Error`, `Profile.Email.Error`.
- **Telemetry**: `acct_profile_updated` {fields}, `acct_email_change_requested`.

## Settings (F-11, US-ACCT-06)
- **States**: Value only (local + synced). The Guest note `Settings.GuestNote` reads "Saved on this device".
- **AutomationIds**: `Settings.OrderUpdates.Push`, `Settings.OrderUpdates.Email`, `Settings.OrderUpdates.Sms`, `Settings.Marketing.Push`, `Settings.Marketing.Email`, `Settings.Analytics`, `Settings.GuestNote`, `Settings.PrivacyPolicy`.
- **Telemetry**: `acct_preferences_updated` {category}. `acct_analytics_consent_granted` is emitted only on grant. Nothing is emitted when consent is revoked (NFR-OBS-03).

## PaymentMethods (F-11, US-ACCT-07)
- **States**: FeedView list. None = "No saved cards". Each row: brand, "•••• 1234", expiry, `Default` chip (text), `Expired` chip (text). Add → processor sheet with "Save for next time".
- **AutomationIds**: `PaymentMethods.Add`, `PaymentMethods.Item.<id>`, `PaymentMethods.Item.<id>.Default`, `PaymentMethods.Item.<id>.SetDefault`, `PaymentMethods.Item.<id>.Expired`, `PaymentMethods.Item.<id>.Remove`, `PaymentMethods.Remove.Confirm`, `PaymentMethods.Empty`.
- **Telemetry**: `acct_payment_method_saved`, `acct_payment_method_default_set`, `acct_payment_method_removed` (no card data, constitution VII).

## Favorites (F-12, US-ACCT-05)
- **States**: FeedView list of `FavoriteEntry`. None = `Favorites.Empty` (explains the heart on Menu/ItemDetail + `Favorites.Empty.BrowseMenu`). Item card: photo, name, price, Availability chip (text + icon) at the Pickup Store, plus `Add` (disabled unless Orderable). NoLongerOffered = "No longer available" + Remove.
- **Responsive**: Compact = single-column list. Medium = 2 columns. Expanded = adaptive grid (`ItemsRepeater` + `UniformGridLayout`).
- **AutomationIds**: `Favorites.Item.<menuItemId>`, `Favorites.Item.<menuItemId>.Availability`, `Favorites.Item.<menuItemId>.Add`, `Favorites.Item.<menuItemId>.Remove`, `Favorites.Item.<menuItemId>.NoLongerAvailable`, `Favorites.Empty`, `Favorites.Empty.BrowseMenu`.
- **Telemetry**: `acct_favorites_viewed` {count}, `acct_favorite_added_to_cart` {direct|options}, `acct_favorite_removed`.

## Rewards (F-13, US-ACCT-08)
- **States**: FeedView `LoyaltyAccount` + rewards. Balance, `ProgressBar` to the next tier with text ("35 of 50 points"), rewards list (redeemable state as text), history list, expiry note, and a warning card when ≤ 30 days remain. Unverified email: redeem disabled with a reason.
- **AutomationIds**: `Rewards.Balance`, `Rewards.Progress`, `Rewards.NextTier`, `Rewards.Item.<rewardId>`, `Rewards.Item.<rewardId>.Status`, `Rewards.History`, `Rewards.History.Item.<transactionId>`, `Rewards.Expiry`, `Rewards.ExpiryWarning`, `Rewards.VerifyRequired`.
- **Telemetry**: `acct_rewards_viewed`, `acct_reward_applied` (from 005 checkout via `ILoyaltyService`), `acct_points_credited` (server-side metric; the client logs it on observing it).

## Cross-cutting telemetry
- `acct_secure_storage_unavailable` {platform} (SC-ACCT-005). Emitted at startup if `IKeyValueStorage.IsEncrypted` is false on a non-WASM target.
- SC-ACCT-001 (30% of orders from Members) is computed from 005's `order_submit_succeeded` with an `is_member` property (cross-spec request to 005).
- SC-ACCT-002 denominator: 005 emits `order_save_details_shown`. 006 emits the numerator, `acct_signup_completed` with source=guest_order.
- No event carries email, name, phone, or card data. `MemberId` is never sent. Only a salted, rotating hash is allowed, if Layer 7 requires one.

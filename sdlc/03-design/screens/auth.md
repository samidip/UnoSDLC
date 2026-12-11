# Screens: Sign-in, Account hub & Privacy (group `auth`)

**Specs**: [006-customer-account](../../../specs/006-customer-account/spec.md) · [004-cart](../../../specs/004-cart/spec.md) (merge summary, US-CART-03 S3, IC-02) · **UI contract**: [006 ui-contract](../../../specs/006-customer-account/contracts/ui-contract.md)
**Canvas page**: `auth` · **Boards**: `SignIn-*`, `SignUp-*`, `ResetPassword-*`, `Account-*`, `PrivacyData-*`, `Auth-States` in [canvas/project](../canvas/project/) · **Manifest**: [auth.json](../canvas/manifests/auth.json)
**Data shown**: Member Maya Chen, maya.chen@example.com, (206) 555-0142, preferred Pickup Store Elm Street, Vegetarian. Guest Cart 2 items before sign-in, 3 after the merge. 35 Loyalty Points, 4 Favorites, 2 saved cards (Visa ending 4242 default), order #A123. App version 1.0.0 (142) Debug.

## Mockups

Exported from the [canvas](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) (page: auth). The canvas is the editable source; these PNGs are snapshots.

| Screen | Compact (390) | Expanded (1280) |
|---|---|---|
| Account | [Account-Compact.png](../mockups/auth/Account-Compact.png) | [Account-Expanded.png](../mockups/auth/Account-Expanded.png) |
| PrivacyData | [PrivacyData-Compact.png](../mockups/auth/PrivacyData-Compact.png) | [PrivacyData-Expanded.png](../mockups/auth/PrivacyData-Expanded.png) |
| ResetPassword | [ResetPassword-Compact.png](../mockups/auth/ResetPassword-Compact.png) | [ResetPassword-Expanded.png](../mockups/auth/ResetPassword-Expanded.png) |
| SignIn | [SignIn-Compact.png](../mockups/auth/SignIn-Compact.png) | [SignIn-Expanded.png](../mockups/auth/SignIn-Expanded.png) |
| SignUp | [SignUp-Compact.png](../mockups/auth/SignUp-Compact.png) | [SignUp-Expanded.png](../mockups/auth/SignUp-Expanded.png) |
| States | [Auth-States.png](../mockups/auth/Auth-States.png) | |

**Walking skeleton (interactive)**: `SignIn-Compact`: the show-password toggle is local state (`setState`). Forgot password? → `ResetPassword-Compact`, Create account → `SignUp-Compact`, Sign in → `Account-Compact`. `Account-Compact` rows → `Profile`, `Favorites`, `Orders`, `PaymentMethods`, `Settings`, `PrivacyData` (`-Compact`). The Expanded boards link the same way to `-Expanded`.

**Not in this group**: Profile, Settings, PaymentMethods, Favorites (US-ACCT-04 to 07) are drawn by group `profile`. The hub only links to them and shows a Profile summary in the Expanded detail pane. Rewards (US-ACCT-08, R3, P3) is not drawn, and the hub row `Account.Section.Rewards` stays hidden until R3.

## SignIn (US-ACCT-02)

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Full page with no TabBar. `NavigationBar` "Sign in" with back, store chip hidden. One column: heading, Apple and Google, "or use email" divider, Email, Password (with show/hide), Forgot password?, Sign in, Cart-merge note, Create account at the bottom | `ScrollViewer` + `AutoLayout` (Spacing 16, Padding 16) |
| Expanded | Shell `NavigationView` stays. Centered auth card, max 440 wide, on the background. Adds `SignIn.KeepSignedIn` (WebAssembly only, off by default) | `CardContentControl` `OutlinedCardContentControlStyle`, `MaxWidth="{utu:Responsive Narrow=Infinity, Wide=480}"`, `HorizontalAlignment=Center` |

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Continue with Apple / Google | Button outlined | `OutlinedButtonStyle` (provider glyph via `ControlExtensions.Icon`) | `SignIn.Apple`, `SignIn.Google` |
| Email | TextField | `TextBox` `OutlinedTextBoxStyle`, `InputScope=EmailSmtpAddress`, `InputExtensions.ReturnType=Next`, `AutoFocusNext` | `SignIn.Email` |
| Password + show/hide | TextField + IconButton | `PasswordBox` `OutlinedPasswordBoxStyle` (`PasswordRevealMode` toggled; the toggle's Name switches between "Show password" and "Hide password") | `SignIn.Password` |
| Keep me signed in (Web) | Checkbox | `CheckBox`, `Visibility` via `#if __WASM__` / platform flag | `SignIn.KeepSignedIn` |
| Forgot password? | text link | `TextButtonStyle` → `ResetPassword` (passes email) | `SignIn.ForgotPassword` |
| Sign in | Button filled, full width | `FilledButtonStyle`, progress ring while signing in, fields disabled | `SignIn.Submit` |
| Create account | text link | `TextButtonStyle` → `SignUp` | `SignIn.CreateAccount` |
| Error / throttled | error-container banner | `InfoBar`-style `Border` `ErrorContainerBrush`, `LiveSetting=Assertive` | `SignIn.Error`, `SignIn.Throttled`, `SignIn.Throttled.Reset` |

**States**: Invalid credentials: the generic "Email or password is incorrect…" with no hint about whether the email exists (ACCT-FR-007). Throttled after 5 failures in 15 min: fields and Submit disabled, countdown "Try again in 14:32", Reset password offered (S4). Offline: banner, Submit disabled with the reason, input kept. Signing in: ring on Submit. All are on `Auth-States`.

## SignUp (US-ACCT-01)

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Full page, no TabBar. Apple and Google (no password needed), divider, Name, Email, Password, strength meter + rules, Terms (required) + link, Marketing consent (optional, unchecked), Create account, Sign in link | `ScrollViewer` + `AutoLayout` |
| Expanded | Centered card (max 440). Board shows the post-guest-order prefill (S3) with `SignUp.LinkedOrderNote` "Your order #A123 will be saved to this account" and the Terms validation error, so Submit is disabled | same auth-card family |

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Apple / Google | Button outlined | `OutlinedButtonStyle` | `SignUp.Apple`, `SignUp.Google` |
| Name / Email / Password | TextField | `OutlinedTextBoxStyle` / `PasswordBox`; inline errors | `SignUp.Name`, `SignUp.Email`, `SignUp.Password`, `SignUp.<Field>.Error` |
| Strength meter | 4-segment bar + text "Strength: Fair (2 of 4)" + rule list | `ProgressBar`-like `ItemsRepeater` of segments + `TextBlock` (`LiveSetting=Polite`); text, never color alone | `SignUp.PasswordStrength` |
| Password rules hint | checklist (check = done, circle = tip) | `ItemsRepeater` of icon + `TextBlock` | inside `SignUp.PasswordStrength` |
| Terms (required) | Checkbox + text link | `CheckBox` + `HyperlinkButton` | `SignUp.AcceptTerms`, `SignUp.TermsLink`, `SignUp.AcceptTerms.Error` |
| Marketing consent | Checkbox, **unchecked by default**, separate from Terms | `CheckBox IsChecked=False` | `SignUp.MarketingConsent` |
| Create account | Button filled | `FilledButtonStyle`, `IsEnabled` = `SignUpRules.Validate` | `SignUp.Submit` |
| Linked order note | primary-container note | `Border` `PrimaryContainerBrush` | `SignUp.LinkedOrderNote` |

**States**: Email already registered (S4): neutral panel "This email can't be used for a new account. If it's yours, sign in or reset your password." with no other details (`SignUp.EmailUnavailable`, `.SignIn`, `.Reset`). Success with email: `SignUp.CheckEmail` "Welcome, Maya", verification sent, order now and verify later (`SignUp.CheckEmail.Done`). Both are on `Auth-States`.

## ResetPassword (US-ACCT-02 S3)

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Full page: heading, Email (prefilled from SignIn), info list (single-use, 1 hour; social accounts use their provider), Send reset link, Back to sign in | `AutoLayout` |
| Expanded | Centered card. The board also shows the "after Send" message below it as an annotation | auth-card family |

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Email | TextField | `OutlinedTextBoxStyle` | `ResetPassword.Email` |
| Send reset link | Button filled | `FilledButtonStyle` | `ResetPassword.Submit` |
| Sent confirmation | illustration + text, same copy for any email | `ContentControl` state swap, `LiveSetting=Polite` | `ResetPassword.Sent` |
| Back to sign in | text button | `TextButtonStyle` (back) | `ResetPassword.BackToSignIn` |

## Account hub (F-11)

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Tab root (wordmark header, TabBar). Member header (avatar, name, email, verified line), section list of 64px rows with supporting text, Sign out (outlined), "Signing out removes your personal data from this device", version label. Merge-summary snackbar above the TabBar after sign-in | `ResponsiveView` Narrow: `ListView` of sections, each row a `Navigation.Request` |
| Expanded | List + detail: hub list on the left (max 360, selected row in the secondary-container pill), and on the right the `AccountDetail` region with a Profile summary (Name, Email, Phone, Preferred Pickup Store, Dietary chips, Favorites, Orders and Saved-card tiles, Edit profile). Columns wrap at narrow width | Wide: `Grid` (320 / *) + `ContentControl` `Region.Name="AccountDetail"` (default Profile for Members, Settings for Guests) |

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Avatar, name, email | Avatar + text | `PersonPicture` + `HeadlineSmall` / `BodyMedium` | `Account.Header.Name`, `Account.Header.Email` |
| Unverified banner (not drawn, Maya is verified) | primary-container banner + Resend | `Border` + `TextButtonStyle` | `Account.VerifyBanner`, `Account.VerifyBanner.Resend` |
| Section rows | List rows (navigating) | `ListView` `ListViewItemStyle` | `Account.Section.Profile`, `.Favorites`, `.PaymentMethods`, `.Settings`, `.PrivacyData`, `.Orders` (see open questions) |
| Sign out | Button outlined | `OutlinedButtonStyle` → confirm dialog | `Account.SignOut`, `Account.SignOut.Confirm` |
| Version label (DevPanel entry, 7 taps, Debug only, F035) | label | `TextBlock` with `Tapped` counter | `Account.Version` |
| Detail pane | surface region | `ContentControl` region | `Account.Detail` |
| Merge summary (IC-02) | Snackbar "Signed in. Carts combined: Almond Croissant added, Latte now 2." + View cart | 004 `CartNoticeHost` | `Cart.Notice.Merged` |

**States**: Guest (signed out) is on `Auth-States`: a primary-container card with Sign in / Create account (`Account.SignIn`, `Account.SignUp`), the Settings row ("Saved on this device"), and the version label. Loading uses the FeedView skeleton of the header and rows. An error uses the foundation ErrorState with Retry.

## PrivacyData (US-ACCT-03)

| Width | Layout | Uno intent |
|---|---|---|
| Compact | Pushed page (TabBar kept). Two cards: **Download my data** (description, status chip "Ready – download until Mon, Dec 14", Download file, Request a new export) and **Delete account** (consequence line, D-13 retention text, Delete account). Board shows step 1 of deletion: the consequences Dialog | `AutoLayout` of `CardContentControl`s |
| Expanded | Inside the hub's `AccountDetail` pane (hub list on the left, Privacy and data selected). Board shows step 2: the re-auth Dialog scoped to the pane | nested route `./AccountDetail/PrivacyData` |

| Element | DS component | Uno control · style | AutomationId |
|---|---|---|---|
| Export request / status / download | Button text + status chip (icon + text) + Button tonal | `TextButtonStyle`, `Border` `HCAvailableContainerBrush`, `FilledTonalButtonStyle` | `PrivacyData.Export`, `PrivacyData.Export.Status`, `PrivacyData.Export.Download` |
| Delete account | Button outlined | `OutlinedButtonStyle` | `PrivacyData.Delete` |
| Consequences dialog: lose 35 points (pending too), history, 4 Favorites, 2 saved cards; data deleted within 30 days; orders kept 7 years, anonymized (D-13) | Dialog | `ContentDialog` `MaterialContentDialogStyle` | `PrivacyData.Delete.Consequences`, `.Continue`, `.Cancel` |
| Re-auth dialog: password or Apple / Google, then Delete permanently | Dialog + TextField + Buttons | `ContentDialog` + `PasswordBox` | `PrivacyData.Reauth.Password`, `.Reauth.Apple`, `.Reauth.Google`, `.Reauth.Error`, `PrivacyData.Delete.Confirm` |
| Waiting for active order | low-stock container note (icon + text) | `Border` `HCLowStockContainerBrush` | `PrivacyData.Delete.Waiting` |

**States**: Deletion waiting for order #A123 (S4) is on `Auth-States`. Done: signed out everywhere → `-/Main/Account` Guest view (`PrivacyData.Delete.Done` snackbar). Export statuses: Requested, Processing, Ready, Expired (text). Offline: export and delete are disabled with "Needs a connection".

## Auth-States board

Row 1: SignIn invalid credentials · SignIn too many attempts · ResetPassword sent · SignIn offline. Row 2: Account signed out (Guest) · SignUp email already registered · SignUp check your email · PrivacyData deletion waiting for active order.

## Stories covered

| Story | Scenarios | Compact | Expanded |
|---|---|---|---|
| US-ACCT-01 | S1 fields, strength, terms; S2 Apple/Google; S3 prefill + linked order; S4 email unavailable; S5 marketing unchecked | SignUp-Compact, Auth-States | SignUp-Expanded |
| US-ACCT-02 | S1 sign in + Cart merge; S3 reset (same response); S4 throttle; S5 sign out; S6 keyboard and autofill (Expanded) | SignIn-Compact, ResetPassword-Compact, Account-Compact, Auth-States | SignIn-Expanded, ResetPassword-Expanded, Account-Expanded |
| US-ACCT-03 | S1 export + download; S2 consequences + re-auth; S3 retention text (D-13); S4 waiting for order | PrivacyData-Compact, Auth-States | PrivacyData-Expanded |
| US-ACCT-04 | Profile summary only (full form in group `profile`) | Account-Compact (row) | Account-Expanded (detail pane) |
| US-CART-03 | S3 merge summary on sign-in (IC-02) | Account-Compact | Account-Expanded |

## Kit requests and open questions

- **Kit**: a provider-button pattern (Apple and Google glyphs) is needed. The boards use outlined Buttons with text only. Provider brand marks must follow the Apple and Google guidelines in Layer 4.
- **Kit**: `KitTopBar` cannot hide the Cart badge. Auth pages keep it, which is acceptable.
- **DS Dialog**: the `actions` prop shape is not documented in ds-components.md, so the dialog actions are drawn as Buttons inside the Dialog children. The Designer should check the render.
- **AutomationId gap**: the contract has no ID for an "Order history" row in the hub. The boards use `Account.Section.Orders`. Either add it to the 006 ui-contract or drop the row (Orders is already a tab).
- **Merge notice**: `Cart.Notice.Merged` is a 004 ID shown by `CartNoticeHost` over the Account screen after sign-in. Confirm the copy pattern with 004 ("Carts combined: {added}, {changed}").
- **Sign-out confirm**: `Account.SignOut.Confirm` is in the contract but not drawn. It uses the standard dialog "Sign out? Your Cart stays on your account."

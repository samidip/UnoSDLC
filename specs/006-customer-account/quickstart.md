# Quickstart: Customer Account (006, ACCT)

Run and validate every story in `DataMode=Mock` with the Uno App MCP. Conventions and DevPanel come from the
[foundation plan](../../sdlc/02-planning/foundation/plan.md). AutomationIds are listed in
[contracts/ui-contract.md](contracts/ui-contract.md).

## 1. Prerequisites
- Foundation F001–F038 complete. 006 Phase 1–2 tasks done (FCR-1..7 accepted).
- `src/HearthCrumb/appsettings.development.json`: `"DataMode": "Mock"`.
- Unit tests green: `dotnet test tests/HearthCrumb.Core.Tests --filter FullyQualifiedName~Account` and
  `dotnet test tests/HearthCrumb.Data.Tests --filter FullyQualifiedName~Account`.

## 2. Seeded Members (`src/HearthCrumb.Data/Mock/Seed/members.json`)

| Seed | Sign-in | Data | Used by |
|---|---|---|---|
| **Rosa** | `rosa@example.com` / `CroissantLover1!` (email, verified) | Preferred store Elm Street; dietary none; 3 Favorites: `butter-croissant`, `sourdough-loaf`, and `retired-rye-loaf` (not on the menu); **140 points**, last activity 11 months 5 days before `MockClock` now; history of 4 transactions | US2, US4, US5, US8 |
| **Daniel** | `daniel@example.com` / `EventCakes2026!` (email, verified) | 2 saved cards: Visa 4242 12/2028 (default), Mastercard 4444 01/2025 (expired); 1 active order (Received) owned by 005 seed | US3 S4, US7 |
| **Maya** | `maya@example.com` / `QuickCoffee99` (email, **unverified**) | No favorites, 0 points | US3 S1–S3, verification banner |
| **Apple/Google** | Mock "Social" provider: `apple-sub-001` (`relay@privaterelay.example`), `google-sub-001` (`sam.g@example.com`) | Created on first use | US1 S2 |

Mock passwords exist only in the seed. Throttle and reset tokens use `MockClock`.

## 3. DevPanel (Debug) controls for 006 (`DevPanel.Account.<Action>`, FCR-5)
Open: Account tab → tap `Account.Version` 7 times.

| Action | AutomationId | Effect |
|---|---|---|
| Outbox | `DevPanel.Account.Outbox` | Lists mock emails (verification, reset, email-change notice, export ready) |
| Verify email | `DevPanel.Account.VerifyEmail` | Completes the latest verification link |
| Open reset link | `DevPanel.Account.OpenResetLink` | Uses the latest reset token (second use fails) |
| Complete data requests | `DevPanel.Account.CompleteDataRequests` | Export → Ready; Deletion → Completed (if unblocked) |
| Expire session | `DevPanel.Account.ExpireSession` | Next refresh fails → Guest |
| Credit points | `DevPanel.Account.CreditPoints` | +N points to the signed-in Member |
| Set now | `DevPanel.SetNow` (foundation) | Advance time: throttle window, 90-day session, expiry warning |
| Advance order | `DevPanel.AdvanceOrderStatus` (foundation) | Picked Up → points credit; Cancelled → restore |
| Set availability | `DevPanel.SetAvailability` (foundation) | e.g. `sourdough-loaf` SoldOut at Elm Street |

## 4. Start the app (Uno App MCP)
```
uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: "net10.0-desktop", connectionTimeoutSeconds: 120)
```
Repeat per platform with `net10.0-browserwasm` and `net10.0-android` (`uno_app_close` between them). For each story, capture
screenshots at **compact (390×844)** and **expanded (1280×800)**. Desktop/WASM: resize the window. Android: phone + tablet emulator.
Use `uno_app_find_elements` by AutomationId and assert text/state. After XAML edits, use `uno_app_hot_reload_status`, not a rebuild.

## 5. Story validation (Independent Tests)

### US-ACCT-01 Create an account
1. `Main.Tab.Account` → `Account.SignUp`. Tap `SignUp.Submit` while it is disabled and check that the `SignUp.*.Error` fields show the required errors (S1).
2. Type `short` into `SignUp.Password` → `SignUp.PasswordStrength` reads "Too short". Then `Bakery-Lover-2026` → "Strong".
3. Fill name/email `new@example.com`, check `SignUp.AcceptTerms`; assert `SignUp.MarketingConsent` is unchecked (S5) → Submit → `SignUp.CheckEmail`. DevPanel Outbox shows a verification email (S1).
4. Sign out, then `SignUp.Apple` → signed in, Account header shows the relay email; Profile has no password option (S2). Repeat with `SignUp.Google`.
5. Sign up with `rosa@example.com` → `SignUp.EmailUnavailable` with SignIn/Reset only (S4).
6. S3 (with 005): place a guest order, accept "Save your details" on OrderConfirmation → `SignUp.Name`/`SignUp.Email` prefilled, `SignUp.LinkedOrderNote` visible; after sign-up, the order appears in Orders.
7. "Second device": `uno_app_close`, start on `net10.0-browserwasm`, sign in as the new Member → profile name matches.

### US-ACCT-02 Sign in / stay / out / reset
1. Guest on Menu → favorite heart (002) or `Account.SignIn` → sign in as Rosa → you return to the starting screen, and a Guest cart line is merged (S1, with 004).
2. `uno_app_close` + `uno_app_start` → `Account.Header.Name` = Rosa (S2). `DevPanel.SetNow` +91 days, restart → Guest.
3. `SignIn.ForgotPassword` → `ResetPassword.Email` = `nobody@example.com` and then `rosa@example.com` → identical `ResetPassword.Sent` text. `DevPanel.Account.OpenResetLink` twice → the second use fails (S3).
4. Wrong password 5× → the 6th try shows `SignIn.Throttled` + `SignIn.Throttled.Reset` (S4).
5. `Account.SignOut` → `Account.SignIn` visible; Favorites/Profile caches are gone; Back does not reveal Member pages (S5).
6. Desktop/WASM: focus `SignIn.Email`, type, Enter → focus moves to `SignIn.Password`, Enter submits (S6). Manual check with a browser password manager on WASM.

### US-ACCT-03 Export & delete
1. Sign in as Maya → `Account.Section.PrivacyData` → `PrivacyData.Export` → status "Requested". `DevPanel.Account.CompleteDataRequests` → `PrivacyData.Export.Download` opens a JSON containing profile, preferences, favorites, loyalty, orders (S1).
2. `PrivacyData.Delete` → `PrivacyData.Delete.Consequences` lists points/history/saved payments → `PrivacyData.Delete.Continue` → `PrivacyData.Reauth.Password` wrong → `PrivacyData.Reauth.Error`; correct → `PrivacyData.Delete.Confirm` (S2).
3. After confirm → Guest on Account tab, back stack cleared. Signing in as Maya fails. The DevPanel shows the request `Scheduled` with due date +30 days. Mock anonymized order records keep totals, with no name/email (S3).
4. Sign in as Daniel (active order) → delete → `PrivacyData.Delete.Waiting` (S4).

### US-ACCT-04 Profile & preferences
1. Rosa → `Account.Section.Profile` → edit `Profile.Name`, `Profile.Phone` → `Profile.Save` → `Profile.Saved`. Checkout (005) contact shows the new values (S1).
2. `Profile.Email.Change` → `rosa.new@example.com` → `Profile.PendingEmail`. The Outbox has a verify mail to the new address and a notice to the old one. VerifyEmail → the email is replaced (S2).
3. Select `Profile.Dietary.gluten-free`, Save → Menu shows the removable Gluten-Free filter (002). Restart on WASM → same (S3).
4. `Profile.PreferredStore.Change` → StorePicker → Elm Street. Clear the device Pickup Store (fresh WASM profile), sign in → the StoreChip shows Elm Street (S4).

### US-ACCT-05 Favorites
1. `DevPanel.SetAvailability` `sourdough-loaf` SoldOut at Elm Street. Rosa → `Account.Section.Favorites` → 3 items. `Favorites.Item.sourdough-loaf.Availability` reads "Sold out", and its Add is disabled (S1).
2. `Favorites.Item.butter-croissant.Add` → added directly (no required options) or ItemDetail opens for items with required options (S2).
3. `Favorites.Item.retired-rye-loaf.NoLongerAvailable` visible → Remove → gone (S3).
4. Sign in as Maya → `Favorites.Empty` (S4).

### US-ACCT-06 Notifications & privacy
1. Guest → `Account.Section.Settings` → OrderUpdates toggles on, Marketing toggles off, `Settings.GuestNote` visible (S1, S3).
2. Toggle `Settings.Analytics` off → the app log shows no further non-essential `acct_*`/`menu_*` events (S2). Sign in as Rosa → the setting syncs (check on WASM).
3. Restart as Guest → the toggles persist on the device (S3).

### US-ACCT-07 Payment methods
1. Daniel → `Account.Section.PaymentMethods` → Visa 4242 has the `Default` chip, and Mastercard 4444 has the `Expired` chip (S4).
2. `PaymentMethods.Add` → processor test sheet → card 4111 with "Save for next time" → the row shows brand/last4/expiry only (S1).
3. `PaymentMethods.Item.<id>.SetDefault` on the new card → Checkout preselects it (S2). With only the expired card as default, Checkout preselects none (S4).
4. Remove → confirm → gone. Signing in on WASM shows it gone (S3).

### US-ACCT-08 Rewards
1. Rosa → `Account.Section.Rewards` → `Rewards.Balance` 140, `Rewards.NextTier` "60 points to 200", history, and `Rewards.ExpiryWarning` visible (last activity ≥ 11 months, S2/S4).
2. Place a $25.40 pre-tax order (005), `DevPanel.AdvanceOrderStatus` → PickedUp → within one refresh the balance is 165 (S1).
3. At checkout apply the 50-point reward → $0 line. The balance is unchanged until Place Order, and is −50 after. Cancel (D-07) → restored (S3).

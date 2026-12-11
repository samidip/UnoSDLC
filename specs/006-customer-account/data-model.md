# Data Model: Customer Account (006, ACCT)

**Plan**: [plan.md](plan.md) · **Conventions**: [foundation plan](../../sdlc/02-planning/foundation/plan.md#conventions)

All types are C# immutable `record`s in `src/HearthCrumb.Core/Models/` (namespace
`HearthCrumb.Core.Models`), named per the [glossary](../../sdlc/01-requirements/glossary.md).
Collections are `IImmutableList<T>`/`IImmutableSet<T>`. Identifiers are strongly typed
`readonly record struct`s (`MemberId`, `DataRequestId`, …). Money uses foundation `Money`.

**Referenced, not defined here**: `MenuItem`, `MenuItemId`, `DietaryTag`, `Availability` (see
`specs/002-menu/data-model.md`); `Store`, `StoreId` (see `specs/003-stores/data-model.md`); `Cart`
(see `specs/004-cart/data-model.md`); `Order`, `OrderId`, `OrderStatus`, `CustomerContact` (see
`specs/005-order/data-model.md`).

## Owned entities

### Member (session projection), `Models/Member.cs`
The signed-in Customer as seen by the rest of the app. This is the `SignIn` route result and the
`EntityMessage<Member>` payload.

| Field | Type | Rules |
|---|---|---|
| Id | `MemberId` | = `CustomerAccount.Id` |
| DisplayName | `string` | from Profile.Name |
| Email | `string` | |
| IsEmailVerified | `bool` | false → reminder banner, can't change email or redeem rewards (edge case, ACCT-FR-002) |
| PreferredStoreId | `StoreId?` | for 003 default Pickup Store (US-ACCT-04 S4) |
| SignInMethod | `AuthProvider` | |

### CustomerAccount, `Models/CustomerAccount.cs`
| Field | Type | Rules |
|---|---|---|
| Id | `MemberId` | |
| Status | `AccountStatus` | `Active`, `PendingDeletion`, `Deleted` (state machine below) |
| CreatedAt | `DateTimeOffset` | |
| IsEmailVerified | `bool` | ACCT-FR-002 |
| Identities | `IImmutableList<AuthIdentity>` | ≥ 1 |
| TermsAcceptedAt | `DateTimeOffset` | required at sign-up (US-ACCT-01 S1) |
| DeletionRequestedAt | `DateTimeOffset?` | set when Status = PendingDeletion |

### AuthIdentity, `Models/CustomerAccount.cs`
| Field | Type | Rules |
|---|---|---|
| Provider | `AuthProvider` | `Email`, `Apple`, `Google` (D-08, ACCT-FR-001) |
| Subject | `string` | email for `Email`; provider `sub` otherwise. Apple "Hide my email" relay = separate identity (edge case) |
| HasPassword | `bool` | true only for `Email` (US-ACCT-01 S2: social = no password) |

### Profile, `Models/Profile.cs`
| Field | Type | Rules |
|---|---|---|
| Name | `string` | 1–80 chars, required (ACCT-FR-011) |
| Email | `string` | RFC 5322 basic check (`ProfileRules.IsValidEmail`) |
| PendingEmail | `string?` | set on email change; replaces Email only after verification; old address notified (US-ACCT-04 S2) |
| Phone | `string?` | E.164 after normalization (`ProfileRules.NormalizePhone`), US numbers (D-11) |
| PreferredStoreId | `StoreId?` | 003 Store |
| DietaryPreferences | `IImmutableSet<DietaryTag>` | 002 enum. Menu pre-applies them as removable filters (US-ACCT-04 S3) |
| UpdatedAt | `DateTimeOffset` | last-write-wins for offline edits (R-12) |

### Preferences, `Models/Preferences.cs`
| Field | Type | Default (US-ACCT-06 S1) |
|---|---|---|
| OrderUpdates | `ChannelSet(Push, Email, Sms)` | all `true` |
| Marketing | `ChannelSet(Push, Email, Sms=false fixed)` | all `false` (ACCT-FR-004) |
| AnalyticsConsent | `bool` | `true` (US launch, research R-08) |
| MarketingConsentAt | `DateTimeOffset?` | timestamp when marketing consent was last granted |
| UpdatedAt | `DateTimeOffset` | |

`Preferences.Default` is the static default. Guests store Preferences on the device (US-ACCT-06 S3).
Members sync them through `IAccountService`.

### Favorite, `Models/Favorite.cs`
| Field | Type | Rules |
|---|---|---|
| MenuItemId | `MenuItemId` | key. Unique per Member |
| AddedAt | `DateTimeOffset` | list order: newest first |

`FavoriteEntry` (presentation-ready, built by `FavoriteRules.Classify`): `Favorite`, `MenuItem?`,
`Availability?`, `FavoriteState { Orderable, Unavailable, NoLongerOffered }` (US-ACCT-05 S1–S3).

### LoyaltyAccount / LoyaltyTransaction / Reward, `Models/Loyalty.cs`
| LoyaltyAccount field | Type | Rules |
|---|---|---|
| Balance | `int` | ≥ 0 |
| LastActivityAt | `DateTimeOffset` | earn or redeem resets the 12-month expiry (D-10) |
| PendingRedemption | `AppliedReward?` | reserved at checkout; deducted on order placement |
| History | `IImmutableList<LoyaltyTransaction>` | newest first |

| LoyaltyTransaction field | Type |
|---|---|
| Id | `string` |
| Kind | `LoyaltyTransactionKind { Earn, Redeem, Restore, Expire, Forfeit }` |
| Points | `int` (signed) |
| OrderId | `OrderId?` |
| OccurredAt | `DateTimeOffset` |

| Reward field | Type | Rules |
|---|---|---|
| Id | `RewardId` | |
| Name | `LocalizedText` | |
| PointsCost | `int` | one of the tiers 50 / 100 / 200 (D-10) |
| Kind | `RewardKind { FreeItem, Discount }` | |
| MenuItemId / Discount | `MenuItemId?` / `Money?` | |

`AppliedReward(RewardId, PointsCost, Money Value)` is what 005 adds to the checkout quote.

### SavedPaymentMethod, `Models/SavedPaymentMethod.cs`
| Field | Type | Rules |
|---|---|---|
| Id | `string` | |
| ProcessorTokenRef | `string` | opaque processor reference. **Never** a card number (NFR-SEC-01, ACCT-FR-015) |
| Brand | `CardBrand { Visa, Mastercard, Amex, Discover, Other }` | |
| Last4 | `string` | exactly 4 digits |
| ExpiryMonth / ExpiryYear | `int` / `int` | |
| IsDefault | `bool` | at most one per Member |

### DataRequest, `Models/DataRequest.cs`
| Field | Type | Rules |
|---|---|---|
| Id | `DataRequestId` | |
| Kind | `DataRequestKind { Export, Deletion }` | |
| Status | `DataRequestStatus` | state machine below |
| RequestedAt | `DateTimeOffset` | |
| DueBy | `DateTimeOffset` | Export: +72 h. Deletion: +30 days (`DataRetentionRules`) |
| DownloadUrl / DownloadExpiresAt | `Uri?` / `DateTimeOffset?` | Export when Ready (7-day link) |
| BlockedByOrderId | `OrderId?` | Deletion waiting for an active order (US-ACCT-03 S4) |

### Requests and results, `Models/AuthRequests.cs`
`SignUpRequest(Name, Email, Password, AcceptTerms, MarketingConsent, GuestOrderLinkToken?)`,
`SignUpPrefill(Name, Email, Phone?, GuestOrderLinkToken)` (from 005 `CustomerContact`, ACCT-FR-003),
`SignInRequest(ReturnHint?)`, `AuthResult { Succeeded, InvalidCredentials, Throttled(TimeSpan RetryAfter), EmailUnavailable, Failed }`,
`PasswordStrength { TooShort, Weak, Fair, Strong }`, `ReauthToken(string Value, DateTimeOffset ExpiresAt)`.

## Relationships

```mermaid
erDiagram
  CustomerAccount ||--|{ AuthIdentity : "signs in with"
  CustomerAccount ||--|| Profile : has
  CustomerAccount ||--|| Preferences : has
  CustomerAccount ||--o{ Favorite : saves
  Favorite }o--|| MenuItem : "refers to (002)"
  CustomerAccount ||--o| LoyaltyAccount : earns
  LoyaltyAccount ||--o{ LoyaltyTransaction : records
  LoyaltyTransaction }o--o| Order : "for (005)"
  CustomerAccount ||--o{ SavedPaymentMethod : stores
  CustomerAccount ||--o{ DataRequest : files
  Profile }o--o| Store : "preferred (003)"
```

## State machines

### Account status (ACCT-FR-009, ACCT-FR-010, D-13)
```mermaid
stateDiagram-v2
  [*] --> Active : sign-up (email unverified flag false until verified)
  Active --> PendingDeletion : deletion confirmed with re-auth\n(all sessions revoked, sign-in fails)
  PendingDeletion --> Deleted : personal data erased ≤ 30 days\norders anonymized, kept 7 years
  Deleted --> [*]
```
There is no way back from `PendingDeletion` in the app, because every session is revoked. Pending points are forfeited (`Forfeit` transaction, edge case).

### DataRequest
```mermaid
stateDiagram-v2
  [*] --> Requested
  Requested --> Processing : export job started
  Processing --> Ready : file built ≤ 72 h (downloadUrl)
  Ready --> Expired : 7 days after Ready
  Requested --> WaitingForActiveOrder : deletion while order Received/Preparing/ReadyForPickup
  WaitingForActiveOrder --> Scheduled : order PickedUp or Cancelled
  Requested --> Scheduled : deletion, no active order
  Scheduled --> Completed : erased ≤ 30 days after confirmation
  Expired --> [*]
  Completed --> [*]
```

## Rule classes (`src/HearthCrumb.Core/Rules/`, pure, exhaustively unit-tested)

| Class | Enforces | Key members |
|---|---|---|
| `PasswordRules` | ACCT-FR-001, US-ACCT-01 S1 | `MinLength = 10`, `MaxLength = 128`; `Evaluate(pw) → PasswordStrength` (TooShort < 10; score = character classes + (len ≥ 14) + (len ≥ 18); Weak ≤ 1, Fair 2–3, Strong ≥ 4); `IsAcceptable(pw, email)` = length ok and pw ≠ email |
| `SignUpRules` | ACCT-FR-001, ACCT-FR-004 | `Validate(SignUpRequest) → errors` (name, email, password, terms required); `DefaultMarketingConsent = false` |
| `SignInThrottleRules` | ACCT-FR-007, US-ACCT-02 S4 | `MaxFailures = 5`, `Window = 15 min`; `Evaluate(failures[], now) → (Allowed \| Blocked(retryAfter))` |
| `SessionRules` | ACCT-FR-006, US-ACCT-02 S2 | `InactivityLimit = 90 days`; `IsExpired(lastActivity, now)`; `PersistAcrossBrowserSessions(isWeb, keepSignedIn)` |
| `ProfileRules` | ACCT-FR-011, ACCT-FR-002 | `IsValidEmail`, `NormalizePhone` (US E.164), `ApplyEmailChange(profile, newEmail) → PendingEmail` |
| `FavoriteRules` | ACCT-FR-012 | `Classify(favorite, menuItem?, availability?) → FavoriteEntry`; `CanAddDirectly(menuItem)` = no required Option Groups |
| `PaymentMethodRules` | ACCT-FR-015, US-ACCT-07 S2/S4 | `IsExpired(method, today)` (after last day of expiry month); `CheckoutDefault(methods, today)` = default if not expired, else none |
| `DataRetentionRules` | ACCT-FR-009, ACCT-FR-010, D-13 | `ExportDueBy = +72 h`; `PersonalDataDeleteBy = confirmedAt + 30 days`; `OrderRetention = 7 years anonymized`; `IsActiveOrder(OrderStatus)` |
| `LoyaltyRules` | ACCT-FR-013, D-10 | `PointsFor(Money preTaxAfterDiscounts) = floor(dollars)`; `Tiers = [50, 100, 200]`; `NextTier(balance)`/`ProgressToNextTier`; `CanRedeem(account, reward, isEmailVerified)`; `ExpiresOn(lastActivity) = +12 months`; `ShouldWarnExpiry(now) = now ≥ ExpiresOn − 30 days`; `RestoreOnCancel(transaction)` |

## Services (interfaces in `src/HearthCrumb.Core/Services/`)

| Interface | Members (all async, `CancellationToken`) |
|---|---|
| `IAuthService` (006) | `CurrentMember`, `RestoreSessionAsync`, `SignUpAsync(SignUpRequest)`, `SignUpWithProviderAsync(AuthProvider, SignUpPrefill?)`, `SignInAsync(email, password, keepSignedIn)`, `SignInWithProviderAsync(AuthProvider)`, `SignOutAsync`, `RequestPasswordResetAsync(email)`, `ResendVerificationAsync`, `ReauthenticateAsync(password \| provider) → ReauthToken` |
| `IIdentityService` (006, **FCR-2**) | Backend for the Uno custom provider: `SignUp`, `SignIn`, `SignInWithProvider`, `Refresh`, `SignOut`, `RequestPasswordReset`, `Reauthenticate` → tokens |
| `IAccountService` (006) | `GetProfileAsync`, `UpdateProfileAsync`, `ChangeEmailAsync`, `GetPreferencesAsync`, `UpdatePreferencesAsync`, `GetSavedPaymentMethodsAsync`, `SavePaymentMethodAsync(processorTokenRef, brand, last4, expiry)`, `SetDefaultPaymentMethodAsync`, `RemovePaymentMethodAsync`, `GetCheckoutPaymentDefaultAsync` (for 005), `RequestExportAsync`, `RequestDeletionAsync(ReauthToken)`, `GetDataRequestsAsync` |
| `IFavoritesService` (006) | `GetFavoritesAsync`, `IsFavoriteAsync(MenuItemId)`, `ToggleAsync(MenuItemId)` (called by 002 US-MENU-07), `RemoveAsync(MenuItemId)` |
| `ILoyaltyService` (006) | `GetAccountAsync`, `GetRewardsAsync`, `GetSummaryAsync` (for 001 US-HOME-05), `ApplyRewardAsync(RewardId) → AppliedReward` / `ReleaseRewardAsync` (for 005 checkout) |

## Messages published (`EntityMessage<T>` via `IMessenger`)

| Message | When | Consumers |
|---|---|---|
| `EntityMessage<Member>(Created)` | sign-in, sign-up, session restore | 004 Cart merge (US-CART-03), 003 default Pickup Store, 002 dietary filters, 001 greeting |
| `EntityMessage<Member>(Deleted)` | sign-out, account deletion, refresh failure | all areas drop Member data (ACCT-FR-008) |
| `EntityMessage<Profile>(Updated)` | profile saved | 002 (dietary), 003 (preferred store), 005 (checkout contact) |
| `EntityMessage<Preferences>(Updated)` | settings changed | 005 notification channels (US-ORDER-07), telemetry consent |
| `EntityMessage<Favorite>(Created\|Deleted)` | toggle/remove | 002 heart state, Favorites list |
| `EntityMessage<SavedPaymentMethod>(Created\|Updated\|Deleted)` | save/default/remove | 005 checkout |
| `EntityMessage<LoyaltyAccount>(Updated)` | credit/redeem/restore/expire | 001 snapshot, Rewards |

Consumed: `EntityMessage<Order>(Updated)` from 005 (PickedUp → credit points, Cancelled → restore,
terminal → unblock deletion).

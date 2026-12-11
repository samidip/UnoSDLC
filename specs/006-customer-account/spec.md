# Feature Specification: Customer Account

**Feature Branch**: `006-customer-account`  
**Area Code**: `ACCT`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Customers can optionally create an account, sign in on any device, manage profile and preferences (preferred store, dietary needs), see favorites, save payment methods, control notification and privacy settings, earn loyalty points and rewards, and delete their account and data."

**Personas**: Rosa (P-3), Daniel (P-2), Maya (P-1) · **Depends on**: none (enhances 001, 002, 004, 005)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create an account (Priority: P1)

**Story ID**: `US-ACCT-01`

As a customer, I want to create an account with email and password, Apple, or Google, either
on its own or right after a guest order, so my orders and preferences follow me across devices.

**Why this priority**: Enables history, sync, and loyalty (G-3). Guest checkout keeps it
optional (D-02).

**Independent Test**: Create an account with email and password. Verify the email. Sign in on a
second device and the profile is there. Repeat with Apple and Google.

**Acceptance Scenarios**:

1. **Given** the sign-up screen, **When** the customer chooses email, **Then** name, email, password (minimum 10 characters, strength shown), and consent to terms are required, and a verification email is sent.
2. **Given** the sign-up screen, **When** the customer chooses Apple or Google, **Then** the account is created from the provider's identity, with no password (D-08).
3. **Given** a Guest who just ordered, **When** they accept "Save your details", **Then** sign-up is pre-filled with their order contact info and the order is linked (ORDER-FR-014).
4. **Given** an email already registered, **When** signing up, **Then** the customer is offered sign-in or password reset instead, without revealing more account details.
5. **Given** sign-up, **When** optional marketing consent is shown, **Then** it is unchecked by default and separate from terms consent.

---

### User Story 2 - Sign in, stay signed in, sign out, reset password (Priority: P1)

**Story ID**: `US-ACCT-02`

As a Member, I want to sign in on any of my devices, stay signed in, sign out when I want, and
reset a forgotten password, so access is easy and secure.

**Why this priority**: Required for every Member feature.

**Independent Test**: Sign in, restart the app, and you're still signed in. Sign out and the
device returns to Guest. "Forgot password" emails a reset link that works once.

**Acceptance Scenarios**:

1. **Given** valid credentials, **When** the customer signs in, **Then** they reach where they started and their Cart merges (US-CART-03).
2. **Given** a signed-in Member, **When** the app restarts, **Then** they remain signed in for up to 90 days of inactivity.
3. **Given** "Forgot password", **When** the customer enters their email, **Then** a single-use reset link valid for 1 hour is sent. The response is the same whether or not the email exists.
4. **Given** 5 failed sign-in attempts in 15 minutes, **When** another attempt is made, **Then** sign-in is temporarily slowed or blocked, with a message offering password reset.
5. **Given** a signed-in Member, **When** they sign out, **Then** personal data is removed from the device and the app returns to Guest mode.
6. **Given** a sign-in form on desktop/Web, **When** using the keyboard, **Then** password managers and autofill work and fields advance on Enter.

---

### User Story 3 - Delete my account and export my data (Priority: P1)

**Story ID**: `US-ACCT-03`

As a Member, I want to download my data and permanently delete my account from within the app,
so I stay in control of my personal information.

**Why this priority**: Required by app store policy when account creation exists
(NFR-COMP-01) and by privacy law (NFR-SEC-04). Must ship with US-ACCT-01.

**Independent Test**: Request export and receive a file with profile, preferences, and orders.
Delete the account. Sign-in then fails, and order records are anonymized per D-13.

**Acceptance Scenarios**:

1. **Given** account settings, **When** the Member chooses "Download my data", **Then** a machine-readable export of profile, preferences, favorites, loyalty, and order history is delivered within 72 hours, with an in-app download link.
2. **Given** account settings, **When** the Member chooses "Delete account", **Then** consequences are explained (loses points, history, saved payments) and re-authentication is required to confirm.
3. **Given** confirmed deletion, **When** processed, **Then** the Member is signed out everywhere, personal data is deleted within 30 days, and order records are retained only in anonymized form (D-13).
4. **Given** an active order exists, **When** deletion is requested, **Then** the Member is told deletion completes after the order is finished.

---

### User Story 4 - Manage my profile and preferences (Priority: P2)

**Story ID**: `US-ACCT-04`

As a Member, I want to edit my name, phone, email, preferred Pickup Store, and dietary
preferences, so the app is tailored to me and checkout is pre-filled.

**Why this priority**: Improves the experience. Not needed to place a first order.

**Independent Test**: Set dietary preference "Gluten-Free" and preferred store "Elm Street". The
Menu pre-filters (US-MENU-06) and the store is pre-selected on a new device.

**Acceptance Scenarios**:

1. **Given** the profile, **When** the Member edits name or phone, **Then** changes save and are used at the next checkout.
2. **Given** an email change, **When** saved, **Then** the new email must be verified before it replaces the old one, and the old address is notified.
3. **Given** dietary preferences, **When** saved, **Then** the Menu pre-applies them as removable filters on all devices.
4. **Given** a preferred store, **When** set, **Then** it becomes the default Pickup Store on any new device.

---

### User Story 5 - See my favorites (Priority: P2)

**Story ID**: `US-ACCT-05`

As a regular, I want a Favorites list showing each item's current availability at my store, so I
can quickly order what I love.

**Why this priority**: High value for Rosa's routine. Needs US-MENU-07 favorites toggling.

**Independent Test**: Favorite 3 items, one Sold Out at the current store. Favorites lists all 3
with availability, and the sold-out one can't be added.

**Acceptance Scenarios**:

1. **Given** a Member with Favorites, **When** they open Favorites, **Then** each item shows photo, name, price, and Availability at the Pickup Store.
2. **Given** an available favorite, **When** the Member chooses "Add", **Then** the item opens with options (or is added directly if it has no required options).
3. **Given** a favorite no longer on the menu, **When** shown, **Then** it is marked "No longer available" with an option to remove it.
4. **Given** no Favorites, **When** opened, **Then** an empty state explains how to add them.

---

### User Story 6 - Control notifications and privacy (Priority: P2)

**Story ID**: `US-ACCT-06`

As a customer, I want to choose how I'm notified (push, email, SMS) about orders and offers, and
whether analytics may be collected, so the app respects my preferences.

**Why this priority**: Needed for US-ORDER-07 fallback and consent-aware telemetry (NFR-OBS-03).

**Independent Test**: Turn off marketing email and analytics. No marketing email is sent and
analytics events stop. Order updates continue.

**Acceptance Scenarios**:

1. **Given** settings, **When** opened, **Then** separate toggles exist for order updates (push/email/SMS) and marketing (push/email), with order updates on by default and marketing off.
2. **Given** an analytics consent toggle, **When** turned off, **Then** non-essential analytics stop immediately on that device and the preference syncs for Members.
3. **Given** a Guest, **When** opening settings, **Then** analytics and notification preferences are available and stored on the device.

---

### User Story 7 - Save payment methods (Priority: P2)

**Story ID**: `US-ACCT-07`

As a Member, I want to save a card securely and choose a default, so checkout is one step.

**Why this priority**: Speeds up repeat checkout (SC-ORDER-001). Wallets cover much of this in R1.

**Independent Test**: Save a test card during checkout. Next checkout it's pre-selected showing
brand and last 4. Removing it removes it from all devices.

**Acceptance Scenarios**:

1. **Given** checkout or settings, **When** the Member adds a card with "Save for next time", **Then** it is stored by the payment processor and only brand, last 4, and expiry are shown in the app (NFR-SEC-01).
2. **Given** multiple saved cards, **When** the Member sets a default, **Then** it is pre-selected at checkout.
3. **Given** a saved card, **When** removed, **Then** it is deleted from the processor and disappears on all devices.
4. **Given** an expired saved card, **When** checkout starts, **Then** it is flagged and not pre-selected.

---

### User Story 8 - Earn and redeem loyalty rewards (Priority: P3)

**Story ID**: `US-ACCT-08`

As a regular, I want to earn points on every order and redeem them for rewards, so I'm rewarded
for coming back.

**Why this priority**: R3 engagement feature (D-10).

**Independent Test**: Place a $25 order and 25 points are credited after pickup. With 50+ points,
redeem a reward at checkout and the reward is applied at $0, with points deducted.

**Acceptance Scenarios**:

1. **Given** a Member's order is Picked Up, **When** completed, **Then** 1 point per whole dollar (pre-tax, after discounts) is credited and visible within 5 minutes.
2. **Given** the Rewards screen, **When** opened, **Then** balance, progress to the next tier (50/100/200), available rewards, history, and expiry information are shown.
3. **Given** enough points, **When** the Member applies a reward at checkout, **Then** the reward is applied and points are deducted only when the order is placed. A cancelled order restores them.
4. **Given** 12 months without activity, **When** points expire, **Then** the Member is warned 30 days in advance (D-10).

---

### Edge Cases

- **Same email via Apple "Hide my email"**: treated as a separate identity. Accounts can be linked from settings later.
- **Session expired mid-checkout**: re-authenticate without losing the Cart or checkout inputs.
- **Account signed in on a shared/public computer (Web)**: offer "Keep me signed in" only as opt-in on Web.
- **Email verification never completed**: the Member can still order, but sees a reminder and can't change email or redeem rewards until verified.
- **Deletion requested while points pending**: points are forfeited, and this is stated in the deletion confirmation.
- **Offline**: profile and favorites are viewable from cache. Edits are queued and synced when online, with conflicts resolved by most recent change.

## Requirements *(mandatory)*

### Functional Requirements

- **ACCT-FR-001**: Users MUST be able to create an account with email + password, Sign in with Apple, or Sign in with Google (D-08).
- **ACCT-FR-002**: System MUST verify email ownership for email sign-ups and email changes.
- **ACCT-FR-003**: System MUST offer post-guest-order account creation pre-filled from the order, linking that order.
- **ACCT-FR-004**: System MUST keep marketing consent separate from terms consent, defaulting to off.
- **ACCT-FR-005**: Users MUST be able to sign in, sign out, and reset passwords via a single-use, time-limited link.
- **ACCT-FR-006**: System MUST keep Members signed in for up to 90 days of inactivity and store credentials only in secure device storage (NFR-SEC-02).
- **ACCT-FR-007**: System MUST throttle repeated failed sign-in attempts and MUST NOT reveal whether an email is registered.
- **ACCT-FR-008**: System MUST remove personal data from the device on sign-out.
- **ACCT-FR-009**: Users MUST be able to export their data and delete their account in-app, with re-authentication (NFR-COMP-01, NFR-SEC-04).
- **ACCT-FR-010**: System MUST delete personal data within 30 days of confirmed deletion and anonymize retained order records (D-13).
- **ACCT-FR-011**: Members MUST be able to edit name, phone, email, preferred store, and dietary preferences, synced across devices.
- **ACCT-FR-012**: Members MUST be able to view Favorites with current Availability and add them to the Cart.
- **ACCT-FR-013**: System MUST credit, display, redeem, and expire Loyalty Points per D-10.
- **ACCT-FR-014**: Users MUST be able to set notification channels separately for order updates and marketing, and set analytics consent.
- **ACCT-FR-015**: Members MUST be able to save, set default, and remove payment methods stored only by the payment processor.

### Key Entities

- **Customer Account**: Member identity, status (active / pending deletion), created date, verified email flag.
- **Auth Identity**: Provider (email, Apple, Google), provider subject, linked account.
- **Profile**: Name, email, phone, preferred store, dietary preferences.
- **Preferences**: Notification channels per category, analytics consent, marketing consent (with timestamp).
- **Favorite**: Member × Menu Item, added date.
- **Loyalty Account**: Balance, tier progress, transactions (earn, redeem, expire), last activity.
- **Saved Payment Method**: Processor token reference, brand, last 4, expiry, default flag.
- **Data Request**: Export or deletion request, status, timestamps.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-ACCT-001**: 30% of app orders come from signed-in Members within 12 months (G-3).
- **SC-ACCT-002**: 25% of Guests who see "Save your details" after ordering create an account.
- **SC-ACCT-003**: Sign-up completes in under 60 seconds for 90% of customers (social sign-in under 20 seconds).
- **SC-ACCT-004**: 100% of deletion requests complete within 30 days (audited monthly).
- **SC-ACCT-005**: Zero incidents of credentials or payment data stored outside secure storage or the processor.

## Assumptions

- Identity management (accounts, tokens, social sign-in) is provided by an identity service. The app does not build its own.
- SMS delivery is provided by the back-office notification service.
- Loyalty (US-ACCT-08) ships in R3. Earn and redemption rules are configurable without an app update.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

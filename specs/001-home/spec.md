# Feature Specification: Home & Discovery

**Feature Branch**: `001-home`  
**Area Code**: `HOME`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Home screen for the Hearth & Crumb bakery app: show what's fresh today at the customer's store, let them start an order fast, surface their last order for quick reorder, and show bakery announcements."

**Personas**: Maya (P-1), Alex (P-4), Rosa (P-3) · **Depends on**: 002-menu, 003-stores, 005-order, 006-customer-account

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what's fresh today at my store (Priority: P1)

**Story ID**: `US-HOME-01`

As a customer opening the app, I want to see today's featured bakes at my Pickup Store right
away, so I know what's worth ordering before I go.

**Why this priority**: This is the first screen everyone sees. It answers "what's good today?",
the main reason people open the app, and it works for Guests (Alex) with no sign-in.

**Independent Test**: Launch the app with a Pickup Store set. Featured items for that store appear
with name, photo, price, and availability. Selecting one opens its menu detail.

**Acceptance Scenarios**:

1. **Given** a Pickup Store is selected, **When** the customer opens the app, **Then** Home shows up to 8 featured items available today at that store, each with photo, name, price, and availability.
2. **Given** a featured item is Sold Out at that store, **When** Home loads, **Then** the item is either hidden or shown labeled "Sold out", never as orderable.
3. **Given** no Pickup Store is selected, **When** Home loads, **Then** featured items are shown chain-wide without prices or availability, with a clear prompt to choose a store.
4. **Given** the customer selects a featured item, **When** it is tapped/clicked, **Then** the item detail from the Menu (US-MENU-02) opens.

---

### User Story 2 - Start an order in one step (Priority: P1)

**Story ID**: `US-HOME-02`

As a commuter, I want a single prominent "Start order" action that shows my Pickup Store and
estimated pickup time, so I can get to ordering without hunting.

**Why this priority**: It speeds up the core "skip the line" journey (goal G-1).

**Independent Test**: From Home, activate "Start order". The full menu opens for the selected
store. With no store selected, store selection opens first, then the menu.

**Acceptance Scenarios**:

1. **Given** a Pickup Store that is open, **When** Home loads, **Then** it shows the store name, open/closed status, and current ASAP pickup estimate (e.g., "Ready in ~10 min").
2. **Given** a Pickup Store, **When** the customer activates "Start order", **Then** the Menu opens scoped to that store.
3. **Given** no Pickup Store, **When** the customer activates "Start order", **Then** store selection (US-STORE-02) opens and returns to the Menu once a store is chosen.
4. **Given** the Pickup Store is closed, **When** Home loads, **Then** it shows the next opening time and offers scheduled pickup instead of ASAP.
5. **Given** the customer wants a different store, **When** they select the store name on Home, **Then** store selection opens.

---

### User Story 3 - Reorder my usual from Home (Priority: P2)

**Story ID**: `US-HOME-03`

As a regular, I want my most recent order shown on Home with a one-step "Order again", so my
daily routine takes seconds.

**Why this priority**: Strong retention lever, but needs order history (R2).

**Independent Test**: As a Member with at least one past order, Home shows a "Your last order"
card. "Order again" fills the cart via Reorder (US-ORDER-05).

**Acceptance Scenarios**:

1. **Given** a Member with a past Order, **When** Home loads, **Then** a card shows the last order's date, item summary (first 3 items + "and N more"), and total.
2. **Given** that card, **When** the customer chooses "Order again", **Then** the Reorder flow (US-ORDER-05) runs and the Cart opens.
3. **Given** a Guest or a Member with no orders, **When** Home loads, **Then** no reorder card is shown and no empty placeholder takes its place.

---

### User Story 4 - See bakery announcements (Priority: P3)

**Story ID**: `US-HOME-04`

As a customer, I want to see current announcements (holiday hours, seasonal launches), so I
don't miss what's new or show up to a closed store.

**Why this priority**: Marketing value, but not required to place an order.

**Independent Test**: With one active announcement, Home shows it. After its end date it no
longer appears.

**Acceptance Scenarios**:

1. **Given** active Announcements, **When** Home loads, **Then** up to 3 are shown, most recent first, each with title, short text, and optional image and link.
2. **Given** an Announcement linked to a menu item or category, **When** the customer selects it, **Then** that item or category opens.
3. **Given** the customer dismisses an Announcement, **When** Home reloads, **Then** it stays dismissed on that device.
4. **Given** an Announcement past its end date, **When** Home loads, **Then** it is not shown.

---

### User Story 5 - Personalized greeting and rewards snapshot (Priority: P3)

**Story ID**: `US-HOME-05`

As a Member, I want Home to greet me by name and show my Loyalty Points, so the app feels like
my bakery.

**Why this priority**: Supports engagement goal G-3. Depends on loyalty (US-ACCT-08, R3).

**Independent Test**: Signed in as a Member with points, Home shows a greeting and point balance.
Selecting the balance opens Rewards.

**Acceptance Scenarios**:

1. **Given** a signed-in Member, **When** Home loads, **Then** a time-of-day greeting with their first name is shown.
2. **Given** a Member enrolled in loyalty, **When** Home loads, **Then** their current points and progress to the next Reward are shown.
3. **Given** a Guest, **When** Home loads, **Then** a non-intrusive "Sign in to earn rewards" prompt is shown instead.

---

### Edge Cases

- **Offline**: Home shows the last-loaded content with a "Last updated <time>" label. "Start order" still opens the cached menu, but checkout is blocked until reconnected (D-09, NFR-REL-01).
- **No featured items** for a store today: Home shows the store's top categories instead of an empty section.
- **Store closes permanently or temporarily** while selected: Home explains why and prompts the customer to choose another store.
- **Slow network**: each Home section loads independently. A slow announcement doesn't block featured items.
- **Deep link to Home** from a shared link on Web: works without sign-in.

## Requirements *(mandatory)*

### Functional Requirements

- **HOME-FR-001**: System MUST show up to 8 featured Menu Items for the selected Pickup Store, each with photo, name, price, and Availability.
- **HOME-FR-002**: System MUST NOT present a Sold Out or Not Offered item as orderable on Home.
- **HOME-FR-003**: System MUST show chain-wide featured items, without price or availability, when no Pickup Store is selected.
- **HOME-FR-004**: System MUST display the Pickup Store's name, open/closed state, and ASAP pickup estimate, or the next opening time if closed.
- **HOME-FR-005**: System MUST provide a single primary "Start order" action that leads to the Menu for the Pickup Store, routing through store selection when none is set.
- **HOME-FR-006**: Users MUST be able to change Pickup Store from Home.
- **HOME-FR-007**: System MUST show the Member's most recent Order with an "Order again" action, and hide it for Guests or Members with no orders.
- **HOME-FR-008**: System MUST show up to 3 active Announcements within their start/end window; users MUST be able to dismiss them per device.
- **HOME-FR-009**: System MUST show a personalized greeting and Loyalty Points summary for signed-in Members enrolled in loyalty.
- **HOME-FR-010**: System MUST load each Home section independently, so one section's failure or slowness does not block the others.
- **HOME-FR-011**: System MUST show cached Home content with a "last updated" label when offline.

### Key Entities

- **Featured Placement**: Which Menu Items are featured, where, and when; may be chain-wide or store-specific. Has priority, start, and end.
- **Announcement**: Title, body, optional image, optional link target (item, category, store, or URL), start/end, dismissible flag.
- **Pickup Store** *(from 003-stores)*: Name, status, hours, ASAP estimate.
- **Order** *(from 005-order)*: Most recent order summary for the reorder card.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-HOME-001**: Home shows featured content within 3 seconds of launch for 90% of sessions (NFR-PERF-01).
- **SC-HOME-002**: 60% of sessions that create a Cart start from Home's "Start order" or a featured item.
- **SC-HOME-003**: Returning Members reach a filled Cart from Home in 2 steps or fewer via "Order again".
- **SC-HOME-004**: Fewer than 1% of orders are placed for a store that turned out to be closed (announcement and status effectiveness).

## Assumptions

- Featured placements and Announcements are managed by marketing in the existing back-office; the app only displays them.
- The ASAP pickup estimate is provided by the back-office per store and refreshed at least every 5 minutes.
- Greeting and loyalty sections depend on 006-customer-account and are hidden until those stories ship.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

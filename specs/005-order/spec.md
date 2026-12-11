# Feature Specification: Checkout & Orders

**Feature Branch**: `005-order`  
**Area Code**: `ORDER`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Customers check out their cart for pickup (ASAP or scheduled), pay in-app, receive a confirmation with order number, track order status until pickup, get notified when ready, view order history and receipts, reorder, cancel early, and later, get local delivery."

**Personas**: Maya (P-1), Daniel (P-2), Rosa (P-3) · **Depends on**: 003-stores, 004-cart, 006-customer-account (optional for Guests)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Check out for ASAP pickup and pay (Priority: P1)

**Story ID**: `US-ORDER-01`

As a commuter, I want to check out my Cart for the earliest pickup, pay with my phone's wallet
or a card, and get an order number, so my order is waiting when I arrive.

**Why this priority**: This is the core "skip the line" outcome (G-1) and the only story that
earns revenue.

**Independent Test**: With a valid Cart as a Guest, enter contact details, pay with a test card,
and see a confirmation with order number, pickup estimate, and store address. A confirmation
email arrives.

**Acceptance Scenarios**:

1. **Given** a valid Cart (revalidated per US-CART-04), **When** the customer starts checkout, **Then** they see Pickup Store, pickup time (ASAP with estimate), contact details, payment method, and final itemized total with tax.
2. **Given** a Guest, **When** checking out, **Then** name, email, and mobile number are required, validated, and used only for this order (D-02).
3. **Given** a Member, **When** checking out, **Then** contact details are pre-filled from their profile.
4. **Given** payment methods, **When** the customer chooses one, **Then** card, Apple Pay (on supported devices), and Google Pay (on supported devices/browsers) are offered (D-03).
5. **Given** the customer submits, **When** payment succeeds, **Then** a confirmation shows the Order Number, items, total, pickup estimate, store address, and "Track order", and a confirmation email is sent.
6. **Given** payment is declined, **When** the result returns, **Then** a clear reason is shown, the Cart is kept intact, and the customer can retry or pick another method.
7. **Given** the customer submits twice quickly or loses connection mid-submit, **When** the outcome is resolved, **Then** at most one Order exists and the customer is charged at most once (NFR-REL-03).
8. **Given** a Guest after confirmation, **When** the confirmation shows, **Then** a "Save your details for next time" prompt leads to account creation (US-ACCT-01) pre-filled with their contact info.

---

### User Story 2 - Track my order status (Priority: P1)

**Story ID**: `US-ORDER-02`

As a customer, I want to see my order's live status (Received → Preparing → Ready for Pickup →
Picked Up), so I know when to walk in.

**Why this priority**: Without it, customers arrive too early and queue anyway, which defeats G-1.

**Independent Test**: Place an order and advance its status in test data. The status screen
updates through each stage without manual refresh.

**Acceptance Scenarios**:

1. **Given** an active Order, **When** the customer opens it, **Then** the current status, a progress indicator with labeled steps, Order Number, pickup estimate, and store are shown.
2. **Given** status changes, **When** the order is open on screen, **Then** the update appears within 30 seconds without manual refresh.
3. **Given** "Ready for Pickup", **When** shown, **Then** pickup instructions appear (e.g., "Pickup shelf by the door. Show order #A123.").
4. **Given** an active Order, **When** the customer opens the app, **Then** an active-order banner is visible from Home and Menu until it is Picked Up.
5. **Given** a Guest, **When** they open the link in their confirmation email, **Then** the status page opens on any device without sign-in.

---

### User Story 3 - Schedule pickup for later (Priority: P2)

**Story ID**: `US-ORDER-03`

As an event planner, I want to choose a pickup date and 15-minute slot up to 7 days ahead, so
my order is ready exactly when I need it.

**Why this priority**: Drives order-ahead revenue (G-2). R1 focuses on ASAP.

**Independent Test**: Choose next Friday 8:15am. Only slots within store hours with capacity are
selectable, and the confirmation shows the scheduled time.

**Acceptance Scenarios**:

1. **Given** checkout, **When** the customer chooses "Schedule", **Then** dates up to 7 days ahead and 15-minute Pickup Slots within that store's hours (including Special Hours) are offered (D-04).
2. **Given** a slot at capacity, **When** slots are shown, **Then** it is shown unavailable, not hidden, so the customer understands why.
3. **Given** Cart items with Available From times, **When** slots are shown, **Then** only slots at or after every item's availability time are selectable.
4. **Given** a scheduled Order, **When** confirmed, **Then** the confirmation and email show the date and slot, and a calendar entry can be added.
5. **Given** the selected slot fills while the customer is paying, **When** they submit, **Then** they are asked to pick another slot before any charge.

---

### User Story 4 - View order history and receipts (Priority: P2)

**Story ID**: `US-ORDER-04`

As a Member, I want to see my past orders and download or share an itemized receipt, so I can
track spending and expense team orders.

**Why this priority**: Key for Daniel's expense needs and for trust. Requires accounts.

**Independent Test**: As a Member with 3 past orders, the list shows all 3, newest first. Opening
one shows details, and "Receipt" produces a shareable document.

**Acceptance Scenarios**:

1. **Given** a Member, **When** they open Orders, **Then** past and active orders are listed newest first, each with date, store, item summary, total, and status.
2. **Given** an order, **When** opened, **Then** full items, options, notes, prices, tax, payment method (type + last 4), and pickup details are shown.
3. **Given** an order, **When** "Receipt" is chosen, **Then** an itemized receipt can be saved as a document, printed (desktop/Web), or shared via the platform share function.
4. **Given** more than 20 orders, **When** scrolling, **Then** older orders load progressively.
5. **Given** a Guest, **When** they create an account with the same email, **Then** their past guest orders are linked to the account.

---

### User Story 5 - Reorder a past order (Priority: P2)

**Story ID**: `US-ORDER-05`

As a regular, I want to reorder a previous order in one step, so my usual takes seconds.

**Why this priority**: Retention lever for Maya and Rosa. Also powers Home (US-HOME-03).

**Independent Test**: From a past order, choose "Order again". The Cart is filled with the same
lines, revalidated for the current Pickup Store, with any unavailable items listed.

**Acceptance Scenarios**:

1. **Given** a past order, **When** "Order again" is chosen, **Then** its lines (items, options, quantities, notes) are added to the Cart for the current Pickup Store.
2. **Given** some items are unavailable now, **When** reordering, **Then** available lines are added and unavailable ones are listed with a reason.
3. **Given** a non-empty Cart, **When** reordering, **Then** the customer chooses to replace or add to the existing Cart.
4. **Given** the past order was from a different store, **When** reordering, **Then** the customer is told it will use the current Pickup Store, or can switch.

---

### User Story 6 - Cancel an order before preparation (Priority: P2)

**Story ID**: `US-ORDER-06`

As a customer whose plans changed, I want to cancel my order while it's still "Received" and get
a full refund, so I'm not charged for food I won't collect.

**Why this priority**: Fairness and lower support load. Rare in R1 volumes.

**Independent Test**: With an order in Received, cancel. Status becomes Cancelled and a refund
confirmation is shown and emailed. With an order in Preparing, cancel isn't offered and store
contact is shown.

**Acceptance Scenarios**:

1. **Given** status is Received, **When** the customer chooses "Cancel order" and confirms, **Then** the order is cancelled, a full refund is initiated, and confirmation is shown and emailed (D-07).
2. **Given** status is Preparing or later, **When** the order is viewed, **Then** no cancel action is shown, and the store's phone is offered instead.
3. **Given** the status changes to Preparing while the customer is confirming cancellation, **When** they confirm, **Then** cancellation is refused with an explanation and the store's phone.

---

### User Story 7 - Get notified when my order is ready (Priority: P2)

**Story ID**: `US-ORDER-07`

As a customer, I want a notification when my order is Ready for Pickup, so I don't have to keep
the app open.

**Why this priority**: Big convenience boost for G-1. Needs notification permission and
preferences.

**Independent Test**: With notifications allowed, advance an order to Ready. A notification
arrives and opening it shows the order status.

**Acceptance Scenarios**:

1. **Given** notifications are allowed, **When** an order becomes Ready for Pickup, **Then** a notification with Order Number and store is delivered within 60 seconds.
2. **Given** the customer opens the notification, **When** the app launches, **Then** that order's status page is shown.
3. **Given** notifications are not allowed or unsupported, **When** an order becomes Ready, **Then** an email/SMS fallback is sent per the customer's preferences (US-ACCT-06).
4. **Given** after the first order, **When** asking for notification permission, **Then** the app explains the benefit first and never asks more than once per 30 days after a denial.

---

### User Story 8 - Local delivery (Priority: P3)

**Story ID**: `US-ORDER-08`

As a customer, I want my order delivered to an address within the store's delivery zone, so I can
enjoy fresh bakes without going out.

**Why this priority**: R3 per D-01. Requires delivery logistics not in place at launch.

**Independent Test**: Enter an address inside the zone. A delivery fee and time are quoted, and
the order tracks to "Delivered". Enter an address outside the zone and delivery is unavailable.

**Acceptance Scenarios**:

1. **Given** checkout, **When** the customer chooses Delivery and enters an address, **Then** eligibility, fee, and estimated delivery window are shown.
2. **Given** an address outside the delivery zone, **When** validated, **Then** delivery is unavailable and pickup is suggested.
3. **Given** a delivery order, **When** tracked, **Then** status includes "Out for Delivery" and "Delivered".

---

### Edge Cases

- **Store stops accepting orders** between cart and submit: submission is refused before charging, and the customer is offered another store or a later slot.
- **ASAP estimate jumps** (e.g., rush): the new estimate is shown before payment, and the customer confirms.
- **App closed during payment** (e.g., wallet sheet): on return, the true order outcome is shown. No duplicate order, no orphaned charge.
- **Refund failure**: the customer sees "Refund pending" and support contact. Never a silent failure.
- **Order not picked up** by store close: status remains Ready, and store policy applies (outside app scope). The app shows store contact.
- **Offline at checkout**: checkout is disabled with an explanation (D-09). Active order status shows the last known state with a timestamp.
- **Email typo by Guest**: the confirmation screen shows the email used and allows a resend to a corrected address.

## Requirements *(mandatory)*

### Functional Requirements

- **ORDER-FR-001**: System MUST revalidate the Cart (CART-FR-011) and store acceptance before payment.
- **ORDER-FR-002**: System MUST show the final itemized total including tax before the customer confirms payment.
- **ORDER-FR-003**: System MUST collect and validate name, email, and mobile number from Guests. Members' details MUST be pre-filled.
- **ORDER-FR-004**: System MUST support card, Apple Pay, and Google Pay where the platform supports them, via a tokenizing processor (NFR-SEC-01).
- **ORDER-FR-005**: System MUST guarantee at most one Order and at most one charge per checkout attempt (NFR-REL-03).
- **ORDER-FR-006**: System MUST show a confirmation with Order Number, items, total, pickup time, and store, and send a confirmation email.
- **ORDER-FR-007**: System MUST show live Order Status (Received, Preparing, Ready for Pickup, Picked Up, Cancelled), updating within 30 seconds.
- **ORDER-FR-008**: System MUST show an active-order banner across primary screens until the order is Picked Up or Cancelled.
- **ORDER-FR-009**: System MUST provide a sign-in-free order status link for Guests.
- **ORDER-FR-010**: Users MUST be able to schedule pickup in 15-minute slots up to 7 days ahead within store hours, respecting slot capacity and item availability times (D-04).
- **ORDER-FR-011**: System MUST re-check slot capacity at submission and require a new slot before charging if it is full.
- **ORDER-FR-012**: Members MUST be able to view order history (paginated) and order details.
- **ORDER-FR-013**: Users MUST be able to save, print (desktop/Web), or share an itemized Receipt.
- **ORDER-FR-014**: System MUST link prior Guest orders to a new account with the same verified email.
- **ORDER-FR-015**: Users MUST be able to reorder a past order into the Cart for the current Pickup Store, with unavailable lines reported.
- **ORDER-FR-016**: Users MUST be able to cancel an Order with full refund only while status is Received (D-07).
- **ORDER-FR-017**: System MUST notify the customer when an order is Ready for Pickup via push notification, or email/SMS fallback per preferences.
- **ORDER-FR-018**: System MUST support Delivery orders with zone validation, fee, and delivery statuses (R3, D-01).
- **ORDER-FR-019**: System MUST NOT offer tipping (D-12).

### Key Entities

- **Order**: Order Number, customer (Guest contact or Member), Pickup Store, Fulfillment Method, Pickup Time (ASAP/Scheduled slot), lines, price breakdown, payment reference, status, timestamps.
- **Order Line**: Snapshot of item, options, quantity, note, and price at purchase.
- **Order Status Event**: Status, timestamp, source (system/store).
- **Pickup Slot**: Store × date × 15-min window, capacity, remaining.
- **Payment**: Processor token reference, method type, last 4 (cards), amount, outcome, refund records.
- **Receipt**: A document rendering of the Order for sharing or printing.
- **Delivery Details** *(R3)*: Address, zone, fee, delivery window.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-ORDER-001**: A returning Member completes ASAP checkout in under 60 seconds. A Guest does it in under 2 minutes.
- **SC-ORDER-002**: Zero duplicate charges in production (monitored continuously).
- **SC-ORDER-003**: At least 95% of checkout attempts with valid payment complete successfully.
- **SC-ORDER-004**: 90% of orders are Ready for Pickup on or before the pickup time shown at confirmation.
- **SC-ORDER-005**: "Ready" notifications reach the customer within 60 seconds in 95% of cases.
- **SC-ORDER-006**: 25% of 7–10am transactions are app pickups within 12 months (G-1).

## Assumptions

- Order intake, status updates, slot capacity, and refunds are handled by the back-office, which store staff update. The app submits and reflects.
- Confirmation emails and SMS fallback are sent by the back-office.
- Delivery (US-ORDER-08) requires a delivery partner or in-house couriers, to be decided before R3.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

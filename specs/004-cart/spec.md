# Feature Specification: Shopping Cart

**Feature Branch**: `004-cart`  
**Area Code**: `CART`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Customers add configured menu items to a cart for their Pickup Store, review and edit quantities and options, see subtotal and estimated tax, keep the cart across sessions and devices, get warned when items sell out or prices change, add item notes, and apply promo codes."

**Personas**: Daniel (P-2), Maya (P-1) · **Depends on**: 002-menu, 003-stores · **Feeds**: 005-order

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Add an item to my cart (Priority: P1)

**Story ID**: `US-CART-01`

As a customer, I want to add a configured item to my Cart with clear confirmation, so I can keep
browsing and build my order.

**Why this priority**: Required for any order.

**Independent Test**: From item detail, add "Latte, Large, Oat" ×2. A confirmation appears, the
cart indicator shows 2, and the Cart contains one line with the correct options and price.

**Acceptance Scenarios**:

1. **Given** a valid item configuration (US-MENU-03), **When** the customer chooses "Add to cart", **Then** a Cart Line is added and a non-blocking confirmation with "View cart" appears.
2. **Given** an identical configuration already in the Cart, **When** added again, **Then** the existing line's quantity increases (up to 24) instead of creating a duplicate line.
3. **Given** a Cart exists, **When** any screen with navigation is shown, **Then** a cart indicator displays the total item count, announced by screen readers.
4. **Given** the Cart would exceed 100 items (D-06), **When** the customer adds more, **Then** it is prevented with an explanation.

---

### User Story 2 - Review and edit my cart (Priority: P1)

**Story ID**: `US-CART-02`

As an event planner, I want to see every line with its options, quantity, and price, change
quantities, edit options, or remove items, and see the subtotal and estimated tax, so my order
is exactly right before I pay.

**Why this priority**: Prevents order errors (goal G-4) and is essential for large orders.

**Independent Test**: With 3 lines, change one quantity, edit another's options, remove the
third. Totals update correctly after each change.

**Acceptance Scenarios**:

1. **Given** a Cart, **When** opened, **Then** each line shows item name, chosen options, quantity, line price, and photo, followed by subtotal, estimated tax, and estimated total.
2. **Given** a line, **When** the customer changes quantity, **Then** line price and totals update immediately. Setting quantity to 0 asks for confirmation, then removes the line.
3. **Given** a line, **When** the customer chooses "Edit", **Then** the item's option screen opens pre-filled and saving updates that line in place.
4. **Given** a removed line, **When** removal happens, **Then** an "Undo" option is available for at least 5 seconds.
5. **Given** an empty Cart, **When** opened, **Then** an empty state offers "Browse menu".
6. **Given** a desktop/Web window, **When** the Cart is shown, **Then** it can appear as a side panel alongside the menu (NFR-PLAT-02).

---

### User Story 3 - Keep my cart between visits and devices (Priority: P1)

**Story ID**: `US-CART-03`

As a customer, I want my Cart saved if I close the app, and available on my other devices when
I'm signed in, so I don't lose work, like Daniel starting an order on the laptop and finishing on
the phone.

**Why this priority**: Losing a 40-item cart is a serious failure. Cross-device continuity is part
of the "everywhere" promise (NFR-PLAT-03).

**Independent Test**: As a Guest, add items, close and relaunch, and the Cart is intact. As a
Member, add on desktop, open on mobile, and the same Cart appears.

**Acceptance Scenarios**:

1. **Given** a Guest with a Cart, **When** the app restarts on the same device, **Then** the Cart is restored.
2. **Given** a Member, **When** they open the app on another device, **Then** their Cart is the same (within 10 seconds of the last change).
3. **Given** a Guest Cart and a Member Cart both exist, **When** the Guest signs in, **Then** the carts merge (identical lines combine quantities, capped at limits) and the customer is told what merged.
4. **Given** a Cart untouched for 7 days, **When** the app opens, **Then** the Cart is cleared and the customer is told why.

---

### User Story 4 - Be warned about sold-out items and price changes (Priority: P1)

**Story ID**: `US-CART-04`

As a customer, I want my Cart checked against my store's current availability and prices,
especially when I switch stores or go to checkout, so I'm never surprised after paying.

**Why this priority**: Directly mitigates the inventory risk (D-05, SC-MENU-002).

**Independent Test**: Add "Butter Croissant". Mark it Sold Out in test data. Open the Cart and
the line is flagged unavailable, checkout is blocked until it's resolved, and a substitute is
suggested.

**Acceptance Scenarios**:

1. **Given** a line becomes Sold Out or Not Offered, **When** the Cart is opened or checkout starts, **Then** the line is flagged with the reason, excluded from totals, and checkout is blocked until the customer removes or replaces it.
2. **Given** a price changed since the item was added, **When** the Cart is revalidated, **Then** the new price is shown with a notice of the change.
3. **Given** the customer switches Pickup Store (US-STORE-02), **When** the switch completes, **Then** every line is revalidated against the new store and a summary of changes is shown.
4. **Given** an option is no longer available (e.g., oat milk out), **When** revalidated, **Then** the line is flagged and "Edit" lets the customer pick another option.

---

### User Story 5 - Add a note to an item (Priority: P3)

**Story ID**: `US-CART-05`

As a customer, I want to add a short note to a line (e.g., "please slice", "warm it up"), so the
store prepares it the way I like.

**Why this priority**: Useful but not essential. Many requests are covered by options.

**Independent Test**: Add "please slice" to a sourdough line. The note shows in the Cart and is
carried into the Order.

**Acceptance Scenarios**:

1. **Given** a Cart Line, **When** the customer adds a note of up to 100 characters, **Then** it appears under the line and is included in the Order.
2. **Given** a note over 100 characters, **When** typed, **Then** input stops at the limit with a visible counter.

---

### User Story 6 - Apply a promo code (Priority: P3)

**Story ID**: `US-CART-06`

As a customer with a promo code, I want to apply it to my Cart and see the discount, so I get the
offer I was promised.

**Why this priority**: A marketing lever planned for R3.

**Independent Test**: Apply valid code "WELCOME10" and the discount line appears. Apply an
expired code and a clear reason is shown.

**Acceptance Scenarios**:

1. **Given** a valid code, **When** applied, **Then** a discount line shows the code and amount, and totals update.
2. **Given** an invalid, expired, or ineligible code, **When** applied, **Then** the specific reason is shown (e.g., "Minimum order $20").
3. **Given** a code is applied and the Cart later becomes ineligible, **When** revalidated, **Then** the discount is removed with a notice.
4. **Given** one code is applied, **When** another is entered, **Then** the customer is told only one code can be used per order.

---

### Edge Cases

- **Rapid repeated taps** on "Add to cart": add exactly one line, or the intended quantity. Never duplicates.
- **Cart from a store that's now closed**: Cart is kept, and checkout offers a scheduled pickup or a store switch.
- **Item with a time window** (Available From 11:00) and an ASAP pickup: flagged, and scheduled pickup is offered.
- **Offline**: Cart edits work locally and sync when reconnected. Last-write-wins per line, with the customer notified if a conflict changed their Cart.
- **Signing out**: the Member's Cart stays in their account. The device returns to an empty Guest Cart.

## Requirements *(mandatory)*

### Functional Requirements

- **CART-FR-001**: System MUST maintain one Cart per customer, scoped to one Pickup Store.
- **CART-FR-002**: Users MUST be able to add configured items. Identical configurations MUST merge into one line.
- **CART-FR-003**: System MUST enforce limits of 24 per line and 100 items per Cart (D-06).
- **CART-FR-004**: System MUST show a persistent cart indicator with item count on all primary screens.
- **CART-FR-005**: System MUST show each line's item, options, quantity, note, and price, plus subtotal, estimated tax, discounts, and estimated total.
- **CART-FR-006**: Users MUST be able to change quantity, edit options, and remove lines, with undo for removal.
- **CART-FR-007**: System MUST persist Guest Carts on the device across restarts.
- **CART-FR-008**: System MUST sync Member Carts across devices within 10 seconds of a change.
- **CART-FR-009**: System MUST merge Guest and Member Carts on sign-in and summarize the result.
- **CART-FR-010**: System MUST clear Carts inactive for 7 days and inform the customer.
- **CART-FR-011**: System MUST revalidate availability, options, and prices on Cart open, on Pickup Store change, and at checkout start. Invalid lines block checkout until resolved.
- **CART-FR-012**: System MUST notify the customer of any price change detected during revalidation.
- **CART-FR-013**: Users MUST be able to add a note of up to 100 characters per line.
- **CART-FR-014**: Users MUST be able to apply one Promo Code per Cart and see specific rejection reasons.
- **CART-FR-015**: System MUST ensure repeated add actions never create unintended duplicate lines.

### Key Entities

- **Cart**: Owner (device or Member), Pickup Store, lines, applied Promo Code, last-updated time.
- **Cart Line**: Menu Item, selected Options, quantity, note, unit price at time of add, validation state.
- **Price Summary**: Subtotal, estimated tax (based on store), discount, estimated total.
- **Promo Code**: Code, discount rule, eligibility rules (minimum, items, dates), single-use flags.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-CART-001**: 100% of submitted Orders exactly match the Cart the customer reviewed (no unexplained changes in items, options, or prices).
- **SC-CART-002**: Cart abandonment caused by sold-out discovery at checkout is under 2% of checkout starts.
- **SC-CART-003**: Members see a cart change on a second device within 10 seconds in 95% of cases.
- **SC-CART-004**: A 40-item, 10-line Cart can be reviewed and edited on desktop in under 2 minutes (usability test).

## Assumptions

- Tax is estimated from the Pickup Store's location. The final tax is computed at checkout.
- Promo code rules are configured in the back-office (R3).
- Cart limits (D-06) can be configured without an app update.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

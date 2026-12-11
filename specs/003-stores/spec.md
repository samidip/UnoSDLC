# Feature Specification: Store Locator & Pickup Store

**Feature Branch**: `003-stores`  
**Area Code**: `STORE`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Customers find nearby bakery stores (with or without sharing location), see hours, holiday hours, and details, view stores on a map, and choose a Pickup Store that drives menu availability, pricing, and pickup times."

**Personas**: Alex (P-4), Maya (P-1), Daniel (P-2) · **Depends on**: none (foundation for 001, 002, 004, 005)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find stores near me (Priority: P1)

**Story ID**: `US-STORE-01`

As a customer, I want to see stores nearest to my current location with their distance and
open/closed status, so I can pick the most convenient one.

**Why this priority**: Choosing a store comes before every order (D-05).

**Independent Test**: Grant location permission. Stores list sorted by distance, each with
distance, address, and open/closed status.

**Acceptance Scenarios**:

1. **Given** location permission is granted, **When** store search opens, **Then** stores are listed nearest first, each with name, address, distance, and status ("Open until 6pm", "Closed · Opens 7am").
2. **Given** permission hasn't been requested, **When** store search opens, **Then** the app explains why location helps *before* the system prompt appears, and offers "Search by city or ZIP instead".
3. **Given** permission is denied, **When** store search opens, **Then** the app goes straight to manual search (US-STORE-03) without asking again in that session.
4. **Given** a store closes within 30 minutes, **When** listed, **Then** it shows "Closing soon".

---

### User Story 2 - Choose my Pickup Store (Priority: P1)

**Story ID**: `US-STORE-02`

As a customer, I want to set a Pickup Store that the app remembers, so the menu, prices, and
pickup times always match where I'm going.

**Why this priority**: Every downstream feature depends on it.

**Independent Test**: Choose "Elm Street". Restart the app. Elm Street is still selected and the
Menu reflects its availability.

**Acceptance Scenarios**:

1. **Given** a store list, **When** the customer chooses "Order from here", **Then** it becomes the Pickup Store and the app returns to where store selection was triggered.
2. **Given** a selected Pickup Store, **When** the app restarts, **Then** the selection persists on that device. For Members it also syncs across devices (NFR-PLAT-03).
3. **Given** a non-empty Cart for Store A, **When** the customer switches to Store B, **Then** they are warned that items and prices may change, and the Cart is revalidated for Store B (US-CART-04).
4. **Given** a store that is temporarily not accepting app orders, **When** the customer tries to choose it, **Then** the reason is shown and selection is prevented.

---

### User Story 3 - Find a store without sharing location (Priority: P1)

**Story ID**: `US-STORE-03`

As a privacy-conscious or desktop/web customer, I want to search stores by city, ZIP code, or
store name, so I can choose a store without giving my location.

**Why this priority**: Location is unavailable or declined for many desktop and Web users (Alex,
Daniel). Without this, they can't order.

**Independent Test**: With location denied, search "98101". Stores near that ZIP are listed by
distance from it.

**Acceptance Scenarios**:

1. **Given** the store search, **When** the customer enters a city, ZIP, or store name, **Then** matching stores are listed, sorted by distance from the searched place or by name match.
2. **Given** no matches, **When** results are shown, **Then** the app lists all stores alphabetically with a "No stores near <query>" note.
3. **Given** there are only 12 stores, **When** the customer chooses "See all stores", **Then** every store is listed.

---

### User Story 4 - View store details and hours (Priority: P2)

**Story ID**: `US-STORE-04`

As a customer, I want a store's full details (address, phone, weekly hours, special/holiday
hours, amenities, and a directions link), so I know when and how to get there.

**Why this priority**: Important but the list (P1) already shows status and address.

**Independent Test**: Open a store with a holiday closure next week. Weekly hours, the special
hours notice, and a working "Directions" link are shown.

**Acceptance Scenarios**:

1. **Given** a store, **When** details open, **Then** address, phone, 7-day hours (today highlighted), amenities (seating, Wi-Fi, parking, accessible entrance), and photo are shown.
2. **Given** Special Hours within the next 14 days, **When** details open, **Then** they appear prominently above regular hours.
3. **Given** the customer selects "Directions", **When** activated, **Then** the device's default maps app or a web map opens with the store address.
4. **Given** the customer selects the phone number on a device that can call, **When** activated, **Then** a call is offered. On other devices the number can be copied.

---

### User Story 5 - Browse stores on a map (Priority: P2)

**Story ID**: `US-STORE-05`

As a customer, I want to see stores on a map, so I can judge which is on my route.

**Why this priority**: Nice spatial context. The list is sufficient for R1.

**Independent Test**: Switch to map view. All stores appear as markers, and selecting one shows
its summary with "Order from here".

**Acceptance Scenarios**:

1. **Given** the store search, **When** the customer switches to map view, **Then** stores appear as markers, centered on the user's location or the search area.
2. **Given** a marker, **When** selected, **Then** a summary (name, status, distance) with "Order from here" and "Details" appears.
3. **Given** a wide window, **When** store search shows, **Then** list and map can appear side by side.
4. **Given** a screen reader user, **When** in map view, **Then** an equivalent accessible list is available. The map is not the only way to choose.

---

### Edge Cases

- **Location services off at OS level** (vs. app permission denied): explain how to enable, and offer manual search.
- **Location far from any store** (> 50 miles): show "No stores nearby" with the full list.
- **Store hours span midnight** or are closed all day: status text stays correct.
- **Time zone**: store hours are always shown in the store's local time.
- **Selected store is deactivated**: on next launch, the customer is told and asked to choose again. The Cart is preserved but revalidated.
- **Offline**: cached store list and hours shown with "last updated" (NFR-REL-01). Distance is computed from the last known location if available.

## Requirements *(mandatory)*

### Functional Requirements

- **STORE-FR-001**: System MUST list stores sorted by distance from the user's location when permission is granted.
- **STORE-FR-002**: System MUST explain the benefit of location before requesting permission and MUST offer manual search as an alternative (NFR-SEC-05).
- **STORE-FR-003**: Users MUST be able to search stores by city, ZIP, or store name without granting location.
- **STORE-FR-004**: System MUST show each store's open/closed status, including "Closing soon" (≤ 30 min) and next opening time, in the store's local time.
- **STORE-FR-005**: Users MUST be able to set a Pickup Store, which MUST persist on the device and sync to the Member's account.
- **STORE-FR-006**: System MUST prevent selecting a store that isn't accepting app orders and MUST show the reason.
- **STORE-FR-007**: Switching Pickup Store with a non-empty Cart MUST warn the user and trigger Cart revalidation.
- **STORE-FR-008**: System MUST show store details: address, phone, 7-day hours, Special Hours (next 14 days), amenities, photo.
- **STORE-FR-009**: System MUST hand off to the platform's maps experience for directions and to the dialer for calls where supported.
- **STORE-FR-010**: System MUST offer a map view with store markers and an accessible non-map equivalent.
- **STORE-FR-011**: System MUST show cached store data offline with a "last updated" label.

### Key Entities

- **Store**: Name, address, coordinates, phone, time zone, photo, amenities, accepting-orders flag (+ reason), ASAP estimate.
- **Opening Hours**: Store × weekday: open/close times (may be closed or span midnight).
- **Special Hours**: Store × date: override hours or closure, with a reason label.
- **Pickup Store Selection**: Customer (or device) × Store, timestamp.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-STORE-001**: 95% of first-time customers choose a Pickup Store within 30 seconds of starting store search.
- **SC-STORE-002**: At least 98% of customers who decline location still complete store selection.
- **SC-STORE-003**: Fewer than 1% of pickup orders are placed for a store outside its open hours for the chosen pickup time.
- **SC-STORE-004**: Store status (open/closed) shown in the app matches actual store hours 100% of the time in testing across time zones.

## Assumptions

- The store list, hours, special hours, and accepting-orders flag come from the back-office.
- Geocoding city/ZIP text to coordinates is available from a mapping service.
- All 12 stores are in one time zone today, but the app must not assume this.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

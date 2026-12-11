# Feature Specification: Menu & Product Catalog

**Feature Branch**: `002-menu`  
**Area Code**: `MENU`  
**Created**: 2026-12-04  
**Status**: Ready for Planning  
**Input**: User description: "Customers browse the bakery menu by category, see item details including photos, price, options, allergens and dietary tags, see what's available at their store right now, search, and filter by dietary needs."

**Personas**: Rosa (P-3), Alex (P-4), Maya (P-1), Daniel (P-2) · **Depends on**: 003-stores (Pickup Store context)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Browse the menu by category (Priority: P1)

**Story ID**: `US-MENU-01`

As a customer, I want to browse the menu grouped into categories (Breads, Pastries, Cakes &
Tarts, Cookies & Bars, Savory, Drinks, Seasonal), so I can see everything the bakery offers.

**Why this priority**: Nothing can be ordered without it. It's the base of the whole order funnel.

**Independent Test**: Open the Menu with sample data. Categories are listed, each item shows
photo, name, and price, and switching categories updates the list.

**Acceptance Scenarios**:

1. **Given** the Menu is opened, **When** it loads, **Then** categories are shown in bakery-defined order and the first category's items are visible.
2. **Given** a category, **When** the customer selects it, **Then** its items appear, each with photo, name, short description, and starting price ("from $4.25" if options change price).
3. **Given** a wide (desktop) window, **When** the Menu is shown, **Then** categories and items are visible side by side. **Given** a phone, **Then** categories are a horizontally scrollable selector above the items (NFR-PLAT-02).
4. **Given** no Pickup Store, **When** the customer browses, **Then** items are shown without availability, with a prompt to choose a store before ordering.

---

### User Story 2 - View item details and allergens (Priority: P1)

**Story ID**: `US-MENU-02`

As a customer with dietary needs, I want an item's full details (photos, description, price,
ingredients, allergens, "may contain" warnings, dietary tags, and nutrition), so I can decide
safely.

**Why this priority**: Allergen disclosure is a legal and safety requirement (NFR-COMP-02) and a
trust driver for Rosa.

**Independent Test**: Open any item. All detail fields render, allergens appear as text labels,
and the disclaimer is visible.

**Acceptance Scenarios**:

1. **Given** an item, **When** its detail opens, **Then** it shows photo(s), name, description, price, ingredients, Allergens, "may contain" Allergens, Dietary Tags, and calories per serving.
2. **Given** an item containing Allergens, **When** detail is shown, **Then** each Allergen is labeled in text (not color/icon alone) and an allergen disclaimer is visible without scrolling past the allergen section (NFR-A11Y-04).
3. **Given** an item with no Allergens declared, **When** detail is shown, **Then** it explicitly states "No major allergens declared" alongside the cross-contact disclaimer.
4. **Given** a screen reader, **When** the customer navigates the detail, **Then** price, allergens, and availability are announced in a logical order.

---

### User Story 3 - Choose options and see the price update (Priority: P1)

**Story ID**: `US-MENU-03`

As a customer, I want to pick options (size, milk type, slicing, add-ons) and quantity on an
item, with the price updating as I choose, so I know exactly what I'm buying before adding it to
my cart.

**Why this priority**: Drinks and many bakes need options. Without this, orders are wrong
(goal G-4).

**Independent Test**: Open "Latte". Select Large and Oat milk. The price updates to base +
modifiers, and "Add to cart" (US-CART-01) is enabled only when required groups are satisfied.

**Acceptance Scenarios**:

1. **Given** an item with a required single-select Option Group, **When** no choice is made, **Then** "Add to cart" is disabled and the group is marked required.
2. **Given** options with price modifiers, **When** the customer changes selections or quantity, **Then** the displayed total updates immediately.
3. **Given** a multi-select group with a maximum (e.g., "up to 3 add-ons"), **When** the maximum is reached, **Then** further choices are disabled with an explanation.
4. **Given** an item has a default option, **When** detail opens, **Then** the default is pre-selected.
5. **Given** quantity selection, **When** the customer tries to exceed 24, **Then** it is prevented with a message (D-06).

---

### User Story 4 - See what's available at my store right now (Priority: P1)

**Story ID**: `US-MENU-04`

As a commuter, I want to see whether each item is available, low in stock, sold out, or available
later today at my Pickup Store, so I don't order something I can't get.

**Why this priority**: Each store bakes on site and sells out (D-05). Ordering sold-out items is
the top operational risk.

**Independent Test**: With a store where "Butter Croissant" is Sold Out and "Sourdough" is
Available From 11:00, the menu shows those states and blocks adding sold-out items.

**Acceptance Scenarios**:

1. **Given** a Pickup Store, **When** the Menu shows, **Then** each item shows its Availability for that store: Available, Low Stock ("Only a few left"), Sold Out, or Available From <time>.
2. **Given** an item is Sold Out, **When** the customer views it, **Then** it cannot be added to the Cart and an alternative suggestion from the same category is offered.
3. **Given** an item is Available From 11:00 and the pickup time is ASAP before 11:00, **When** the customer tries to add it, **Then** they are offered a scheduled pickup at or after 11:00 (US-ORDER-03) instead.
4. **Given** an item is Not Offered at this store, **When** browsing, **Then** it is hidden from this store's menu.
5. **Given** the Menu is open, **When** an item's availability changes, **Then** the displayed status updates within 60 seconds without a manual refresh.

---

### User Story 5 - Search the menu (Priority: P2)

**Story ID**: `US-MENU-05`

As a customer who knows what they want, I want to search by name or ingredient, so I find it
without browsing.

**Why this priority**: Faster for repeat customers. Browsing covers R1.

**Independent Test**: Search "cinnamon". Matching items across categories appear. Search
"zzzz" and a helpful empty state appears.

**Acceptance Scenarios**:

1. **Given** the Menu, **When** the customer types 2 or more characters, **Then** matching items (by name, description, or ingredient) appear as they type.
2. **Given** a query with no matches, **When** results are shown, **Then** an empty state suggests browsing categories.
3. **Given** desktop or Web, **When** the customer uses the keyboard, **Then** search can be focused and results navigated without a mouse.

---

### User Story 6 - Filter by dietary needs (Priority: P2)

**Story ID**: `US-MENU-06`

As a customer with dietary restrictions, I want to filter the menu to items that are
Gluten-Free, Vegan, Vegetarian, Dairy-Free, or Nut-Free, or that exclude a chosen Allergen, so I
only see what I can eat.

**Why this priority**: High trust value for Rosa. Item detail (P1) already covers safety.

**Independent Test**: Apply "Gluten-Free". Only GF-tagged items remain, the filter state is
visible, and clearing it restores all items.

**Acceptance Scenarios**:

1. **Given** the Menu, **When** the customer applies one or more Dietary Tag filters, **Then** only items matching *all* selected tags are shown.
2. **Given** an "exclude Allergen" filter (e.g., no tree nuts), **When** applied, **Then** items containing *or that may contain* that Allergen are hidden.
3. **Given** active filters, **When** the customer navigates away and back, **Then** filters persist for the session and are clearly indicated with a count.
4. **Given** a Member with saved dietary preferences (US-ACCT-04), **When** they open the Menu, **Then** those filters are pre-applied and can be cleared.

---

### User Story 7 - Mark an item as a favorite (Priority: P3)

**Story ID**: `US-MENU-07`

As a Member, I want to mark items as favorites from the menu or item detail, so I can find
them quickly later (list in US-ACCT-05).

**Why this priority**: Convenience. Depends on accounts.

**Independent Test**: As a Member, favorite an item. It shows as favorited, and it appears in
the Favorites list on any device.

**Acceptance Scenarios**:

1. **Given** a Member, **When** they toggle favorite on an item, **Then** its state changes immediately and syncs to their account.
2. **Given** a Guest, **When** they toggle favorite, **Then** they are invited to sign in, and the favorite is applied after sign-in.

---

### Edge Cases

- **Price differs by store**: Switching Pickup Store refreshes prices and availability. Items open in detail update in place.
- **Item removed from menu** while detail is open: the detail explains it's no longer available and offers to return to the menu.
- **Missing photo**: a branded placeholder is shown. Layout does not shift.
- **Very long names / 200% text**: names wrap, and price and availability are never truncated (NFR-A11Y-03).
- **Seasonal category** with no items today: the category is hidden, not shown empty.
- **Offline**: cached menu shown with "Availability may be out of date". Adding to cart is allowed, but revalidated before checkout (US-CART-04).

## Requirements *(mandatory)*

### Functional Requirements

- **MENU-FR-001**: System MUST present Menu Items grouped by Category in bakery-defined order.
- **MENU-FR-002**: System MUST show each item's photo, name, short description, and price (or "from" price when options change it).
- **MENU-FR-003**: System MUST show full item details: photos, description, ingredients, Allergens, "may contain" Allergens, Dietary Tags, calories.
- **MENU-FR-004**: System MUST label Allergens and Dietary Tags with text and show the allergen disclaimer wherever allergen info appears.
- **MENU-FR-005**: System MUST support required/optional and single/multi-select Option Groups with min/max selections, defaults, and price modifiers.
- **MENU-FR-006**: System MUST recalculate and display the item total as options and quantity change.
- **MENU-FR-007**: System MUST prevent adding an item until all required Option Groups are satisfied.
- **MENU-FR-008**: System MUST limit quantity per selection to 24 (D-06).
- **MENU-FR-009**: System MUST hide items that are Not Offered at the Pickup Store.
- **MENU-FR-010**: System MUST show real-time Availability (Available, Low Stock, Sold Out, Available From) per item for the Pickup Store, refreshed at most 60 seconds apart while visible.
- **MENU-FR-011**: System MUST prevent adding Sold Out items and suggest an alternative in the same category.
- **MENU-FR-012**: System MUST route items Available From a later time to scheduled pickup at or after that time.
- **MENU-FR-013**: Users MUST be able to search items by name, description, and ingredient.
- **MENU-FR-014**: Users MUST be able to filter by Dietary Tags (AND logic) and exclude Allergens (including "may contain").
- **MENU-FR-015**: System MUST pre-apply a Member's saved dietary preferences as removable filters.
- **MENU-FR-016**: Members MUST be able to toggle an item as Favorite. Guests are prompted to sign in.
- **MENU-FR-017**: System MUST display the cached menu offline with an "availability may be out of date" notice.

### Key Entities

- **Category**: Name, display order, optional image, active window (for Seasonal).
- **Menu Item**: Name, descriptions, photos, base price per store, ingredients, Allergens, may-contain Allergens, Dietary Tags, calories, Option Groups, Category.
- **Option Group**: Name, required flag, selection min/max, Options.
- **Option**: Name, price modifier, default flag, availability.
- **Store Availability**: Item × Store × time: status and optional available-from time.
- **Favorite** *(owned by 006-customer-account)*: Member × Menu Item.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-MENU-001**: 85% of customers who open item detail can find allergen information without scrolling past the first screen (usability test, 10+ participants).
- **SC-MENU-002**: Fewer than 0.5% of orders contain an item that was sold out at submission.
- **SC-MENU-003**: Menu with 100+ items scrolls without visible stutter on mid-range devices (NFR-PERF-02).
- **SC-MENU-004**: Customers using search find their target item in under 10 seconds in 90% of attempts.
- **SC-MENU-005**: Zero customer complaints attributed to missing or incorrect allergen display in the first 90 days.

## Assumptions

- Menu, prices, allergens, and availability come from the existing back-office. The app does not author menu content.
- Availability is maintained by store staff in the back-office. The app reflects it within 60 seconds.
- Nutrition is limited to calories per serving at launch. Full nutrition panels may be added later.
- Cross-cutting NFRs in `sdlc/01-requirements/nfr.md` apply.

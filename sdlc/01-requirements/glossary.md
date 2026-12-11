# Glossary (Ubiquitous Language)

**Owner**: Business Analyst · **Date**: 2026-12-04

Specs, designs, code, tests, and telemetry all use these terms. In code, use these names for
types, routes, and events. Don't invent synonyms (e.g., use *Pickup Store*, never "location" or
"branch").

| Term | Definition |
|---|---|
| **Allergen** | One of the major food allergens declared per item: milk, eggs, fish, shellfish, tree nuts, peanuts, wheat, soybeans, sesame. "May contain" is shown separately. |
| **Announcement** | A time-boxed message from the bakery (holiday hours, seasonal launch) shown on Home. |
| **Availability** | Whether an item can be ordered *at a given store, for a given pickup time*. Values: Available, Low Stock, Sold Out, Not Offered, Available From (time). |
| **Cart** | The customer's in-progress, unsubmitted selection of items for one Pickup Store. |
| **Cart Line** | One item + chosen options + quantity (+ optional note) in the Cart. |
| **Category** | A menu grouping: Breads, Pastries, Cakes & Tarts, Cookies & Bars, Savory, Drinks, Seasonal. |
| **Customer** | A person using the app: **Guest** (no account) or **Member** (signed in). |
| **Daily Bake** | The set of items a store produces today; determines Availability. |
| **Dietary Tag** | A positive claim on an item: Vegan, Vegetarian, Gluten-Free, Dairy-Free, Nut-Free. |
| **Favorite** | A menu item a Member has saved for quick access. |
| **Fulfillment Method** | How the customer receives an order: **Pickup** (R1) or **Delivery** (R3). |
| **Guest** | A customer who has not signed in. Guests can browse, build a cart, and check out. |
| **Loyalty Points** | Points a Member earns per dollar spent, redeemable for Rewards. |
| **Member** | A customer signed in to a Hearth & Crumb account. |
| **Menu Item** | A product a customer can order (e.g., "Butter Croissant"). Has a base price and optional Option Groups. |
| **Option Group / Option** | A choice on an item (Size: Small/Large; Milk: Whole/Oat). Groups are required or optional, single- or multi-select, and may change price. |
| **Order** | A submitted, paid request for items from a Pickup Store, with a unique **Order Number** shown to staff. |
| **Order Status** | Lifecycle stage: Received → Preparing → Ready for Pickup → Picked Up; or Cancelled. |
| **Pickup Store** | The store the customer has chosen to order from. Drives menu availability, prices, tax, and pickup times. |
| **Pickup Time** | **ASAP** (earliest estimate) or a **Scheduled** pickup slot. |
| **Pickup Slot** | A 15-minute window during store hours with limited order capacity. |
| **Promo Code** | A code that applies a discount to an eligible Cart (R3). |
| **Receipt** | An itemized, shareable record of a paid order, including tax and payment method (last 4 digits only). |
| **Reorder** | Creating a new Cart from a previous Order's lines. |
| **Reward** | An item or discount a Member redeems with Loyalty Points. |
| **Special Hours** | Store hours that override regular hours on a date (holidays, closures). |
| **Store** | A Hearth & Crumb bakery location. |

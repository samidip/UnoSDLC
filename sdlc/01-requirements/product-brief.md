# Product Brief: Hearth & Crumb Bakery App

**Owner**: Business Analyst · **Status**: Approved for planning · **Date**: 2026-12-04

> Hearth & Crumb is a fictional bakery chain used to demonstrate an agentic SDLC built on
> Uno Platform.

## 1. Business Context

Hearth & Crumb runs **12 neighborhood bakeries** in one metro area. Every store bakes on site each
morning, so what's on the shelf varies by store and sells out through the day. Today, customers
order at the counter or by phone. Morning lines run 10–15 minutes, phone orders for office
events are error-prone, and the business has no way to recognize repeat customers.

## 2. Problem Statement

- **Customers** can't tell what's available at their store before they arrive, wait in line for
  a 30-second purchase, and have no easy way to order ahead for events.
- **The business** loses morning-rush sales to the line, can't plan the daily bake from demand
  signals, and has no direct relationship with its regulars.

## 3. Vision

> *Fresh from our oven to your hands with zero waiting: on whatever device you have.*

One app lets customers see what's fresh at their store, order ahead, and pick up without
waiting in line. It runs on phones, tablets, desktops, and the web from a single product.

## 4. Goals and Measures

| ID | Goal | Measure (12 months post-launch) |
|---|---|---|
| G-1 | Shorten the morning line | 25% of 7–10am transactions are app pickups |
| G-2 | Grow order-ahead revenue | Scheduled/event orders ≥ 8% of revenue |
| G-3 | Build a direct relationship | 30% of app orders come from signed-in customers |
| G-4 | Reduce order errors | Phone-order error complaints down 80% |
| G-5 | Reach every customer device | One release ships to iOS, Android, Windows, macOS, Linux, and Web |

## 5. Target Users

See [personas.md](personas.md). Primary: the **Commuter** (Maya), the **Event Planner** (Daniel),
and the **Regular with dietary needs** (Rosa). Secondary: the **First-time Browser** (Alex).

## 6. Scope

### In scope: App feature areas

| Area | Spec | Summary |
|---|---|---|
| Home | [001-home](../../specs/001-home/spec.md) | What's fresh today, quick start, reorder, announcements |
| Menu | [002-menu](../../specs/002-menu/spec.md) | Browse, search, filter, item detail, allergens, availability |
| Stores | [003-stores](../../specs/003-stores/spec.md) | Find, compare, and choose a pickup store |
| Cart | [004-cart](../../specs/004-cart/spec.md) | Build and edit an order before checkout |
| Order | [005-order](../../specs/005-order/spec.md) | Checkout, pay, track, history, reorder, cancel |
| Customer Account | [006-customer-account](../../specs/006-customer-account/spec.md) | Sign-up/in, profile, favorites, preferences, loyalty, privacy |

### Release slices

| Release | Theme | Includes |
|---|---|---|
| **R1 (MVP)** | "Skip the line" | All P1 stories: browse menu, choose store, cart, ASAP pickup checkout, order tracking, account basics, Home essentials |
| **R2** | "Come back often" | P2 stories: scheduled pickup, history/reorder, favorites, saved payment, notifications, search/filters, map |
| **R3** | "Delight & grow" | P3 stories: loyalty, promo codes, delivery, announcements, personalization |

The Product Manager owns final release assignment ([Layer 2](../02-planning/)). This is the BA's
recommended slicing.

### Out of scope (all releases unless re-scoped)

- Custom cake design/consultation orders (handled in-store)
- Store staff / kitchen fulfillment app (separate back-office system)
- Catering quotes above 100 items
- Multi-currency, multi-country operation
- Third-party marketplace integrations (delivery aggregators)
- Gift cards

## 7. Constraints and Dependencies

| Type | Item |
|---|---|
| Platform | Must run on iOS, Android, Windows, macOS, Linux, and Web from one product (G-5) |
| Integration | Menu, store, inventory, and order data come from the existing bakery POS/back-office via an API |
| Payments | A PCI-compliant payment processor tokenizes cards; the app never handles raw card data |
| Store policy | iOS/Android stores require in-app account deletion when account creation exists |
| Legal | Allergen disclosure required; privacy compliance for US state privacy laws (e.g., CCPA/CPRA) |

## 8. Key Risks

| Risk | Mitigation |
|---|---|
| Inventory accuracy: app shows item available but it's sold out | Real-time availability ([MENU-FR-010](../../specs/002-menu/spec.md)), revalidation at checkout ([CART-FR-011](../../specs/004-cart/spec.md)) |
| Pickup timing: order not ready when customer arrives | Status tracking + "ready" notification ([005-order](../../specs/005-order/spec.md)) |
| Allergen liability | Explicit disclaimer + never color-only cues ([NFR-A11Y-04](nfr.md)) |
| Low sign-up rate | Guest checkout + post-order "save your details" prompt ([D-02](decisions.md)) |

## 9. Related Documents

- [personas.md](personas.md) · [glossary.md](glossary.md) · [decisions.md](decisions.md) · [nfr.md](nfr.md)
- [story-map.md](story-map.md) · [traceability.md](traceability.md)
- [Constitution](../../.specify/memory/constitution.md)

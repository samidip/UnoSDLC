# Story Map

**Owner**: Business Analyst · **Date**: 2026-12-04

The story map arranges the 39 stories along the customer's journey (left to right), and by
release (top to bottom). Read across one release row to see a complete, shippable experience.
That's why each release is a thin slice through the whole journey rather than one finished
feature at a time.

```mermaid
flowchart LR
  A[Discover<br/>Home] --> B[Choose store<br/>Stores] --> C[Browse & pick<br/>Menu] --> D[Build order<br/>Cart] --> E[Pay<br/>Order] --> F[Track & collect<br/>Order] --> G[Come back<br/>Account / Home]
```

## Journey × Release

| | **1. Discover** | **2. Choose store** | **3. Browse & pick** | **4. Build order** | **5. Pay** | **6. Track & collect** | **7. Come back** |
|---|---|---|---|---|---|---|---|
| **R1: Skip the line** (P1) | US-HOME-01 What's fresh · US-HOME-02 Start order | US-STORE-01 Nearby · US-STORE-02 Choose · US-STORE-03 Search w/o location | US-MENU-01 Browse · US-MENU-02 Details & allergens · US-MENU-03 Options · US-MENU-04 Availability | US-CART-01 Add · US-CART-02 Edit · US-CART-03 Persist & sync · US-CART-04 Revalidate | US-ORDER-01 ASAP checkout | US-ORDER-02 Track status | US-ACCT-01 Sign up · US-ACCT-02 Sign in · US-ACCT-03 Delete/export |
| **R2: Come back often** (P2) | US-HOME-03 Reorder card | US-STORE-04 Details & hours · US-STORE-05 Map | US-MENU-05 Search · US-MENU-06 Dietary filters | | US-ORDER-03 Schedule | US-ORDER-06 Cancel · US-ORDER-07 Ready notification | US-ORDER-04 History & receipts · US-ORDER-05 Reorder · US-ACCT-04 Profile · US-ACCT-05 Favorites · US-ACCT-06 Notifications & privacy · US-ACCT-07 Saved payment |
| **R3: Delight & grow** (P3) | US-HOME-04 Announcements · US-HOME-05 Greeting & points | | US-MENU-07 Favorite toggle | US-CART-05 Item notes · US-CART-06 Promo code | US-ORDER-08 Delivery | | US-ACCT-08 Loyalty |

## Walking skeleton (thinnest end-to-end slice)

To prove the architecture on every platform as early as possible, the PM should consider
building this path first. It's the minimum that lets one customer order one croissant:

`US-STORE-03` → `US-STORE-02` → `US-MENU-01` → `US-MENU-02` → `US-CART-01` → `US-ORDER-01` (guest) → `US-ORDER-02`

## Dependency notes for the PM

- **003-stores is foundational**: Menu availability, Cart scope, and pickup times all depend on the Pickup Store.
- **Reorder** (US-ORDER-05) powers the Home card (US-HOME-03). Build it first.
- **Favorites**: the toggle (US-MENU-07) and the list (US-ACCT-05) are split across specs but should be delivered together. The BA recommends moving US-MENU-07 into R2 alongside US-ACCT-05.
- **US-ACCT-03** (delete/export) must ship in the same release as US-ACCT-01 (app store policy).
- **US-ACCT-06** (notification preferences) is a prerequisite for the US-ORDER-07 email/SMS fallback.

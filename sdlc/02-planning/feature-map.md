# Feature Map: Stories → App Features → Screens

**Owner**: Product Manager · **Date**: 2026-12-07 · **Source**: `specs/001…006`, [story-map](../01-requirements/story-map.md)

The BA organized the specs by **business area** (Home, Menu, Stores, Cart, Order, Account). The PM
reorganizes the same 39 stories by **app feature**: the surfaces a customer actually navigates.
A feature can draw stories from several specs, and each story belongs to **exactly one** feature.
This file is what the Designer (Layer 3) draws, and what the Developer (Layer 4) routes.

## Information architecture

```mermaid
flowchart TB
  Shell[Shell<br/>splash · auth restore] --> Main
  subgraph Main[Main: responsive shell]
    direction LR
    Home[🏠 Home] --- Menu[🥐 Menu] --- Orders[🧾 Orders] --- Account[👤 Account]
  end
  Main -. global header .-> StoreChip[Pickup Store chip] --> StorePicker --> StoreDetail
  Main -. global header .-> CartBadge[Cart badge] --> Cart --> Checkout --> OrderConfirmation --> OrderStatus
  Menu --> ItemDetail --> Cart
  Home --> ItemDetail
  Orders --> OrderDetail --> Receipt
  Account --> SignIn & Profile & Favorites & Rewards & Settings & PaymentMethods & PrivacyData
```

- **Four top-level sections** (Home, Menu, Orders, Account) fit the 3–5 tab guideline: a **TabBar** on compact widths and a **NavigationView** sidebar on expanded widths, from one responsive shell (PD-03).
- **Pickup Store** and **Cart** are global and reachable from every section header. They are not tabs, because they are *context* for ordering, not destinations.
- On expanded widths, the Cart opens as a **side panel** next to the Menu (US-CART-02, scenario 6). On compact widths it is a full page.

## App features

| ID | Feature | Where it lives | Stories | Specs |
|---|---|---|---|---|
| **F-01** | App Shell & Navigation | Shell, Main (TabBar ↔ NavigationView), global header, offline banner, active-order banner host | *(enabler: NFR-PLAT-02, NFR-PLAT-04, NFR-A11Y-02, NFR-REL-01)* | n/a |
| **F-02** | Store Picker | StorePicker (list · search · map), StoreDetail | US-STORE-01, US-STORE-02, US-STORE-03, US-STORE-04, US-STORE-05 | 003 |
| **F-03** | Home | Home tab | US-HOME-01, US-HOME-02, US-HOME-03, US-HOME-04, US-HOME-05 | 001 |
| **F-04** | Menu Browse & Search | Menu tab | US-MENU-01, US-MENU-04, US-MENU-05, US-MENU-06 | 002 |
| **F-05** | Item Detail & Customize | ItemDetail | US-MENU-02, US-MENU-03 | 002 |
| **F-06** | Cart | Cart badge, Cart page / side panel | US-CART-01, US-CART-02, US-CART-03, US-CART-04, US-CART-05, US-CART-06 | 004 |
| **F-07** | Checkout & Payment | Checkout, OrderConfirmation | US-ORDER-01, US-ORDER-03, US-ORDER-08 | 005 |
| **F-08** | Order Tracking & Notifications | OrderStatus, active-order banner, push/email/SMS | US-ORDER-02, US-ORDER-06, US-ORDER-07 | 005 |
| **F-09** | Orders & Receipts | Orders tab, OrderDetail, Receipt | US-ORDER-04, US-ORDER-05 | 005 |
| **F-10** | Sign-in & Identity | SignIn, SignUp, ResetPassword | US-ACCT-01, US-ACCT-02 | 006 |
| **F-11** | Account & Settings | Account tab, Profile, Settings, PaymentMethods, PrivacyData | US-ACCT-03, US-ACCT-04, US-ACCT-06, US-ACCT-07 | 006 |
| **F-12** | Favorites | Favorite toggle (Menu/ItemDetail), Favorites list | US-MENU-07, US-ACCT-05 | 002, 006 |
| **F-13** | Rewards | Rewards, Home points summary host | US-ACCT-08 | 006 |
| **F-14** | Dev & Demo Tools *(Debug builds only)* | DevPanel | *(enabler: deterministic testing for Layer 5)* | n/a |

**Coverage**: 39/39 stories mapped, each to exactly one feature (checked by `scripts/validate-plan.mjs`).

## Screen & route inventory (handoff to Layer 3 Design)

Route names use [glossary](../01-requirements/glossary.md) terms and become the navigation route
names, the `AutomationId` prefixes, and the `x:Uid` prefixes in code (see the
[foundation plan](foundation/plan.md#conventions)).

| Route | Screen | Feature | Data in → result out | Compact | Expanded | First release |
|---|---|---|---|---|---|---|
| `Shell` | Splash / startup | F-01 | none | full | full | R1 |
| `Main` | Responsive shell | F-01 | none | TabBar | NavigationView | R1 |
| `Home` | Home | F-03 | none | page | page, 2-column | R1 |
| `Menu` | Menu | F-04 | optional `Category` | page | categories + items + cart panel | R1 |
| `ItemDetail` | Item detail & options | F-05 | `MenuItem` (or `CartLine` to edit) → `CartLine` | page | dialog-sized page | R1 |
| `StorePicker` | Find & choose a store | F-02 | none → `Store` | page | list + map side by side | R1 |
| `StoreDetail` | Store details | F-02 | `Store` | page | flyout / page | R2 |
| `Cart` | Cart | F-06 | none | page | side panel | R1 |
| `Checkout` | Checkout | F-07 | `Cart` | page | 2-column (summary + form) | R1 |
| `OrderConfirmation` | Confirmation | F-07 | `Order` | page | page | R1 |
| `OrderStatus` | Track order | F-08 | `Order` / order link | page | page | R1 |
| `Orders` | Order history | F-09 | none | tab | list + detail | R2 |
| `OrderDetail` | Order detail | F-09 | `Order` | page | detail pane | R2 |
| `Receipt` | Receipt | F-09 | `Order` | page / share | printable | R2 |
| `SignIn` | Sign in | F-10 | none → `Member` | page | centered card | R1 |
| `SignUp` | Create account | F-10 | optional guest contact | page | centered card | R1 |
| `ResetPassword` | Reset password | F-10 | none | page | centered card | R1 |
| `Account` | Account hub | F-11 | none | tab | list + detail | R1 |
| `PrivacyData` | Export & delete data | F-11 | none | page | detail pane | R1 |
| `Profile` | Profile & preferences | F-11 | none | page | detail pane | R2 |
| `Settings` | Notifications & privacy | F-11 | none | page | detail pane | R2 |
| `PaymentMethods` | Saved payment methods | F-11 | none | page | detail pane | R2 |
| `Favorites` | Favorites | F-12 | none | page | grid | R2 |
| `Rewards` | Rewards | F-13 | none | page | page | R3 |
| `DevPanel` | Dev & demo controls | F-14 | none | page | page | I0 (Debug only) |

**23 screens** in R1–R3, plus the DevPanel. The Designer produces compact and expanded mockups for
every R1/R2 screen (constitution Layer 3 gate). Each screen also needs **loading, empty, error, and
offline** states, which the MVUX `FeedView` templates render.

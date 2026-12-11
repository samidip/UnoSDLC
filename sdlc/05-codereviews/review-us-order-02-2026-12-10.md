# Code review: US-ORDER-02 — Track order status

**Date:** 2026-12-10  
**Work item:** WI-ORDER-02  
**Disposition:** Incomplete — findings remain open and cross-platform evidence is missing.

## Scope

Reviewed the current status stream, status navigation, guest-link parsing, active-order banner,
mock service and story tests against ORDER-FR-007/008/009 and US-ORDER-02. Order history, push
and cancellation are later work. [Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### Medium — The active-order banner is absent from Home and Menu

**Location:** [OrdersPage.xaml:15](../../src/HearthCrumb/Presentation/Orders/OrdersPage.xaml#L15),
[HomePage.xaml](../../src/HearthCrumb/Presentation/Home/HomePage.xaml),
[MenuPage.xaml](../../src/HearthCrumb/Presentation/Menu/MenuPage.xaml)  
**References:** US-ORDER-02 S4, ORDER-FR-008

The only application page hosting `ActiveOrderBanner` is the Orders tab, not Home or Menu.
An active order therefore is not visible on the two explicitly required primary screens.
Bind the shared active-order feed on those screens and verify visibility, navigation, updates,
and disappearance on completion.

### Medium — Guest status links have a parser but no activation path

**Location:** [OrderLinkRules.cs:19](../../src/HearthCrumb.Core/Rules/OrderLinkRules.cs#L19),
[App.xaml.cs:31](../../src/HearthCrumb/App.xaml.cs#L31),
[OrderRoutes.cs:16](../../src/HearthCrumb/Presentation/Orders/OrderRoutes.cs#L16)  
**References:** US-ORDER-02 S5, ORDER-FR-009

The parser constructs an `OrderLink` and the page accepts one, but no application source calls
the parser or routes an incoming status URI to that page; startup navigates to Main. Thus
parser/service tests alone do not connect a guest email link to the status UI. Wire supported
platform/browser activation to validated link navigation, and test cold and warm opens, invalid
tokens and a different device. Actual platform association and email delivery are unverified;
the current backend is a process-local mock.

## Evidence and limits

Examined stream and poll behavior, link resolution, order data shown, banner wiring and story
tests. The shared targeted runs passed 123 Core and 48 Data tests across eight stories; no app,
deep-link activation, platform, accessibility or security penetration test was run.

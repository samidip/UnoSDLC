# Implementation Plan: App Foundation (Iteration 0)

**Work item**: WI-FND | **Features**: F-01 App Shell & Navigation, F-14 Dev & Demo Tools | **Date**: 2026-12-07 | **Version**: 1.1 (after the [integration review](../integration-review.md))
**Input**: [Constitution](../../../.specify/memory/constitution.md), [feature map](../feature-map.md), all six specs
**Grounding**: Uno Platform docs MCP (Uno.Sdk features, .NET version support, Storage, Authentication, MapControl, MVUX testing); Uno Platform skills (`uno-navigation-responsive-shell`, `uno-navigation-routes`, `uno-mvux-*`, `uno-toolkit-material-theme`)

## Summary

This plan builds what every feature needs and no feature owns: the Uno Platform solution, the
responsive navigation shell, dependency injection, configuration, the service interfaces, the mock
data layer, offline caching, telemetry and error-handling seams, test projects, and the naming
conventions. **Every `specs/*/plan.md` builds on this document and must not redefine anything in
it.** If a feature plan needs a change here, it raises a change to this plan.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (LTS). Uno Platform 7.x default; .NET 11 STS not adopted.
**Primary Dependencies**: `Uno.Sdk` single project with `UnoFeatures`:
`SimpleTheme; Material; Toolkit; Hosting; Configuration; Logging; MVUX; Mvvm; Navigation; Http; HttpKiota; Serialization; Localization; Storage; Authentication; AuthenticationOidc`
(`SimpleTheme` is the default theme, in App.xaml. `Material` is there for the Settings toggle and loaded only when chosen. `Mvvm` supplies the CommunityToolkit.Mvvm `IMessenger` that MVUX messaging observes. `AuthenticationOidc` supports Apple/Google sign-in, per 006 research.)
**Storage**: Uno.Extensions.Storage. `IKeyValueStorage` is secure on iOS (Keychain) and Android (Keystore), but **not** on every target: Skia Desktop defaults to an unencrypted file, and WebAssembly to browser storage. Credentials therefore go through an `ISecureStorage` seam (the OS secret store on Desktop; tokens handled per 006 research on Web) to meet NFR-SEC-02. `IOfflineCache` (file storage) holds the JSON offline cache and durable device state.
**Testing**: NUnit unit tests for `Core` (domain rules, `HearthCrumb.Core.Tests`) and `Data` (mock and API services, `HearthCrumb.Data.Tests`), both referencing the app's `net10.0` target. Uno.UITest UI tests for journeys. MVUX feed mocks (`Uno.HotTesting.Reactive`, auto-referenced in Debug) for state previews. Agents verify against the running app with the Uno App MCP.
**Target Platform**: `net10.0-android; net10.0-ios; net10.0-browserwasm; net10.0-desktop`. Desktop covers Windows, macOS, and Linux via Skia. Uno 7 removed the Mac Catalyst head. No WinAppSDK head (see Complexity Tracking).
**Project Type**: Cross-platform client app + domain library + data library
**Performance Goals**: NFR-PERF-01..03: content ≤ 3 s cold start on a mid-range phone; 300 ms navigation; smooth scrolling with 100+ items
**Constraints**: Offline read (D-09); no raw card data (NFR-SEC-01); WCAG 2.2 AA (NFR-A11Y-01); every string localizable (NFR-L10N-01)
**Scale/Scope**: 23 screens, 12 stores, ~60 menu items, 3 releases

## Constitution Check

| Principle | Gate | Status |
|---|---|---|
| I. Spec Before Code | Every route, service, and telemetry event below traces to a feature (F-xx) or story | ✅ PASS |
| II. One Codebase | Single Uno project, 4 TFMs; platform code isolated under `Infrastructure/Platform/` behind interfaces | ✅ PASS (seams justified below) |
| III. Design System | `SimpleToolkitTheme` (default; `MaterialToolkitTheme` by Settings toggle) + `Themes/ColorPaletteOverride.xaml` (from Layer 3); no hex colors or font sizes in pages | ✅ PASS |
| IV. Grounded, Verified | Grounding sources listed above; Uno App MCP verification task in every story phase | ✅ PASS |
| V. Scenarios → Tests | Test projects created in I0; AutomationId convention defined; each story phase has test tasks | ✅ PASS |
| VI. Accessible | AutomationId + `AutomationProperties.Name` convention; text-and-icon status chips; 44×44 targets | ✅ PASS |
| VII. Observable | `ITelemetry` + `TelemetryEvents` constants keyed to SC IDs; consent gate | ✅ PASS |
| VIII. Simplicity | MVUX, Navigation Extensions, Toolkit; 3 src projects (justified below) | ✅ PASS |

## Project Structure

```text
HearthCrumb.sln
Directory.Build.props                  # common: Nullable, TreatWarningsAsErrors, analyzers
Directory.Packages.props               # central package versions
global.json                            # Uno.Sdk version pin
src/
├── HearthCrumb/                       # Uno single project (the app)
│   ├── HearthCrumb.csproj             # TFMs + UnoFeatures above
│   ├── App.xaml / App.xaml.cs         # host builder, DI, routes
│   ├── appsettings.json               # DataMode, endpoints, feature flags
│   ├── appsettings.development.json
│   ├── Presentation/
│   │   ├── Shell/                     # Shell.xaml, ShellModel.cs, MainPage (responsive shell), MainModel
│   │   ├── Home/  Menu/  Stores/  Cart/  Order/  Account/   # one folder per spec area: <Route>Page.xaml + <Route>Model.cs
│   │   ├── Controls/                  # shared UserControls: StoreChip, CartBadge, AvailabilityChip, AllergenList,
│   │   │                              #   PriceText, OfflineBanner, ActiveOrderBanner, EmptyState, ErrorState
│   │   └── Dev/                       # DevPanelPage (Debug only)
│   ├── Infrastructure/
│   │   ├── Cache/                     # OfflineCache : IOfflineCache (Uno Storage)
│   │   ├── Telemetry/                 # LoggingTelemetry : ITelemetry (Layer 7 replaces sink)
│   │   ├── Connectivity/              # ConnectivityService : IConnectivity
│   │   ├── Authentication/            # auth provider wiring, ISecureStorage implementations (006)
│   │   └── Platform/                  # platform seam implementations: Location, Payments, Notifications, Share, Launcher
│   ├── Themes/                        # ColorPaletteOverride.xaml, FontOverride, control style dictionaries (Layer 3)
│   ├── Strings/en/Resources.resw      # all UI text (x:Uid)
│   ├── Platforms/                     # Android/, iOS/, Desktop/, WebAssembly/ (heads, manifests, entitlements)
│   ├── Core/                          # domain layer: no UI code (namespaces HearthCrumb.Models, .Rules, .Services…)
│   │   ├── Models/                    # immutable records named per glossary: Store, MenuItem, Cart, Order…
│   │   ├── Rules/                     # pure domain logic: StoreHoursRules, PricingRules, CartRules,
│   │   │                              #   AvailabilityRules, PickupSlotRules, LoyaltyRules
│   │   ├── Services/                  # interfaces only: IStoreService, IMenuService, ICartService…
│   │   ├── Telemetry/                 # ITelemetry, IAnalyticsConsent, TelemetryEvents (partial per area, with SC refs)
│   │   └── Abstractions/              # IClock, IConnectivity, IOfflineCache
│   └── Data/                          # service implementations (namespace HearthCrumb.Data.*)
│       ├── Shared/                    # services identical in Mock and Api modes (e.g., PickupStoreService)
│       ├── Mock/                      # Mock*Service + MockControl : IMockControl (partial per area)
│       │   └── Seed/                  # stores.json, menu.json, … (EmbeddedResource, names HearthCrumb.Data.Mock.Seed.*)
│       └── Api/                       # Kiota client generated from openapi.yaml + Api*Service implementations
│           └── openapi.yaml           # merged from specs/*/contracts/*-api.yaml
tests/
├── HearthCrumb.Core.Tests/            # NUnit: Rules/*, one fixture per rule class; <Area>/ folders
├── HearthCrumb.Data.Tests/            # NUnit: mock service behavior; API contract tests against openapi.yaml
└── HearthCrumb.UITests/               # Uno.UITest (NUnit): <Area>/<StoryId>Tests.cs, one test per acceptance scenario
```

**Structure decision**: One source project. Uno Platform Studio builds a single Uno app project, so
`Core` and `Data` are folders inside `src/HearthCrumb` rather than separate libraries (they started
as `HearthCrumb.Core` / `HearthCrumb.Data`; namespaces are unchanged). `Core` holds the business
rules every spec defines (store hours, pricing, availability, slots, cart limits, loyalty) and stays
free of UI code, so rules get fast, exhaustive unit tests: the test projects reference the app's
plain `net10.0` target. `Data` holds the swappable mock and live implementations (PD-05).
Presentation and platform seams sit beside them in the same project. Feature plans add files
**only inside these folders**. Two consequences of sharing the app compilation: MVUX generates
bindable wrappers for Core records used in feeds (as it did before), and `Money` is a plain
`readonly struct` rather than a `record struct` so MVUX keeps it a simple value.

## Conventions

These are binding for all feature plans and tasks.

### Naming (from the [glossary](../../01-requirements/glossary.md))

| Thing | Pattern | Example |
|---|---|---|
| Domain record | Glossary term, singular | `MenuItem`, `CartLine`, `PickupSlot`, `Order` |
| Enum | Glossary values | `Availability { Available, LowStock, SoldOut, NotOffered, AvailableFrom }`, `OrderStatus { Received, Preparing, ReadyForPickup, PickedUp, Cancelled }` |
| Service interface | `I<Noun>Service` in `HearthCrumb.Core.Services` | `ICartService` |
| Mock / live impl. | `Mock<Noun>Service`, `Api<Noun>Service` in `HearthCrumb.Data.Mock` / `.Api` | `MockCartService` |
| Page + MVUX model | `<Route>Page` + `<Route>Model` (`partial record`) in `HearthCrumb.Presentation.<Area>` | `ItemDetailPage`, `ItemDetailModel` |
| Route name | Route column of the [feature map](../feature-map.md#screen--route-inventory-handoff-to-layer-3-design) | `ItemDetail` |
| AutomationId | `<Route>.<Element>[.<key>]` | `ItemDetail.AddToCart`, `Menu.Item.butter-croissant` |
| x:Uid (localization) | `<Route>.<Element>` (same as AutomationId) | `Checkout.PlaceOrder` |
| Telemetry event | `<area>_<object>_<action>` snake_case, constant in `TelemetryEvents` with an SC/story ref | `order_submit_succeeded` (SC-ORDER-003) |
| Code reference to reqs | `// <AREA>-FR-NNN` comment on the rule/method that enforces it | `// CART-FR-003` |
| Test name | `<StoryId>_S<n>_<Behavior>` | `US_CART_01_S2_IdenticalConfigMergesQuantity` |

### Services (interfaces in Core; owned by the spec listed)

| Interface | Owner spec | Responsibility |
|---|---|---|
| `IStoreService` | 003 | Stores list/search, hours, special hours, accepting-orders |
| `IPickupStoreService` | 003 | Get/set the current Pickup Store; broadcasts change |
| `ILocationService` | 003 | Permission state + current position (platform seam) |
| `IMenuService` | 002 | Categories, items, options per store |
| `IAvailabilityService` | 002 | Per-store availability; observable refresh ≤ 60 s |
| `IContentService` | 001 | Featured placements, announcements |
| `ICartService` | 004 | Cart CRUD, merge, revalidate, sync |
| `IPromoService` | 004 | Promo validation (R3) |
| `ICheckoutService` | 005 | Quote, pickup slots, submit with idempotency key |
| `IPaymentService` | 005 | Tokenize via processor sheet (platform seam) |
| `IOrderService` | 005 | Status stream, history, cancel, reorder |
| `INotificationService` | 005 | Push registration (platform seam) |
| `IAccountService` | 006 | Profile, preferences, export, delete |
| `IAuthService` | 006 | Wraps Uno.Extensions.Authentication custom provider |
| `IFavoritesService` | 006 | Favorites (toggle UI lives in 002) |
| `ILoyaltyService` | 006 | Balance, rewards, redemption |
| `IIdentityService` | 006 | Credential backend for the custom auth provider |
| `IAnalyticsConsent` | foundation (set by 006) | Consent flag read by `ITelemetry` (NFR-OBS-03) |
| `ITelemetry`, `IClock`, `IConnectivity`, `IOfflineCache`, `ISecureStorage`, `IStartupTask` | foundation | Cross-cutting |

**All interfaces, including platform seams (`ILocationService`, `IPaymentService`, `INotificationService`, `IShareService`, `ILauncherService`), live in `src/HearthCrumb/Core/Services`**, so mock implementations in `Data` can reference them. Platform implementations live in `src/HearthCrumb/Infrastructure/Platform/`.

**Change propagation**: services publish `EntityMessage<T>` through CommunityToolkit.Mvvm
`IMessenger`. Models react via MVUX messaging (`uno-mvux-messaging` skill), e.g., a Pickup
Store change refreshes Menu, Cart, and Home without the screens knowing about each other.

### Shared catalogs are partial per area

Three catalogs are touched by every spec. So that six specs don't edit one file, each is a C# `partial`, with one file per area: `IMockControl` / `MockControl` (`MockControl.<Area>.cs`), `TelemetryEvents` (`TelemetryEvents.<Area>.cs`), and `PricingRules` (`PricingRules.<Area>.cs`). The foundation owns only the cross-cutting members.

### Offline cache semantics

`IOfflineCache` never evicts entries automatically. Removal is explicit. That makes it safe for durable device state: the Pickup Store, the Guest Cart and its outbox, and dismissed Announcements. Reads return `Cached<T>(Value, LastUpdated)`, so every screen can show "last updated" (NFR-REL-01).

### Startup pipeline

`ShellModel` runs the registered `IStartupTask`s in order before showing `Main`:
1. Record launch time (001, SC-HOME-001).
2. Restore the session (006).
3. Reconcile unfinished checkouts (005, NFR-REL-03).
4. Route a pending deep link or notification tap (005).

### Data mode (PD-05)

`appsettings.json` → `"DataMode": "Mock" | "Api"`. Debug builds default to `Mock`. Mock services
are deterministic: seeded data plus `IClock`. **`IMockControl`** lets tests and the DevPanel
change the world.

- **Foundation members**: `SetNow`, `SetOffline`, `FailNextRequest(area)`, `SetLatency`, `ResetDeviceState`, `SignInAs(memberId?)`, and `ApplyScenario(name)`. Each spec registers its own named scenarios.
- **Spec members**: each spec adds its own members in its partial file, for example `SetAvailability` and `SetPrice` (002), `SetLocation` and `SetStoreAcceptingOrders` (003), `SimulateRemoteCartChange` (004), and `FailNextPayment(declineCode)`, `DropNextSubmitResponse`, and `AdvanceOrderStatus` (005). Each is defined in its owning spec plan. The Uno App MCP drives the DevPanel by AutomationId, so Layer 5 can
reproduce any acceptance scenario on any platform.

### Navigation

Use Uno Navigation Extensions with `ViewMap` / `DataViewMap` / `ResultDataViewMap`. Each area
registers its routes in an `Register<Area>Routes(IViewRegistry, IRouteRegistry)` static method in
`Presentation/<Area>/<Area>Routes.cs`, called from `App.xaml.cs`. Navigation uses XAML
`uen:Navigation.Request` where possible and `INavigator` from models otherwise. Pages never call
navigation from code-behind. The shell follows the `uno-navigation-responsive-shell` skill:
TabBar ↔ NavigationView with regions `Home`, `Menu`, `Orders`, `Account`.

### Responsive breakpoints (NFR-PLAT-02; values confirmed by Layer 3)

| Name | Width | Shell | Typical layout |
|---|---|---|---|
| Compact | < 600 | TabBar (bottom) | single column |
| Medium | 600–1023 | TabBar or rail | 2 columns where useful |
| Expanded | ≥ 1024 | NavigationView (left) | list + detail, Cart side panel |

These are implemented with the Toolkit `Responsive` markup extension and `ResponsiveView`, never
with platform checks.

### UI states

Every data-bound screen uses MVUX `FeedView` with **Progress, Error (with retry), None (empty),
and Value** templates. When `IConnectivity` reports offline, the shared `OfflineBanner` shows
"last updated" (NFR-REL-01). Errors are shown with `ErrorState` and never fail silently
(NFR-REL-02).

## Platform seams

| Seam | Interface | Android | iOS | Desktop | WebAssembly |
|---|---|---|---|---|---|
| Location | `ILocationService` | Geolocator | Geolocator | Geolocator / IP fallback: manual search | Browser geolocation |
| Wallet payment | `IPaymentService` | Google Pay | Apple Pay | Card via processor web element | Processor web element (+ Google Pay on supported browsers) |
| Push | `INotificationService` | FCM | APNs | Windows/macOS/Linux local notifications while running; email/SMS fallback | Web Push where supported |
| Share / print receipt | `IShareService` | share sheet | share sheet | save/print | download/print |
| Maps / dialer handoff | `ILauncherService` | intents | URL schemes | default browser map | new tab |

## Testing strategy

| Level | Project | Covers | Runs |
|---|---|---|---|
| Rules | `HearthCrumb.Core.Tests` | Every `<AREA>-FR` with logic: hours, pricing, limits (D-06), slots (D-04), cancel window (D-07), loyalty (D-10) | Every build |
| Services | `HearthCrumb.Data.Tests` | Mock behavior, idempotent submit (NFR-REL-03), API contract conformance | Every build |
| Journeys | `HearthCrumb.UITests` | One test per Given/When/Then scenario, via AutomationIds, seeded by `IMockControl`. All area fixtures derive from one shared `UiTestBase` | Per iteration: Desktop, WASM, Android (PD-06) |
| Agent verification | Uno App MCP | Each story's Independent Test, observed in the running app with screenshots at compact and expanded widths | Every story before "done" |

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| 3 source projects (App, Core, Data) | Fast, UI-free tests for business rules; swappable data layer (PD-05) | A single project can't unit-test rules without the UI runtime, and mixes mocks with presentation |
| Platform seams (location, payments, push, share, launcher) | Wallets, push, and OS handoffs have no single cross-platform API | Web-only payment everywhere would lose Apple Pay / Google Pay (D-03); no push means no US-ORDER-07 |
| No WinAppSDK head | Desktop (Skia) covers Windows | Keeping one Windows head halves Windows test/package effort. Layer 6 confirms Microsoft Store packaging of the desktop head |
| Kiota-generated API client | Contract-first: OpenAPI in `specs/*/contracts/` is the agreement with the back-office | Hand-written clients drift from the contract |

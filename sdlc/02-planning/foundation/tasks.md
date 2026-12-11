---
description: "Foundation task list: Iteration 0 (WI-FND)"
---

# Tasks: App Foundation (Iteration 0)

**Input**: [plan.md](plan.md), [feature map](../feature-map.md), [constitution](../../../.specify/memory/constitution.md)
**Prerequisites**: none. **Blocks**: every `specs/*/tasks.md`. Feature task lists say "Foundation F001–F038"; since v1.1, read that as F001–F048.

These are Spec Kit-format tasks with an `F` prefix (F001…) so they never collide with feature
task IDs. `[P]` = parallelizable. There are no story labels, because foundation work serves all
stories.

## Phase 1: Solution Setup

- [ ] F001 Create `HearthCrumb` Uno app with the Uno template (`dotnet new unoapp`, .NET 10, Material, Toolkit, MVUX, Navigation, Hosting, Configuration, Logging, Http, Localization, Serialization) at src/HearthCrumb/HearthCrumb.csproj
- [ ] F002 Set `TargetFrameworks` to `net10.0-android;net10.0-ios;net10.0-browserwasm;net10.0-desktop` and add `Mvvm;HttpKiota;Storage;Authentication;AuthenticationOidc` to `UnoFeatures` in src/HearthCrumb/HearthCrumb.csproj
- [ ] F003 [P] Create class library src/HearthCrumb.Core/HearthCrumb.Core.csproj (net10.0, Nullable enabled, no Uno references)
- [ ] F004 [P] Create class library src/HearthCrumb.Data/HearthCrumb.Data.csproj (net10.0) referencing HearthCrumb.Core and CommunityToolkit.Mvvm
- [ ] F005 [P] Add Directory.Build.props (Nullable, TreatWarningsAsErrors, analyzers, LangVersion) and Directory.Packages.props (central versions) at repo root
- [ ] F006 [P] Create test projects tests/HearthCrumb.Core.Tests, tests/HearthCrumb.Data.Tests (NUnit), and tests/HearthCrumb.UITests (Uno.UITest, NUnit)
- [ ] F007 Create HearthCrumb.sln including all six projects and verify `dotnet build` succeeds for each TFM

## Phase 2: Cross-cutting Abstractions (Core)

- [ ] F008 [P] Add `IClock` + `SystemClock` in src/HearthCrumb.Core/Abstractions/IClock.cs
- [ ] F009 [P] Add `IConnectivity` in src/HearthCrumb.Core/Abstractions/IConnectivity.cs
- [ ] F010 [P] Add `IOfflineCache` (Get/Set with last-updated timestamp) in src/HearthCrumb.Core/Abstractions/IOfflineCache.cs
- [ ] F011 [P] Add `ITelemetry` and `TelemetryEvents` (constants with SC/story refs, consent-aware) in src/HearthCrumb.Core/Telemetry/
- [ ] F012 [P] Add shared value records `Money` (USD, banker-safe rounding) and `LocalizedText` in src/HearthCrumb.Core/Models/Common.cs
- [ ] F013 Add empty service interface files listed in the plan's Services table (signatures filled by each feature plan) in src/HearthCrumb.Core/Services/

## Phase 3: Data Layer Skeleton

- [ ] F014 Add `IMockControl` + `MockControl` (SetAvailability, AdvanceOrderStatus, SetSlotCapacity, FailNextPayment, SetOffline, SetNow) in src/HearthCrumb.Data/Mock/MockControl.cs
- [ ] F015 [P] Add `MockClock : IClock` controlled by MockControl.SetNow in src/HearthCrumb.Data/Mock/MockClock.cs
- [ ] F016 [P] Add seed loader for embedded JSON in src/HearthCrumb.Data/Mock/Seed/SeedLoader.cs
- [ ] F017 Add empty merged contract src/HearthCrumb.Data/Api/openapi.yaml and a Kiota generation script at src/HearthCrumb.Data/Api/generate.sh (feature plans append their paths)
- [ ] F018 Add `DataMode` switch: `services.AddHearthCrumbData(config)` registering Mock* or Api* implementations in src/HearthCrumb.Data/ServiceCollectionExtensions.cs

## Phase 4: App Host, Shell & Navigation (F-01)

- [ ] F019 Configure host builder (configuration, logging, localization, serialization, storage, HTTP, authentication placeholder, navigation) in src/HearthCrumb/App.xaml.cs
- [ ] F020 Add appsettings.json and appsettings.development.json (`DataMode`, API base URL, feature flags) in src/HearthCrumb/
- [ ] F021 Implement `Shell` + `ShellModel` (extended splash, session restore) in src/HearthCrumb/Presentation/Shell/
- [ ] F022 Implement responsive `MainPage` per the `uno-navigation-responsive-shell` skill: TabBar (compact) ↔ NavigationView (expanded), regions Home/Menu/Orders/Account with placeholder pages, in src/HearthCrumb/Presentation/Shell/MainPage.xaml
- [ ] F023 Add global header with `StoreChip` and `CartBadge` placeholders in src/HearthCrumb/Presentation/Controls/
- [ ] F024 Add per-area route registration stubs `Register<Area>Routes` for Home, Menu, Stores, Cart, Order, Account in src/HearthCrumb/Presentation/<Area>/<Area>Routes.cs
- [ ] F025 Define breakpoints (Compact < 600, Medium 600–1023, Expanded ≥ 1024) as a shared `ResponsiveLayout` resource in src/HearthCrumb/App.xaml

## Phase 5: Shared UI & Infrastructure

- [ ] F026 [P] Wire `MaterialToolkitTheme` with placeholder `Themes/ColorPaletteOverride.xaml` (Layer 3 replaces it) in src/HearthCrumb/App.xaml
- [ ] F027 [P] Create shared controls `OfflineBanner`, `EmptyState`, `ErrorState` (with retry command), and `ActiveOrderBanner` host in src/HearthCrumb/Presentation/Controls/
- [ ] F028 [P] Create shared `FeedView` templates (Progress/Error/None) resource dictionary in src/HearthCrumb/Themes/FeedViewTemplates.xaml
- [ ] F029 [P] Implement `OfflineCache : IOfflineCache` on Uno.Extensions.Storage in src/HearthCrumb/Infrastructure/Cache/OfflineCache.cs
- [ ] F030 [P] Implement `ConnectivityService : IConnectivity` in src/HearthCrumb/Infrastructure/Connectivity/ConnectivityService.cs
- [ ] F031 [P] Implement `LoggingTelemetry : ITelemetry` honoring the analytics consent flag in src/HearthCrumb/Infrastructure/Telemetry/LoggingTelemetry.cs
- [ ] F032 [P] Add platform seam interfaces (`ILocationService`, `IPaymentService`, `INotificationService`, `IShareService`, `ILauncherService`) in src/HearthCrumb.Core/Services/, with no-op default implementations in src/HearthCrumb/Infrastructure/Platform/
- [ ] F033 Create `Strings/en/Resources.resw` with shell strings, keyed per the x:Uid convention, in src/HearthCrumb/Strings/en/Resources.resw

## Phase 6: Dev & Demo Tools (F-14)

- [ ] F034 Implement `DevPanelPage` + `DevPanelModel` (Debug only) exposing every `IMockControl` action with AutomationIds `DevPanel.<Action>` in src/HearthCrumb/Presentation/Dev/
- [ ] F035 Add a hidden entry point to DevPanel (7 taps on version label in Account; Debug builds only) in src/HearthCrumb/Presentation/Shell/MainPage.xaml

## Phase 7: Verification of the Foundation

- [ ] F036 [P] Add a smoke test (app launches, 4 tabs present via AutomationIds `Main.Tab.<Region>`) in tests/HearthCrumb.UITests/Shell/ShellSmokeTests.cs
- [ ] F037 [P] Add unit tests for `Money` and `MockClock` in tests/HearthCrumb.Core.Tests/Common/
- [ ] F038 Verify with the Uno App MCP that the shell runs on Desktop, WebAssembly, and Android: switch tabs, resize across breakpoints, and capture compact and expanded screenshots in src/HearthCrumb/Presentation/Shell/MainPage.xaml

## Phase 8: Integration Review Additions (v1.1)

- [ ] F039 Make `IMockControl`/`MockControl` partial, with foundation members `SetNow`, `SetOffline`, `FailNextRequest`, `SetLatency`, `ResetDeviceState`, `SignInAs`, `ApplyScenario` and a scenario registry, in src/HearthCrumb.Data/Mock/MockControl.cs
- [ ] F040 [P] Make `TelemetryEvents` a `static partial class` (one `TelemetryEvents.<Area>.cs` per spec) and add `IAnalyticsConsent` in src/HearthCrumb.Core/Telemetry/
- [ ] F041 [P] Create `static partial class PricingRules` with shared `Money` helpers in src/HearthCrumb.Core/Rules/PricingRules.cs
- [ ] F042 [P] Add `Cached<T>(Value, LastUpdated)` reads and the no-auto-eviction guarantee to `IOfflineCache` in src/HearthCrumb.Core/Abstractions/IOfflineCache.cs
- [ ] F043 [P] Add `ISecureStorage` in src/HearthCrumb.Core/Abstractions/ISecureStorage.cs, with a Desktop OS-secret-store implementation in src/HearthCrumb/Infrastructure/Authentication/ (NFR-SEC-02)
- [ ] F044 [P] Define the `ILauncherService` (`CanCall`, `OpenUriAsync`, `CopyToClipboardAsync`) and `IShareService` (`ShareLinkAsync`, `SaveOrPrintAsync`) members in src/HearthCrumb.Core/Services/
- [ ] F045 Add the `IStartupTask` pipeline that `ShellModel` runs before `Main` (launch time, session restore, checkout reconciliation, deep-link routing) in src/HearthCrumb/Presentation/Shell/ShellModel.cs
- [ ] F046 [P] Create `src/HearthCrumb.Data/Shared/` with registration hooks in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] F047 [P] Add a shared `UiTestBase` (launch per platform, `ApplyScenario` through the DevPanel, compact/expanded resize, screenshot capture) in tests/HearthCrumb.UITests/UiTestBase.cs
- [ ] F048 Add DevPanel sections that render each area's `IMockControl` members and scenarios, with AutomationIds `DevPanel.<Area>.<Action>`, in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml

**Checkpoint**: the app launches on all four TFMs with a responsive shell, mock data mode, DevPanel,
and test projects. Feature work in `specs/*/tasks.md` can start in parallel.

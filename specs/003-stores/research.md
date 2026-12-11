# Research: Store Locator & Pickup Store (003-stores)

**Date**: 2026-12-07 · **Plan**: [plan.md](plan.md) · Every unknown in the Technical Context is resolved below.
Claims about third-party libraries that could not be verified in official Uno docs are marked **(to confirm in spike)**.

Uno docs consulted:
- Geolocation: https://platform.uno/docs/articles/features/windows-devices-geolocation.html
- URI Launcher: https://platform.uno/docs/articles/features/windows-system.html
- MapControl: https://platform.uno/docs/articles/controls/map-control-support.html
- WebView2: https://platform.uno/docs/articles/controls/WebView.html (incl. `#webassembly-support`)
- WebView2 implemented members: https://platform.uno/docs/articles/implemented/microsoft-ui-xaml-controls-webview2.html
- Passing Navigation Data: https://platform.uno/docs/articles/external/uno.chefs/doc/navigation/PassingNavigationData.html
- Supported platforms: https://platform.uno/docs/articles/getting-started/requirements.html

---

## R1. Geolocation across Android, iOS, Desktop, WebAssembly

**Decision**: `GeolocatorLocationService : ILocationService` wraps `Windows.Devices.Geolocation.Geolocator` on
**Android, iOS, and WebAssembly**. On **Desktop (Skia: Windows, macOS, Linux)** it returns
`LocationPermission.Unsupported`. StorePicker then opens in manual search mode (US-STORE-03), which is the
paved path for Alex and Daniel anyway. Calls are `RequestAccessAsync` then `GetGeopositionAsync` with a 10 s timeout and
`DesiredAccuracy.Default`. Store distances don't need high accuracy, and on WASM high accuracy is only used when
`DesiredAccuracyInMeters < 50`.

Platform specifics (from the Uno Geolocation doc):
- **Android**: requires `ACCESS_FINE_LOCATION` in `Platforms/Android/AndroidManifest.xml`. `RequestAccessAsync` returns `Denied` when `IsLocationEnabled` is false, so the service checks the OS location setting first and maps that case to `ServicesOff`. This separates the "location services off" edge case from "app permission denied". We add `ACCESS_COARSE_LOCATION` too, so Android 12+ users can grant approximate location.
- **iOS**: `NSLocationWhenInUseUsageDescription` in `Info.plist` (in-use only, NFR-SEC-05). No background location.
- **WASM**: `RequestAccessAsync` itself triggers the browser permission dialog, so it must only be called after the in-app pre-prompt (R2). The default timeout is 10 s in Uno's implementation. When the result is `Denied`, the docs recommend showing instructions for re-enabling it, and we do.
- **Desktop**: `Geolocator` is documented for Android, iOS, macOS, and WASM. Skia Desktop on Windows/Linux is not listed. Whether "macOS" covers the Skia macOS desktop head is **to confirm in spike**. Until confirmed, Desktop is `Unsupported` everywhere (one behavior, no per-OS fork).

**Rationale**: Uses the platform API Uno already implements (constitution VIII). Desktop customers lose nothing, because manual search is a P1 story.
**Alternatives considered**: IP-based geolocation on Desktop (rejected: imprecise, sends the IP to a third party, conflicts with NFR-SEC-05, YAGNI). Uno.Extensions or Essentials-style wrappers (no added value over `Geolocator`). A Windows Location API P/Invoke on Desktop (platform fork for a P1 story that manual search already satisfies).

## R2. Permission pre-prompt UX

**Decision**: A three-state in-app flow driven by `ILocationService.CheckPermissionAsync()`, which never prompts:

| Permission state | StorePicker opens in | UI |
|---|---|---|
| `NotDetermined` | `LocationPrompt` | Card `StorePicker.LocationPrompt` explains the benefit ("See the closest bakery and its distance; your location stays on this device"). Buttons: **Use my location** (`.UseLocation`) calls `RequestPermissionAsync()`, which shows the OS prompt. **Search by city or ZIP instead** (`.SearchInstead`). STORE-FR-002 |
| `Granted` | `Nearby` | List sorted by distance (STORE-FR-001) |
| `Denied` (OS or earlier this session) | `ManualSearch` | Search box focused. No prompt, no nag (US-STORE-01 S3). A subtle "Use my location" text link appears only if the OS allows asking again |
| `ServicesOff` | `ManualSearch` + `StorePicker.LocationHelp` | Explains how to turn on location services. "Open settings" uses `ms-settings:privacy` (mapped on Android to `Settings.ActionPrivacySettings`; on iOS it opens the main settings page, per the Launcher doc) |
| `Unsupported` (Desktop) | `ManualSearch` | No location UI at all |

A denial is remembered for the session in `ILocationService` (`DeniedThisSession`), so the pre-prompt never reappears in that session.

**Rationale**: iOS and browsers give one shot at the system prompt. Asking only after intent maximizes grants, and SC-STORE-002 makes the decline path first-class.
**Alternatives considered**: Prompt on app launch (hurts grant rate, violates "explain before prompt"). Persisting "never ask again" across sessions (the spec scopes it to the session).

## R3. Distance calculation

**Decision**: Haversine great-circle distance in **miles** (Earth radius 3958.8 mi) in `StoreSearchRules.DistanceMiles(GeoPoint a, GeoPoint b)`, computed **on the device**. Sort ascending, with ties broken by name (ordinal, ignoring case). "Nearby" means ≤ 50 miles. If no store is within 50 miles, the outcome is `NoneNearby` and the full list is shown alphabetically ("No stores nearby"). Display rounds to 0.1 mi below 10 mi and whole miles at or above 10 mi, formatted with the current culture (NFR-L10N-02). Offline, the origin is `ILocationService.LastKnownPosition` if one exists. Otherwise distances are hidden.
**Rationale**: Accurate to well under 1% at metro scale. Pure and testable. Keeps coordinates off the network (NFR-SEC-05).
**Alternatives considered**: Driving distance or ETA from a routing API (cost, network dependency, and coordinates leave the device. Not needed: the spec asks for distance). Server-side sorting with lat/lng (sends location to the server).

## R4. Geocoding city/ZIP text

**Decision**: The back-office endpoint **`GET /stores/search?q=<text>`** (see [stores-api.yaml](contracts/stores-api.yaml)) resolves the text server-side. It returns `origin` (GeoPoint + label) when the text is a known place (city or ZIP), plus `nameMatches` (store ids whose name contains the text). The client computes distances from `origin` with `StoreSearchRules` and merges the results:
1. A place resolved: stores sorted by distance from the origin (US-STORE-03 S1). If none is within 50 mi, the outcome is `NoneNearby`.
2. Otherwise, name matches: sorted by name-match rank (prefix before contains), then by name.
3. Neither: all stores alphabetically, with the note "No stores near <query>" (US-STORE-03 S2).

**Mock mode**: `MockStoreService` resolves through `Seed/places.json` (≈ 15 Seattle-metro ZIPs and cities plus one far place, Spokane 99201, for the > 50 mi case). **Offline**: the client falls back to `StoreSearchRules.MatchLocally` (case-insensitive contains on store name, city, and postal code against the cached catalog), sorted by name.
**Rationale**: No geocoding API key ships in the client. The back-office can pick and swap providers. One request returns everything. Only the typed text is sent, never device coordinates.
**Alternatives considered**: A client-side geocoding SDK (key in the client, a new dependency, and a different provider per platform). A bundled ZIP centroid table (stale and large; YAGNI with 12 stores). Name/city/ZIP string match only (fails "stores near 98101" when no store has that ZIP).

## R5. Time-zone handling

**Decision**: `Store.TimeZoneId` is an **IANA id** (e.g., `America/Los_Angeles`). `StoreHoursRules` converts `IClock.UtcNow` to store-local time with `TimeZoneInfo.FindSystemTimeZoneById(store.TimeZoneId)` (cached per id). .NET resolves IANA ids on all supported OSes. Every comparison happens in **store-local wall-clock time**: `DateOnly` + `TimeOnly`, with special hours keyed by local `DateOnly`. Status text shows store-local times with a short zone suffix only when the store's zone differs from the device's zone. Daylight-saving rules:
- Nonexistent local times (spring forward) shift forward to the first valid instant.
- Ambiguous times (fall back) use the earlier offset.

Tests cover `America/Los_Angeles`, `America/New_York`, `Pacific/Honolulu` (no DST), and `Australia/Lord_Howe` (30-min DST), plus the 2027-03-14 and 2027-11-07 US transitions.
**WASM**: .NET on WebAssembly needs time-zone data. The Uno head must not set `InvariantTimezone=true`. A Phase 1 task asserts that `FindSystemTimeZoneById("America/New_York")` works on WASM. Behavior is verified in the running WASM app via the Uno App MCP, because no Uno doc covers it (search returned no WASM time-zone guidance).
**Rationale**: SC-STORE-004 demands 100% correctness across time zones. Using the store's local time is what the spec mandates.
**Alternatives considered**: Fixed UTC offsets in the data (break at DST transitions). NodaTime (an extra dependency. BCL `TimeZoneInfo` suffices with IANA ids; revisit only if WASM time-zone data proves unreliable).

## R6. Map approach: PD-09 spike

Facts from Uno docs:
- `MapControl` is supported only on **iOS and Android**. It needs the `Uno.WinUI.Maps` package plus `MapResources`, and the "Display a map" feature is not marked for Wasm.
- `WebView2` works on all targets. On WebAssembly it is an `<iframe>`, and for cross-origin pages `ExecuteScriptAsync` fails and `NewWindowRequested` never fires.

| Option | All 4 TFMs, one path | Interaction / a11y | Cost / risk |
|---|---|---|---|
| A. **Mapsui** (`Mapsui.Uno.WinUI`, MIT, renders with SkiaSharp) | Yes. Same Skia pipeline Uno uses on every target **(to confirm in spike)** | Native C# marker hit-testing (`MapInfo`) → `storeId`. The map is not reachable by screen readers, so the accessible list stays primary | One NuGet. Needs an OSM-compatible tile source (OSM tile usage policy limits production use, so a commercial tile provider is to be chosen in the spike). WASM bundle size impact **(to confirm in spike)** |
| B. WebView2 + Leaflet (local HTML) | Yes (docs) | JS↔C# bridge for marker clicks. On WASM it must be same-origin, or `ExecuteScriptAsync` fails | Two languages, web a11y inside a native app, the iframe CSP/X-Frame constraints from the docs |
| C. Platform `MapControl` (Android/iOS) + static image fallback (Desktop/WASM) | No: two code paths | Interactive on mobile only. Desktop and Web get a static picture | Google/Apple map keys. Violates constitution II/VIII "one codebase" spirit |
| D. List only + "Open in maps" links | Yes | Fully accessible | Doesn't satisfy US-STORE-05 S1–S3 |

**Decision (recommendation)**: **Option A, Mapsui**, wrapped in a feature-local `StoreMap` UserControl (`Presentation/Stores/StoreMap.xaml`). Its API: `Stores` (IEnumerable<StoreWithDistance>), `Center` (GeoPoint?), `SelectedStoreId` (two-way), `StoreSelectedCommand`. Pages never touch Mapsui types, so B can replace A without touching `StorePickerModel`. **Fallback order if A fails**: B, then D (D means raising a Layer 7 change proposal to descope US-STORE-05 to R3).

**Spike exit criteria** (time-box 2 days in I5; report at `specs/003-stores/spike-map.md`):
1. 12 store markers plus base tiles render on Desktop (Windows, macOS, Linux), WebAssembly (Chromium + Safari), Android, and iOS from one XAML/C# path.
2. Tapping or clicking a marker raises a C# callback with the `storeId` within 100 ms. Programmatic `Center` and fit-to-bounds work.
3. Pan and zoom are smooth (no visible stutter) on a mid-range Android device. WASM: first map render ≤ 2 s on broadband. The WASM payload grows by ≤ 2 MB compressed (NFR-PERF-03 not regressed).
4. Marker and selection colors come from theme resources and work in light and dark (constitution III, NFR-A11Y-05).
5. The map container is findable by AutomationId `StorePicker.Map` through the Uno App MCP. Marker selection can be driven without pixel hunting via `StorePicker.Store.<storeId>.ShowOnMap`.
6. The license (MIT) is acceptable. A production tile provider has been selected with terms and cost recorded.
7. The report records a go/no-go decision, the package id and version for `Directory.Packages.props`, and any FCRs.

## R7. Maps and dialer handoff via Launcher

**Decision**: `StoreLinkRules` (Core, pure) builds the URIs. `ILauncherService.OpenUriAsync` launches them.

| Target | Directions URI | Call |
|---|---|---|
| Android | `geo:<lat>,<lng>?q=<urlencoded address>` (opens the default maps app chooser) | `tel:<E.164>`, `CanCall` = has telephony |
| iOS | `https://maps.apple.com/?q=<name>&address=<urlencoded address>&ll=<lat>,<lng>` | `tel:`, `CanCall` = `canOpenURL(tel:)` **(to confirm in US4 verification on iPhone vs iPad)** |
| Desktop | `https://www.google.com/maps/search/?api=1&query=<urlencoded address>` in the default browser | `CanCall` = false → Copy (`StoreDetail.CopyPhone`) |
| WASM | same web map URL, opened in a new tab | `CanCall` = false → Copy |

Grounding (URI Launcher doc):
- `Launcher.LaunchUriAsync` is supported on iOS, Android, WASM, and macOS. Skia Desktop on Windows/Linux is not listed, so the Desktop `LauncherService` falls back to `Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })` (**to confirm in US4 verification**).
- On WASM there must be **no `await` between the user's click and the launcher call**, or the browser blocks the popup. The Directions and Call commands therefore build the URI synchronously and call the launcher first. Telemetry goes after the launch.
- Clipboard copy uses `Windows.ApplicationModel.DataTransfer.Clipboard.SetContent`. Per-target support is **to confirm in US4 verification**.

**Rationale**: Respects the device's default maps app (US-STORE-04 S3) and stays testable. In Mock mode, a recording decorator exposes `LastLaunchedUri` (FCR-01) so UI tests assert on the URI instead of on an external app.
**Alternatives considered**: An in-app map with directions (out of scope). The same Google URL everywhere (ignores the iOS default and the Android chooser).

## R8. Navigation and result contract

**Decision**:
- `StorePicker` is registered as `ResultDataViewMap<StorePickerPage, StorePickerModel, Store>`. Callers use `INavigator.NavigateRouteForResultAsync<Store>("StorePicker")` (or XAML `uen:Navigation.Request="!StorePicker"` from `StoreChip` hosts that don't need the result).
- On choose, `StorePickerModel` sets the Pickup Store and then calls `NavigateBackWithResultAsync(this, data: store)`. This returns to the trigger point (US-STORE-02 S1), the same pattern as the Chefs doc's `NavigateBackWithResultAsync`.
- `StoreDetail` is registered as `DataViewMap<StoreDetailPage, StoreDetailModel, Store>` and opened from StorePicker with `NavigateDataForResultAsync<Store, Store>`. Its "Order from here" returns the Store to StorePicker, which runs the single selection flow (`ChooseStore`).

**Rationale**: One selection code path (warning, block, persist, telemetry) for list, map summary, and details.
**Alternatives considered**: Each screen setting the Pickup Store itself (duplicates FR-006/FR-007 logic).

## R9. Pickup Store persistence and sync

**Decision**:
- `PickupStoreService` stores `PickupStoreSelection { StoreId, SelectedAt, Source }` in `IOfflineCache` (FCR-03).
- For Members it pushes the selection to the `Profile` preferred store through `IAccountService` (defined in specs/006-customer-account). On sign-in it reconciles with last-write-wins on `SelectedAt`.
- On launch, `RestoreAsync` loads the selection and validates it against the catalog. A missing store or `IsActive = false` returns `StoreDeactivated`, clears the selection, and publishes `PickupStoreChangedMessage` with `Reason = StoreDeactivated`. The Cart is preserved, and 004 revalidates it.

**Rationale**: Covers US-STORE-02 S2 and the "store deactivated" edge case. Last-write-wins is the simplest rule that makes devices converge (NFR-PLAT-03).
**Alternatives considered**: Server as the only source (fails for Guests and offline).

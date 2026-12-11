# Developer agent brief (Layer 4)

**Read this whole file before writing code.** Every area agent in an iteration works from it, in parallel,
in the same source tree. Where it is silent, the [constitution](../../../.specify/memory/constitution.md)
and the [foundation plan](../../02-planning/foundation/plan.md#conventions) decide.

## Inputs, in order of authority

1. `specs/<NNN-area>/spec.md`: the stories and Given/When/Then scenarios you build. They are the acceptance test.
2. `specs/<NNN-area>/contracts/ui-contract.md`: routes, navigation, FeedView states, **AutomationIds** (verbatim), x:Uid keys, responsive behavior.
3. `specs/<NNN-area>/plan.md`, `data-model.md`, `tasks.md`, `research.md`: how to build it. `tasks.md` lists your tasks by story label (`[US1]`…).
4. `sdlc/03-design/screens/<group>.md` and the PNGs in `sdlc/03-design/mockups/<group>/`: what it looks like. **Open the PNGs** (Compact and Expanded) and match them.
5. `sdlc/03-design/design-system.md`: component → Uno control/style map, state patterns, a11y rules.
6. `sdlc/03-design/issues/DI-*.md`: known mockup defects. **Don't copy a defect into XAML**; the issue says what the fix is (RC-1 no store chip on pushed pages, RC-2 full-width text fields, RC-7 nowrap times/phones/prices, single shared scenario).

The foundation (I0) and the cross-area **seams** (Core models, service interfaces, seed JSON) already exist.
Treat them as frozen: if you need a change to a seam you don't own, don't make it. Work around it and report it.

## Grounding: Uno Platform skills and docs, not memory

- Load the matching `uno-platform-studio:*` skill before you write that kind of code: `uno-mvux-feed-basics`, `uno-mvux-feedview`,
  `uno-mvux-listfeed`, `uno-mvux-state-basics`, `uno-mvux-commands`, `uno-mvux-messaging`, `uno-mvux-selection`, `uno-navigation-routes`,
  `uno-navigation-data`, `uno-navigation-xaml`, `uno-navigation-code`, `uno-navigation-qualifiers`, `uno-toolkit-chip`, `uno-toolkit-card`,
  `uno-toolkit-autolayout`, `uno-toolkit-responsive`, `uno-toolkit-navigationbar`, `uno-themes-material`.
- Ask the Uno docs MCP (`uno_platform_docs_search`, then `uno_platform_docs_fetch`) for any API you aren't certain of.
- **Do not use the Uno App MCP** (`uno-app`): one app instance is shared, and the integrator runs it after all areas merge.

## Rules (the Layer 4 gate checks most of them)

- **MVUX**: `<Route>Model` is a `partial record` in `HearthCrumb.Presentation.<Area>`; data comes in as `IFeed`/`IListFeed`/`IState`;
  every data-bound region is a `mvux:FeedView` with `ProgressTemplate="{StaticResource FeedProgressTemplate}"`,
  `ErrorTemplate="{StaticResource FeedErrorTemplate}"` (or an `ErrorState` with `RetryCommand="{Binding Refresh}"`) and a None template.
  Commands are model methods bound in XAML. **No navigation, commands or business logic in code-behind.**
- **Navigation**: register views and routes only in your `Presentation/<Area>/<Area>Routes.cs` (`app.Regions` for tab roots, `app.Pages`
  for pushed pages). Navigate with `uen:Navigation.Request` / `uen:Navigation.Data` in XAML, or `INavigator` in the model.
  Pushed pages use a Toolkit `NavigationBar` (back + title) and **no store chip** (RC-1).
- **Theme**: Material styles and theme resources only (`PrimaryBrush`, `HC*Brush` from `Themes/HearthCrumbBrushes.xaml`). No hex colors.
  Typography via styles (`HeadlineSmall`, `TitleMedium`, `BodyMedium`, `LabelLarge`…); never `FontSize` on a `TextBlock`.
  Cards are `utu:CardContentControl`; chips `utu:Chip`/`ChipGroup`; icon-only buttons put the `FontIcon` as content with `IconButtonStyle`.
  Shared gutters/max width: `PageGutterCompact|Medium|Expanded`, `MaxContentWidth` (Themes/HearthCrumbStyles.xaml).
- **Responsive**: `{utu:Responsive Narrow=…, Normal=…, Wide=…}` = Compact < 600 / Medium 600–1023 / Expanded ≥ 1024 (App.xaml `DefaultResponsiveLayout`).
  Same visual tree at every width so AutomationIds are stable. No platform checks, no percentage sizes.
- **Accessibility**: every interactive element gets `AutomationProperties.AutomationId` exactly as the ui-contract lists it and an accessible
  name; status uses text + icon, never color alone; targets ≥ 48×48 (`MinTouchTarget`); headings set `AutomationProperties.HeadingLevel`.
- **Localization**: every user-visible string comes from `Strings/en/Resources.resw` via `x:Uid` (`<Route>.<Element>.<Property>`), or
  `Strings.Get`/`Strings.Format` in code (`Presentation/Controls/Strings.cs`). Never `Binding StringFormat`; compose with `Run`s.
  **`Resources.resw` is shared**: edit it only with the Edit tool (it refuses stale writes; re-read and retry if another agent got there first),
  and add your entries in one block `<!-- ==== <Area> ==== -->` inserted just before `</root>`.
- **Data**: services implement the Core interfaces. Mock services call `await control.SimulateRequestAsync("<AREA>", ct)` first, read seeds with
  `SeedLoader.Load<T>`, use `IClock` for time, and publish changes as `EntityMessage<T>` (or the spec's message record) via `IMessenger`.
  Register them in `src/HearthCrumb.Data/ServiceCollectionExtensions.<Area>.cs` by implementing the partial methods
  `Add<Area>Shared` / `Add<Area>Mock` / `Add<Area>Api` (Api may stay unimplemented in I1: leave the partial empty and say so).
  App-side services (platform seams, presentation services) go in `src/HearthCrumb/Infrastructure/AppServices.<Area>.cs` via the partial `Add<Area>`.
  Mock controls go in `IMockControl.<Area>.cs` + `MockControl.<Area>.cs` (use `Update(() => …)` to change state and raise `Changed`;
  implement `partial void Reset<Area>()`). Named scenarios: `services.AddSingleton(new MockScenario(...))` in your `Add<Area>Mock`.
- **Rules**: business rules live in `src/HearthCrumb.Core/Rules/` as pure static methods with `// <AREA>-FR-NNN` comments, so they get fast unit tests.
- **Telemetry**: track the events your plan names via `ITelemetry` with constants in `TelemetryEvents.<Area>.cs`.
- **Traceability**: put the story ID (`US-<AREA>-NN`) in the XML doc comment of each page, model, service and rule class you write for it.
  Test names are `<StoryId>_S<n>_<Behavior>` with underscores (`US_STORE_03_S1_SearchByCityListsMatches`), one per acceptance scenario where it is
  testable below the UI. UI tests go in `tests/HearthCrumb.UITests/<Area>/<StoryId>Tests.cs` deriving from `UiTestBase` (they compile; Layer 5 runs them).

### Lessons from I1 (each one shipped a defect that compiled and passed unit tests)

- **Selection of a record**: an `IState<SomeRecord>` bound to `SelectedItem` (ListView, ChipGroup) needs `[Value]` on the property. Without it
  MVUX exposes a de-normalized proxy that never equals the list's items, and the two-way binding fails silently (DV-08).
- **Pushed pages are not inside `MainPage`**: header controls (StoreChip, CartBadge, their popups) are not in the tree there. Anything a pushed
  page must show (for example the add-to-cart confirmation) is hosted on that page (DV-11). A page's `FindServiceProvider()` has no
  `INavigator`: pass `this.Navigator()` explicitly to `ActivatorUtilities.CreateInstance`.
- **Invokable custom controls**: a tappable card or chip-as-button needs an automation peer with the Invoke pattern plus Enter/Space handling
  (see `ProductCard`, `ActionChip`). Put the AutomationId on the element that has the peer, not on a TextBlock inside a template (DV-09, DV-10).
- **`{utu:Responsive}` cannot produce star `GridLength`s** (`Wide=2*` collapses the column to 0). Use an `Auto` column sized by its content (DV-12).
- **Cards stretch**: set `HorizontalAlignment="Stretch"` on every `utu:CardContentControl`; the style centers them.
- **Overlays on content** (InfoBar as a snackbar) need an opaque `Background` (`HCSurfaceContainerHighestBrush`) and an outline.
- **Times**: store hours and pickup times are shown in the store's time zone (003 "Time zone"), never `ToLocalTime()`. Order times use the snapshot `StoreTimeZoneId` via `StoreTime.ToStoreLocal` (PCR-01).

### Lessons from I2 (each one passed the build and unit tests, and was caught by the MCP UI tests or the running app)

- **One ViewMap per model, mapped to the generated ViewModel**: register `ViewMap<Page, XxxViewModel>` (the bindable class MVUX generates),
  not `ViewMap<Page, XxxModel>`. With two maps on one model, navigation injected the raw model: feeds rendered as "StateImpl" and methods
  were not commands (DV-13).
- **No default nested route under a tab region**: a nested route inside the Menu tab left the previous tab page visible after returning from a
  pushed page (the tab overlap). A panel that lives inside a tab page hosts itself and creates its ViewModel with
  `ActivatorUtilities.CreateInstance` (DV-14).
- **List keys must change for an update to show**: MVUX reuses a list item whose `[Key]` is unchanged, so a card whose status changes needs
  the status in its key (`CardKey = "<id>|<Status>|<AvailableFrom>"`) (DV-15).
- **Atomic state updates**: change an `IState` from its current value with `UpdateAsync(v => …)`, never read-then-write (`await State` then
  `SetAsync`): quick taps otherwise lose a step.
- **Selectors write back**: a `ChipGroup`/`ListView` writes `SelectedItem` when its items refresh or a chip is unchecked. Keep the user's
  choice in its own state and treat selector writes as requests (see `MenuCatalogRules.ClassifySelectorWrite`); don't use `Single` on a
  `ChipGroup` whose items refresh (it re-selects the first chip). Don't subclass `ChipGroup`/`Chip` to change toggling: the subclass rendered
  no chips; use the `CategoryChips.KeepSelection` behavior (DV-16).
- **Text in a horizontal `StackPanel` never wraps**: it gets infinite width. Use a `Grid` with an `Auto` icon column and a `*` text column.
- **Long-lived DevPanel lists are not virtualized**: scenario lists use `ItemsControl` so UI tests and the App MCP can find every button.
- **Mock state survives a device reset unless the area resets it**: server-side mock data (saved member carts) is restored in `Reset<Area>()`,
  so a scenario gives the same result on every run.

## Ownership: write only here

| Area | Your folders and files |
|---|---|
| any | `src/HearthCrumb.Core/Rules/<YourRules>.cs` and `*.<Area>.cs` partials · `src/HearthCrumb.Core/Telemetry/TelemetryEvents.<Area>.cs` · `src/HearthCrumb.Data/Mock/*<Area-noun>*` · `src/HearthCrumb.Data/Mock/IMockControl.<Area>.cs`, `MockControl.<Area>.cs` · `src/HearthCrumb.Data/ServiceCollectionExtensions.<Area>.cs` · `src/HearthCrumb/Presentation/<AreaFolder>/**` · `src/HearthCrumb/Infrastructure/AppServices.<Area>.cs` · `tests/*/<Area>/**` · your block in `Strings/en/Resources.resw` |
| Stores (003) | also `src/HearthCrumb.Data/Shared/PickupStoreService.cs`, `src/HearthCrumb/Presentation/Controls/StoreChip.*`, `src/HearthCrumb/Presentation/Shell/MainModel.Stores.cs` (adds `IFeed<string> StoreName`), `Infrastructure/Platform/Location*` |
| Menu (002) | also `Presentation/Controls/AvailabilityTag.*`, `ProductCard.*`, `DietaryTag.*`, `PriceText.*`, `AllergenList.*` |
| Cart (004) | also `Presentation/Controls/CartBadge.*` (+ `CartBadgeModel`), `QuantityStepper.*`, `PriceSummary.*`, `Presentation/Shell/MainModel.Cart.cs` (adds `IFeed<int> CartCount`) |
| Order (005) | also `Presentation/Controls/OrderProgress.*`, `ActiveOrderBanner.*` (fill the I0 host), `Infrastructure/Platform/Payment*`, `Notification*` |

Never edit: `specs/`, `sdlc/` (the integrator writes the Layer 4 docs), `App.xaml(.cs)`, `MainPage.xaml`, `AppRoutes.cs`,
foundation files, another area's folders, or the Core seams (Models, Services) except to add members your spec owns that the seams agent missed
(say so in your report).

## Build and verify (parallel-safe)

Other agents build at the same time. Use your own artifacts path so builds don't collide:

```bash
A=/private/tmp/claude-501/s/582544030104/scratchpad/artifacts-<area>
dotnet build src/HearthCrumb.Core/HearthCrumb.Core.csproj --artifacts-path $A
dotnet build src/HearthCrumb.Data/HearthCrumb.Data.csproj --artifacts-path $A
dotnet build src/HearthCrumb/HearthCrumb.csproj -f net10.0-desktop --artifacts-path $A
dotnet test tests/HearthCrumb.Core.Tests --artifacts-path $A
dotnet test tests/HearthCrumb.Data.Tests --artifacts-path $A
dotnet build tests/HearthCrumb.UITests --artifacts-path $A
```

If the app build fails **only** in another area's files, that agent is mid-edit: carry on, rebuild later, don't touch their files.
Your work is done when your projects build with 0 errors, your tests pass, and `node sdlc/04-development/scripts/validate-dev.mjs --check`
reports 0 errors attributable to your files.

## Report (final message, concise)

1. Stories and scenarios built, with the test name for each scenario (or why it is UI-only).
2. Files created or changed, grouped by project.
3. Decisions and deviations (spec ref → what you did and why), seam changes you needed, open questions.
4. Build, test and gate results (paste the summary lines).
5. What the integrator should check in the running app (AutomationIds to tap, expected text), at Compact and Expanded.

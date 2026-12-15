# Hearth & Crumb Design System

**Owner**: Designer (Layer 3) · **Version**: 1.0.0 · **Date**: 2026-12-07 · **Base**: Uno Material (Material Design 3) + Uno Toolkit

Hearth & Crumb doesn't invent a component library. It is a **brand layer on the org's Uno Material Design
System**: the same roles, type scale, shapes and components that Uno Material ships in XAML. It changes the
palette, adds a serif display face, and defines a few bakery-specific tokens. This is constitution
Principle III ("the design system is the contract") in practice. Designers mock up with the components that
developers will actually write, and every token has exactly one XAML key.

```
tokens/hearth-crumb.tokens.json  ──build-tokens.mjs──►  generated/ColorPaletteOverride.xaml   → src/HearthCrumb/Themes/ (both themes: Colors.OverrideSource)
        (source of truth)                               generated/MaterialFontsOverride.xaml  → src/HearthCrumb/Themes/ (Material only: FontOverrideSource)
                                                        generated/HearthCrumbBrushes.xaml     → merged in App.xaml
                                                        generated/hearth-crumb.css            → the Claude Design canvas (overrides DS CSS vars)
                                                        generated/contrast-report.md          → WCAG gate (fails the build below AA)
```

**Default theme in the app**: the running app uses Uno's **Simple** theme, because Uno Platform Studio supports only Simple. It takes
the same palette and brushes, but Simple's own control shapes and Inter type (no Fraunces). The mockups and the Material details below
apply when Settings → Simple design system is off (Debug builds). Use only style keys both themes share. Simple-only fixes live in
`src/HearthCrumb/Themes/SimpleOverrides.xaml`.

## 1. Foundations

### Color

The brand is a warm bakery palette: **crust** (burnt-orange primary), **flour** (warm off-white surfaces),
**cocoa** (secondary) and **sage** (tertiary, used for "available" and dietary cues). Each role is a Material 3
role, so Uno Material's ~288 generated brushes (state layers, disabled, pressed) derive from it automatically.

| Role | Light | Dark | Used for |
|---|---|---|---|
| Primary / On | `#8F4C1F` / `#FFFFFF` | `#FFB68E` / `#532200` | Primary actions (Add to cart, Place order), active state, links |
| Primary container / On | `#FFDBC8` / `#331200` | `#713610` / `#FFDBC8` | Featured banners, selected chips, the active order banner |
| Secondary / container | `#755846` / `#F9DCC9` | `#E5BFA8` / `#5B4130` | Tonal buttons, nav indicator pill, quantity stepper |
| Tertiary / container | `#4F6440` / `#D1EABC` | `#B5CEA1` / `#384C2A` | Dietary tags, "open now", pickup ready |
| Error / container | `#BA1A1A` / `#FFDAD6` | `#FFB4AB` / `#93000A` | Validation, payment declined, cart badge |
| Background / Surface | `#FFF8F4` / `#FFFBF8` | `#1A120E` / `#2A201B` | Page and card grounds |
| Surface variant / On | `#F4DED4` / `#52443C` | `#52443C` / `#D7C2B8` | Secondary text, input fills |
| Outline / variant | `#85736A` / `#D7C2B8` | `#A08D84` / `#52443C` | Field borders, dividers |

Uno Material has no keys for the M3 *surface-container* levels, so they are emitted as `HCSurfaceContainer{Lowest,Low,,High,Highest}Brush`.

**Brand extensions** (`HearthCrumbBrushes.xaml`, `HC*Brush`):

| Token | Light (bg / fg) | Meaning | Rule |
|---|---|---|---|
| `HCAvailableContainer` | `#D1EABC` / `#0D2002` | In stock, open now | always with a check icon and the word "Available" or "Open" |
| `HCLowStockContainer` | `#FFDEA6` / `#261A00` | Only N left, closing soon | always with "Only 3 left" text |
| `HCSoldOutContainer` | `#EDE0DA` / `#52443C` | Sold out, closed | always with the "Sold out" text and the item dimmed to 60% |
| `HCRewardsContainer` | `#FFDEA6` / `#261A00` | Loyalty stars (R3) | star icon plus a number |
| `HCPhotoPlaceholder` | `#F6E5DB` / `#85736A` | Image loading or missing | glyph plus caption, 3:1 non-text contrast |

**Contrast gate**: 56 foreground/background pairs across light and dark. Text pairs need ≥ 4.5:1 and non-text pairs need ≥ 3:1.
The lowest text ratio is 5.90:1 (light) and 5.04:1 (dark). See [generated/contrast-report.md](generated/contrast-report.md).
Colors are never the only signal (NFR-A11Y-04).

### Typography

| Scale | Family | Why |
|---|---|---|
| Display, Headline | **Fraunces** (variable serif, SIL OFL 1.1), weight 400–500 | Warm, hand-made bakery character for page titles and hero copy |
| Title, Body, Label | Roboto (Uno Material default) | Legibility at small sizes. Prices, options and forms stay neutral |

Sizes are the unchanged Material 3 scale (Display Large 57/64 … Label Small 11/16). This means every Uno
`DisplayLarge`…`LabelSmall` `TextBlock` style works as is. Only the family keys for Display and Headline change,
via `MaterialFontsOverride.xaml` (`DisplayLargeFontFamily` … `HeadlineSmallFontFamily`), with the font at
`Assets/Fonts/Fraunces.ttf`. Text scales with the OS setting up to 200% (NFR-A11Y-03). Layouts must reflow, not clip.

### Shape, spacing, elevation, motion

- **Shape**: the Material 3 defaults. Cards 12, chips and fields 8 (Uno: 4 for fields), sheets and dialogs 28, buttons are full pills.
- **Spacing**: a 4px grid. Page gutters are 16 (compact), 24 (medium) and 32 (expanded). Max content width is 1200.
- **Elevation**: tonal elevation first, shadows only on FAB, menus and elevated cards (level 1).
- **Motion**: Uno Material defaults. Respect Reduce Motion: the order-status progress animates only when it's allowed.

### Breakpoints and layout

| Width class | Range | Navigation | Cart | Typical grid |
|---|---|---|---|---|
| Compact | < 600 | Bottom `TabBar` (4 tabs) | Page | 1 column, 2-up product cards |
| Medium | 600–1023 | `NavigationView` compact (rail) | Page | 2 columns |
| Expanded | ≥ 1024 | `NavigationView` left pane (240) | Side panel on Menu | 3–4 columns, list + detail |

Implemented with the Toolkit `Responsive` markup extension and a shared `ResponsiveLayout` resource (foundation F025).
Mockups are drawn at Compact (390) and Expanded (1280). Medium follows the Expanded structure with the rail.

## 2. Components: canvas → Uno

Mockups mount the org design system's real components. Each one maps to exactly one Uno control and style.

| Design-system component | Uno control · style key | Hearth & Crumb use |
|---|---|---|
| Button `filled` | `Button` · `FilledButtonStyle` | One primary action per screen: Add to cart, Go to checkout, Place order |
| Button `tonal` | `Button` · `FilledTonalButtonStyle` | Secondary actions: Reorder, Change store |
| Button `outlined` | `Button` · `OutlinedButtonStyle` | Tertiary actions: View receipt, Edit |
| Button `text` | `Button` · `TextButtonStyle` | Inline actions: See all, Forgot password? |
| IconButton | `Button` · `IconButtonStyle` (+ `ControlExtensions.Icon`) | Favorite toggle (`IconToggleButtonStyle`), quantity −/+, close |
| FAB / ExtendedFAB | `Button` · `FabStyle` | Expanded Menu: View cart (n) when the side panel is collapsed |
| Card (elevated / filled / outlined) | Toolkit `CardContentControl` · `ElevatedCardContentControlStyle` / `FilledCardContentControlStyle` / `OutlinedCardContentControlStyle` | Product card, store card, order card, summary |
| List / ListItem | `ListView` · Material `ListViewItemStyle` | Store list, account hub, order history, cart lines |
| Chip `filter` / `assist` / `input` | Toolkit `Chip` in `ChipGroup` · `FilterChipStyle` / `AssistChipStyle` / `InputChipStyle` | Category and dietary filters, "Open now" |
| SegmentedButton | Toolkit `TabBar` · `SegmentedStyle` (or `ChipGroup` single select) | ASAP vs Scheduled pickup, Light/Dark/System |
| Tabs | Toolkit `TabBar` · `TopTabBarStyle` | Orders: Active / Past |
| TextField | `TextBox` / `PasswordBox` · `OutlinedTextBoxStyle` + `ControlExtensions.Icon`, Toolkit `InputExtensions` (ReturnType, AutoFocusNext) | Sign in, checkout contact, store search |
| SearchBar | `TextBox` · `OutlinedTextBoxStyle` with leading search icon | Menu and store search |
| Checkbox / Switch / RadioButton | `CheckBox` / `ToggleSwitch` / `RadioButton` · Material defaults | Options, notification and consent toggles, pickup-time choice |
| ProgressIndicator | `ProgressRing` / `ProgressBar` · Material | `FeedView` ProgressTemplate, order status |
| Snackbar | Toolkit-style snackbar presenter (`INotificationPresenter` in Layer 4) | "Added to cart · View", undo remove |
| Dialog | `ContentDialog` via Navigation `ShowMessageDialogAsync` | Replace cart?, Delete account confirm |
| BottomSheet / SideSheet | Toolkit `DrawerFlyoutPresenter` (bottom / right) | Item options on compact (optional), cart side panel on expanded |
| Badge | `InfoBadge` on TabBarItem / header | Cart count, active order |
| TopAppBar | Toolkit `NavigationBar` | Pushed pages (title + back) |
| NavigationBar | Toolkit `TabBar` · `BottomTabBarStyle` | Compact shell (`KitTabBar`) |
| NavigationRail / Drawer | `NavigationView` · Material | Expanded shell (`KitSideNav`) |
| Divider | Toolkit `Divider` | Sections in lists and summaries |

### Hearth & Crumb composites (Layer 4 builds these as `UserControl`s in `Presentation/Controls/`)

| Composite | Built from | Notes |
|---|---|---|
| `StoreChip` | Assist-style button + location icon + store name + chevron | In the global header (PD-03). Opens `StorePicker`. Announced as "Pickup store: Elm Street. Change store" |
| `CartBadge` | `IconButton` + `InfoBadge` | In the global header. On Expanded Menu it toggles the cart side panel |
| `ProductCard` | `CardContentControl` filled + photo + name + price + `AvailabilityTag` + favorite toggle | 2-up compact, 3–4-up expanded. Sold-out cards dim to 60% and keep their text |
| `AvailabilityTag` | `Border` with `HC*Container` brush + icon + text | Available / Only N left / Sold out / Available from 2:00 PM |
| `DietaryTag` | Small `Chip` (non-interactive) with the tertiary container | Vegan, Gluten-free, Nut-free. Full allergen list on ItemDetail |
| `QuantityStepper` | Two `IconButton`s + value `TextBlock` | 48×48 targets. The value is announced with `AutomationProperties.LiveSetting` |
| `PriceSummary` | `Grid` of label/value rows + `Divider` | Subtotal, estimated tax, total. Shared by Cart, Checkout and Receipt |
| `OrderProgress` | 4-step tracker (Received → Baking → Ready → Picked up) | Each step has an icon and a label, plus a live region |
| `ActiveOrderBanner` | Primary-container banner + link | Shown on Home and Orders while an order is active (foundation F027) |
| `OfflineBanner`, `EmptyState`, `ErrorState` | Foundation F027 controls | Used by every `FeedView` |

## 3. State patterns

Every data screen is an MVUX `FeedView`, so its states share one look (foundation F028):

| State | Pattern | Copy rule |
|---|---|---|
| Loading | Skeleton blocks in the surface-container-high color, shaped like the content, plus an indeterminate ring after 1 s | No "Loading..." text unless it takes longer than 3 s |
| Empty | Inline illustration, headline, one sentence, one action | Says what to do next: "Your cart is empty. Browse the menu." |
| Error | Error-container banner or full-state, plain language, **Retry** | Never shows codes or stack traces. Keeps the user's input |
| Offline | `OfflineBanner` at the top with the last-updated time. Cached content stays visible. Browsing and Add to cart still work (rechecked at checkout); Checkout and account changes are disabled with a reason (DD-06) | "You're offline. Showing what we saved at 9:41 AM." |
| Sold out / closed | `AvailabilityTag` + dimmed card + alternative (next opening, schedule (R2, PD-12)) | Text + icon, never color alone |

The states boards on the canvas show these for each area.

## 4. Accessibility rules (WCAG 2.2 AA, constitution VI)

- Contrast is enforced by `build-tokens.mjs`. Pair each background only with its own `on-` color.
- Touch targets are at least 44×44 (we use 48). Spacing between targets is 8 or more.
- Every interactive element has an `AutomationId` (`<Route>.<Element>`, from each spec's `ui-contract.md`) and an accessible name. Icon-only buttons set `AutomationProperties.Name`.
- Focus order follows the reading order. Focus is visible (Material focus ring). Dialogs trap focus and restore it on close.
- Dynamic changes (cart count, order status, added to cart) use live regions.
- Text scales to 200% without loss. Layouts reflow, and prices and buttons never truncate.
- Motion respects Reduce Motion.

## 5. Where it lives

| Artifact | Path |
|---|---|
| Token source | [tokens/hearth-crumb.tokens.json](tokens/hearth-crumb.tokens.json) |
| Build + contrast gate | [scripts/build-tokens.mjs](scripts/build-tokens.mjs) |
| Generated XAML / CSS | [generated/](generated/) |
| Mockups (canvas source) | [canvas/project/](canvas/project/) · published canvas linked in the [README](README.md) |
| Per-screen specs for Layer 4 | [screens/](screens/) |
| Canvas authoring brief + DS API | [reference/](reference/) |

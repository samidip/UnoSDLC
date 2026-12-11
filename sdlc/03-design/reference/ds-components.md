# Uno Material Design System: component API (canvas)

A summary of the org's **Uno Material Design System** (Claude Design system, bundle global
`DesignSystem_0f59e7`), taken from its `.d.ts` files. Each component draws the Uno Material
style named in the right-hand column, so a mockup that mounts `Button variant="tonal"` maps
directly to `FilledTonalButtonStyle` in XAML. See [design-system.md](../design-system.md) for the full mapping.

## Mounting

```html
<x-import component-from-global-scope="DesignSystem_0f59e7.Button" variant="filled" icon="Check">Add to cart</x-import>
<x-import component-from-global-scope="DesignSystem_0f59e7.Chip" type="filter" selected="{{ yes }}">Vegan</x-import>
<x-import component-from-global-scope="DesignSystem_0f59e7.TextField" label="Email" supporting-text="We send your receipt here" style="width: 100%"></x-import>
```

- Write camelCase props in kebab-case (`supporting-text`, `trailing-icon`, `full-width`).
- Pass booleans, numbers, arrays and objects through `{{ hole }}`, where the value comes from `renderVals()`. A bare string `"true"` stays a string.
- Element content becomes `children`. `style="…"` on the `x-import` only places and sizes the slot.
- **Icons**: the `icon` props take a name from the list at the end. Some icons the bakery needs aren't in that set (home, storefront, shopping bag, bakery, receipt, credit card, lock, eye, plus/minus). For those, use inline stroke SVG in markup, `aria-hidden="true"`, 24px, `stroke="currentColor"`, `stroke-width="2"`.

## Components

| Component | Props | Uno XAML equivalent |
|---|---|---|
| `Button` | `variant` filled\|tonal\|elevated\|outlined\|text · `size` xsmall\|small(40px, default)\|medium\|large\|xlarge · `shape` round\|square · `icon`, `trailingIcon` · `toggle`, `selected`, `disabled`, `fullWidth` · children | `FilledButtonStyle`, `FilledTonalButtonStyle`, `ElevatedButtonStyle`, `OutlinedButtonStyle`, `TextButtonStyle` |
| `IconButton` | `icon` · `variant` standard\|filled\|tonal\|outlined · `size` · `toggle`, `selected`, `disabled` · **`label` (accessible name, required)** | `IconButtonStyle`, `IconToggleButtonStyle` |
| `FAB` | `icon`, `size` small\|regular\|medium\|large, `color` primary\|secondary\|tertiary\|surface, `solid`, `lowered`, `label` | `FabStyle` family |
| `ExtendedFAB` | `icon`, children, `size`, `color`, `solid`, `extended` | `FabStyle` + content |
| `SegmentedButton` | `segments` [{label, icon, disabled}], `selected` [indices], `multiple`, `density` 0…-3 | Toolkit `SegmentedStyle` (TabBar) / `ChipGroup` |
| `Card` | `variant` elevated\|filled\|outlined · `interactive` · `media` (url) · `mediaHeight` · `headline`, `subhead`, `supportingText` · `actions` · children | Toolkit `CardContentControl` (`ElevatedCardContentControlStyle`, `FilledCardContentControlStyle`, `OutlinedCardContentControlStyle`) |
| `List` / `ListItem` | List: `items` [ListItem], `segmented`, `dividers`. ListItem: `headline`, `overline`, `supportingText`, `leading` + `leadingType` icon\|avatar\|monogram\|image, `trailing` (icon name), `trailingText`, `selected`, `disabled` | `ListView` + `ListViewItemStyle` |
| `Divider` | `inset` none\|inset\|middle, `vertical` | Toolkit `Divider` |
| `Dialog` | `open`, `icon`, `headline`, children, `actions`, `fullscreen`, `modal`, `confirmLabel` (positions inside nearest positioned ancestor) | `ContentDialog` (`MaterialContentDialogStyle`) via Navigation dialogs |
| `BottomSheet` | `open`, `modal`, children, `maxHeight` | Toolkit `DrawerFlyoutPresenter` (bottom) |
| `SideSheet` | see `.prompt.md` | Toolkit `DrawerFlyoutPresenter` (right) |
| `Badge` | `value` true (dot) \| number \| text, `max` | `InfoBadge` / TabBarItem badge |
| `ProgressIndicator` | `type` linear\|circular, `value` 0–1 (omit = indeterminate), `size`, `thick` | `ProgressBar` / `ProgressRing` (FeedView progress template) |
| `Snackbar` | `message`, `action`, `closable`, `longerAction` | Toolkit / custom snackbar (`ShowMessageDialogAsync` alternative) |
| `TextField` | `variant` outlined(default)\|filled · `label`, `value`, `placeholder`, `supportingText`, `error`, `disabled` · `leadingIcon`, `trailingIcon`, `prefix`, `suffix`, `multiline`, `type` | `TextBox` `OutlinedTextBoxStyle` + `ControlExtensions.Icon`; `PasswordBox` |
| `SearchBar` | `placeholder`, `value`, `leadingIcon`, `trailingIcon`, `results` | `TextBox` `OutlinedTextBoxStyle` with search icon / `AutoSuggestBox` |
| `TopAppBar` | `title`, `subtitle`, `size` small\|medium\|large, `centered`, `scrolled`, `leadingIcon`, `actions` [name or {icon,label}] | Toolkit `NavigationBar` |
| `NavigationBar` | `items` [{icon, label, badge}], `selected` | Toolkit `TabBar` `BottomTabBarStyle` |
| `NavigationRail` / `NavigationDrawer` | rail: `items`, `selected`, `expanded`, `fab`. drawer: `sections`, `selected`, `headline` | `NavigationView` |
| `Tabs` | `tabs` [{label, icon, badge}], `selected`, `variant` primary\|secondary | Toolkit `TabBar` `TopTabBarStyle` |
| `Checkbox` | `checked`, `indeterminate`, `error`, `disabled`, `label` | `CheckBox` |
| `RadioButton` | `checked`, `disabled`, `label`, `name` | `RadioButton` |
| `Switch` | `checked`, `disabled`, `icons`, `label` | `ToggleSwitch` |
| `Chip` | `type` assist\|filter\|input\|suggestion, children, `icon`, `selected`, `elevated`, `disabled`, `onRemove` | Toolkit `Chip` / `ChipGroup` (`FilterChipStyle`, `AssistChipStyle`, `InputChipStyle`, `SuggestionChipStyle`) |
| `Avatar` | `initials`, `size`, `checked` (prefer `initials`: avatar images need extra files) | `PersonPicture` |
| `DatePicker`, `TimePicker` | see `.prompt.md` | `CalendarDatePicker`, `TimePicker` |

## Icon names available

Accessibility, AccountCircle, Add, AddCircle, Alarm, ArrowBack, ArrowDropDown, ArrowDropUp,
ArrowForward, Bookmark, BookmarkFilled, Cancel, Check, CheckSmall, ChevronBackward,
ChevronForward, Close, DarkMode, Delete, DirectionsCar, DirectionsWalk, DoNotDisturbOn, Download,
Edit, Error, Favorite, Groups, Image, Inbox, KeyboardArrowDown, KeyboardArrowUp, Language,
LightMode, Link, List, LocationOn, Mail, Menu, MoreHoriz, MoreVert, Notifications, Person,
Photo, Redo, Schedule, Search, Send, Settings, Share, Star,
StarFilled, Stars, StarsFilled, Today, Undo, Upload, Wifi (plus media/formatting glyphs not
relevant here). The full list is in the system's `components/icons/Icon.d.ts`.

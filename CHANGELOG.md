# Changelog

## Unreleased

### Fixed

- **Light theme accent.** The light theme darkens the accent, but applying a palette (which `SollyThemeService` does on start) overwrote that, so the light theme always used the dark theme's bright accent. The theme now adjusts lightness with `--s-l-shift`, which a palette never touches.
- **Contrast (WCAG AA, 4.5:1).** Accent-colored text uses new `--s-accent-ink` tokens: unchanged in the dark theme, dark enough for every built-in palette in the light theme. `--s-text-mute` and the light `--s-text-dim` are less faint. Custom CSS that colors text with `--s-accent` / `--s-accent-soft` / `--s-accent-90` should switch to `--s-accent-ink` / `-ink-soft` / `-ink-90`.
- **Accessible names and roles**, all found with axe-core:
  - `SSelect` and `SDatePicker` triggers are named by their label (`aria-labelledby`), or by the placeholder without one. The date picker's calendar is a named dialog that the trigger `aria-controls`, and its grid has rows.
  - `SRating`: an editable rating is a named slider with `aria-valuetext` ("3 of 5", `ValueFormat`); a read-only one is an image named with its value instead of a slider-less element carrying slider attributes.
  - `SProgress` always has a name (`AriaName`, "Progress" by default).
  - `SCheckbox Indeterminate` sets the checkbox's `indeterminate` property instead of `aria-checked`, which isn't allowed on a native checkbox.
  - `SModal` no longer renders `<header>` / `<footer>`, which made a second page banner while open.
  - `SVirtualList` can be focused and scrolled with the keyboard.
  - `SCarousel` dots have a 24px hit target (WCAG 2.2 target size); they look the same.

### Added

- `SPopover AriaLabel` and `PanelId`.
- Browser tests run axe-core on every demo page in both themes and on open popups (select list, calendar, menu, modal, drawer, command palette).

- A misspelt or removed parameter no longer disappears silently. Components capture unknown attributes and render them as HTML, so `<SSplitter InitialSize="240">` compiled and did nothing. Every component now logs a warning (category `Solly.UI`) for an unknown attribute written in PascalCase, once per component and name, with a suggestion when a parameter has a similar name: `SButton: 'Varaint' is not a parameter … Did you mean 'Variant'?`. Lower-case HTML, `aria-*` and `data-*` attributes are not affected.

## 0.4.1

### Fixed

- `SSelect` and `SDatePicker` can be used from the keyboard again: arrows and Space on the trigger (and in the calendar) also scrolled the page, and the scroll closed the list right after it opened.
- `SSelect` and `SCommandPalette` prepare their list before opening, so a key pressed while the popup appears is no longer reset.
- Popovers, dropdowns and autocomplete suggestions no longer flash at the wrong place for one round trip before they are positioned, and close on an outside click from the moment they are visible.
- Popups are placed by their layout size, not the size mid enter-animation, which put them a few pixels off.

### Added

- `SollyInterop.PreventScrollKeysAsync(element)` for custom widgets that handle arrow keys.
- Browser tests (Playwright, `SollyUI.E2E`) for positioning, focus trap, scroll lock, hotkeys, drag, swipe and theme persistence. They run in CI.
- The SIL Open Font License for the bundled Space Grotesk and JetBrains Mono fonts (`fonts/OFL.txt`).

## 0.4.0

A cleanup release: one set of conventions across all components, safer JS interop, and a batch of bug fixes. It contains **breaking changes** — see the migration table below.

### Breaking changes

| Before (0.3.x) | Now (0.4.0) |
|---|---|
| `SAlertLevel`, `SBadgeLevel`, `SChipLevel`, `SToastLevel`, `STimelineLevel` | One enum, `SColor`: `Accent`, `Neutral`, `Info`, `Success`, `Warning`, `Error` |
| `Level="SAlertLevel.Warning"` | `Color="SColor.Warning"` (alert, badge, chip, progress, timeline item) |
| `new SToastMessage { Level = … }` | `new SToastMessage { Color = … }` |
| `STimelineLevel.Danger` / `Muted` | `SColor.Error` / `SColor.Neutral` (CSS: `s-tl-error` / `s-tl-neutral`) |
| `SollyOptions.Theme = "dark"` | `SollyOptions.Theme = STheme.Dark` (`Dark`, `Light`, `Auto`) |
| `SollyThemeService.SetAsync("light")` | `SetThemeAsync(STheme.Light)`. Custom theme names are replaced by `SetPaletteAsync(h, s, l)` |
| `Placement="bottom-end"` (string) | `Placement="SPlacement.Bottom" Align="SAlign.End"` |
| `SFormActions Align="between"` | `SFormActions Justify="SJustify.Between"` |
| `SForm OnValidSubmit` / `OnInvalidSubmit` without arguments | `EventCallback<EditContext>` (lambdas without parameters still work) |
| `SSplitter InitialSize` | `Size` with `@bind-Size`; `SizeChanged` fires once per drag, not on every mouse move |
| `SAutocomplete`, `SSelect`, `SCommandPalette` providers `Func<string, Task<…>>` | `Func<string, CancellationToken, Task<…>>` |
| `SVirtualList ItemsProvider` `Func<int, int, Task<(items, total)>>` | Blazor's `ItemsProviderDelegate<TItem>` (has `CancellationToken`) |
| `SCommand` mutable class | `sealed record` with `init` properties (use `with { … }`) |
| Hard-coded Russian/English UI strings | English defaults, each overridable by a parameter (`EmptyText`, `CancelText`, `PreviousPageLabel`, …) |
| Inline theme script in the host page | `<script src="_content/SollyUI/solly-boot.js"></script>` in `<head>` |

### Added

- `SFieldBase<T>`: one base class for all inputs (label, hint, validation, `EditContext` integration).
- `SOverlayBase`: shared open/close lifecycle for modal, drawer and command palette, with `@bind-Open` and `OnClosing`.
- Two-way binding: `STabs @bind-ActiveId`, `SStepper @bind-CurrentStep`, `SCarousel @bind-Current`, `SSplitter @bind-Size`, `SPopover @bind-Open`.
- `STheme.Auto` follows the OS color scheme.
- Keyboard support: splitter (arrows, Home/End), date picker grid navigation, select Home/End.
- `solly-boot.js` applies the persisted theme and palette before first paint.
- Styles for every `SColor` on alerts, toasts and timeline items.

### Fixed

- SVG `stroke-width` was rendered with the current culture (`1,6` in ru-RU) and ignored by browsers.
- `SPopover` ignored its placement and offset parameters.
- `SButton` re-rendered on every pointer move (ripple effect is now pure JS).
- `SNavLink` prefix matching treated `/form` as active on `/form-layout`.
- Nested overlays released each other's scroll lock.
- `SForm` / `SFormSummary` kept a stale `EditContext` when the model changed.
- Child components (tabs, steps, columns, slides) were never unregistered when removed.
- Carousel autoplay used an `async void` timer and could throw after disposal.
- Autocomplete leaked its portal and did not cancel superseded searches.
- `STextArea` disposed the shared JS interop service.
- `SToastService` exposed its live list; enumerating it while toasts changed could throw. It is now thread-safe.
- Modal / drawer close could run twice on a double click.
- JS interop no longer throws on circuit disconnect; unexpected `JSException`s are logged.

### Infrastructure

- Central package management (`Directory.Packages.props`) and shared `Directory.Build.props`.
- The library builds with warnings as errors.
- Test suite updated to the new API, plus regression tests for the fixes above.

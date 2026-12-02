# Changelog

## Unreleased

### Added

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

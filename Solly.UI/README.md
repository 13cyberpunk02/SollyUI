# Solly.UI

A glassmorphism + neon component library for Blazor. Frosted-glass surfaces, a single-hue neon accent system, and a full set of form, overlay, layout, and data components — all driven by one design-token palette you can recolor at runtime.

Works in **Blazor Server** and **Blazor WebAssembly**. No Node build step — CSS and fonts ship inside the package as static web assets.

[![NuGet](https://img.shields.io/nuget/v/SollyUI.svg)](https://www.nuget.org/packages/SollyUI)
[![License: MIT](https://img.shields.io/badge/License-MIT-informational.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com)
[![Tests](https://github.com/13cyberpunk02/SollyUI/actions/workflows/tests.yml/badge.svg)](https://github.com/13cyberpunk02/SollyUI/actions/workflows/tests.yml)

---

## Install

```bash
dotnet add package SollyUI
```

## Setup

Register the services in `Program.cs`:

```csharp
using Solly.UI;

builder.Services.AddSollyUI(options =>
{
    options.Theme = STheme.Dark;     // Dark | Light | Auto (follows the OS)
    options.Palette = SPalette.Teal; // accent hue
});
```

Add to the `<head>` of your host page (`App.razor` or `index.html`):

```html
<!-- applies the persisted theme and palette before first paint (no flash) -->
<script src="_content/SollyUI/solly-boot.js"></script>
<link rel="stylesheet" href="_content/SollyUI/solly.css"/>
```

Add the usings to `_Imports.razor`:

```razor
@using Solly.UI
@using Solly.UI.Components
@using Solly.UI.Core
@using Solly.UI.Icons
```

## Quick start

```razor
<SButton Variant="SVariant.Primary" Icon="@SIcons.Check">Save</SButton>

<SCard Title="Revenue" Eyebrow="LAST 30 DAYS">
    <SProgress Value="72" Color="SColor.Success" ShowValue Label="Storage" />
</SCard>

<SAlert Color="SColor.Warning" Title="Heads up" Dismissible>
    You're using 92% of your quota.
</SAlert>
```

## Conventions

- **Colors.** Every status-colored component takes `Color` of type `SColor`: `Accent`, `Neutral`, `Info`, `Success`, `Warning`, `Error`.
- **Placement.** Floating elements take `Placement` (`SPlacement`) and `Align` (`SAlign`), and flip to the other side when there is no room.
- **Binding.** Stateful components support two-way binding: `@bind-Value`, `@bind-Open`, `@bind-Current`, `@bind-Size`, `@bind-ActiveId`. The bound value is only re-applied when the parent changes it.
- **Forms.** All inputs share one base: `Label`, `Hint`, `Disabled`, `Required`, and validation through `EditContext` (`SForm` or `EditForm`). Extra attributes (`name`, `autocomplete`, `data-*`, …) go to the native input element, not the wrapper.
- **Text.** Built-in strings are English (`"Cancel"`, `"No results"`, `"Previous page"` …); every one is a parameter you can override for localization.
- **Async sources.** Search and data providers receive a `CancellationToken`; a newer query cancels the previous one.

---

## Components

40+ components across six families. Every one is themeable, keyboard-accessible, and works identically under Server and WebAssembly.

**Form controls** - `SButton`, `SInput`, `STextArea`, `SNumberInput<T>`, `SCheckbox`, `SRadioGroup<T>`, `SSwitch`, `SSlider`, `SSelect<T>` (searchable, multi-select, async), `SDatePicker`, `SRating<T>` (stars/hearts, half values), `SColorPicker` (HSV field + hex, feeds the theme palette), `SAutocomplete<T>` (free-text with static or async suggestions).

**Forms** - `SForm`, `SFormSection`, `SFormField`, `SFormActions`, with a built-in validation summary.

**Data display** - `STable<T>` (sorting, pagination, search, row selection, cell templates, server-side data via items provider), `STree<T>` (data-driven hierarchy with cascading tri-state checkboxes), `SVirtualList<T>` (virtualized rendering for thousands of rows, static or async provider), `SCard`, `SBadge`, `SChip`, `SAvatar` (+ `SAvatarGroup`), `SAlert`, `SProgress` (linear + circular), `SSkeleton`, `SEmpty`, `STimeline` (event feed with status markers), `SCarousel` (slides with arrows, dots, autoplay, swipe).

**Navigation** - `STabs`, `SAccordion`, `SBreadcrumbs`, `SDropdownMenu` (with nested submenus), `SStepper` (multi-step wizard with per-step validation), `SPagination` (standalone).

**Overlays** - `SModal`, `SDrawer`, `SPopover`, `STooltip`, `SPopconfirm`, `SToast` (service-driven), `SCommandPalette` (Cmd/Ctrl+K, fuzzy search, grouped, static or async source).

**Layout & shell** - `SShell`, `SSidebar`, `SHeader`, `SNavGroup`, `SNavLink`, `SCollapseButton`, `SSplitter` (draggable resizable panes), `SThemeToggle`, `SAmbient`, `SIcon`.

---

## Theming

Everything derives from a single accent hue expressed as three CSS custom properties (`--s-h`, `--s-s`, `--s-l`). Change the hue and the entire neon system — glows, gradients, focus rings — recolors.

Pick a preset or a custom hue at runtime:

```razor
@inject SollyThemeService Theme

<SButton OnClick="@(() => Theme.SetPaletteAsync(SPalette.Violet))">Violet</SButton>
<SButton OnClick="@(() => Theme.SetPaletteAsync(280, 90, 60))">Custom</SButton>
<SButton OnClick="@(() => Theme.SetThemeAsync(STheme.Auto))">Follow the OS</SButton>
<SButton OnClick="Theme.ToggleAsync">Toggle dark/light</SButton>
```

Built-in palettes: `Teal` (default), `Cyan`, `Violet`, `Magenta`, `Amber`, `Lime`, plus `Custom`. Theme and palette choices persist to `localStorage`.

---

## Requirements

- .NET 10.0
- Blazor Server or Blazor WebAssembly

---

## License

[MIT](LICENSE) © 2026 13cyberpunk02

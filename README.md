# SollyUI

A glassmorphism + neon component library for Blazor — frosted-glass surfaces, a single-hue neon accent system, and a full component set for Blazor Server and WebAssembly.

[![NuGet](https://img.shields.io/nuget/v/SollyUI.svg)](https://www.nuget.org/packages/SollyUI)
[![License: MIT](https://img.shields.io/badge/License-MIT-informational.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com)
[![Tests](https://github.com/13cyberpunk02/SollyUI/actions/workflows/tests.yml/badge.svg)](https://github.com/13cyberpunk02/SollyUI/actions/workflows/tests.yml)

**[Live demo →](https://13cyberpunk02.github.io/SollyUI/)**

# SollyUI with dark theme
![SollyUI with dark theme](https://raw.githubusercontent.com/13cyberpunk02/SollyUI/refs/heads/main/Solly.UI/CommonFiles/1.jpg)
# SollyUI with light theme
![SollyUI with light theme](https://raw.githubusercontent.com/13cyberpunk02/SollyUI/refs/heads/main/Solly.UI/CommonFiles/2.jpg)
# Simple page from the example project
![Simple page from the example project](https://raw.githubusercontent.com/13cyberpunk02/SollyUI/refs/heads/main/Solly.UI/CommonFiles/3.jpg)

## Install

```bash
dotnet add package SollyUI
```

See the [library README](Solly.UI/README.md) for setup, usage, and the full component list.

## Repository layout

| Project | Description |
|---|---|
| [`Solly.UI`](Solly.UI) | The component library. This is what ships to NuGet. |
| [`SollyUI.Demo.Shared`](SollyUI.Demo.Shared) | Razor Class Library with the demo pages, shared by both hosts. |
| [`SollyUI.Demo`](SollyUI.Demo) | Blazor **Server** host for the demo. |
| [`SollyUI.Demo.Wasm`](SollyUI.Demo.Wasm) | Blazor **WebAssembly** host for the demo. |
| [`SollyUI.Tests`](SollyUI.Tests) | bUnit + xUnit test suite. |

Package versions are managed centrally in `Directory.Packages.props`; shared build settings live in `Directory.Build.props`. See [CHANGELOG.md](CHANGELOG.md) for release notes.

## Running the demo

Server:

```bash
dotnet run --project SollyUI.Demo
```

WebAssembly:

```bash
dotnet run --project SollyUI.Demo.Wasm
```

Both hosts render the same demo pages from `SollyUI.Demo.Shared`, proving the components work identically under Server and WASM.

## Tests

```bash
dotnet test
```

## License

[MIT](LICENSE) © 2026 13cyberpunk02

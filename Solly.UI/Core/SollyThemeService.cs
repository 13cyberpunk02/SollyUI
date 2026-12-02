using Microsoft.Extensions.Options;
using Solly.UI.Core.Interop;

namespace Solly.UI.Core;

/// <summary>
/// Current theme and accent palette. Scoped service; changes are applied to the document and
/// persisted in localStorage. Call <see cref="InitAsync"/> once after the first render
/// (<c>SThemeToggle</c> does this for you).
/// </summary>
public sealed class SollyThemeService(SollyInterop interop, IOptions<SollyOptions> options)
{
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;
    private STheme _systemTheme = STheme.Dark;

    public STheme Theme { get; private set; } = options.Value.Theme;

    public (int H, int S, int L) Palette { get; private set; } = options.Value.InitialPalette;

    /// <summary>The theme actually shown (Auto resolved against the OS preference).</summary>
    public STheme EffectiveTheme => Theme == STheme.Auto ? _systemTheme : Theme;

    public bool IsDark => EffectiveTheme == STheme.Dark;

    public event Action? Changed;

    /// <summary>Reads the persisted theme and palette. Safe to call repeatedly; runs once.</summary>
    public async Task InitAsync()
    {
        if (_initialized) return;
        await _initLock.WaitAsync();
        try
        {
            if (_initialized) return;

            _systemTheme = await interop.GetSystemThemeAsync();
            Theme = await interop.GetStoredThemeAsync() ?? Theme;
            Palette = await interop.GetStoredPaletteAsync() ?? Palette;

            // apply without persisting, so options-based defaults stay defaults
            await interop.SetThemeAsync(Theme, persist: false);
            await interop.SetPaletteAsync(Palette.H, Palette.S, Palette.L, persist: false);

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }

        Changed?.Invoke();
    }

    public async Task SetThemeAsync(STheme theme)
    {
        if (Theme == theme) return;
        Theme = theme;
        await interop.SetThemeAsync(theme);
        Changed?.Invoke();
    }

    /// <summary>Switches between dark and light (Auto is resolved first).</summary>
    public Task ToggleAsync() => SetThemeAsync(IsDark ? STheme.Light : STheme.Dark);

    public Task SetPaletteAsync(SPalette palette) =>
        SetPaletteAsync(palette == SPalette.Custom ? options.Value.InitialPalette : palette.ToHsl());

    public Task SetPaletteAsync(int hue, int saturation = 100, int lightness = 47) =>
        SetPaletteAsync((hue, saturation, lightness));

    private async Task SetPaletteAsync((int H, int S, int L) hsl)
    {
        var clamped = (Math.Clamp(hsl.H, 0, 360), Math.Clamp(hsl.S, 0, 100), Math.Clamp(hsl.L, 0, 100));
        if (Palette == clamped) return;
        Palette = clamped;
        await interop.SetPaletteAsync(Palette.H, Palette.S, Palette.L);
        Changed?.Invoke();
    }
}

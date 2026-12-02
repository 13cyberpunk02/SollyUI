using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Solly.UI.Core;

namespace SollyUI.Tests.ComponentTests;

public class ThemeServiceTests : SollyTestContext
{
    private SollyThemeService Svc => Services.GetRequiredService<SollyThemeService>();

    [Fact]
    public void Defaults_to_dark()
    {
        Svc.Theme.Should().Be(STheme.Dark);
        Svc.IsDark.Should().BeTrue();
    }

    [Fact]
    public async Task SetThemeAsync_changes_theme_and_raises_event()
    {
        var raised = 0;
        Svc.Changed += () => raised++;

        await Svc.SetThemeAsync(STheme.Light);

        Svc.Theme.Should().Be(STheme.Light);
        Svc.IsDark.Should().BeFalse();
        raised.Should().Be(1);
    }

    [Fact]
    public async Task SetThemeAsync_to_same_theme_is_a_noop()
    {
        var raised = 0;
        Svc.Changed += () => raised++;

        await Svc.SetThemeAsync(STheme.Dark);

        raised.Should().Be(0);
    }

    [Fact]
    public async Task ToggleAsync_flips_between_dark_and_light()
    {
        await Svc.ToggleAsync();
        Svc.Theme.Should().Be(STheme.Light);

        await Svc.ToggleAsync();
        Svc.Theme.Should().Be(STheme.Dark);
    }

    [Fact]
    public async Task Auto_theme_resolves_to_a_concrete_effective_theme()
    {
        await Svc.SetThemeAsync(STheme.Auto);

        Svc.Theme.Should().Be(STheme.Auto);
        Svc.EffectiveTheme.Should().NotBe(STheme.Auto);
    }

    [Fact]
    public async Task SetPaletteAsync_clamps_out_of_range_values()
    {
        await Svc.SetPaletteAsync(400, 150, -5);

        Svc.Palette.S.Should().BeInRange(0, 100);
        Svc.Palette.L.Should().BeInRange(0, 100);
        Svc.Palette.H.Should().BeInRange(0, 360);
    }
    
    [Fact]
    public async Task SetPaletteAsync_enum_updates_palette()
    {
        await Svc.SetPaletteAsync(SPalette.Violet);
        var (h, _, _) = SPalette.Violet.ToHsl();
        Svc.Palette.H.Should().Be(h);
    }

    [Fact]
    public async Task SetPaletteAsync_raw_updates_palette()
    {
        await Svc.SetPaletteAsync(200, 90, 50);
        Svc.Palette.Should().Be((200, 90, 50));
    }

    [Fact]
    public async Task SetPaletteAsync_raises_changed()
    {
        var raised = 0;
        Svc.Changed += () => raised++;
        await Svc.SetPaletteAsync(SPalette.Cyan);
        raised.Should().Be(1);
    }
}
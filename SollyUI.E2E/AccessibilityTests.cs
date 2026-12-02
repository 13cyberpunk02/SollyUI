using System.Text;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

namespace SollyUI.E2E;

/// <summary>
/// axe-core (WCAG 2.x A/AA rules) on every demo page in both themes, and on the popups,
/// which only exist in the DOM while open.
/// </summary>
public sealed class AccessibilityTests(DemoServerFixture server) : E2ETestBase(server)
{
    public static TheoryData<string, string> PagesInBothThemes()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in new[] { "dark", "light" })
            foreach (var row in (IEnumerable<object[]>)PageSmokeTests.Routes)
                data.Add((string)row[0], theme);
        return data;
    }

    [Theory]
    [MemberData(nameof(PagesInBothThemes))]
    public async Task Page_has_no_accessibility_violations(string route, string theme)
    {
        await OpenInThemeAsync(route, theme);
        await AssertAccessibleAsync();
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_select_list_is_accessible(string theme)
    {
        await OpenInThemeAsync("select", theme);
        await Block("Basic").Locator(".s-select-trigger").ClickAsync();
        await Page.Locator(".s-pop-panel[data-place]").WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_calendar_is_accessible(string theme)
    {
        await OpenInThemeAsync("datepicker", theme);
        await Block("Basic").Locator(".s-dp-trigger").ClickAsync();
        await Page.Locator(".s-pop-panel[data-place] .s-cal").WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_menu_is_accessible(string theme)
    {
        await OpenInThemeAsync("menu", theme);
        await Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Actions" }).ClickAsync();
        await Page.GetByRole(AriaRole.Menu).WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_modal_is_accessible(string theme)
    {
        await OpenInThemeAsync("modal", theme);
        await Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open modal" }).ClickAsync();
        await Page.GetByRole(AriaRole.Dialog).WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_drawer_is_accessible(string theme)
    {
        await OpenInThemeAsync("drawer", theme);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Открыть слева" }).ClickAsync();
        await Page.GetByRole(AriaRole.Dialog).WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Open_command_palette_is_accessible(string theme)
    {
        await OpenInThemeAsync("command-palette", theme);
        var palette = Page.Locator(".s-cmdk");
        await EventuallyAsync(async () =>
        {
            if (await palette.CountAsync() == 0) await Page.Keyboard.PressAsync("Control+k");
            return await palette.CountAsync() > 0;
        }, "Ctrl+K opens the palette");
        await Page.Locator(".s-cmdk-item").First.WaitForAsync();
        await AssertAccessibleAsync(popup: true);
    }

    // ------------------------------------------------------------------

    private async Task OpenInThemeAsync(string route, string theme)
    {
        await OpenAsync(route);
        if (theme == "dark") return;   // the demo's default

        // solly-boot.js applies the stored theme before first paint
        await Page.EvaluateAsync($"localStorage.setItem('solly-theme', '{theme}')");
        await Page.ReloadAsync();
        await Page.Locator("[data-e2e-ready]").WaitForAsync(new() { State = WaitForSelectorState.Attached });
    }

    /// <param name="popup">
    /// Popups are portaled to &lt;body&gt; on purpose, outside the page landmarks, so the
    /// "all content in landmarks" best practice does not apply to them.
    /// </param>
    private async Task AssertAccessibleAsync(bool popup = false)
    {
        // contrast is measured on what is painted: let enter animations (fades) finish
        await Page.EvaluateAsync("""
            () => Promise.allSettled(document.getAnimations()
                .filter(a => isFinite(a.effect?.getTiming().iterations))
                .map(a => a.finished))
            """);

        var result = await Page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions
            {
                Type = "tag",
                Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"],
            },
            Rules = popup ? new Dictionary<string, RuleOptions> { ["region"] = new() { Enabled = false } } : null,
        });

        if (result.Violations.Length == 0) return;

        var report = new StringBuilder();
        foreach (var violation in result.Violations)
        {
            report.AppendLine($"{violation.Id} ({violation.Impact}): {violation.Help}");
            foreach (var node in violation.Nodes.Take(5))
            {
                report.AppendLine($"    {string.Join(" ", node.Target)}");
                foreach (var check in node.Any.Concat(node.All).Concat(node.None))
                    report.AppendLine($"      {check.Message}");
            }
            if (violation.Nodes.Length > 5) report.AppendLine($"    … and {violation.Nodes.Length - 5} more");
        }
        throw new Xunit.Sdk.XunitException("Accessibility violations:\n" + report);
    }
}

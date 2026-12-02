namespace SollyUI.E2E;

/// <summary>Every demo page renders interactively without a JS error or a Blazor error.</summary>
public sealed class PageSmokeTests(DemoServerFixture server) : E2ETestBase(server)
{
    public static TheoryData<string> Routes =>
    [
        "", "theming", "button", "input", "number", "textarea", "checkbox", "radio", "switch", "slider",
        "select", "datepicker", "rating", "color-picker", "autocomplete", "form", "form-layout", "card",
        "badge", "primitives", "feedback", "table", "tree", "virtual-list", "timeline", "carousel",
        "tabs", "accordion", "breadcrumbs", "menu", "stepper", "modal", "drawer", "popover", "tooltip",
        "popconfirm", "toast", "command-palette", "shell", "splitter", "icon",
    ];

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Page_renders_without_errors(string route)
    {
        await OpenAsync(route);

        (await Page.Locator("h1").CountAsync()).Should().BeGreaterThan(0);
        (await EvalAsync("getComputedStyle(document.body).fontFamily")).Should().Contain("Solly");
    }
}

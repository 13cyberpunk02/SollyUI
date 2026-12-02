namespace SollyUI.E2E;

/// <summary>Floating and modal UI: real positioning, portals, dismiss, focus trap, scroll lock.</summary>
public sealed class OverlayTests(DemoServerFixture server) : E2ETestBase(server)
{
    private Task<bool> IsChildOfBodyAsync(string selector) =>
        Page.EvaluateAsync<bool>($"document.querySelector('{selector}')?.parentElement === document.body");

    private Task<string> BodyOverflowAsync() => EvalAsync("document.body.style.overflow");

    // ---------------------------------------------------------------- popover

    [Fact]
    public async Task Popover_opens_below_its_anchor_in_a_portal()
    {
        await OpenAsync("popover");
        var anchor = Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open popover" });

        await anchor.ClickAsync();
        var panel = Page.Locator(".s-pop-panel[data-place]");   // data-place: positioned, i.e. shown
        await panel.WaitForAsync();

        (await IsChildOfBodyAsync(".s-pop-panel")).Should().BeTrue("the panel escapes clipping containers");
        var a = await BoxAsync(anchor);
        var p = await SettledBoxAsync(panel);
        p.Y.Should().BeGreaterThanOrEqualTo(a.Y + a.Height, "placement is Bottom");
        p.X.Should().BeApproximately(a.X, 2, "align is Start");
    }

    [Fact]
    public async Task Popover_closes_on_outside_click_and_on_escape()
    {
        await OpenAsync("popover");
        var anchor = Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open popover" });
        var panel = Page.Locator(".s-pop-panel[data-place]");   // data-place: positioned, i.e. shown

        await anchor.ClickAsync();
        await panel.WaitForAsync();
        await Page.Locator("h1").ClickAsync();
        await panel.WaitForAsync(new() { State = WaitForSelectorState.Detached });

        await anchor.ClickAsync();
        await panel.WaitForAsync();
        await Page.Keyboard.PressAsync("Escape");
        await panel.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    [Fact]
    public async Task Click_inside_the_popover_keeps_it_open()
    {
        await OpenAsync("popover");
        await Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open popover" }).ClickAsync();
        var panel = Page.Locator(".s-pop-panel[data-place]");   // data-place: positioned, i.e. shown
        await panel.WaitForAsync();

        await panel.GetByText("Panel").ClickAsync();

        (await panel.IsVisibleAsync()).Should().BeTrue();
    }

    // ---------------------------------------------------------------- dropdown menu

    [Fact]
    public async Task Menu_item_runs_and_closes_the_menu()
    {
        await OpenAsync("menu");
        await Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Actions" }).ClickAsync();
        var menu = Page.Locator(".s-dd-menu");
        await menu.WaitForAsync();

        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Duplicate" }).ClickAsync();

        await menu.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await Page.Locator(".s-toast").Filter(new() { HasText = "Duplicate" }).WaitForAsync();
    }

    // ---------------------------------------------------------------- tooltip

    [Theory]
    [InlineData("Top")]
    [InlineData("Bottom")]
    [InlineData("Left")]
    [InlineData("Right")]
    public async Task Tooltip_appears_on_the_requested_side(string side)
    {
        await OpenAsync("tooltip");
        var anchor = Block("Placement").GetByRole(AriaRole.Button, new() { Name = side, Exact = true });

        await anchor.HoverAsync();
        var tip = Page.GetByRole(AriaRole.Tooltip);
        await tip.WaitForAsync();

        var a = await BoxAsync(anchor);
        var t = await SettledBoxAsync(tip);
        switch (side)
        {
            case "Top":    (t.Y + t.Height).Should().BeLessThanOrEqualTo(a.Y); break;
            case "Bottom": t.Y.Should().BeGreaterThanOrEqualTo(a.Y + a.Height); break;
            case "Left":   (t.X + t.Width).Should().BeLessThanOrEqualTo(a.X); break;
            case "Right":  t.X.Should().BeGreaterThanOrEqualTo(a.X + a.Width); break;
        }

        await Page.Mouse.MoveAsync(5, 5);
        await tip.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    // ---------------------------------------------------------------- modal

    [Fact]
    public async Task Modal_traps_focus_locks_scroll_and_restores_both()
    {
        await OpenAsync("modal");
        var opener = Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open modal" });
        await opener.FocusAsync();
        await opener.PressAsync("Enter");

        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Hello" });
        await dialog.WaitForAsync();
        (await BodyOverflowAsync()).Should().Be("hidden");

        // Tab keeps cycling inside the dialog
        for (var i = 0; i < 4; i++)
        {
            await Page.Keyboard.PressAsync("Tab");
            (await dialog.EvaluateAsync<bool>("d => d.contains(document.activeElement)")).Should().BeTrue();
        }

        await Page.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });

        (await BodyOverflowAsync()).Should().BeEmpty();
        (await opener.EvaluateAsync<bool>("b => b === document.activeElement")).Should().BeTrue("focus returns to the opener");
    }

    [Fact]
    public async Task Modal_closes_on_backdrop_click()
    {
        await OpenAsync("modal");
        await Block("Basic").GetByRole(AriaRole.Button, new() { Name = "Open modal" }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Hello" });
        await dialog.WaitForAsync();

        await Page.Locator(".s-modal-backdrop").ClickAsync(new() { Position = new() { X = 10, Y = 10 } });

        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    // ---------------------------------------------------------------- drawer

    [Fact]
    public async Task Drawer_slides_in_from_the_left_and_closes_with_escape()
    {
        await OpenAsync("drawer");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Открыть слева" }).ClickAsync();

        var drawer = Page.Locator(".s-drawer-left");
        await drawer.WaitForAsync();
        await Page.WaitForFunctionAsync("() => document.querySelector('.s-drawer-left').getBoundingClientRect().left >= 0");
        (await BoxAsync(drawer)).X.Should().BeLessThan(50);
        (await BodyOverflowAsync()).Should().Be("hidden");

        await Page.Keyboard.PressAsync("Escape");
        await drawer.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        (await BodyOverflowAsync()).Should().BeEmpty();
    }

    // ---------------------------------------------------------------- command palette

    [Fact]
    public async Task Command_palette_opens_with_the_hotkey_filters_and_closes()
    {
        await OpenAsync("command-palette");

        await PressHotkeyUntilOpenAsync();
        var input = Page.Locator(".s-cmdk-input");
        await input.WaitForAsync();
        (await input.EvaluateAsync<bool>("i => i === document.activeElement")).Should().BeTrue("the search box gets focus");

        var before = await Page.Locator(".s-cmdk-item").CountAsync();
        await input.PressSequentiallyAsync("zzzzzz");
        await Page.Locator(".s-cmdk-empty").WaitForAsync();
        before.Should().BeGreaterThan(0);

        await Page.Keyboard.PressAsync("Escape");
        await Page.Locator(".s-cmdk").WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    [Fact]
    public async Task Command_palette_keyboard_selection_runs_the_command()
    {
        await OpenAsync("command-palette");
        await PressHotkeyUntilOpenAsync();
        await Expect(Page.Locator(".s-cmdk-input")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Page.Locator(".s-cmdk-item.s-active")).ToHaveAttributeAsync("data-sidx", "1");

        // item 1 is "Table", a navigation command
        await Page.Keyboard.PressAsync("Enter");
        await Page.Locator(".s-cmdk").WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await Assertions.Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/table$"));
    }

    // ---------------------------------------------------------------- select

    [Fact]
    public async Task Select_is_usable_from_the_keyboard()
    {
        // regression: ArrowDown on the trigger also scrolled the page, and the scroll closed the list
        await OpenAsync("select");
        var trigger = Block("Basic").Locator(".s-select-trigger");
        var scrollBefore = await Page.EvaluateAsync<double>("window.scrollY");

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");   // opens
        var list = Page.Locator(".s-select-list");
        await list.WaitForAsync();

        var t = await BoxAsync(trigger);
        (await SettledBoxAsync(Page.Locator(".s-pop-panel[data-place]"))).Y.Should().BeGreaterThanOrEqualTo(t.Y + t.Height);

        var count = await list.Locator(".s-select-item").CountAsync();
        for (var i = 0; i < count; i++) await Page.Keyboard.PressAsync("ArrowDown");

        var last = list.Locator(".s-select-item").Last;
        await Expect(last).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bs-active\b"));
        await Expect(last).ToBeInViewportAsync();
        (await Page.EvaluateAsync<double>("window.scrollY")).Should().Be(scrollBefore, "the keys must not scroll the page");
        var expected = (await last.InnerTextAsync()).Trim();

        await Page.Keyboard.PressAsync("Enter");
        await list.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        (await Block("Basic").Locator(".demo-note").InnerTextAsync()).Should().Contain(expected);
    }

    // ---------------------------------------------------------------- date picker

    [Fact]
    public async Task Date_picker_is_usable_from_the_keyboard()
    {
        // same regression as the select: arrows scrolled the page and closed the calendar
        await OpenAsync("datepicker");
        var block = Block("Basic");
        var scrollBefore = await Page.EvaluateAsync<double>("window.scrollY");

        await block.Locator(".s-dp-trigger").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        var calendar = Page.Locator(".s-cal");
        await Expect(calendar).ToBeFocusedAsync();

        var today = DateTime.Today;
        var target = today.AddDays(8);   // one week and a day: crosses rows, maybe months
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(calendar.Locator(".s-cal-day.s-focus")).ToHaveTextAsync(target.Day.ToString());

        await Page.Keyboard.PressAsync("Enter");
        await calendar.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await Expect(block.Locator(".demo-note")).ToContainTextAsync(target.ToString("yyyy-MM-dd"));
        (await Page.EvaluateAsync<double>("window.scrollY")).Should().Be(scrollBefore);
    }

    // ---------------------------------------------------------------- autocomplete

    [Fact]
    public async Task Autocomplete_suggests_and_fills_the_input()
    {
        await OpenAsync("autocomplete");
        var input = Page.Locator(".s-ac-input").First;

        await input.PressSequentiallyAsync("ав");   // the demo lists countries in Russian
        var popup = Page.Locator(".s-ac-pop[data-place]");
        await popup.WaitForAsync();
        (await IsChildOfBodyAsync(".s-ac-pop")).Should().BeTrue();

        var first = (await popup.Locator(".s-ac-option").First.InnerTextAsync()).Trim();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");

        await popup.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        (await input.InputValueAsync()).Should().Be(first);
    }

    /// <summary>
    /// The hotkey is registered after the palette's first render, which can land a moment
    /// after the page becomes interactive. Retry like a user would.
    /// </summary>
    private async Task PressHotkeyUntilOpenAsync()
    {
        var palette = Page.Locator(".s-cmdk");
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await Page.Keyboard.PressAsync("Control+k");
            try
            {
                // attached, not visible: pressing again while it animates in would toggle it shut
                await palette.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 1000 });
                break;
            }
            catch (TimeoutException) { }
        }
        await Expect(Page.Locator(".s-cmdk-input")).ToBeFocusedAsync();
    }
}

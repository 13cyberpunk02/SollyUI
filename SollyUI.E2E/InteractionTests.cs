namespace SollyUI.E2E;

/// <summary>Pointer and keyboard behaviour implemented in solly.js: drag, swipe, auto-grow, theme, hover glow.</summary>
public sealed class InteractionTests(DemoServerFixture server) : E2ETestBase(server)
{
    // ---------------------------------------------------------------- splitter

    [Fact]
    public async Task Splitter_drag_resizes_the_pane_within_bounds()
    {
        await OpenAsync("splitter");
        var block = Block("Horizontal");
        var pane = block.Locator(".s-split-first");
        var handle = block.Locator(".s-split-handle");

        (await BoxAsync(pane)).Width.Should().BeApproximately(240, 1, "Size=240 must be applied");

        var h = await BoxAsync(handle);
        await Page.Mouse.MoveAsync(h.X + h.Width / 2, h.Y + h.Height / 2);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(h.X + 100, h.Y + h.Height / 2, new() { Steps = 5 });
        await Page.Mouse.UpAsync();

        (await BoxAsync(pane)).Width.Should().BeApproximately(340, 3);
        // the size reaches .NET once, on release
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", new System.Text.RegularExpressions.Regex("^3[34][0-9]$"));

        // far past MaxSize=500
        h = await BoxAsync(handle);
        await Page.Mouse.MoveAsync(h.X + h.Width / 2, h.Y + h.Height / 2);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(h.X + 900, h.Y + h.Height / 2, new() { Steps = 5 });
        await Page.Mouse.UpAsync();

        (await BoxAsync(pane)).Width.Should().BeApproximately(500, 1);
    }

    [Fact]
    public async Task Splitter_live_size_is_bound_back_to_the_page()
    {
        await OpenAsync("splitter");
        var block = Block("Live size");
        var handle = block.Locator(".s-split-handle");

        await handle.FocusAsync();
        await Page.Keyboard.PressAsync("End");

        await block.GetByText("480px").WaitForAsync();
    }

    // ---------------------------------------------------------------- carousel

    [Fact]
    public async Task Carousel_arrows_and_swipe_change_slides()
    {
        await OpenAsync("carousel");
        var carousel = Block("Basic").Locator(".s-carousel");
        var active = carousel.Locator(".s-carousel-slide.s-active");

        (await active.InnerTextAsync()).Should().Contain("Slide 1");

        await carousel.GetByRole(AriaRole.Button, new() { Name = "Next slide" }).ClickAsync();
        await active.GetByText("Slide 2").WaitForAsync();

        // swipe right → previous
        var box = await BoxAsync(carousel);
        var y = box.Y + box.Height / 2;
        await Page.Mouse.MoveAsync(box.X + 100, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(box.X + 300, y, new() { Steps = 4 });
        await Page.Mouse.UpAsync();
        await active.GetByText("Slide 1").WaitForAsync();

        // loops backwards from the first slide
        await carousel.GetByRole(AriaRole.Button, new() { Name = "Previous slide" }).ClickAsync();
        await active.GetByText("Slide 3").WaitForAsync();
    }

    // ---------------------------------------------------------------- textarea

    [Fact]
    public async Task Textarea_auto_grows_with_content()
    {
        await OpenAsync("textarea");
        var textarea = Block("Auto-grow").Locator("textarea");
        var before = (await BoxAsync(textarea)).Height;

        await textarea.FillAsync(string.Join('\n', Enumerable.Range(1, 8).Select(i => $"line {i}")));

        await EventuallyAsync(async () => (await BoxAsync(textarea)).Height > before + 40, "the textarea grows");
        (await textarea.EvaluateAsync<bool>("el => el.scrollHeight <= el.clientHeight")).Should().BeTrue("no inner scrollbar");
    }

    // ---------------------------------------------------------------- theme

    [Fact]
    public async Task Theme_toggle_switches_persists_and_survives_reload_without_flash()
    {
        await OpenAsync("");
        (await EvalAsync("document.documentElement.dataset.sollyTheme")).Should().Be("dark");

        await Page.Locator(".s-theme-toggle").First.ClickAsync();
        await Page.WaitForFunctionAsync("() => document.documentElement.dataset.sollyTheme === 'light'");
        (await EvalAsync("localStorage.getItem('solly-theme')")).Should().Be("light");

        // solly-boot.js applies it before Blazor starts: check the very first paint
        await Page.ReloadAsync(new() { WaitUntil = WaitUntilState.Commit });
        await Page.WaitForFunctionAsync("() => document.body !== null");
        (await EvalAsync("document.documentElement.dataset.sollyTheme")).Should().Be("light");
    }

    [Fact]
    public async Task Palette_choice_is_persisted_and_restored()
    {
        await OpenAsync("color-picker");
        await Page.EvaluateAsync("localStorage.setItem('solly-palette', JSON.stringify([280, 90, 60]))");

        await Page.ReloadAsync();

        (await EvalAsync("document.documentElement.style.getPropertyValue('--s-h')")).Should().Be("280");
    }

    // ---------------------------------------------------------------- button glow

    [Fact]
    public async Task Button_glow_follows_the_pointer_without_a_server_round_trip()
    {
        await OpenAsync("button");
        var button = Page.Locator(".s-btn").First;
        var b = await BoxAsync(button);

        await Page.Mouse.MoveAsync(b.X + 10, b.Y + 5);
        await Page.Mouse.MoveAsync(b.X + 30, b.Y + 8);

        (await button.EvaluateAsync<string>("el => el.style.getPropertyValue('--gx')")).Should().Be("30px");
        (await button.EvaluateAsync<string>("el => el.style.getPropertyValue('--gy')")).Should().Be("8px");
    }

    // ---------------------------------------------------------------- color picker

    [Fact]
    public async Task Color_field_click_picks_a_color()
    {
        await OpenAsync("color-picker");
        var block = Block("Basic");
        var hex = block.Locator(".demo-note");
        var before = await hex.InnerTextAsync();

        var field = block.Locator(".s-cp-field");
        var f = await BoxAsync(field);
        await Page.Mouse.ClickAsync(f.X + f.Width * 0.9f, f.Y + f.Height * 0.1f);

        await Expect(hex).Not.ToHaveTextAsync(before);
        (await hex.InnerTextAsync()).Should().MatchRegex("^#[0-9A-F]{6}$");
    }
}

namespace SollyUI.E2E;

/// <summary>
/// One fresh browser page per test. Fails the test on any browser console error,
/// uncaught page exception, or the Blazor error banner.
/// </summary>
[Collection(DemoCollection.Name)]
public abstract class E2ETestBase(DemoServerFixture server) : IAsyncLifetime
{
    private readonly List<string> _errors = [];

    protected DemoServerFixture Server { get; } = server;
    protected IPage Page { get; private set; } = default!;

    private int _serverLogStart;

    public async Task InitializeAsync()
    {
        _serverLogStart = Server.ServerLog.Length;   // tests in the collection run one at a time
        Page = await Server.NewPageAsync();
        Page.Console += (_, message) =>
        {
            if (message.Type == "error") lock (_errors) _errors.Add($"console: {message.Text}");
        };
        Page.PageError += (_, error) => { lock (_errors) _errors.Add($"page error: {error}"); };
    }

    /// <summary>Navigates and waits until the circuit has rendered interactively.</summary>
    protected async Task OpenAsync(string path)
    {
        await Page.GotoAsync(Server.BaseUrl + "/" + path.TrimStart('/'));
        await Page.Locator("[data-e2e-ready]").WaitForAsync(new() { State = WaitForSelectorState.Attached });
    }

    /// <summary>The demo block (card) with this title; scopes locators on pages with several examples.</summary>
    protected ILocator Block(string title) =>
        Page.Locator(".demo-block").Filter(new() { Has = Page.GetByText(title, new() { Exact = true }) }).First;

    protected async Task<LocatorBoundingBoxResult> BoxAsync(ILocator locator) =>
        await locator.BoundingBoxAsync() ?? throw new InvalidOperationException("Element is not visible.");

    /// <summary>Box after enter animations (scale/translate) finished; measuring mid-animation is off by a few px.</summary>
    protected async Task<LocatorBoundingBoxResult> SettledBoxAsync(ILocator locator)
    {
        await locator.EvaluateAsync("el => Promise.all(el.getAnimations({ subtree: true }).map(a => a.finished))");
        return await BoxAsync(locator);
    }

    /// <summary>Retries a condition evaluated in the test (for values Playwright can't assert directly).</summary>
    protected static async Task EventuallyAsync(Func<Task<bool>> condition, string because, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException($"Timed out waiting until {because}.");
            await Task.Delay(50);
        }
    }

    protected static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    protected Task<string> EvalAsync(string expression) => Page.EvaluateAsync<string>(expression);

    protected async Task AssertHealthyAsync()
    {
        (await Page.Locator("#blazor-error-ui").IsVisibleAsync()).Should().BeFalse("the Blazor error banner appeared");
        lock (_errors) _errors.Should().BeEmpty();

        // SComponentBase logs a misspelt or removed parameter that ended up as an HTML attribute
        var unknown = Server.ServerLog[_serverLogStart..].Split('\n').Where(l => l.Contains("is not a parameter")).ToList();
        unknown.Should().BeEmpty("the demo must only use parameters that exist");
    }

    public async Task DisposeAsync()
    {
        await AssertHealthyAsync();
        await Page.Context.CloseAsync();
    }
}

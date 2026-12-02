using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Solly.UI.Core;

/// <summary>
/// Base for all Solly components. Provides the common <c>Class</c>, <c>Style</c> and
/// splatted <c>Attributes</c> parameters, plus a render-stable unique id.
/// </summary>
/// <remarks>
/// Convention: <see cref="Class"/>, <see cref="Style"/> and <see cref="Attributes"/> go on the
/// component's root element — build them with <see cref="RootClass"/> and <see cref="RootStyle"/>.
/// </remarks>
public abstract class SComponentBase : ComponentBase
{
    /// <summary>Additional HTML attributes, applied to the root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <summary>Extra CSS classes for the root element.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Extra inline style for the root element.</summary>
    [Parameter] public string? Style { get; set; }

    [Inject] private IServiceProvider ServiceProvider { get; set; } = default!;

    /// <summary>Unique id, stable for the component's lifetime.</summary>
    protected string Uid { get; } = NewId();

    /// <summary>Builds the root class list: the given parts followed by <see cref="Class"/>.</summary>
    protected string RootClass(params ReadOnlySpan<string?> parts) => Css.Classes([.. parts, Class]);

    /// <summary>Builds the root style: the given declarations followed by <see cref="Style"/>.</summary>
    protected string? RootStyle(params ReadOnlySpan<string?> parts) => Css.Styles([.. parts, Style]);

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var task = base.SetParametersAsync(parameters);
        if (Attributes is { Count: > 0 }) ReportUnknownParameters(Attributes);
        return task;
    }

    // ------------------------------------------------------------ unknown parameters
    //
    // CaptureUnmatchedValues accepts anything: a misspelt or renamed parameter does not fail
    // to compile, it silently becomes an HTML attribute and the setting is ignored.
    // HTML, aria-* and data-* attributes are lower case, so a PascalCase name is almost
    // certainly meant as a parameter. Warn once per component type and name.

    private static readonly ConcurrentDictionary<(Type, string), byte> Reported = new();

    private void ReportUnknownParameters(IReadOnlyDictionary<string, object> attributes)
    {
        foreach (var name in attributes.Keys)
        {
            if (name.Length == 0 || !char.IsAsciiLetterUpper(name[0])) continue;
            if (!Reported.TryAdd((GetType(), name), 0)) continue;

            var logger = ServiceProvider?.GetService<ILoggerFactory>()?.CreateLogger("Solly.UI");
            if (logger is null) return;

            var component = ComponentName(GetType());
            var suggestion = ClosestParameter(GetType(), name);
            logger.LogWarning(
                "{Component}: '{Name}' is not a parameter, so it was rendered as an HTML attribute and has no effect.{Hint}",
                component, name, suggestion is null ? " Check the spelling, or the CHANGELOG if it was renamed." : $" Did you mean '{suggestion}'?");
        }
    }

    private static string ComponentName(Type type) =>
        type.IsGenericType ? type.Name[..type.Name.IndexOf('`')] : type.Name;

    /// <summary>A parameter whose name differs only by case or by up to two edits.</summary>
    internal static string? ClosestParameter(Type type, string name) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.IsDefined(typeof(ParameterAttribute)))
            .Select(p => (p.Name, Distance: string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) ? 0 : Levenshtein(p.Name, name)))
            .Where(x => x.Distance <= 2)
            .OrderBy(x => x.Distance)
            .Select(x => x.Name)
            .FirstOrDefault();

    private static int Levenshtein(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }

    internal static string NewId() => $"s{Guid.NewGuid():N}"[..9];
}

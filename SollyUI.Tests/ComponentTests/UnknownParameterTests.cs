using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Solly.UI.Components;
using Solly.UI.Core;

namespace SollyUI.Tests.ComponentTests;

/// <summary>
/// A misspelt or renamed parameter is swallowed by CaptureUnmatchedValues; it must at least be logged.
/// Names are unique per test: each (component, name) pair is reported once per process.
/// </summary>
public class UnknownParameterTests : SollyTestContext
{
    private readonly CapturingLoggerProvider _logs = new();

    public UnknownParameterTests()
    {
        Services.AddSingleton<ILoggerFactory>(new LoggerFactory([_logs]));
    }

    [Fact]
    public void PascalCase_attribute_is_reported_as_an_unknown_parameter()
    {
        RenderC<SSplitter>(p => p.AddUnmatched("InitialSizeX", 240));

        _logs.Warnings.Should().ContainSingle()
            .Which.Should().Contain("SSplitter").And.Contain("'InitialSizeX'").And.Contain("HTML attribute");
    }

    [Fact]
    public void Close_match_is_suggested()
    {
        RenderC<SButton>(p => p.AddUnmatched("Varaint", "x"));

        _logs.Warnings.Should().ContainSingle().Which.Should().Contain("Did you mean 'Variant'?");
    }

    [Fact]
    public void Html_aria_and_data_attributes_are_not_reported()
    {
        RenderC<SCard>(p => p
            .AddUnmatched("id", "c1")
            .AddUnmatched("title", "t")
            .AddUnmatched("aria-label", "card")
            .AddUnmatched("data-test", "x"));

        _logs.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Each_name_is_reported_once_per_component_type()
    {
        RenderC<SBadge>(p => p.AddUnmatched("OnceOnly", 1));
        RenderC<SBadge>(p => p.AddUnmatched("OnceOnly", 2));
        var cut = RenderC<SBadge>(p => p.AddUnmatched("OnceOnly", 3));
        cut.Render(p => p.AddUnmatched("OnceOnly", 4));

        _logs.Warnings.Should().ContainSingle();
    }

    [Fact]
    public void Field_components_are_checked_too()
    {
        // SFieldBase overrides SetParametersAsync
        RenderC<SInput>(p => p.AddUnmatched("PlaceHolderText", "x"));

        _logs.Warnings.Should().ContainSingle().Which.Should().Contain("SInput");
    }

    [Theory]
    [InlineData("variant", "Variant")]
    [InlineData("Disable", "Disabled")]
    [InlineData("Completely", null)]
    public void Closest_parameter(string name, string? expected) =>
        SComponentBase.ClosestParameter(typeof(SButton), name).Should().Be(expected);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _warnings = [];
        public IReadOnlyList<string> Warnings { get { lock (_warnings) return [.. _warnings]; } }
        public ILogger CreateLogger(string categoryName) => new Logger(this);
        public void Dispose() { }

        private sealed class Logger(CapturingLoggerProvider owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel != LogLevel.Warning) return;
                lock (owner._warnings) owner._warnings.Add(formatter(state, exception));
            }
        }
    }
}

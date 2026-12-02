using Bunit;
using Microsoft.AspNetCore.Components;
using FluentAssertions;
using Solly.UI.Components;

namespace SollyUI.Tests.ComponentTests;

/// <summary>
/// Accessible names and roles found by axe-core in the browser tests, pinned here so they
/// can't regress without a browser.
/// </summary>
public class AccessibilityMarkupTests : SollyTestContext
{
    private static readonly string[] Options = ["Alpha", "Beta"];

    [Fact]
    public void Select_trigger_is_named_by_its_label()
    {
        var cut = RenderC<SSelect<string>>(p => p.Add(x => x.Items, Options).Add(x => x.Label, "Fruit"));

        var labelId = cut.Find(".s-label").Id;
        labelId.Should().NotBeNullOrEmpty();
        cut.Find("[role=combobox]").GetAttribute("aria-labelledby").Should().Be(labelId);
        cut.Find("[role=combobox]").HasAttribute("aria-label").Should().BeFalse();
    }

    [Fact]
    public void Select_without_label_is_named_by_its_placeholder()
    {
        var cut = RenderC<SSelect<string>>(p => p.Add(x => x.Items, Options).Add(x => x.Placeholder, "Pick one"));

        cut.Find("[role=combobox]").GetAttribute("aria-label").Should().Be("Pick one");
        cut.Find("[role=combobox]").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    [Fact]
    public void Date_picker_trigger_is_named_and_controls_the_calendar()
    {
        var cut = RenderC<SDatePicker>(p => p.Add(x => x.Label, "Start"));
        var trigger = cut.Find(".s-dp-trigger");

        trigger.GetAttribute("aria-labelledby").Should().Be(cut.Find(".s-label").Id);

        trigger.Click();
        var panel = cut.Find(".s-pop-panel");
        trigger = cut.Find(".s-dp-trigger");
        trigger.GetAttribute("aria-controls").Should().Be(panel.Id);
        panel.GetAttribute("role").Should().Be("dialog");
        panel.GetAttribute("aria-label").Should().Be("Start");
    }

    [Fact]
    public void Calendar_grid_is_made_of_rows()
    {
        var cut = RenderC<SDatePicker>(p => p.Add(x => x.Value, new DateTime(2026, 7, 22)));
        cut.Find(".s-dp-trigger").Click();

        var rows = cut.FindAll(".s-cal-grid > [role=row]");
        rows.Should().HaveCount(7, "a header row and six weeks");
        rows[0].QuerySelectorAll("[role=columnheader]").Should().HaveCount(7);
        rows.Skip(1).Should().OnlyContain(r => r.QuerySelectorAll("[role=gridcell]").Length == 7);
        cut.Find(".s-cal-grid").GetAttribute("aria-label").Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Editable_rating_is_a_named_slider_with_value_text()
    {
        var cut = RenderC<SRating<int>>(p => p.Add(x => x.Value, 3));
        var root = cut.Find(".s-rating");

        root.GetAttribute("role").Should().Be("slider");
        root.GetAttribute("aria-label").Should().Be("Rating");
        root.GetAttribute("aria-valuetext").Should().Be("3 of 5");
        root.HasAttribute("aria-readonly").Should().BeFalse();
    }

    [Fact]
    public void Read_only_rating_is_an_image_named_with_its_value()
    {
        var cut = RenderC<SRating<double>>(p => p
            .Add(x => x.Value, 4)
            .Add(x => x.ReadOnly, true)
            .Add(x => x.Label, "Score")
            .Add(x => x.ValueFormat, "{0} из {1}"));
        var root = cut.Find(".s-rating");

        root.GetAttribute("role").Should().Be("img");
        root.GetAttribute("aria-label").Should().Be("Score: 4 из 5");
        root.HasAttribute("aria-valuenow").Should().BeFalse("value attributes are only allowed on a slider");
    }

    [Fact]
    public void Progress_without_label_still_has_a_name()
    {
        RenderC<SProgress>(p => p.Add(x => x.Value, 40))
            .Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progress");

        RenderC<SProgress>(p => p.Add(x => x.Value, 40).Add(x => x.Circular, true).Add(x => x.AriaName, "Upload"))
            .Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Upload");
    }

    [Fact]
    public void Indeterminate_checkbox_uses_the_dom_property_not_aria_checked()
    {
        var cut = RenderC<SCheckbox>(p => p.Add(x => x.Indeterminate, true));

        cut.Find("input").HasAttribute("aria-checked").Should().BeFalse();
        Module.Invocations.Should().Contain(i => i.Identifier == "setIndeterminate" && (bool)i.Arguments[1]! == true);

        cut.Render(p => p.Add(x => x.Indeterminate, false));
        Module.Invocations.Should().Contain(i => i.Identifier == "setIndeterminate" && (bool)i.Arguments[1]! == false);
    }

    [Fact]
    public void Virtual_list_is_reachable_by_keyboard()
    {
        var cut = RenderC<SVirtualList<int>>(p => p
            .Add(x => x.Items, new[] { 1, 2, 3 })
            .Add(x => x.ItemTemplate, (RenderFragment<int>)(i => b => b.AddContent(0, i))));
        cut.Find(".s-vlist").GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Modal_header_is_not_a_page_banner()
    {
        var cut = RenderC<SModal>(p => p.Add(x => x.Open, true).Add(x => x.Title, "Hello"));
        cut.FindAll("header").Should().BeEmpty();
        cut.FindAll("footer").Should().BeEmpty();
    }
}

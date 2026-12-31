using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.Desktop.Docking;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Desktop.Tests;

/// <summary>
/// The active tab reads as a closed page: its accent bar stays clear of the group frame's rounded corner (full width,
/// the first tab's bar was curved at one end and square at the other), and it has a line down each side, except the
/// first tab's left, where the frame's own stroke is.
/// </summary>
public class DockTabStripActiveTabTests
{
    static DockGroup Group(int count, int active)
    {
        var group = new DockGroup();
        for (var i = 0; i < count; i++)
            group.Tabs.Add(new DockTab { PanelTypeId = "panel" + i });
        group.ActiveTabIndex = active;
        return group;
    }

    static DockTabStrip Strip(int count, int active)
    {
        var strip = new DockTabStrip();
        strip.SetTabs(Group(count, active), t => t.PanelTypeId, _ => true, false);
        return strip;
    }

    [Fact]
    public void Accent_bar_is_inset_by_the_frame_corner_and_rounded()
    {
        var strip = Strip(3, 0);

        var bar = strip.AccentBars[0];
        bar.Margin.Left.ShouldBe(6);
        bar.Margin.Right.ShouldBe(6);
        bar.CornerRadius.ShouldBe(new CornerRadius(1));
    }

    [Fact]
    public void Only_the_active_tab_shows_its_accent_and_sides()
    {
        var strip = Strip(3, 1);

        strip.AccentBars.Select(b => b.IsVisible).ShouldBe([false, true, false]);
        strip.TabEdges.Select(e => e.Left.IsVisible).ShouldBe([false, true, false]);
        strip.TabEdges.Select(e => e.Right.IsVisible).ShouldBe([false, true, false]);
    }

    [Fact]
    public void First_tab_active_leaves_its_left_side_to_the_frame()
    {
        var strip = Strip(2, 0);

        strip.TabEdges[0].Left.IsVisible.ShouldBeFalse();
        strip.TabEdges[0].Right.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void Side_lines_hug_the_tab_edges_and_let_clicks_through()
    {
        var strip = Strip(2, 1);

        var (left, right) = strip.TabEdges[1];
        left.HorizontalOptions.ShouldBe(LayoutOptions.Start);
        right.HorizontalOptions.ShouldBe(LayoutOptions.End);
        left.WidthRequest.ShouldBe(1);
        left.InputTransparent.ShouldBeTrue();
        right.InputTransparent.ShouldBeTrue();
    }

    [Fact]
    public void Focus_change_keeps_the_active_tab_edged()
    {
        var strip = Strip(3, 2);

        strip.IsGroupFocused = true;
        strip.IsGroupFocused = false;

        strip.TabEdges[2].Left.IsVisible.ShouldBeTrue();
        strip.TabEdges[2].Right.IsVisible.ShouldBeTrue();
        strip.AccentBars[2].IsVisible.ShouldBeTrue();
    }
}

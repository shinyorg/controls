using System.Text.RegularExpressions;

namespace Sample.Blazor.UITests.Features;

/// <summary>ShinyTabBar on <c>/tabbar</c>: selection binding, active state, badges, label-less variant.</summary>
public class TabBarTests : BlazorTest
{
    static readonly Regex Active = new(@"\bshiny-tabbar-item--active\b");

    // the sample layout has its own tab bar in the footer, so stay inside the mock phones
    ILocator FirstBar => Page.Locator(".phone .shiny-tabbar").Nth(0);
    ILocator HideBar => Page.Locator(".phone .shiny-tabbar").Nth(1);
    ILocator SecondBar => Page.Locator(".phone .shiny-tabbar").Nth(2);
    ILocator HideScroller => Page.Locator("#tabbar-hide-scroller");
    ILocator SelectedKey => Page.Locator("p.state strong");

    ILocator Item(ILocator bar, string label) => bar.Locator(".shiny-tabbar-item").Filter(new() { HasTextString = label });

    [Test]
    public async Task Clicking_A_Tab_Selects_It_And_Updates_The_Binding()
    {
        await Open("tabbar");
        await Expect(SelectedKey).ToHaveTextAsync("home");
        await Expect(Item(FirstBar, "Home")).ToHaveClassAsync(Active);

        await Item(FirstBar, "Search").ClickAsync();
        await Expect(SelectedKey).ToHaveTextAsync("search");
        await Expect(Item(FirstBar, "Search")).ToHaveClassAsync(Active);
        await Expect(Item(FirstBar, "Home")).Not.ToHaveClassAsync(Active);
        await Expect(FirstBar.Locator(".shiny-tabbar-item--active")).ToHaveCountAsync(1);

        // the content above follows the bound key
        await Expect(Page.Locator(".phone-body--photo h3")).ToHaveTextAsync("Search");
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task Active_Tab_Takes_The_Active_Colour()
    {
        await Open("tabbar");
        await Item(FirstBar, "Chat").ClickAsync();
        await Expect(Item(FirstBar, "Chat")).ToHaveCSSAsync("color", "rgb(124, 58, 237)"); // #7C3AED
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task Badges_Show_Count_And_Dot()
    {
        await Open("tabbar");
        await Expect(Item(FirstBar, "Chat").Locator(".shiny-tabbar-item-badge")).ToHaveTextAsync("5");
        await Expect(Item(FirstBar, "Profile").Locator(".shiny-tabbar-item-badge--dot")).ToHaveCountAsync(1);
        await Expect(Item(FirstBar, "Home").Locator(".shiny-tabbar-item-badge")).ToHaveCountAsync(0);
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task Icon_Only_Bar_Has_No_Labels_And_Its_Own_Selection()
    {
        await Open("tabbar");
        await Expect(SecondBar).ToHaveClassAsync(new Regex(@"\bshiny-tabbar--no-labels\b"));
        await Expect(SecondBar.Locator(".shiny-tabbar-item-label")).ToHaveCountAsync(0);

        // third item = Chat; selecting it must not move the first bar
        await SecondBar.Locator(".shiny-tabbar-item").Nth(2).ClickAsync();
        await Expect(SecondBar.Locator(".shiny-tabbar-item").Nth(2)).ToHaveClassAsync(Active);
        await Expect(SelectedKey).ToHaveTextAsync("home");
        await Expect(Item(FirstBar, "Home")).ToHaveClassAsync(Active);
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task IsVisible_False_Hides_The_Bar_And_Makes_It_Inert()
    {
        await Open("tabbar");
        await Expect(HideBar).ToBeVisibleAsync();

        await Page.GetByLabel("IsVisible").UncheckAsync();
        await Expect(HideBar).ToHaveClassAsync(new Regex(@"\bshiny-tabbar--hidden\b"));
        await Expect(HideBar).ToHaveAttributeAsync("inert", "");
        await Expect(HideBar).ToBeHiddenAsync();

        await Page.GetByLabel("IsVisible").CheckAsync();
        await Expect(HideBar).ToBeVisibleAsync();
        await Expect(HideBar).Not.ToHaveAttributeAsync("inert", new Regex(".*"));
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task Scrolling_Down_Hides_The_Bar_And_Scrolling_Up_Brings_It_Back()
    {
        await Open("tabbar");
        await Expect(HideBar).ToHaveClassAsync(new Regex(@"\bshiny-tabbar--scroll-slide\b"));

        await HideScroller.EvaluateAsync("el => el.scrollTop = 300");
        await Expect(HideBar).ToHaveAttributeAsync("data-scroll-hidden", "");
        await Expect(HideBar).ToBeHiddenAsync();

        await HideScroller.EvaluateAsync("el => el.scrollTop = 200");
        await Expect(HideBar).Not.ToHaveAttributeAsync("data-scroll-hidden", new Regex(".*"));
        await Expect(HideBar).ToBeVisibleAsync();
        await AssertNoConsoleErrors();
    }

    [Test]
    public async Task Scroll_Behavior_None_Leaves_The_Bar_In_Place()
    {
        await Open("tabbar");
        await Page.GetByLabel("ScrollBehavior").SelectOptionAsync("None");
        await Expect(HideBar).Not.ToHaveClassAsync(new Regex(@"\bshiny-tabbar--scroll-"));

        await HideScroller.EvaluateAsync("el => el.scrollTop = 300");
        await Page.WaitForTimeoutAsync(400);
        await Expect(HideBar).Not.ToHaveAttributeAsync("data-scroll-hidden", new Regex(".*"));
        await Expect(HideBar).ToBeVisibleAsync();
        await AssertNoConsoleErrors();
    }
}

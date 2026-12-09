using Shiny.Maui.Controls.Themes;
using Shiny.Maui.Controls.Toast;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// Controls on the popover / control / card materials: glass under the Glass theme with ink that reads
/// on the wash, and exactly their v1 look under a solid theme.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class MaterialAdoptionTests
{
    readonly Application app;
    readonly ResourceDictionary glass = new GlassTheme().GetDictionary(false, default);
    readonly ResourceDictionary basic = new BasicTheme().GetDictionary(false, default);

    // Material's popover is tonal: the case where a light container met light inverse ink.
    readonly ResourceDictionary tonal = ShinyTheme.FromSeed(Color.FromArgb("#6750A4"), configure: t => t.Material.Popover = MaterialSpec.Tonal("SurfaceContainer")).GetDictionary(false, default);

    public MaterialAdoptionTests()
    {
        TestDispatcherProvider.Install();
        this.app = new Application { UserAppTheme = AppTheme.Light };
    }

    T Host<T>(T view, ResourceDictionary theme) where T : View
    {
        this.app.Resources.MergedDictionaries.Clear();
        this.app.Resources.MergedDictionaries.Add(theme);
        var page = new ContentPage { Content = view };
        page.Parent = this.app;
        return view;
    }

    Color Token(ResourceDictionary d, string key) => (Color)d[key];

    [Fact]
    public void ATooltipOnGlassSwitchesToOnSurfaceInkAndAGlassTail()
    {
        var bubble = Host(new TooltipBubble { Text = "Hi" }, this.glass);

        ShinyMaterial.GetIsGlass(bubble.Card).ShouldBeTrue();
        bubble.TextLabel.TextColor.ShouldBe(Token(this.glass, ShinyThemeKeys.Color.OnSurface));
        bubble.ResolvedFill.ShouldBe(ShinyMaterial.GetApproximateFill(bubble.Card)!);
        bubble.ResolvedFill.ShouldNotBe(Token(this.glass, ShinyThemeKeys.Color.InverseSurface));
    }

    [Fact]
    public void ATooltipOnASolidThemeKeepsItsInverseSurface()
    {
        var bubble = Host(new TooltipBubble { Text = "Hi" }, this.basic);

        ShinyMaterial.GetIsGlass(bubble.Card).ShouldBeFalse();
        bubble.TextLabel.TextColor.ShouldBe(Token(this.basic, ShinyThemeKeys.Color.InverseOnSurface));
        ((SolidColorBrush)bubble.Card.Background).Color.ShouldBe(Token(this.basic, ShinyThemeKeys.Color.InverseSurface));
    }

    [Fact]
    public void AnExplicitBubbleColourStaysSolidOnGlass()
    {
        var bubble = Host(new TooltipBubble { Text = "Hi", BubbleColor = Colors.Red }, this.glass);

        ShinyMaterial.GetIsGlass(bubble.Card).ShouldBeFalse();
        ((SolidColorBrush)bubble.Card.Background).Color.ShouldBe(Colors.Red);
    }

    [Fact]
    public void ANeutralToastOnGlassReadsOnTheWash()
    {
        var toast = Host(new ToastView(new ToastConfig { Text = "Saved" }), this.glass);

        ShinyMaterial.GetIsGlass(toast.Chrome).ShouldBeTrue();
        toast.TextLabel.TextColor.ShouldBe(Token(this.glass, ShinyThemeKeys.Color.OnSurface));
    }

    [Fact]
    public void ANeutralToastOnASolidThemeKeepsItsInversePair()
    {
        var toast = Host(new ToastView(new ToastConfig { Text = "Saved" }), this.basic);

        ShinyMaterial.GetIsGlass(toast.Chrome).ShouldBeFalse();
        toast.TextLabel.TextColor.ShouldBe(Token(this.basic, ShinyThemeKeys.Color.InverseOnSurface));
        toast.Chrome.BackgroundColor.ShouldBe(Token(this.basic, ShinyThemeKeys.Color.InverseSurface));
    }

    [Fact]
    public void ANeutralToastOnATonalPopoverKeepsItsInversePair()
    {
        var toast = Host(new ToastView(new ToastConfig { Text = "Saved" }), this.tonal);

        ShinyMaterial.GetIsGlass(toast.Chrome).ShouldBeFalse();
        toast.TextLabel.TextColor.ShouldBe(Token(this.tonal, ShinyThemeKeys.Color.InverseOnSurface));
        toast.Chrome.BackgroundColor.ShouldBe(Token(this.tonal, ShinyThemeKeys.Color.InverseSurface));
    }

    [Fact]
    public void ATooltipOnATonalPopoverKeepsItsInverseSurface()
    {
        var bubble = Host(new TooltipBubble { Text = "Hi" }, this.tonal);

        bubble.TextLabel.TextColor.ShouldBe(Token(this.tonal, ShinyThemeKeys.Color.InverseOnSurface));
        ((SolidColorBrush)bubble.Card.Background).Color.ShouldBe(Token(this.tonal, ShinyThemeKeys.Color.InverseSurface));
    }

    [Fact]
    public void AChipSelectedAfterBeingGlassPaintsItsSelectionFillInBothSchemes()
    {
        var glassTheme = new GlassTheme();
        var chip = Host(new ChipView(), glassTheme.GetDictionary(false, default));
        chip.Refresh();
        ShinyMaterial.GetIsGlass(chip.Chrome).ShouldBeTrue();

        chip.IsSelected = true;
        chip.Refresh();
        ShinyMaterial.GetIsGlass(chip.Chrome).ShouldBeFalse();
        Brush.IsNullOrEmpty(chip.Chrome.Background).ShouldBeTrue();

        // The scheme flips while the chip stays selected: the fill has to follow it.
        var dark = glassTheme.GetDictionary(true, default);
        this.app.Resources.MergedDictionaries.Clear();
        this.app.Resources.MergedDictionaries.Add(dark);

        Brush.IsNullOrEmpty(chip.Chrome.Background).ShouldBeTrue();
        chip.Chrome.BackgroundColor.ShouldBe(Token(dark, ShinyThemeKeys.Color.SecondaryContainer));

        // And back to unselected: glass again.
        chip.IsSelected = false;
        chip.Refresh();
        ShinyMaterial.GetIsGlass(chip.Chrome).ShouldBeTrue();
    }

    [Fact]
    public void AStatusToastKeepsItsStatusColoursOnGlass()
    {
        var toast = Host(new ToastView(new ToastConfig { Text = "Oops", Type = ToastType.Danger }), this.glass);
        ShinyMaterial.GetIsGlass(toast.Chrome).ShouldBeFalse();
    }

    [Fact]
    public void AFabItemOnGlassIsPrimaryTintedGlass()
    {
        var item = Host(new FabMenuItem { Text = "Share" }, this.glass);
        var pill = (Border)item.Content!;

        var recipe = ShinyMaterial.GetRecipe(pill).ShouldNotBeNull();
        recipe.Kind.ShouldBe(MaterialKind.Glass);
        recipe.Style.ShouldBe(GlassStyle.Tinted);
        recipe.Tint!.WithAlpha(1).ShouldBe(Token(this.glass, ShinyThemeKeys.Color.Primary));
    }

    [Fact]
    public void AFabOnGlassIsPrimaryTintedGlassAndSolidOnBasic()
    {
        var fab = Host(new Fab { Text = "Add" }, this.glass);
        var surface = (Border)fab.Content!;

        var recipe = ShinyMaterial.GetRecipe(surface).ShouldNotBeNull();
        recipe.Style.ShouldBe(GlassStyle.Tinted);
        recipe.Tint!.WithAlpha(1).ShouldBe(Token(this.glass, ShinyThemeKeys.Color.Primary));

        var solid = Host(new Fab { Text = "Add" }, this.basic);
        ShinyMaterial.GetRecipe((Border)solid.Content!).ShouldBeNull();
    }

    [Fact]
    public void AFabWithItsOwnColourStaysSolidOnGlass()
    {
        var fab = Host(new Fab { Text = "Add", FabBackgroundColor = Colors.Red }, this.glass);
        ShinyMaterial.GetRecipe((Border)fab.Content!).ShouldBeNull();
    }

    [Fact]
    public void AnExplicitFabColourStaysSolidOnGlass()
    {
        var item = Host(new FabMenuItem { Text = "Share", FabBackgroundColor = Colors.Orange }, this.glass);
        var pill = (Border)item.Content!;

        ShinyMaterial.GetRecipe(pill).ShouldBeNull();
        pill.BackgroundColor.ShouldBe(Colors.Orange);
    }

    [Fact]
    public void AFabItemOnASolidThemeKeepsItsPrimaryFill()
    {
        var item = Host(new FabMenuItem { Text = "Share" }, this.basic);
        var pill = (Border)item.Content!;

        ShinyMaterial.GetRecipe(pill).ShouldBeNull();
        pill.BackgroundColor.ShouldBe(Token(this.basic, ShinyThemeKeys.Color.Primary));
    }
}

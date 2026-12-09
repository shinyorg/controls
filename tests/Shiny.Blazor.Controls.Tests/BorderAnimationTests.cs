using System.Globalization;
using Shouldly;
using Xunit;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// What the border animations write to the stylesheet. The movement itself is CSS, so this is
/// everything the components decide.
/// </summary>
public class BorderAnimationTests
{
    [Fact]
    public void TheBeamLapRunsFromTheOffsetOnceRound()
        => new BorderBeam { InitialOffset = 25 }.Lap.ShouldBe(("25%", "125%"));


    [Fact]
    public void AReversedLapRunsBackwards()
        => new BorderBeam { InitialOffset = 25, Reverse = true }.Lap.ShouldBe(("75%", "-25%"));


    [Fact]
    public void TheStyleIsWrittenInvariantly()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            // A comma decimal separator would make every one of these custom properties invalid CSS.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var style = new BorderBeam
            {
                CornerRadius = 12.5,
                BorderWidth = 1.5,
                Size = 60.5,
                Duration = TimeSpan.FromSeconds(6.5),
                Delay = TimeSpan.FromSeconds(1.25)
            }.RootStyle;

            style.ShouldContain("--shiny-border-radius:12.5px;");
            style.ShouldContain("--shiny-border-width:1.5px;");
            style.ShouldContain("--shiny-border-beam-size:60.5px;");
            style.ShouldContain("--shiny-border-beam-duration:6.5s;");
            style.ShouldContain("--shiny-border-beam-delay:1.25s;");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }


    [Fact]
    public void TheTrackFollowsTheThemeUnlessSet()
    {
        new BorderBeam().RootStyle.ShouldNotContain("--shiny-border-track");
        new ShineBorder { TrackColor = "transparent" }.RootStyle.ShouldContain("--shiny-border-track:transparent;");
    }


    [Fact]
    public void TheCallersStyleComesLastSoItWins()
        => new ShineBorder { Style = "padding:20px" }.RootStyle.ShouldEndWith("padding:20px");


    [Fact]
    public void TheShineGradientWrapsTheColoursInTransparency()
    {
        new ShineBorder { ShineColors = ["red", "blue"] }.Gradient
            .ShouldBe("radial-gradient(transparent,transparent,red,blue,transparent,transparent)");

        new ShineBorder().Gradient.ShouldContain("#A07CFE,#FE8FB5,#FFBE7B");
        new ShineBorder { ShineColors = [] }.Gradient.ShouldContain("#A07CFE");
    }


    [Fact]
    public void StateBecomesModifierClasses()
    {
        var classes = new BorderBeam { Overlay = true, IsRunning = false }.StateClasses;

        classes.ShouldContain("shiny-border-beam--overlay");
        classes.ShouldContain("shiny-border-beam--paused");
        classes.ShouldContain("shiny-border-beam--respect-motion");

        new ShineBorder { RespectReducedMotion = false }.StateClasses.ShouldBeEmpty();
    }

    [Fact]
    public void TheDefaultGradientIsMagicUisFromToTransparent()
        => new BorderBeam().LinearGradient.ShouldBe("linear-gradient(to left,#ffaa40 0%,#9c40ff 50%,transparent 100%)");


    [Fact]
    public void ManyColoursSpreadOverTheFrontHalf()
        => new BorderBeam { Colors = ["red", "lime", "blue"] }.LinearGradient
            .ShouldBe("linear-gradient(to left,red 0%,lime 25%,blue 50%,transparent 100%)");


    [Fact]
    public void ColoursWinOverThePaletteWhichWinsOverFromAndTo()
    {
        new BorderBeam { ColorFrom = "red", ColorTo = "blue" }.ResolvedColors.ShouldBe(["red", "blue"]);
        new BorderBeam { Palette = BorderBeamPalette.Ocean }.ResolvedColors[0].ShouldBe("#67E8F9");
        new BorderBeam { Palette = BorderBeamPalette.Ocean, Colors = ["lime"] }.ResolvedColors.ShouldBe(["lime"]);
        new BorderBeam { Palette = BorderBeamPalette.Ocean, Colors = [] }.ResolvedColors.Count.ShouldBe(3);
        new BorderBeam { Palette = BorderBeamPalette.Theme }.ResolvedColors[0].ShouldStartWith("var(--shiny-color-primary");
    }


    [Fact]
    public void EveryPresetPaletteHasColours()
    {
        foreach (var palette in Enum.GetValues<BorderBeamPalette>())
            new BorderBeam { Palette = palette }.ResolvedColors.Count.ShouldBeGreaterThan(0);
    }


    [Fact]
    public void ARatioBeamIsAConicGradientTrailingItsHead()
    {
        var beam = new BorderBeam { LengthRatio = 0.5, Colors = ["red", "blue"] };

        beam.UsesRatio.ShouldBeTrue();
        beam.ConicGradient.ShouldBe("conic-gradient(from -180deg,transparent 0deg,blue 90deg,red 180deg,transparent 180deg)");
        beam.BeamClasses.ShouldContain("shiny-border-beam--ratio");
        beam.RootStyle.ShouldContain("--shiny-border-beam-conic:");

        new BorderBeam { LengthRatio = 0.5, Colors = ["red", "blue"], Reverse = true }.ConicGradient
            .ShouldBe("conic-gradient(from 0deg,red 0deg,blue 90deg,transparent 180deg)");
    }


    [Fact]
    public void ARatioBeamSpinsOnceRoundFromItsOffset()
    {
        // Centre at the top-left (-45deg), head a quarter-span ahead.
        new BorderBeam { LengthRatio = 0.25 }.Spin.ShouldBe((0d, 360d));
        new BorderBeam { LengthRatio = 0.25, Reverse = true }.Spin.ShouldBe((-90d, -450d));
    }


    [Fact]
    public void GlowPulseAndHaloOnlyWriteWhatIsOn()
    {
        var plain = new BorderBeam();
        plain.RootStyle.ShouldNotContain("--shiny-border-beam-glow-size");
        plain.RootStyle.ShouldNotContain("--shiny-border-beam-halo");
        plain.BeamClasses.ShouldNotContain("--pulse");
        plain.HasInnerGlow.ShouldBeFalse();

        var lit = new BorderBeam { InnerGlowSize = 16, OuterGlowSize = 10, OuterGlowOpacity = 0.5, PulseAmount = 0.4, ColorFrom = "red" };
        lit.HasInnerGlow.ShouldBeTrue();
        lit.RootStyle.ShouldContain("--shiny-border-beam-glow-size:16px;");
        lit.RootStyle.ShouldContain("--shiny-border-beam-halo:color-mix(in srgb,red 50%,transparent);");
        lit.RootStyle.ShouldContain("--shiny-border-beam-halo-dim:color-mix(in srgb,red 30%,transparent);");
        lit.RootStyle.ShouldContain("--shiny-border-beam-pulse-min:0.6;");
        lit.BeamClasses.ShouldContain("shiny-border-beam--halo");
        lit.BeamClasses.ShouldContain("shiny-border-beam--pulse");
    }


    [Fact]
    public void FeedbackAndActivityBecomeModifierClasses()
    {
        var beam = new BorderBeam();
        beam.BeamClasses.ShouldContain("shiny-border-beam--press-feedback");
        beam.BeamClasses.ShouldContain("shiny-border-beam--focus-feedback");
        beam.BeamClasses.ShouldNotContain("--inactive");

        var off = new BorderBeam { IsActive = false, PressFeedback = false, FocusFeedback = false };
        off.BeamClasses.ShouldBe("shiny-border-beam--inactive");
    }
}

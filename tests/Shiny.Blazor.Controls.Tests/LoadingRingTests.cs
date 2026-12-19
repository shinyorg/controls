using System.Globalization;
using Shiny.Blazor.Controls.Images;
using Shouldly;
using Xunit;

namespace Shiny.Blazor.Controls.Tests;

public class LoadingRingTests
{
    [Fact]
    public void TheCircleIsWrittenInvariantly()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            // A decimal comma ("45,833") isn't an SVG length: the browser dropped the radius and drew no ring.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var ring = new LoadingRing { Size = 48, StrokeWidth = 4 };

            ring.RadiusText.ShouldBe("45.833");
            ring.StrokeText.ShouldBe("8.333");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}

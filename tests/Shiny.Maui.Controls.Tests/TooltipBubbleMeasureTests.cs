using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// A bubble's height has to be measured at the width it is drawn at. Its card caps its width with
/// MaximumWidthRequest, which a handler applies only to the size it reports, after measuring the content
/// against the whole constraint (and a Grid's Auto column offers no constraint at all). Measured that way
/// the text was one long line, the card was arranged at its maximum width where the text wraps, and the
/// walkthrough's Skip / Back / Next row ended up below the card's bottom edge.
/// </summary>
/// <remarks>
/// Every view gets a stub handler that measures the way the AppKit head's handlers do: a layout measures
/// its children against the constraint it's given and then clamps what it reports to its maximum, and a
/// label wraps to the width it's offered.
/// </remarks>
[Collection(ApplicationResourcesCollection.Name)]
public class TooltipBubbleMeasureTests
{
    const string ThreeLines = "This is the first step of the tour. It has no target, so the card shows centred on the screen with three lines of text.";

    static readonly Size Display = new(1800, 1169);


    public TooltipBubbleMeasureTests()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }


    [Theory]
    [InlineData(TooltipPlacement.Center)]
    [InlineData(TooltipPlacement.Bottom)]
    [InlineData(TooltipPlacement.Right)]
    public void TheWalkthroughNavRowIsInsideTheCard(TooltipPlacement placement)
    {
        var callout = new WalkthroughCallout(() => { }, () => { }, () => { });
        var style = new WalkthroughCalloutStyle(true, null, null, -1, 320, true, true, true, true, "Next", "Back", "Skip", "Done");
        var step = new WalkthroughStep { Title = "Welcome", Text = ThreeLines, Display = WalkthroughDisplay.Popover, Placement = placement };
        callout.Apply(style, false);
        callout.Configure(step, 0, 4, style);
        Stub.Attach(callout.View);

        Rect? target = placement == TooltipPlacement.Center ? null : new Rect(300, 300, 120, 40);
        var layout = callout.View.Place(target, Display, placement, 14, 16, true);
        ((IView)callout.View).Arrange(layout.Bubble);

        var card = callout.View.Card;
        var nav = Descendants(callout.View).OfType<Label>().Single(l => l.Text == "Next");
        var inCard = BottomIn(nav, card);
        var inBubble = BottomIn(nav, callout.View);

        card.Width.ShouldBeLessThanOrEqualTo(320);
        inCard.ShouldBeLessThanOrEqualTo(card.Height - card.Padding.Bottom + 0.5, $"the nav row ends at {inCard} in a {card.Height}-tall card");
        // layout.Bubble is the rect the desktop overlay takes clicks in.
        inBubble.ShouldBeLessThanOrEqualTo(layout.Bubble.Height + 0.5, $"the nav row ends at {inBubble} in a {layout.Bubble.Height}-tall bubble");
        card.Frame.Bottom.ShouldBeLessThanOrEqualTo(layout.Bubble.Height + 0.5);
        ((IView)callout.View).DesiredSize.Height.ShouldBe(layout.Bubble.Height);
    }


    [Fact]
    public void AMeasureAtTheDisplaysWidthWrapsTheTextAtTheCardsWidth()
    {
        var bubble = new TooltipBubble { Title = "Welcome", Text = ThreeLines, MaxBubbleWidth = 320, BubblePadding = new Thickness(16, 14), ShowTail = false };
        Stub.Attach(bubble);

        var size = ((IView)bubble).Measure(Display.Width - 32, Display.Height - 32);

        // 14 + title 15 + 4 + text wrapped at 288 (three lines of 15) + 14.
        size.Width.ShouldBe(320);
        size.Height.ShouldBe(14 + 15 + 4 + (3 * Stub.LineHeight) + 14);
    }


    [Theory]
    [InlineData(1000, 320, 320)]
    [InlineData(200, 320, 200)]
    [InlineData(double.PositiveInfinity, 320, 320)]
    [InlineData(1000, double.PositiveInfinity, 1000)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity)]
    public void TheCardsContentIsMeasuredNoWiderThanItsMaximum(double offered, double maximum, double expected)
        => TooltipBubble.BubbleCard.ConstrainWidth(offered, maximum, Thickness.Zero).ShouldBe(expected);


    static double BottomIn(VisualElement view, VisualElement ancestor)
    {
        var bottom = view.Frame.Bottom;
        var parent = view.Parent as VisualElement;
        while (parent is not null && !ReferenceEquals(parent, ancestor))
        {
            bottom += parent.Frame.Y;
            parent = parent.Parent as VisualElement;
        }
        return bottom;
    }


    static IEnumerable<Element> Descendants(IVisualTreeElement root)
        => root.GetVisualChildren().OfType<Element>().SelectMany(c => new[] { c }.Concat(Descendants(c)));


    sealed class Stub : ViewHandler<IView, object>
    {
        public const double CharWidth = 6;
        public const double LineHeight = 15;

        static readonly IMauiContext Context = new MauiContext(new ServiceCollection().BuildServiceProvider());

        Stub() : base(new PropertyMapper<IView, Stub>())
        {
        }


        public static void Attach(Element root)
        {
            var all = new[] { root }.Concat(Descendants(root)).OfType<VisualElement>();
            foreach (var element in all)
            {
                var handler = new Stub();
                handler.SetMauiContext(Context);
                element.Handler = handler;
            }
        }


        protected override object CreatePlatformView() => new();


        public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
        {
            var view = this.VirtualView;
            var measured = view switch
            {
                ILabel label => MeasureText(label.Text ?? string.Empty, widthConstraint),
                ICrossPlatformLayout layout => layout.CrossPlatformMeasure(widthConstraint, heightConstraint),
                _ => Size.Zero
            };

            var width = Explicit(view.Width) ? view.Width : Math.Min(measured.Width, widthConstraint);
            var height = Explicit(view.Height) ? view.Height : Math.Min(measured.Height, heightConstraint);
            width = Math.Max(Explicit(view.MinimumWidth) ? view.MinimumWidth : 0, width);
            height = Math.Max(Explicit(view.MinimumHeight) ? view.MinimumHeight : 0, height);
            if (Explicit(view.MaximumWidth))
                width = Math.Min(width, view.MaximumWidth);
            if (Explicit(view.MaximumHeight))
                height = Math.Min(height, view.MaximumHeight);
            return new Size(width, height);
        }


        public override void PlatformArrange(Rect frame)
        {
            // What the head's container views do on layout: measure at the bounds they were given, then arrange.
            if (this.VirtualView is ICrossPlatformLayout layout)
            {
                layout.CrossPlatformMeasure(frame.Width, frame.Height);
                layout.CrossPlatformArrange(new Rect(0, 0, frame.Width, frame.Height));
            }
        }


        static Size MeasureText(string text, double widthConstraint)
        {
            var natural = text.Length * CharWidth;
            if (natural <= 0)
                return Size.Zero;
            var width = double.IsInfinity(widthConstraint) ? natural : Math.Min(natural, widthConstraint);
            var lines = Math.Ceiling(natural / Math.Max(1, width));
            return new Size(width, lines * LineHeight);
        }


        static bool Explicit(double value) => !double.IsNaN(value) && value >= 0 && !double.IsPositiveInfinity(value);
    }
}

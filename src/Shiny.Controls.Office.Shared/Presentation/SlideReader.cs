using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Shiny.Controls.Office.Packaging;
using Shiny.Controls.Office.Shapes;
using Shiny.Controls.Office.Spreadsheet;
using Shiny.Controls.Office.Text;
using D = DocumentFormat.OpenXml.Drawing;

namespace Shiny.Controls.Office.Presentation;

/// <summary>
/// Reads one slide, resolving every shape through its layout and master.
/// </summary>
sealed class SlideReader
{
    readonly SlidePart? part;
    readonly IUnsupportedFeatureSink unsupported;
    readonly DrawingReader drawing;
    readonly SlideLayoutPart? layout;
    readonly SlideMasterPart? master;
    readonly ThemeFonts fonts;
    readonly ThemeColors colors;
    readonly SlideViewStrings strings;
    int number;

    /// <summary>
    /// The part whose relationships the tree being read resolves against. A layout's logo is related
    /// from the layout, not the slide — resolving it against the slide found nothing, or the wrong
    /// picture.
    /// </summary>
    OpenXmlPart owner;

    public SlideReader(SlidePart part, IUnsupportedFeatureSink unsupported, SlideViewStrings? strings = null)
    {
        this.strings = strings ?? new SlideViewStrings();
        this.part = part;
        this.owner = part;
        this.unsupported = unsupported;
        this.layout = part.SlideLayoutPart;
        this.master = this.layout?.SlideMasterPart;

        var themePart = this.master?.ThemePart;
        this.colors = ThemeColors.From(themePart).WithMap(this.ColorMap(part.Slide?.ColorMapOverride));
        this.fonts = ThemeFonts.From(themePart);
        this.drawing = new DrawingReader(this.colors, themePart?.Theme?.ThemeElements?.FormatScheme);
    }

    /// <summary>A reader for a master, or a layout of it, as the Slide Master view shows them.</summary>
    public SlideReader(SlideMasterPart master, SlideLayoutPart? layout, IUnsupportedFeatureSink unsupported, SlideViewStrings? strings = null)
    {
        this.strings = strings ?? new SlideViewStrings();
        this.part = null;
        this.owner = (OpenXmlPart?)layout ?? master;
        this.unsupported = unsupported;
        this.layout = layout;
        this.master = master;

        var themePart = master.ThemePart;
        this.colors = ThemeColors.From(themePart).WithMap(this.ColorMap(null));
        this.fonts = ThemeFonts.From(themePart);
        this.drawing = new DrawingReader(this.colors, themePart?.Theme?.ThemeElements?.FormatScheme);
    }

    /// <summary>
    /// The colour map in force: the slide's override, else the layout's, else the master's own
    /// <c>p:clrMap</c>. An override is a whole map, never a partial one, so the first one found wins.
    /// </summary>
    IReadOnlyDictionary<string, string>? ColorMap(ColorMapOverride? slideOverride)
        => ThemeColors.ReadMap(slideOverride?.OverrideColorMapping)
            ?? ThemeColors.ReadMap(this.layout?.SlideLayout?.ColorMapOverride?.OverrideColorMapping)
            ?? ThemeColors.ReadMap(this.master?.SlideMaster?.ColorMap);

    /// <summary>
    /// A master or layout as a page: its placeholders included and editable, with the text they carry
    /// ("Click to edit Master title style") drawn in the styles every slide inherits.
    /// </summary>
    public Slide ReadTemplate(int number)
    {
        this.number = number;
        var shapes = new List<SlideShape>();

        if (this.layout is null)
        {
            this.owner = this.master!;
            if (this.master!.SlideMaster?.CommonSlideData?.ShapeTree is { } masterTree)
                shapes.AddRange(this.ReadTree(masterTree, decorativeOnly: false));
        }
        else
        {
            if (this.master?.SlideMaster?.CommonSlideData?.ShapeTree is { } masterTree && this.ShowsMasterShapes())
            {
                this.owner = this.master;
                shapes.AddRange(this.ReadTree(masterTree, decorativeOnly: true));
            }

            this.owner = this.layout;
            if (this.layout.SlideLayout?.CommonSlideData?.ShapeTree is { } layoutTree)
                shapes.AddRange(this.ReadTree(layoutTree, decorativeOnly: false));
        }

        var background = this.layout?.SlideLayout?.CommonSlideData?.Background is { } fromLayout
            ? this.ReadBackgroundElement(fromLayout, this.layout)
            : this.master?.SlideMaster?.CommonSlideData?.Background is { } fromMaster
                ? this.ReadBackgroundElement(fromMaster, this.master)
                : ShapeFill.None;

        return new Slide
        {
            Number = number,
            Shapes = shapes,
            Background = background,
            OwnBackground = this.layout is null
                ? this.master?.SlideMaster?.CommonSlideData?.Background is { } m ? this.ReadBackgroundElement(m, this.master) : null
                : this.layout.SlideLayout?.CommonSlideData?.Background is { } l ? this.ReadBackgroundElement(l, this.layout) : null,
            Title = this.layout?.SlideLayout?.CommonSlideData?.Name?.Value ?? this.strings.SlideMaster
        };
    }

    public Slide Read(int number)
    {
        this.number = number;
        var shapes = new List<SlideShape>();

        // Layout and master shapes paint underneath the slide's own, and only the non-placeholder ones:
        // a placeholder on the master is a template for the slide's content, not content itself.
        if (this.master?.SlideMaster?.CommonSlideData?.ShapeTree is { } masterTree && this.ShowsMasterShapes())
        {
            this.owner = this.master;
            shapes.AddRange(this.ReadTree(masterTree, decorativeOnly: true));
        }

        if (this.layout?.SlideLayout?.CommonSlideData?.ShapeTree is { } layoutTree)
        {
            this.owner = this.layout;
            shapes.AddRange(this.ReadTree(layoutTree, decorativeOnly: true));
        }

        this.owner = this.part!;
        if (this.part!.Slide?.CommonSlideData?.ShapeTree is { } tree)
            shapes.AddRange(this.ReadTree(tree, decorativeOnly: false));

        var title = this.part.Slide?.CommonSlideData?.ShapeTree?
            .Descendants<Shape>()
            .FirstOrDefault(IsTitlePlaceholder)?
            .TextBody?.InnerText;

        var slide = this.part.Slide;

        return new Slide
        {
            Number = number,
            Shapes = shapes,
            Background = this.ReadBackground(),
            OwnBackground = slide?.CommonSlideData?.Background is { } own ? this.ReadBackgroundElement(own, this.part) : null,
            Title = string.IsNullOrWhiteSpace(title) ? null : title,
            Notes = this.ReadNotes(),

            // Read as the attribute's token: show="0" and show="false" are both "hidden".
            IsHidden = OoxmlUnits.EnumAttribute(slide, "show") is "0" or "false",
            Transition = slide is null ? null : SlideTransitionXml.Read(slide),
            Animations = slide is null ? [] : SlideTimingXml.Read(slide)
        };
    }

    /// <summary>The placeholder type token (<c>title</c>, <c>body</c>, <c>ftr</c>...), read from the attribute.</summary>
    static string? PlaceholderTypeOf(PlaceholderShape? placeholder)
        => placeholder is null ? null : OoxmlUnits.EnumAttribute(placeholder, "type") ?? "obj";

    /// <summary>
    /// What clicking a drawing does — an <c>a:hlinkClick</c> on its non-visual properties or a run's.
    /// </summary>
    SlideHyperlink? ReadHyperlink(OpenXmlElement? link)
    {
        if (link is null)
            return null;

        var id = link.GetAttributes().FirstOrDefault(x => x.LocalName == "id").Value;
        var action = OoxmlUnits.EnumAttribute(link, "action");
        var tooltip = OoxmlUnits.EnumAttribute(link, "tooltip");

        if (action is "ppaction://media" or "ppaction://noaction")
            return null;

        if (action is not null && action.StartsWith("ppaction://hlinksldjump", StringComparison.Ordinal))
        {
            var target = string.IsNullOrEmpty(id) ? null : this.owner.Parts.FirstOrDefault(x => x.RelationshipId == id).OpenXmlPart as SlidePart;
            return target is null ? null : new SlideHyperlink(null, SlideIndexOf(target)) { Tooltip = tooltip };
        }

        if (!string.IsNullOrEmpty(id) && this.owner.HyperlinkRelationships.FirstOrDefault(x => x.Id == id) is { } relationship)
            return new SlideHyperlink(relationship.Uri.OriginalString, null, action) { Tooltip = tooltip };

        return action is null ? null : new SlideHyperlink(null, null, action) { Tooltip = tooltip };
    }

    /// <summary>A slide part's position in the running order, for a link that jumps to it.</summary>
    int? SlideIndexOf(SlidePart target)
    {
        var presentation = this.part?.GetParentParts().OfType<PresentationPart>().FirstOrDefault();
        var ids = presentation?.Presentation?.SlideIdList?.Elements<SlideId>().ToList();
        if (presentation is null || ids is null)
            return null;

        var relationship = presentation.Parts.FirstOrDefault(x => ReferenceEquals(x.OpenXmlPart, target)).RelationshipId;
        var index = ids.FindIndex(x => x.RelationshipId?.Value == relationship);
        return index < 0 ? null : index;
    }

    static TextAutofit AutofitOf(OpenXmlElement? bodyProperties)
    {
        if (bodyProperties?.GetFirstChild<D.NormalAutoFit>() is not null)
            return TextAutofit.ShrinkOnOverflow;

        return bodyProperties?.GetFirstChild<D.ShapeAutoFit>() is not null ? TextAutofit.ResizeShape : TextAutofit.None;
    }

    static ShapeTextDirection DirectionOf(OpenXmlElement? bodyProperties) => OoxmlUnits.EnumAttribute(bodyProperties, "vert") switch
    {
        "vert" or "eaVert" or "wordArtVert" or "mongolianVert" => ShapeTextDirection.Rotate90,
        "vert270" => ShapeTextDirection.Rotate270,
        _ => ShapeTextDirection.Horizontal
    };

    bool ShowsMasterShapes() => this.layout?.SlideLayout?.ShowMasterShapes?.Value ?? true;

    static bool IsTitlePlaceholder(Shape shape)
    {
        var type = shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?
            .PlaceholderShape?.Type?.Value;

        return type == PlaceholderValues.Title || type == PlaceholderValues.CenteredTitle;
    }

    IEnumerable<SlideShape> ReadTree(OpenXmlElement tree, bool decorativeOnly)
        => this.ReadTree(tree, decorativeOnly, ChildSpace.Identity, null);

    IEnumerable<SlideShape> ReadTree(OpenXmlElement tree, bool decorativeOnly, ChildSpace space, OpenXmlElement? group)
        => this.ReadTreeLocal(tree, decorativeOnly, space, group);

    /// <summary>
    /// Maps a shape read in a group's child space into slide space, remembering the mapping so a move
    /// can be written back in the group's units.
    /// </summary>
    static SlideShape Place(SlideShape shape, ChildSpace space, OpenXmlElement? group)
    {
        if (group is null)
            return shape;

        var (x, y, w, h) = space.ToSlide(shape.X, shape.Y, shape.Width, shape.Height);
        return shape with { X = x, Y = y, Width = w, Height = h, Space = space, Group = group };
    }

    IEnumerable<SlideShape> ReadTreeLocal(OpenXmlElement tree, bool decorativeOnly, ChildSpace space, OpenXmlElement? parentGroup)
    {
        // decorativeOnly means this tree is a layout or master, whose shapes belong to every slide
        // using it rather than to this one - so nothing read from here is editable.
        var editable = !decorativeOnly;

        foreach (var element in tree.ChildElements)
        {
            switch (element)
            {
                case Shape shape:
                    // On a layout or master, only non-placeholder shapes are decoration to inherit;
                    // placeholders there are templates that the slide fills in.
                    if (decorativeOnly && shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape is not null)
                        continue;

                    var read = this.ReadShape(shape);
                    if (read is not null)
                        yield return Place(read with { IsEditable = editable, Element = editable ? shape : null }, space, parentGroup);

                    break;

                case Picture picture:
                    var image = this.ReadPicture(picture);
                    if (image is not null)
                        yield return Place(image with { IsEditable = editable, Element = editable ? picture : null }, space, parentGroup);

                    break;

                case GraphicFrame frame:
                    var table = this.ReadTable(frame);
                    if (table is not null)
                        yield return Place(table with { IsEditable = editable, Element = editable ? frame : null }, space, parentGroup);

                    break;

                case GroupShape group:
                    // A group has a coordinate space of its own: its children are written in
                    // chOff/chExt units and drawn scaled into off/ext. Each child is mapped into
                    // slide space and keeps the mapping, so a move can be written back in the
                    // group's units.
                    var groupTransform = group.GroupShapeProperties?.TransformGroup;
                    var inner = ChildSpaceOf(groupTransform).Then(space);

                    foreach (var child in this.ReadTree(group, decorativeOnly, inner, group))
                        yield return child with { IsEditable = editable && child.IsEditable, Element = editable ? child.Element : null };

                    // The group's own entry comes after its children, so a click finds it first.
                    if (groupTransform?.Offset is { } offset && groupTransform.Extents is { } extents)
                    {
                        var (gx, gy, gw, gh) = space.ToSlide(
                            OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
                            OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
                            OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
                            OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0));

                        yield return new SlideShape
                        {
                            X = gx,
                            Y = gy,
                            Width = gw,
                            Height = gh,
                            Geometry = ShapeGeometry.None,
                            IsGroup = true,
                            IsEditable = editable,
                            Element = editable ? group : null,
                            Group = parentGroup,
                            Space = space,
                            Id = group.NonVisualGroupShapeProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
                            Hyperlink = this.ReadHyperlink(group.NonVisualGroupShapeProperties?.NonVisualDrawingProperties?.HyperlinkOnClick),
                            Name = group.NonVisualGroupShapeProperties?.NonVisualDrawingProperties?.Name?.Value
                        };
                    }

                    break;

                case ConnectionShape connection:
                    var line = this.ReadConnection(connection);
                    if (line is not null)
                        yield return Place(line with { IsEditable = editable, Element = editable ? connection : null }, space, parentGroup);

                    break;
            }
        }
    }

    SlideShape? ReadShape(Shape shape)
    {
        var placeholder = shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape;

        // The layout placeholder and then the master one, nearest first. Each property comes from the
        // first of the shape, then them, that states it: PowerPoint's own Title and Content layout
        // leaves its placeholders' position to the master, so stopping at the layout loses the shape.
        var chain = placeholder is null ? [] : this.PlaceholderChain(placeholder);
        var inherited = chain.FirstOrDefault();

        var transform = new[] { shape }.Concat(chain)
            .Select(x => x.ShapeProperties?.Transform2D)
            .FirstOrDefault(x => x?.Offset is not null && x.Extents is not null);

        if (transform?.Offset is not { } offset || transform.Extents is not { } extents)
            return null;

        var preset = new[] { shape }.Concat(chain)
            .Select(x => OoxmlUnits.EnumAttribute(x.ShapeProperties?.GetFirstChild<D.PresetGeometry>(), "prst"))
            .FirstOrDefault(x => x is not null);

        if (!DrawingReader.IsKnownGeometry(preset))
        {
            this.unsupported.Report(new UnsupportedFeature(
                "slide", "Preset shape", UnsupportedSeverity.NotRendered,
                $"'{preset}' is drawn as a rectangle."));
        }

        // The shape's own fill, else an inherited placeholder's, else the theme fill style its
        // p:style names — the last is how every shape PowerPoint inserts gets its colour.
        var style = shape.ShapeStyle;
        var fill = new[] { shape }.Concat(chain)
            .Select(x => this.drawing.ReadFill(x.ShapeProperties))
            .FirstOrDefault(x => !x.IsEmpty) ?? ShapeFill.None;

        if (fill.IsEmpty && !StatesFill(shape.ShapeProperties))
            fill = this.drawing.ReadStyleFill(style?.FillReference);

        var custom = shape.ShapeProperties?.GetFirstChild<D.CustomGeometry>() is not null;
        if (custom)
        {
            this.unsupported.Report(new UnsupportedFeature(
                "slide", "Custom geometry", UnsupportedSeverity.NotRendered,
                "Freeform shapes are drawn as their bounding rectangle."));
        }

        var text = this.ReadTextBody(shape.TextBody, placeholder, inherited, shape);
        var bodies = BodyChain(shape.TextBody?.BodyProperties, chain);

        return new SlideShape
        {
            Id = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
            Shadow = this.drawing.ReadShadow(shape.ShapeProperties, style?.EffectReference)
                ?? chain.Select(x => this.drawing.ReadShadow(x.ShapeProperties)).FirstOrDefault(x => x is not null),
            Hyperlink = this.ReadHyperlink(shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.HyperlinkOnClick),
            PlaceholderType = PlaceholderTypeOf(placeholder),
            Autofit = AutofitOf(bodies.FirstOrDefault(StatesAutofit)),
            TextDirection = DirectionOf(bodies.FirstOrDefault(x => OoxmlUnits.EnumAttribute(x, "vert") is not null)),
            X = OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
            Y = OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
            Width = OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
            Height = OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0),
            Prompt = this.ReadPrompt(shape.TextBody, text, placeholder, inherited),
            Geometry = shape.ShapeProperties?.GetFirstChild<D.PresetGeometry>() is null && inherited is null && !custom
                ? ShapeGeometry.None
                : DrawingReader.MapGeometry(preset),
            Fill = fill,
            Outline = shape.ShapeProperties?.GetFirstChild<D.Outline>() is not null || style?.LineReference is not null
                ? this.drawing.ReadOutline(shape.ShapeProperties, style?.LineReference)
                : chain.Select(x => this.drawing.ReadOutline(x.ShapeProperties)).FirstOrDefault(x => x is not null),
            Text = text,
            Rotation = transform.Rotation?.Value is { } rotation ? OoxmlUnits.AngleToDegrees(rotation) : 0,
            FlipHorizontal = transform.HorizontalFlip?.Value ?? false,
            FlipVertical = transform.VerticalFlip?.Value ?? false,
            Name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value
        };
    }

    /// <summary>True when shape properties say something about the fill, <c>a:noFill</c> included.</summary>
    static bool StatesFill(OpenXmlElement? properties)
        => properties?.ChildElements.Any(x => x is D.NoFill or D.SolidFill or D.GradientFill or D.BlipFill or D.PatternFill or D.GroupFill) == true;

    /// <summary>True when body properties choose an autofit — shrink, resize or none.</summary>
    static bool StatesAutofit(D.BodyProperties body)
        => body.GetFirstChild<D.NormalAutoFit>() is not null
            || body.GetFirstChild<D.ShapeAutoFit>() is not null
            || body.GetFirstChild<D.NoAutoFit>() is not null;

    /// <summary>A text body's own <c>a:bodyPr</c>, then each inherited placeholder's, nearest first.</summary>
    static List<D.BodyProperties> BodyChain(D.BodyProperties? own, IReadOnlyList<Shape> chain)
        => new[] { own }.Concat(chain.Select(x => x.TextBody?.BodyProperties)).OfType<D.BodyProperties>().ToList();

    /// <summary>
    /// The placeholders a placeholder inherits from, nearest first: the layout's (by index, then type)
    /// and then the master's (by kind).
    /// </summary>
    /// <remarks>
    /// The master placeholder is looked up from the layout placeholder's own type when there is one —
    /// that is the placeholder the master is actually the parent of.
    /// </remarks>
    List<Shape> PlaceholderChain(PlaceholderShape placeholder)
    {
        var chain = new List<Shape>();
        var nearest = this.FindInheritedPlaceholder(placeholder);
        if (nearest is not null)
            chain.Add(nearest);

        var key = nearest?.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape ?? placeholder;
        var master = this.FindMasterPlaceholder(key) ?? this.FindMasterPlaceholder(placeholder);
        if (master is not null && !chain.Contains(master))
            chain.Add(master);

        return chain;
    }

    /// <summary>The grey the placeholder prompts are drawn in, PowerPoint's own.</summary>
    static readonly ArgbColor PromptInk = new(255, 0x80, 0x80, 0x80);

    /// <summary>
    /// The "Click to add …" text an empty placeholder shows while it is being edited.
    /// </summary>
    /// <remarks>
    /// Laid out by reading the placeholder's first paragraph again with the prompt appended as a run,
    /// so the prompt takes exactly the size, font, alignment and bullet the user's first keystroke
    /// will — a title prompt is title-sized and a body prompt carries its bullet. A layout that wrote
    /// its own prompt (<c>hasCustomPrompt</c>) is quoted instead.
    /// </remarks>
    ShapeTextBody? ReadPrompt(TextBody? body, ShapeTextBody? text, PlaceholderShape? placeholder, Shape? inherited)
    {
        if (placeholder is null || body is null || text is null || text.PlainText.Trim().Length > 0)
            return null;

        var custom = placeholder.HasCustomPrompt?.Value == true ||
            inherited?.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape?.HasCustomPrompt?.Value == true
                ? inherited?.TextBody?.InnerText
                : null;

        var type = placeholder.Type?.Value;
        var prompt = !string.IsNullOrWhiteSpace(custom) ? custom
            : type == PlaceholderValues.Title || type == PlaceholderValues.CenteredTitle ? this.strings.ClickToAddTitle
            : type == PlaceholderValues.SubTitle ? this.strings.ClickToAddSubtitle
            : type is null || type == PlaceholderValues.Body || type == PlaceholderValues.Object ? this.strings.ClickToAddText
            : null;

        if (prompt is null || body.Elements<D.Paragraph>().FirstOrDefault() is not { } first)
            return null;

        // Read, never written: the run goes after a:endParaRPr, which the schema forbids, but this
        // element never leaves the method.
        var synthetic = (D.Paragraph)first.CloneNode(true);
        synthetic.Append(new D.Run(new D.Text(prompt)));

        var paragraph = this.ReadParagraph(synthetic, this.ResolveTextStyles(body, placeholder, inherited, null), new ShapeNumbering());
        paragraph = paragraph with
        {
            Runs = paragraph.Runs.Select(x => x with { Style = x.Style with { Color = PromptInk } }).ToList()
        };

        return text with { Paragraphs = [paragraph] };
    }

    /// <summary>
    /// Finds the layout (then master) placeholder a slide placeholder inherits from.
    /// </summary>
    /// <remarks>
    /// Matching is by index first and type second. Index is the reliable key when a layout has two
    /// body placeholders; type is the fallback for the single title or body case where the slide omits
    /// the index entirely.
    /// </remarks>
    Shape? FindInheritedPlaceholder(PlaceholderShape placeholder)
    {
        var index = placeholder.Index?.Value;
        var type = placeholder.Type?.Value;

        return Find(this.layout?.SlideLayout?.CommonSlideData?.ShapeTree)
            ?? Find(this.master?.SlideMaster?.CommonSlideData?.ShapeTree);

        Shape? Find(OpenXmlElement? tree)
        {
            if (tree is null)
                return null;

            var candidates = tree.Descendants<Shape>()
                .Where(x => x.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape is not null)
                .ToList();

            if (index is not null)
            {
                var byIndex = candidates.FirstOrDefault(x =>
                    x.NonVisualShapeProperties!.ApplicationNonVisualDrawingProperties!.PlaceholderShape!.Index?.Value == index);

                if (byIndex is not null)
                    return byIndex;
            }

            if (type is null)
                return null;

            return candidates.FirstOrDefault(x =>
            {
                var candidateType = x.NonVisualShapeProperties!.ApplicationNonVisualDrawingProperties!.PlaceholderShape!.Type?.Value;

                // A slide's "title" matches a layout's "ctrTitle" and vice versa.
                if (candidateType == type)
                    return true;

                var titles = new[] { PlaceholderValues.Title, PlaceholderValues.CenteredTitle };
                return titles.Contains(type.Value) && candidateType is not null && titles.Contains(candidateType.Value);
            });
        }
    }

    /// <remarks>
    /// Takes the element rather than a typed body because a table cell's <c>a:txBody</c> and a
    /// shape's <c>p:txBody</c> are two types with one shape. Reading the cell's own element — not a
    /// copy re-wrapped as the other type, which is what this used to do — is what lets an edit to a
    /// cell's paragraphs reach the file.
    /// </remarks>
    ShapeTextBody? ReadTextBody(OpenXmlCompositeElement? body, PlaceholderShape? placeholder, Shape? inherited, Shape? shape = null)
    {
        if (body is null)
            return null;

        var paragraphs = new List<ShapeParagraph>();
        var listStyle = this.ResolveTextStyles(body, placeholder, inherited, shape);

        // One counter set per text body. A numbered list is a property of the shape it is in — two
        // bulleted placeholders on the same slide each start at one, and a counter shared across the
        // slide would have the second one carry on from the first.
        var numbering = new ShapeNumbering();

        foreach (var paragraph in body.Elements<D.Paragraph>())
            paragraphs.Add(this.ReadParagraph(paragraph, listStyle, numbering) with { Element = paragraph });

        if (paragraphs.Count == 0)
            return null;

        var properties = body.GetFirstChild<D.BodyProperties>();
        var normalAutofit = properties?.GetFirstChild<D.NormalAutoFit>();

        // A placeholder that says nothing about anchoring, insets or wrapping takes its layout's, and
        // then its master's - a title centred on the master is centred on every slide using it.
        var bodies = BodyChain(properties, placeholder is null ? [] : this.PlaceholderChain(placeholder));
        T? First<T>(Func<D.BodyProperties, T?> pick) where T : struct
            => bodies.Select(pick).FirstOrDefault(x => x is not null);

        return new ShapeTextBody(paragraphs)
        {
            Element = body,
            Anchor = First(x => x.Anchor?.Value) switch
            {
                var v when v == D.TextAnchoringTypeValues.Center => TextAnchor.Middle,
                var v when v == D.TextAnchoringTypeValues.Bottom => TextAnchor.Bottom,
                _ => TextAnchor.Top
            },
            InsetLeft = First(x => x.LeftInset?.Value) is { } l ? OoxmlUnits.EmuToPixels(l) : 9.6,
            InsetRight = First(x => x.RightInset?.Value) is { } r ? OoxmlUnits.EmuToPixels(r) : 9.6,
            InsetTop = First(x => x.TopInset?.Value) is { } t ? OoxmlUnits.EmuToPixels(t) : 4.8,
            InsetBottom = First(x => x.BottomInset?.Value) is { } b ? OoxmlUnits.EmuToPixels(b) : 4.8,
            WordWrap = First(x => x.Wrap?.Value) != D.TextWrappingValues.None,

            // PowerPoint lets text run out of its box unless the box clips it.
            ClipsOverflow = bodies.Select(x => OoxmlUnits.EnumAttribute(x, "vertOverflow")).FirstOrDefault(x => x is not null) == "clip",

            // PowerPoint stores the shrink factor it computed; recomputing it would need its exact
            // font metrics, so the recorded value is honoured instead.
            FontScale = normalAutofit?.FontScale?.Value is { } scale ? scale / 100000d : 1.0,
            LineSpaceReduction = normalAutofit?.LineSpaceReduction?.Value is { } reduction ? reduction / 100000d : 0
        };
    }

    /// <summary>
    /// Every list style a text body inherits from, most specific first, plus the shape's own
    /// <c>p:style</c> font colour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// OOXML resolves each run property separately, walking: the run's <c>a:rPr</c> → the paragraph's
    /// <c>a:pPr</c> → the shape's own <c>a:lstStyle</c> → the layout placeholder's <c>a:lstStyle</c> →
    /// the master placeholder's <c>a:lstStyle</c> → the master's <c>p:txStyles</c> (title, body or other
    /// by placeholder type) → the presentation's <c>p:defaultTextStyle</c>. The first one that states a
    /// property supplies it.
    /// </para>
    /// <para>
    /// This used to stop at the first list style with anything in it — usually the layout's — so a
    /// layout that set only sizes hid the master's text colour, and text fell back to black. On a
    /// theme with a dark background (Midnight) that was black text on navy.
    /// </para>
    /// </remarks>
    TextInheritance ResolveTextStyles(OpenXmlCompositeElement? body, PlaceholderShape? placeholder, Shape? inherited, Shape? shape)
    {
        var chain = new List<OpenXmlCompositeElement>();

        void Add(OpenXmlCompositeElement? style)
        {
            if (style is not null && style.HasChildren && !chain.Contains(style))
                chain.Add(style);
        }

        Add(body?.GetFirstChild<D.ListStyle>());
        var own = chain.Count;

        if (placeholder is not null)
        {
            Add(inherited?.TextBody?.ListStyle);

            // The layout placeholder's own parent on the master. When the slide's placeholder matched
            // the master directly (no layout placeholder), this is the same list style and is skipped.
            Add(this.FindMasterPlaceholder(placeholder)?.TextBody?.ListStyle);
        }

        Add(MasterTextStyle(this.master?.SlideMaster, placeholder));

        Add((this.master?.OpenXmlPackage as DocumentFormat.OpenXml.Packaging.PresentationDocument)?
            .PresentationPart?.Presentation?.DefaultTextStyle);

        // A shape's style reference (p:style/a:fontRef) colours its text below its own list style —
        // it is how a filled shape PowerPoint inserts gets white text.
        var fontColor = shape?.ShapeStyle?.FontReference is { } fontRef ? this.drawing.ReadColor(fontRef) : null;

        return new TextInheritance(chain, own, fontColor);
    }

    /// <summary>
    /// The master's text style a placeholder type draws from: title for titles, body for body, content
    /// (<c>obj</c>, and a placeholder with no type, which means <c>obj</c>) and subtitle placeholders,
    /// other for everything else — including text that is not in a placeholder at all.
    /// </summary>
    /// <remarks>
    /// Not being a placeholder and being a placeholder with no type are different things: the first is
    /// a plain text box, and handing it the body style gives it a bullet it never asked for.
    /// </remarks>
    static OpenXmlCompositeElement? MasterTextStyle(SlideMaster? master, PlaceholderShape? placeholder)
    {
        if (master is null)
            return null;

        if (placeholder is null)
            return master.TextStyles?.OtherStyle;

        var type = placeholder.Type?.Value;
        if (type == PlaceholderValues.Title || type == PlaceholderValues.CenteredTitle)
            return master.TextStyles?.TitleStyle;

        if (type is null || type == PlaceholderValues.Body || type == PlaceholderValues.Object || type == PlaceholderValues.SubTitle)
            return master.TextStyles?.BodyStyle;

        return master.TextStyles?.OtherStyle;
    }

    /// <summary>
    /// The master placeholder a placeholder ultimately inherits from, matched by kind: a title (or
    /// centred title) to the master title, content/body/subtitle to the master body, and date, footer
    /// and slide number to their own kind.
    /// </summary>
    Shape? FindMasterPlaceholder(PlaceholderShape placeholder)
    {
        if (this.master?.SlideMaster?.CommonSlideData?.ShapeTree is not { } tree)
            return null;

        var type = placeholder.Type?.Value;
        var wanted =
            type == PlaceholderValues.Title || type == PlaceholderValues.CenteredTitle ? PlaceholderValues.Title
            : type is null || type == PlaceholderValues.Object || type == PlaceholderValues.SubTitle || type == PlaceholderValues.Body ? PlaceholderValues.Body
            : type.Value;

        return tree.Descendants<Shape>().FirstOrDefault(x =>
            x.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape is { } candidate &&
            (candidate.Type?.Value ?? PlaceholderValues.Object) is var kind &&
            (kind == wanted || (wanted == PlaceholderValues.Title && kind == PlaceholderValues.CenteredTitle)));
    }

    /// <summary>The list styles a text body inherits, most specific first.</summary>
    /// <param name="Chain">Most specific first; the shape's own list style, when it has one, leads.</param>
    /// <param name="OwnCount">1 when <paramref name="Chain"/> starts with the shape's own list style.</param>
    /// <param name="FontColor">The shape's <c>p:style</c> font colour, which sits just under its own list style.</param>
    sealed record TextInheritance(IReadOnlyList<OpenXmlCompositeElement> Chain, int OwnCount, ArgbColor? FontColor)
    {
        /// <summary>Each list style's definition for the level, most specific first.</summary>
        public IReadOnlyList<D.TextParagraphPropertiesType> Levels(int level)
            => this.Chain.Select(x => LevelProperties(x, level)).OfType<D.TextParagraphPropertiesType>().ToList();
    }

    ShapeParagraph ReadParagraph(D.Paragraph paragraph, TextInheritance inheritance, ShapeNumbering numbering)
    {
        var properties = paragraph.ParagraphProperties;
        var level = properties?.Level?.Value ?? 0;

        // Level defaults come from the inherited list styles; the paragraph's own properties override them.
        var levels = inheritance.Levels(level);
        var style = this.ReadRunStyleDefaults(inheritance, level);

        var runs = new List<StyledRun>();
        foreach (var child in paragraph.ChildElements)
        {
            switch (child)
            {
                case D.Run run:
                    runs.Add(new StyledRun(run.Text?.Text ?? string.Empty, this.ApplyRunProperties(style, run.RunProperties)));
                    break;

                case D.Break:
                    runs.Add(new StyledRun(string.Empty, style) { IsBreak = true });
                    break;

                case D.Field field:
                    // A slide number shows the number of the slide it is on - which is the whole point
                    // of it, and what goes stale in the cached text the moment a slide moves. Other
                    // fields render as whatever text PowerPoint last cached. The live number is only
                    // drawn when it is the same length as the cache, so the caret offsets the editor
                    // walks (which count the cached text) stay true.
                    var cached = field.Text?.Text ?? string.Empty;
                    var shown = OoxmlUnits.EnumAttribute(field, "type") == "slidenum" && this.number > 0
                        ? this.number.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : cached;

                    runs.Add(new StyledRun(shown.Length == cached.Length ? shown : cached, this.ApplyRunProperties(style, field.RunProperties)));
                    break;
            }
        }

        var alignment = (properties?.Alignment?.Value ?? levels.Select(x => x.Alignment?.Value).FirstOrDefault(x => x is not null)) switch
        {
            var v when v == D.TextAlignmentTypeValues.Center => TextAlignment.Center,
            var v when v == D.TextAlignmentTypeValues.Right => TextAlignment.Right,
            var v when v == D.TextAlignmentTypeValues.Justified => TextAlignment.Justify,
            _ => TextAlignment.Left
        };

        var (listStyle_, bullet) = ReadBullet(properties, levels.FirstOrDefault(StatesBullet), level, numbering);

        return new ShapeParagraph(runs)
        {
            Level = level,
            Alignment = alignment,
            List = listStyle_,
            Bullet = bullet,
            SpaceBefore = SpacingOf(properties?.SpaceBefore ?? levels.Select(x => x.SpaceBefore).FirstOrDefault(x => x is not null)),
            SpaceAfter = SpacingOf(properties?.SpaceAfter ?? levels.Select(x => x.SpaceAfter).FirstOrDefault(x => x is not null)),
            LineSpacing = LineSpacingOf(properties?.LineSpacing ?? levels.Select(x => x.LineSpacing).FirstOrDefault(x => x is not null))
        };
    }

    /// <summary>
    /// The level definition for an outline level. The master's title/body/other styles and a shape's own
    /// list style are different element types with identical children, so this reaches for the child by
    /// type rather than through a typed property that only one of them has.
    /// </summary>
    static D.TextParagraphPropertiesType? LevelProperties(OpenXmlCompositeElement? listStyle, int level) => level switch
    {
        0 => listStyle?.GetFirstChild<D.Level1ParagraphProperties>(),
        1 => listStyle?.GetFirstChild<D.Level2ParagraphProperties>(),
        2 => listStyle?.GetFirstChild<D.Level3ParagraphProperties>(),
        3 => listStyle?.GetFirstChild<D.Level4ParagraphProperties>(),
        4 => listStyle?.GetFirstChild<D.Level5ParagraphProperties>(),
        5 => listStyle?.GetFirstChild<D.Level6ParagraphProperties>(),
        6 => listStyle?.GetFirstChild<D.Level7ParagraphProperties>(),
        7 => listStyle?.GetFirstChild<D.Level8ParagraphProperties>(),
        _ => listStyle?.GetFirstChild<D.Level9ParagraphProperties>()
    };

    /// <summary>True when a level definition says anything about bullets, turning them off included.</summary>
    static bool StatesBullet(D.TextParagraphPropertiesType level)
        => level.GetFirstChild<D.NoBullet>() is not null
            || level.GetFirstChild<D.CharacterBullet>() is not null
            || level.GetFirstChild<D.AutoNumberedBullet>() is not null;

    /// <summary>
    /// The run formatting a level starts from: every inherited <c>a:defRPr</c> applied least specific
    /// first, so each property comes from the nearest style that states it.
    /// </summary>
    /// <remarks>
    /// Text nobody coloured anywhere is <c>tx1</c> through the colour map — PowerPoint's own default,
    /// and what follows a theme or variant onto a dark background — never a fixed black.
    /// </remarks>
    TextStyle ReadRunStyleDefaults(TextInheritance inheritance, int level)
    {
        // Body text with no face of its own is set in the theme's minor font, as PowerPoint sets it.
        var style = TextStyle.Default with
        {
            FontSize = OoxmlUnits.PointsToPixels(18),
            FontFamily = this.fonts.Minor ?? TextStyle.Default.FontFamily,
            Color = this.colors.Resolve("tx1") ?? TextStyle.Default.Color
        };

        for (var i = inheritance.Chain.Count - 1; i >= 0; i--)
        {
            // The shape's style colour ranks just below its own list style.
            if (i == inheritance.OwnCount - 1 && inheritance.FontColor is { } fontColor)
                style = style with { Color = fontColor };

            if (LevelProperties(inheritance.Chain[i], level)?.GetFirstChild<D.DefaultRunProperties>() is { } defaults)
                style = this.ApplyRunProperties(style, defaults);
        }

        if (inheritance.OwnCount == 0 && inheritance.FontColor is { } styleColor)
            style = style with { Color = styleColor };

        return style;
    }

    /// <summary>
    /// Applies DrawingML run properties.
    /// </summary>
    /// <remarks>
    /// Reads through <see cref="D.TextCharacterPropertiesType"/>, the base every run-property element
    /// shares. Reaching for attributes by name instead throws for elements that do not declare them,
    /// which is not something a viewer should die on.
    /// </remarks>
    TextStyle ApplyRunProperties(TextStyle style, OpenXmlElement? properties)
    {
        if (properties is null)
            return style;

        if (properties is D.TextCharacterPropertiesType typed)
        {
            if (typed.FontSize?.Value is { } size)
                style = style with { FontSize = OoxmlUnits.HundredthPointsToPixels(size) };

            if (typed.Bold?.Value is { } bold)
                style = style with { Bold = bold };

            if (typed.Italic?.Value is { } italic)
                style = style with { Italic = italic };

            if (typed.Underline?.Value is { } underline && underline != D.TextUnderlineValues.None)
                style = style with { Underline = UnderlineStyle.Single };

            if (typed.Strike?.Value is { } strike && strike != D.TextStrikeValues.NoStrike)
                style = style with { Strike = true };
        }

        if (this.drawing.ReadColor(properties.GetFirstChild<D.SolidFill>()) is { } color)
            style = style with { Color = color };

        // a:highlight wraps a colour choice of its own rather than carrying one as an attribute, which
        // is why it goes through the same reader as a solid fill instead of being parsed here.
        if (properties.GetFirstChild<D.Highlight>() is { } highlight)
            style = style with { Highlight = this.drawing.ReadColor(highlight) };

        // A '+' prefix means "the theme's major or minor font", which is resolved by the font scheme
        // rather than being a family name in its own right - and is what makes a theme switch change
        // the deck's type.
        if (properties.GetFirstChild<D.LatinFont>()?.Typeface?.Value is { } typeface)
        {
            if (!typeface.StartsWith('+'))
                style = style with { FontFamily = typeface };
            else if (this.fonts.Resolve(typeface) is { } themed)
                style = style with { FontFamily = themed };
        }

        // Superscript and subscript: baseline is a percentage of the font size, in thousandths.
        if (OoxmlUnits.EnumAttribute(properties, "baseline") is { } baseline &&
            int.TryParse(baseline, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var shift))
        {
            style = shift == 0
                ? style with { BaselineShift = 0, SizeScale = 0 }
                : style with { BaselineShift = shift / 100000d, SizeScale = 0.66 };
        }

        // A linked run takes the theme's hyperlink colour and an underline, as PowerPoint draws it,
        // whatever colour the run itself carries.
        if (properties.GetFirstChild<D.HyperlinkOnClick>() is { } link && this.ReadHyperlink(link) is { } target)
        {
            style = style with
            {
                Link = SlideHyperlinkCodec.Encode(target),
                Color = this.colors.Resolve("hlink") ?? style.Color,
                Underline = UnderlineStyle.Single
            };
        }

        return style;
    }

    /// <summary>
    /// Resolves the mark in front of a paragraph, and what kind of list that makes it.
    /// </summary>
    /// <remarks>
    /// The paragraph's own properties win outright: <c>a:buNone</c> on the paragraph turns off a
    /// bullet the layout supplies, and neither one falls through to the other. An auto-numbered
    /// paragraph is the only case that needs more than the element in front of it — its number comes
    /// from <paramref name="numbering"/>, which has been walking the body's paragraphs in order.
    /// </remarks>
    static (ListStyle Style, string? Bullet) ReadBullet(
        D.ParagraphProperties? properties,
        D.TextParagraphPropertiesType? defaults,
        int level,
        ShapeNumbering numbering)
    {
        OpenXmlElement? source = properties;
        if (source?.GetFirstChild<D.NoBullet>() is not null)
            return (ListStyle.None, null);

        if (source?.GetFirstChild<D.CharacterBullet>() is { } character)
            return (ListStyle.Bullet, MapBullet(character.Char?.Value));

        if (source?.GetFirstChild<D.AutoNumberedBullet>() is { } auto)
            return (ListStyle.Numbered, AutoNumber(auto, level, numbering));

        if (defaults?.GetFirstChild<D.NoBullet>() is not null)
            return (ListStyle.None, null);

        if (defaults?.GetFirstChild<D.CharacterBullet>() is { } inherited)
            return (ListStyle.Bullet, MapBullet(inherited.Char?.Value));

        if (defaults?.GetFirstChild<D.AutoNumberedBullet>() is { } inheritedAuto)
            return (ListStyle.Numbered, AutoNumber(inheritedAuto, level, numbering));

        return (ListStyle.None, null);
    }

    /// <summary>Advances the counter for a level and renders it in the paragraph's own scheme.</summary>
    static string AutoNumber(D.AutoNumberedBullet bullet, int level, ShapeNumbering numbering)
        => ShapeNumbering.Render(
            numbering.Next(level, bullet.StartAt?.Value ?? 1),
            bullet.Type?.Value ?? D.TextAutoNumberSchemeValues.ArabicPeriod);

    /// <summary>Symbol-font bullet code points mapped onto glyphs a text font can actually draw.</summary>
    static string MapBullet(string? glyph) => glyph switch
    {
        null or "" => "\u2022",
        "\uF0B7" => "\u2022",   // Symbol bullet
        "\uF0A7" => "\u25AA",   // Wingdings square
        "\uF076" => "\u25C6",   // Wingdings diamond
        "\uF0D8" => "\u25B8",   // Wingdings arrowhead
        "o" => "\u25E6",
        _ => glyph
    };

    static double SpacingOf(D.SpaceBefore? spacing) => SpacingOf((OpenXmlElement?)spacing);

    static double SpacingOf(D.SpaceAfter? spacing) => SpacingOf((OpenXmlElement?)spacing);

    static double SpacingOf(OpenXmlElement? spacing)
    {
        // Points here are in hundredths, unlike everywhere else in the format.
        if (spacing?.GetFirstChild<D.SpacingPoints>()?.Val?.Value is { } points)
            return OoxmlUnits.PointsToPixels(points / 100d);

        return 0;
    }

    static double LineSpacingOf(D.LineSpacing? spacing)
    {
        if (spacing?.GetFirstChild<D.SpacingPercent>()?.Val?.Value is { } percent)
            return Math.Max(0.5, percent / 100000d);

        if (spacing?.GetFirstChild<D.SpacingPoints>()?.Val?.Value is { } points)
            return Math.Max(0.5, OoxmlUnits.PointsToPixels(points / 100d) / 24d);

        return 1.0;
    }

    SlideShape? ReadPicture(Picture picture)
    {
        var transform = picture.ShapeProperties?.Transform2D;
        var offset = transform?.Offset;
        var extents = transform?.Extents;
        if (offset is null || extents is null)
            return null;

        var blip = picture.BlipFill?.Blip;
        if (blip?.Embed?.Value is not { } relationshipId)
            return null;

        if (this.owner.GetPartById(relationshipId) is not ImagePart imagePart)
            return null;

        byte[] data;
        try
        {
            using var stream = imagePart.GetStream();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            data = copy.ToArray();
        }
        catch (Exception ex)
        {
            this.unsupported.Report(new UnsupportedFeature("media", "Image", UnsupportedSeverity.NotRendered, ex.Message));
            return null;
        }

        return new SlideShape
        {
            X = OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
            Y = OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
            Width = OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
            Height = OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0),
            Geometry = ShapeGeometry.None,
            Image = data,
            ImageCrop = ReadCrop(picture.BlipFill?.SourceRectangle),
            ImageGeometry = DrawingReader.MapGeometry(OoxmlUnits.EnumAttribute(picture.ShapeProperties?.GetFirstChild<D.PresetGeometry>(), "prst")),
            Rotation = transform?.Rotation?.Value is { } rotation ? OoxmlUnits.AngleToDegrees(rotation) : 0,
            FlipHorizontal = transform?.HorizontalFlip?.Value ?? false,
            FlipVertical = transform?.VerticalFlip?.Value ?? false,
            Outline = this.drawing.ReadOutline(picture.ShapeProperties, picture.ShapeStyle?.LineReference),
            Shadow = this.drawing.ReadShadow(picture.ShapeProperties, picture.ShapeStyle?.EffectReference),
            Id = picture.NonVisualPictureProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
            Hyperlink = this.ReadHyperlink(picture.NonVisualPictureProperties?.NonVisualDrawingProperties?.HyperlinkOnClick),
            Media = SlideMediaXml.Read(picture, this.owner),
            Name = picture.NonVisualPictureProperties?.NonVisualDrawingProperties?.Name?.Value
        };
    }

    /// <summary>
    /// A picture's <c>a:srcRect</c> as fractions of its size, or null when it shows the whole picture.
    /// The attributes are thousandths of a percent; negative values pad rather than crop.
    /// </summary>
    static ImageCrop? ReadCrop(D.SourceRectangle? source)
    {
        if (source is null)
            return null;

        var crop = new ImageCrop(
            (source.Left?.Value ?? 0) / 100000d,
            (source.Top?.Value ?? 0) / 100000d,
            (source.Right?.Value ?? 0) / 100000d,
            (source.Bottom?.Value ?? 0) / 100000d);

        return crop.IsEmpty ? null : crop;
    }

    /// <summary>The mapping from a group's child space to the space the group itself is placed in.</summary>
    static ChildSpace ChildSpaceOf(D.TransformGroup? transform)
    {
        if (transform?.Offset is not { } offset || transform.Extents is not { } extents)
            return ChildSpace.Identity;

        // Missing child extents mean the child space is the group's own, which is identity.
        var childOffset = transform.ChildOffset;
        var childExtents = transform.ChildExtents;

        double ox = offset.X?.Value ?? 0, oy = offset.Y?.Value ?? 0;
        double cx = extents.Cx?.Value ?? 0, cy = extents.Cy?.Value ?? 0;
        double chx = childOffset?.X?.Value ?? ox, chy = childOffset?.Y?.Value ?? oy;
        double chcx = childExtents?.Cx?.Value ?? cx, chcy = childExtents?.Cy?.Value ?? cy;

        var sx = chcx == 0 ? 1 : cx / chcx;
        var sy = chcy == 0 ? 1 : cy / chcy;

        // In pixels: scale is unit-free, the offset is converted.
        return new ChildSpace(
            sx,
            OoxmlUnits.EmuToPixels((long)Math.Round(ox - chx * sx)),
            sy,
            OoxmlUnits.EmuToPixels((long)Math.Round(oy - chy * sy)));
    }

    SlideShape? ReadConnection(ConnectionShape connection)
    {
        var transform = connection.ShapeProperties?.Transform2D;
        var offset = transform?.Offset;
        var extents = transform?.Extents;
        if (offset is null || extents is null)
            return null;

        return new SlideShape
        {
            X = OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
            Y = OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
            Width = OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
            Height = OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0),
            Geometry = ShapeGeometry.Line,
            Id = connection.NonVisualConnectionShapeProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
            Rotation = transform?.Rotation?.Value is { } rotation ? OoxmlUnits.AngleToDegrees(rotation) : 0,
            // A connector PowerPoint draws takes its colour and weight from p:style's line reference.
            Outline = this.drawing.ReadOutline(connection.ShapeProperties, connection.ShapeStyle?.LineReference)
                ?? (connection.ShapeProperties?.GetFirstChild<D.Outline>()?.GetFirstChild<D.NoFill>() is not null ? null : new ShapeOutline(new ArgbColor(255, 0, 0, 0), 1)),
            FlipHorizontal = transform?.HorizontalFlip?.Value ?? false,
            FlipVertical = transform?.VerticalFlip?.Value ?? false
        };
    }

    SlideShape? ReadTable(GraphicFrame frame)
    {
        var table = frame.Graphic?.GraphicData?.GetFirstChild<D.Table>();

        var transform = frame.Transform;
        var offset = transform?.Offset;
        var extents = transform?.Extents;

        if (table is null)
        {
            var uri = frame.Graphic?.GraphicData?.Uri?.Value ?? string.Empty;

            if (uri == SlideChartXml.ChartUri && offset is not null && extents is not null &&
                SlideChartXml.PartOf(frame, this.owner) is { } chartPart &&
                SlideChartXml.Read(chartPart, this.drawing.ReadColor) is { } chart)
            {
                return new SlideShape
                {
                    X = OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
                    Y = OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
                    Width = OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
                    Height = OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0),
                    Geometry = ShapeGeometry.None,
                    Chart = chart with
                    {
                        // Series without a colour of their own take the theme's accents in turn.
                        Series = chart.Series.Select((s, i) => s.Color is null ? s with { Color = this.colors.Resolve($"accent{i % 6 + 1}") } : s).ToList()
                    },
                    Id = frame.NonVisualGraphicFrameProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
                    Name = frame.NonVisualGraphicFrameProperties?.NonVisualDrawingProperties?.Name?.Value
                };
            }

            var kind = uri.Contains("chart") ? "Chart" : uri.Contains("diagram") ? "SmartArt" : "Embedded object";

            this.unsupported.Report(new UnsupportedFeature("slide", kind, UnsupportedSeverity.NotRendered));
            return null;
        }

        if (offset is null || extents is null)
            return null;

        var style = SlideTableStyles.Resolve(table, this.colors);

        var columnWidths = table.TableGrid?.Elements<D.GridColumn>()
            .Select(x => OoxmlUnits.EmuToPixels(x.Width?.Value ?? 0))
            .ToList() ?? [];

        var rowHeights = new List<double>();
        var rows = new List<IReadOnlyList<SlideTableCell>>();

        var rowIndex = 0;
        foreach (var row in table.Elements<D.TableRow>())
        {
            rowHeights.Add(OoxmlUnits.EmuToPixels(row.Height?.Value ?? 0));
            var cells = new List<SlideTableCell>();
            var columnIndex = 0;

            foreach (var cell in row.Elements<D.TableCell>())
            {
                var merged = (cell.HorizontalMerge?.Value ?? false) || (cell.VerticalMerge?.Value ?? false);
                var text = this.ReadTextBody(cell.TextBody, null, null);
                var fill = this.drawing.ReadFill(cell.TableCellProperties).Solid;

                // The table style supplies what the cell does not say itself: the header band, the
                // banded rows and the header's white bold text.
                if (style is not null)
                {
                    fill ??= style.FillFor(rowIndex, columnIndex);
                    if (text is not null && style.IsHeader(rowIndex, columnIndex))
                        text = SlideTableStyles.Header(text, style.HeaderInk);
                }

                cells.Add(new SlideTableCell(
                    text,
                    fill,
                    (int)(cell.GridSpan?.Value ?? 1),
                    (int)(cell.RowSpan?.Value ?? 1),
                    merged));

                columnIndex++;
            }

            rows.Add(cells);
            rowIndex++;
        }

        return new SlideShape
        {
            Id = frame.NonVisualGraphicFrameProperties?.NonVisualDrawingProperties?.Id?.Value ?? 0,
            X = OoxmlUnits.EmuToPixels(offset.X?.Value ?? 0),
            Y = OoxmlUnits.EmuToPixels(offset.Y?.Value ?? 0),
            Width = OoxmlUnits.EmuToPixels(extents.Cx?.Value ?? 0),
            Height = OoxmlUnits.EmuToPixels(extents.Cy?.Value ?? 0),
            Geometry = ShapeGeometry.None,
            Table = new SlideTable(columnWidths, rowHeights, rows) { StyleId = table.TableProperties?.GetFirstChild<D.TableStyleId>()?.Text, StyleFlags = SlideTableStyles.FlagsOf(table.TableProperties) },
            Name = frame.NonVisualGraphicFrameProperties?.NonVisualDrawingProperties?.Name?.Value
        };
    }

    ShapeFill ReadBackground()
    {
        if (this.part?.Slide?.CommonSlideData?.Background is { } own)
            return this.ReadBackgroundElement(own, this.part!);

        if (this.layout?.SlideLayout?.CommonSlideData?.Background is { } fromLayout)
            return this.ReadBackgroundElement(fromLayout, this.layout);

        if (this.master?.SlideMaster?.CommonSlideData?.Background is { } fromMaster)
            return this.ReadBackgroundElement(fromMaster, this.master);

        // No background written anywhere: PowerPoint paints bg1, the theme's first light colour —
        // which is what makes a dark theme's slides dark.
        return this.colors.Resolve("bg1") is { } ground ? new ShapeFill { Solid = ground } : ShapeFill.None;
    }

    /// <summary>
    /// One <c>p:bg</c>, resolved against the part it is written in — a picture background's
    /// relationship lives on that part, not on the slide.
    /// </summary>
    internal ShapeFill ReadBackgroundElement(Background background, OpenXmlPart owner)
    {
        if (background.BackgroundProperties?.GetFirstChild<D.BlipFill>() is { } blipFill &&
            blipFill.Blip?.Embed?.Value is { } embed &&
            owner.Parts.FirstOrDefault(x => x.RelationshipId == embed).OpenXmlPart is ImagePart image)
        {
            try
            {
                using var stream = image.GetStream();
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                return new ShapeFill { Image = copy.ToArray() };
            }
            catch (Exception ex)
            {
                this.unsupported.Report(new UnsupportedFeature("media", "Background picture", UnsupportedSeverity.NotRendered, ex.Message));
                return ShapeFill.None;
            }
        }

        if (background.BackgroundProperties is { } properties)
            return this.drawing.ReadFill(properties);

        // A background can also be a reference into the theme's fill style list, which the viewer
        // approximates with the scheme colour it names rather than the full styled fill.
        if (background?.BackgroundStyleReference is { } reference)
        {
            var color = this.drawing.ReadColor(reference);
            if (color is not null)
                return new ShapeFill { Solid = color };
        }

        return ShapeFill.None;
    }

    /// <summary>
    /// The speaker notes: the notes page's body placeholder, one line per paragraph.
    /// </summary>
    /// <remarks>
    /// The body placeholder only, when there is one. Walking every paragraph on the page also picked up
    /// the slide-number and header placeholders, and dropping blank paragraphs meant notes could not
    /// round-trip through an editor that writes them back.
    /// </remarks>
    string? ReadNotes()
    {
        var tree = this.part?.NotesSlidePart?.NotesSlide?.CommonSlideData?.ShapeTree;
        if (tree is null)
            return null;

        if (SlideNotes.BodyOf(tree) is { } body)
        {
            var lines = body.Elements<D.Paragraph>().Select(x => x.InnerText).ToList();
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
                lines.RemoveAt(lines.Count - 1);

            return lines.Count == 0 ? null : string.Join(Environment.NewLine, lines);
        }

        var text = tree.Descendants<D.Paragraph>()
            .Select(x => x.InnerText)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        return text.Count == 0 ? null : string.Join(Environment.NewLine, text);
    }
}

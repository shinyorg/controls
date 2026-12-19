using Shiny.Controls.Office.Document;
using Shiny.Controls.Office.Icons;
using Shiny.Controls.Office.Spreadsheet;
using Shiny.Controls.Office.Text;
using Shiny.Maui.Controls.Ribbons;
using TextAlignment = Shiny.Controls.Office.Text.TextAlignment;

namespace Shiny.Maui.Controls.Office;

/// <summary>The ribbon: Word's tabs and groups, in Word's order.</summary>
public partial class DocumentEditorView
{
    Label? zoomLabel;

    void BuildBar()
    {
        // Clearing and re-adding tabs and quick-access items is a ribbon rebuild per change; do one.
        using var _ = this.ribbon.DeferRebuild();

        this.ribbon.Tabs.Clear();
        this.bindings.Clear();
        this.menuBindings.Clear();
        this.extraPickers.Clear();

        this.fontPicker = this.CreateFontPicker();
        this.sizePicker = this.CreateSizePicker();

        // Undo and redo apply whatever the caret is in, so they sit outside the tabs.
        this.ribbon.QuickAccessItems.Clear();
        this.ribbon.QuickAccessItems.Add(this.Button(OfficeIcon.Undo, $"{S.Undo} (Ctrl+Z)", c => c.Undo(), enabled: c => c.CanUndo));
        this.ribbon.QuickAccessItems.Add(this.Button(OfficeIcon.Redo, $"{S.Redo} (Ctrl+Y)", c => c.Redo(), enabled: c => c.CanRedo));

        this.ribbon.Tabs.Add(this.HomeTab());
        this.ribbon.Tabs.Add(this.InsertTab());
        this.ribbon.Tabs.Add(this.DesignTab());
        this.ribbon.Tabs.Add(this.LayoutTab());
        this.ribbon.Tabs.Add(this.ReferencesTab());
        this.ribbon.Tabs.Add(this.ReviewTab());
        this.ribbon.Tabs.Add(this.ViewTab());

        this.tableTab = this.TableTab();
        this.ribbon.Tabs.Add(this.tableTab);

        this.ribbon.Tabs.Add(OfficeRibbonItems.ShapesTab(g => this.Run(c => c.InsertShape(g, this.ShapeWidth, this.ShapeHeight)), S));

        this.RebuildStylesMenu();
        this.AfterBarBuilt();
        this.RefreshBar();
    }

    // ---- Home ----

    RibbonTab HomeTab()
    {
        var tab = new RibbonTab { Title = S.Home, Key = "home" };

        // Clipboard: Paste is the head of the group, as it is in Word.
        var clipboard = new RibbonGroup { Title = S.Clipboard, Priority = 110 };
        var paste = new RibbonSplitButton
        {
            Text = S.Paste,
            Tooltip = $"{S.Paste} (Ctrl+V)",
            Size = RibbonItemSize.Large,
            AutomationId = "DocToolbarPaste",
            IconTemplate = OfficeRibbonItems.IconTemplateFor(OfficeIcon.Paste),
            Command = new Command(() => _ = this.PasteAsync(false))
        };

        paste.Menu.Add(new RibbonMenuEntry { Text = S.KeepSourceFormatting, Command = new Command(() => _ = this.PasteAsync(false)) });
        paste.Menu.Add(new RibbonMenuEntry { Text = S.KeepTextOnly, Command = new Command(() => _ = this.PasteAsync(true)) });
        this.bindings.Add(new ItemBinding(paste, null, null, false));

        clipboard.Items.Add(paste);
        clipboard.Items.Add(this.AsyncButton(OfficeIcon.Cut, $"{S.Cut} (Ctrl+X)", async _ => { await this.editor.CutAsync(); this.AfterCommand(); }, enabled: c => !c.Selection.IsEmpty));
        clipboard.Items.Add(this.AsyncButton(OfficeIcon.Copy, $"{S.Copy} (Ctrl+C)", async _ => { await this.editor.CopyAsync(); this.AfterCommand(); }, enabled: c => !c.Selection.IsEmpty, viewOnly: true));
        clipboard.Items.Add(this.Toggle(WordIcons.FormatPainter, $"{S.FormatPainter} (Ctrl+Shift+C) — {S.FormatPainterDescription}", c => c.CopyFormatting(), c => c.IsFormatPainterActive));
        tab.Groups.Add(clipboard);

        // Font: the two boxes and the size steppers on top, the marks underneath — Word's own rows.
        var font = new RibbonGroup { Title = S.Font, Priority = 100 };

        var fontBoxes = new RibbonRow();
        if (this.fontPicker is not null)
            fontBoxes.Items.Add(OfficeRibbonItems.Host(this.fontPicker));

        if (this.sizePicker is not null)
            fontBoxes.Items.Add(OfficeRibbonItems.Host(this.sizePicker));

        fontBoxes.Items.Add(this.Button(WordIcons.GrowFont, $"{S.IncreaseFontSize} (Ctrl+Shift+>)", c => c.GrowFont()));
        fontBoxes.Items.Add(this.Button(WordIcons.ShrinkFont, $"{S.DecreaseFontSize} (Ctrl+Shift+<)", c => c.ShrinkFont()));
        fontBoxes.Items.Add(this.Menu(WordIcons.ChangeCase, $"{S.ChangeCase} (Shift+F3)", null,
        [
            Entry(S.CaseSentence, c => c.ChangeCase(TextCase.Sentence)),
            Entry(S.CaseLower, c => c.ChangeCase(TextCase.Lower)),
            Entry(S.CaseUpper, c => c.ChangeCase(TextCase.Upper)),
            Entry(S.CaseCapitalize, c => c.ChangeCase(TextCase.Capitalize)),
            Entry(S.CaseToggle, c => c.ChangeCase(TextCase.Toggle))
        ]));
        fontBoxes.Items.Add(this.Button(OfficeIcon.ClearFormat, $"{S.ClearAllFormatting} (Ctrl+Space)", c => c.ClearFormatting()));
        font.Items.Add(fontBoxes);

        var highlight = this.Toggle(OfficeIcon.Highlight, S.TextHighlightColor, c => { _ = this.PickHighlightAsync(); }, c => c.CaretFormat.Highlight is not null);

        font.Items.Add(OfficeRibbonItems.Row(
            this.Toggle(OfficeIcon.Bold, $"{S.Bold} (Ctrl+B)", c => c.ToggleBold(), c => c.CaretFormat.Bold),
            this.Toggle(OfficeIcon.Italic, $"{S.Italic} (Ctrl+I)", c => c.ToggleItalic(), c => c.CaretFormat.Italic),
            this.Toggle(OfficeIcon.Underline, $"{S.Underline} (Ctrl+U)", c => c.ToggleUnderline(), c => c.CaretFormat.Underline),
            this.Toggle(OfficeIcon.Strikethrough, S.Strikethrough, c => c.ToggleStrikethrough(), c => c.CaretFormat.Strike),
            this.Toggle(WordIcons.Subscript, $"{S.Subscript} (Ctrl+=)", c => c.ToggleSubscript(), c => c.CaretFormat.Subscript),
            this.Toggle(WordIcons.Superscript, $"{S.Superscript} (Ctrl+Shift+=)", c => c.ToggleSuperscript(), c => c.CaretFormat.Superscript),
            new RibbonSeparator(),
            OfficeRibbonItems.Host(this.textColor),
            highlight));
        tab.Groups.Add(font);

        // Paragraph: lists, indents and marks on top; alignment, spacing, shading and borders below.
        var paragraph = new RibbonGroup { Title = S.Paragraph, Priority = 90 };
        var shading = this.CreateColorPicker(color =>
        {
            this.editor.Controller?.SetParagraphShading(color);
            this.AfterCommand();
        });

        this.extraPickers.Add(shading);

        paragraph.Items.Add(OfficeRibbonItems.Row(
            this.Toggle(OfficeIcon.BulletList, $"{S.Bullets} (Ctrl+Shift+L)", c => c.ToggleBulletList(), c => c.CaretFormat.List == ListStyle.Bullet),
            this.Toggle(OfficeIcon.NumberedList, S.Numbering, c => c.ToggleNumberedList(), c => c.CaretFormat.List == ListStyle.Numbered),
            this.Toggle(WordIcons.MultilevelList, $"{S.MultilevelList} — {S.MultilevelListDescription}", c => c.ToggleNumberedList(), c => c.CaretFormat.List == ListStyle.Numbered && c.CaretFormat.ListLevel > 0),
            this.Button(OfficeIcon.Outdent, $"{S.DecreaseIndent} (Ctrl+Shift+M)", c => c.ChangeIndent(-1), enabled: c => c.CaretFormat.IndentLeft > 0 || c.CaretFormat.ListLevel > 0),
            this.Button(OfficeIcon.Indent, $"{S.IncreaseIndent} (Ctrl+M)", c => c.ChangeIndent(1)),
            this.Toggle(WordIcons.ShowMarks, $"{S.ShowHideMarks} (Ctrl+Shift+8)", c => c.ShowFormattingMarks = !c.ShowFormattingMarks, c => c.ShowFormattingMarks, viewOnly: true)));

        paragraph.Items.Add(OfficeRibbonItems.Row(
            this.Toggle(OfficeIcon.AlignLeft, $"{S.AlignLeft} (Ctrl+L)", c => c.SetAlignment(TextAlignment.Left), c => c.CaretFormat.Alignment == TextAlignment.Left),
            this.Toggle(OfficeIcon.AlignCenter, $"{S.Center} (Ctrl+E)", c => c.SetAlignment(TextAlignment.Center), c => c.CaretFormat.Alignment == TextAlignment.Center),
            this.Toggle(OfficeIcon.AlignRight, $"{S.AlignRight} (Ctrl+R)", c => c.SetAlignment(TextAlignment.Right), c => c.CaretFormat.Alignment == TextAlignment.Right),
            this.Toggle(OfficeIcon.AlignJustify, $"{S.Justify} (Ctrl+J)", c => c.SetAlignment(TextAlignment.Justify), c => c.CaretFormat.Alignment == TextAlignment.Justify),
            this.LineSpacingMenu(),
            OfficeRibbonItems.Host(shading),
            this.Menu(WordIcons.Borders, S.Borders, null,
            [
                Entry(S.BottomBorder, c => c.SetParagraphBorders(ParagraphBorderPreset.Bottom), c => c.CaretFormat.Borders is { Bottom: true, Top: false }),
                Entry(S.TopBorder, c => c.SetParagraphBorders(ParagraphBorderPreset.Top), c => c.CaretFormat.Borders is { Top: true, Bottom: false }),
                Entry(S.OutsideBorders, c => c.SetParagraphBorders(ParagraphBorderPreset.Outside), c => c.CaretFormat.Borders is { Top: true, Bottom: true, Left: true }),
                Entry(S.NoBorder, c => c.SetParagraphBorders(ParagraphBorderPreset.None), c => c.CaretFormat.Borders is null),
                Separator,
                Entry(S.HorizontalLine, c => c.InsertHorizontalLine())
            ])));
        tab.Groups.Add(paragraph);

        // Styles: the gallery proper is the shell's; this is the dropdown every Word user knows.
        var styles = new RibbonGroup { Title = S.Styles, Priority = 80 };
        this.stylesMenu = new RibbonMenuButton
        {
            Text = S.StyleNormal,
            Tooltip = S.Styles,
            Size = RibbonItemSize.Large,
            AutomationId = "DocToolbarStyles",
            IconTemplate = OfficeRibbonItems.IconTemplateFor(WordIcons.Styles)
        };

        this.bindings.Add(new ItemBinding(this.stylesMenu, null, null, false));
        styles.Items.Add(this.stylesMenu);

        // Word's own "AaBbCcDd" gallery. The shell layout shows it; the shell-less one keeps the dropdown.
        this.bindings.Add(new ItemBinding(this.styleGallery, null, null, false));
        styles.Items.Add(this.styleGallery);
        tab.Groups.Add(styles);

        // Editing: find, replace, select all.
        var editing = new RibbonGroup { Title = S.Editing, Priority = 60 };
        editing.Items.Add(OfficeRibbonItems.HostLarge(this.findBar));
        editing.Items.Add(this.Button(WordIcons.Replace, $"{S.Replace} (Ctrl+H)", _ => this.ShowReplacePanel(), text: S.Replace));
        editing.Items.Add(this.Button(WordIcons.SelectAll, $"{S.SelectAll} (Ctrl+A)", c => c.SelectAll(), text: S.Select, viewOnly: true));
        tab.Groups.Add(editing);

        return tab;
    }

    RibbonMenuButton LineSpacingMenu()
    {
        var entries = DocumentEditorController.LineSpacingPresets
            .Select(x => Entry(x.ToString("0.0#", System.Globalization.CultureInfo.CurrentCulture), c => c.SetLineSpacing(x), c => Math.Abs(c.CaretFormat.LineSpacing - x) < 0.01))
            .ToList();

        entries.Add(Separator);
        entries.Add(Entry(S.AddRemoveSpaceBefore, c => c.ToggleSpaceBefore()));
        entries.Add(Entry(S.AddRemoveSpaceAfter, c => c.ToggleSpaceAfter()));

        return this.Menu(WordIcons.LineSpacing, S.LineAndParagraphSpacing, null, entries);
    }

    /// <summary>
    /// Refills the Styles dropdown from the document — built-in styles first, then its own.
    /// </summary>
    /// <remarks>
    /// Rebuilt when a document is attached and after a style is applied: applying a built-in the
    /// document lacked adds its definition, which can bring others (its basedOn chain) with it.
    /// </remarks>
    void RebuildStylesMenu()
    {
        if (this.stylesMenu is null)
            return;

        this.stylesMenu.Menu.Clear();
        this.menuBindings.RemoveAll(x => x.Entry.BindingContext is "style");

        if (this.editor.Controller is not { } controller)
            return;

        foreach (var style in controller.AvailableStyles)
        {
            var id = style.Id;
            var entry = new RibbonMenuEntry
            {
                Text = S.StyleNameFor(style.Id) ?? style.Name,
                BindingContext = "style",
                Command = new Command(() =>
                {
                    this.editor.Controller?.ApplyStyle(id);
                    this.AfterCommand();
                })
            };

            this.stylesMenu.Menu.Add(entry);
            this.menuBindings.Add(new MenuBinding(entry, c => c.CurrentStyleId == id));
        }
    }

    string StyleDisplayName(string styleId)
        => S.StyleNameFor(styleId) ?? this.editor.Controller?.AvailableStyles.FirstOrDefault(x => x.Id == styleId)?.Name ?? styleId;

    DocumentEditorStrings S => this.Strings;

    static string Fmt(string format, params object?[] args) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);

    string PositionName(PageNumberPosition position) => position switch
    {
        PageNumberPosition.Left => S.Left,
        PageNumberPosition.Right => S.Right,
        _ => S.Center
    };

    // ---- Insert ----

    RibbonTab InsertTab()
    {
        var tab = new RibbonTab { Title = S.Insert, Key = "insert" };

        var pages = new RibbonGroup { Title = S.Pages, Priority = 100 };
        pages.Items.Add(this.Button(WordIcons.BlankPage, S.BlankPage, c => c.InsertBlankPage(), text: S.BlankPage));
        pages.Items.Add(this.Button(OfficeIcon.PageBreak, $"{S.PageBreak} (Ctrl+Enter)", c => c.InsertPageBreak(), text: S.PageBreak));
        pages.Items.Add(this.Menu(WordIcons.SectionBreak, S.SectionBreak, S.SectionBreak,
        [
            Entry(S.NextPage, c => c.InsertSectionBreak(SectionBreakType.NextPage)),
            Entry(S.Continuous, c => c.InsertSectionBreak(SectionBreakType.Continuous))
        ], enabled: c => !c.IsInTable));
        tab.Groups.Add(pages);

        var tables = new RibbonGroup { Title = S.Tables, Priority = 95 };
        tables.Items.Add(this.AsyncButton(OfficeIcon.Table, S.Table, _ => this.InsertTableAsync(), text: S.Table, large: true));
        tab.Groups.Add(tables);

        var illustrations = new RibbonGroup { Title = S.Illustrations, Priority = 90 };
        illustrations.Items.Add(this.AsyncButton(OfficeIcon.Picture, S.Picture, _ => this.InsertPictureAsync(), text: S.Picture, large: true));
        tab.Groups.Add(illustrations);

        var links = new RibbonGroup { Title = S.Links, Priority = 85 };
        links.Items.Add(this.AsyncButton(WordIcons.Hyperlink, $"{S.Link} (Ctrl+K)", c => this.EditHyperlinkAsync(c), text: S.Link));
        links.Items.Add(this.AsyncButton(WordIcons.Bookmark, S.Bookmark, c => this.BookmarkAsync(c), text: S.Bookmark));
        links.Items.Add(this.Button(WordIcons.RemoveLink, S.RemoveLink, c => c.RemoveHyperlink(), text: S.RemoveLink, enabled: c => c.CurrentHyperlink is not null));
        links.Items.Add(this.Button(OfficeIcon.Next, S.OpenLink, _ => this.editor.OpenLinkAtCaret(), text: S.OpenLink, enabled: c => c.CurrentHyperlink is not null, viewOnly: true));
        tab.Groups.Add(links);

        var comments = new RibbonGroup { Title = S.Comments, Priority = 80 };
        comments.Items.Add(this.AsyncButton(WordIcons.Comment, $"{S.NewComment} (Ctrl+Alt+M)", c => this.NewCommentAsync(c), text: S.Comment, large: true));
        tab.Groups.Add(comments);

        var chrome = new RibbonGroup { Title = S.HeaderAndFooter, Priority = 75 };
        chrome.Items.Add(this.AsyncButton(OfficeIcon.Header, S.Header, _ => this.EditChromeAsync(header: true), text: S.Header));
        chrome.Items.Add(this.AsyncButton(OfficeIcon.Footer, S.Footer, _ => this.EditChromeAsync(header: false), text: S.Footer));

        var numbers = new List<(string, Action<DocumentEditorController>, Func<DocumentEditorController, bool>?)>();
        foreach (var placement in new[] { PageNumberPlacement.Header, PageNumberPlacement.Footer })
        {
            foreach (var position in new[] { PageNumberPosition.Left, PageNumberPosition.Center, PageNumberPosition.Right })
            {
                var where = placement;
                var side = position;
                numbers.Add(Entry(Fmt(S.PageNumberPlacement, where == PageNumberPlacement.Header ? S.TopOfPage : S.BottomOfPage, this.PositionName(side)), c => c.InsertPageNumber(where, side)));
            }
        }

        numbers.Add(Separator);
        numbers.Add(Entry(S.CurrentPosition, c => c.InsertPageNumberField()));
        chrome.Items.Add(this.Menu(OfficeIcon.PageNumber, S.PageNumberMenu, S.PageNumberMenu, numbers));
        tab.Groups.Add(chrome);

        var text = new RibbonGroup { Title = S.TextGroup, Priority = 70 };
        text.Items.Add(this.AsyncButton(WordIcons.DateTime, S.DateAndTime, c => this.InsertDateTimeAsync(c), text: S.DateAndTime));
        tab.Groups.Add(text);

        var symbols = new RibbonGroup { Title = S.Symbols, Priority = 65 };
        symbols.Items.Add(this.Button(WordIcons.Symbol, S.Symbol, _ => this.ShowSymbolPanel(), text: S.Symbol));
        symbols.Items.Add(this.Button(WordIcons.HorizontalLine, S.HorizontalLine, c => c.InsertHorizontalLine(), text: S.Line));
        tab.Groups.Add(symbols);

        return tab;
    }

    // ---- Design ----

    RibbonTab DesignTab()
    {
        var tab = new RibbonTab { Title = S.Design, Key = "design" };
        var background = new RibbonGroup { Title = S.PageBackground, Priority = 100 };

        background.Items.Add(this.Menu(OfficeIcon.Watermark, S.Watermark, S.Watermark,
        [
            Entry(S.WatermarkConfidential, c => c.SetWatermarkText(S.WatermarkConfidential), c => c.WatermarkText == S.WatermarkConfidential),
            Entry(S.WatermarkDraft, c => c.SetWatermarkText(S.WatermarkDraft), c => c.WatermarkText == S.WatermarkDraft),
            Entry(S.WatermarkDoNotCopy, c => c.SetWatermarkText(S.WatermarkDoNotCopy), c => c.WatermarkText == S.WatermarkDoNotCopy),
            Entry(S.WatermarkAsap, c => c.SetWatermarkText(S.WatermarkAsap), c => c.WatermarkText == S.WatermarkAsap),
            Entry(S.CustomWatermarkEllipsis, c => _ = this.CustomWatermarkAsync(c)),
            Entry(S.PictureWatermarkEllipsis, c => { _ = this.PickWatermarkAsync(); }),
            Separator,
            Entry(S.RemoveWatermarkMenu, c =>
            {
                c.SetWatermarkText(null);
                this.Watermark = null;
            })
        ], large: true));

        var pageColor = this.CreateColorPicker(color =>
        {
            this.editor.Controller?.SetPageColor(color);
            this.AfterCommand();
        });

        this.extraPickers.Add(pageColor);
        background.Items.Add(OfficeRibbonItems.Row(
            OfficeRibbonItems.Host(pageColor),
            this.Button(WordIcons.PageColor, S.NoPageColor, c => c.SetPageColor(null), enabled: c => c.PageColor is not null)));

        tab.Groups.Add(background);
        return tab;
    }

    // ---- Layout ----

    RibbonTab LayoutTab()
    {
        var tab = new RibbonTab { Title = S.Layout, Key = "layout" };

        var setup = new RibbonGroup { Title = S.PageSetup, Priority = 100 };

        setup.Items.Add(this.Menu(OfficeIcon.PageMargins, S.Margins, S.Margins,
            PageMarginPresets.For(S).Select(preset => Entry(
                Fmt(S.PresetWithDescription, preset.Name, preset.Description),
                c => c.SetPageMargins(preset.Margins),
                c => SameMargins(c.PageMargins, preset.Margins))), large: true));

        setup.Items.Add(this.Menu(OfficeIcon.Landscape, S.Orientation, S.Orientation,
        [
            Entry(S.Portrait, c => c.SetPageOrientation(PageOrientation.Portrait), c => c.PageOrientation == PageOrientation.Portrait),
            Entry(S.Landscape, c => c.SetPageOrientation(PageOrientation.Landscape), c => c.PageOrientation == PageOrientation.Landscape)
        ]));

        setup.Items.Add(this.Menu(WordIcons.PageSize, S.Size, S.Size,
            PaperSize.Presets.Select(size => Entry(Fmt(S.PresetWithDescription, size.Name, size.Description), c => c.SetPaperSize(size), c => c.PaperSize == size))));

        setup.Items.Add(this.Menu(WordIcons.Columns, S.Columns, S.Columns,
        [
            Entry(S.ColumnsOne, c => c.SetColumns(1), c => c.ColumnCount == 1),
            Entry(S.ColumnsTwo, c => c.SetColumns(2), c => c.ColumnCount == 2),
            Entry(S.ColumnsThree, c => c.SetColumns(3), c => c.ColumnCount == 3)
        ]));

        setup.Items.Add(this.Menu(OfficeIcon.PageBreak, S.Breaks, S.Breaks,
        [
            Entry(S.Page, c => c.InsertPageBreak()),
            Separator,
            Entry(Fmt(S.SectionBreakKind, S.SectionBreak, S.NextPage), c => c.InsertSectionBreak(SectionBreakType.NextPage)),
            Entry(Fmt(S.SectionBreakKind, S.SectionBreak, S.Continuous), c => c.InsertSectionBreak(SectionBreakType.Continuous))
        ]));

        tab.Groups.Add(setup);

        var paragraph = new RibbonGroup { Title = S.Paragraph, Priority = 90 };
        paragraph.Items.Add(OfficeRibbonItems.Row(
            this.Button(OfficeIcon.Outdent, S.DecreaseIndent, c => c.ChangeIndent(-1), text: S.IndentLess),
            this.Button(OfficeIcon.Indent, S.IncreaseIndent, c => c.ChangeIndent(1), text: S.IndentMore),
            this.Menu(OfficeIcon.Indent, S.SpecialIndent, S.Special,
            [
                Entry(S.IndentNone, c => c.SetIndents(null, null, 0), c => Math.Abs(c.CaretFormat.IndentFirstLine) < 0.5),
                Entry(S.FirstLineIndent, c => c.SetIndents(null, null, DocumentEditorController.IndentStep), c => c.CaretFormat.IndentFirstLine > 0.5),
                Entry(S.HangingIndent, c => c.SetIndents(null, null, -DocumentEditorController.IndentStep), c => c.CaretFormat.IndentFirstLine < -0.5)
            ])));

        paragraph.Items.Add(OfficeRibbonItems.Row(
            this.Menu(WordIcons.LineSpacing, S.SpacingBefore, S.Before,
                new double[] { 0, 6, 12, 18, 24 }.Select(x => Entry(Fmt(S.Points, x), c => c.SetParagraphSpacing(x, null), c => Math.Abs(c.CaretFormat.SpaceBefore - x) < 0.5))),
            this.Menu(WordIcons.LineSpacing, S.SpacingAfter, S.After,
                new double[] { 0, 6, 8, 12, 18, 24 }.Select(x => Entry(Fmt(S.Points, x), c => c.SetParagraphSpacing(null, x), c => Math.Abs(c.CaretFormat.SpaceAfter - x) < 0.5)))));

        tab.Groups.Add(paragraph);
        return tab;
    }

    static bool SameMargins(PageMargins a, PageMargins b)
        => Math.Abs(a.Left - b.Left) < 1 && Math.Abs(a.Right - b.Right) < 1 && Math.Abs(a.Top - b.Top) < 1 && Math.Abs(a.Bottom - b.Bottom) < 1;

    // ---- References ----

    RibbonTab ReferencesTab()
    {
        var tab = new RibbonTab { Title = S.References, Key = "references" };

        var toc = new RibbonGroup { Title = S.TableOfContents, Priority = 100 };
        toc.Items.Add(this.Button(WordIcons.TableOfContents, S.TableOfContentsDescription, c => c.InsertTableOfContents(), text: S.TableOfContents, large: true));
        toc.Items.Add(this.Button(WordIcons.UpdateTable, S.UpdateTable, c => c.UpdateTableOfContents(), text: S.UpdateTable, enabled: c => c.HasTableOfContents));
        tab.Groups.Add(toc);

        var notes = new RibbonGroup { Title = S.Footnotes, Priority = 90 };
        notes.Items.Add(this.AsyncButton(WordIcons.Footnote, S.InsertFootnote, c => this.InsertFootnoteAsync(c), text: S.InsertFootnote, large: true));
        notes.Items.Add(this.Button(OfficeIcon.Next, S.NextFootnote, c => c.NextFootnote(), text: S.NextFootnote, enabled: c => c.Footnotes.Count > 0, viewOnly: true));
        tab.Groups.Add(notes);

        return tab;
    }

    // ---- Review ----

    RibbonTab ReviewTab()
    {
        var tab = new RibbonTab { Title = S.Review, Key = "review" };

        var proofing = new RibbonGroup { Title = S.Proofing, Priority = 100 };
        proofing.Items.Add(this.Toggle(OfficeIcon.SpellCheck, S.CheckSpelling, c => c.IsSpellCheckEnabled = !c.IsSpellCheckEnabled, c => c.IsSpellCheckEnabled, text: S.Spelling, large: true));
        proofing.Items.Add(this.Button(OfficeIcon.Previous, S.PreviousMisspelling, _ => this.GoToSpellingError(backwards: true), enabled: c => c.IsSpellCheckEnabled));
        proofing.Items.Add(this.Button(OfficeIcon.Next, S.NextMisspelling, _ => this.GoToSpellingError(backwards: false), enabled: c => c.IsSpellCheckEnabled));
        proofing.Items.Add(this.AsyncButton(WordIcons.WordCount, $"{S.WordCountCommand} (Ctrl+Shift+G)", c => this.ShowWordCountAsync(c), text: S.WordCountCommand, viewOnly: true));
        tab.Groups.Add(proofing);

        var comments = new RibbonGroup { Title = S.Comments, Priority = 90 };
        comments.Items.Add(this.AsyncButton(WordIcons.Comment, $"{S.NewComment} (Ctrl+Alt+M)", c => this.NewCommentAsync(c), text: S.NewComment, large: true));
        comments.Items.Add(this.Menu(WordIcons.DeleteComment, S.Delete, S.Delete,
        [
            Entry(S.Delete, c => c.DeleteComment()),
            Entry(S.DeleteAllComments, c => c.DeleteAllComments())
        ], enabled: c => c.Comments.Count > 0));
        comments.Items.Add(this.Button(OfficeIcon.Previous, S.PreviousComment, c => c.PreviousComment(), text: S.Previous, enabled: c => c.Comments.Count > 0, viewOnly: true));
        comments.Items.Add(this.Button(OfficeIcon.Next, S.NextComment, c => c.NextComment(), text: S.Next, enabled: c => c.Comments.Count > 0, viewOnly: true));
        comments.Items.Add(this.Toggle(WordIcons.Comment, S.ShowComments, c => c.ShowComments = !c.ShowComments, c => c.ShowComments, text: S.Show, viewOnly: true));
        tab.Groups.Add(comments);

        var tracking = new RibbonGroup { Title = S.Tracking, Priority = 80 };
        tracking.Items.Add(this.Toggle(WordIcons.TrackChanges, $"{S.TrackChanges} (Ctrl+Shift+E)", c => c.IsTrackingChanges = !c.IsTrackingChanges, c => c.IsTrackingChanges, text: S.TrackChanges, large: true));
        tab.Groups.Add(tracking);

        var changes = new RibbonGroup { Title = S.Changes, Priority = 70 };
        changes.Items.Add(this.Menu(WordIcons.Accept, S.Accept, S.Accept,
        [
            Entry(S.AcceptAndMoveToNext, c => c.AcceptChange()),
            Entry(S.AcceptAllChanges, c => c.AcceptAllChanges())
        ], large: true, enabled: c => c.Revisions.Count > 0));
        changes.Items.Add(this.Menu(WordIcons.Reject, S.Reject, S.Reject,
        [
            Entry(S.RejectAndMoveToNext, c => c.RejectChange()),
            Entry(S.RejectAllChanges, c => c.RejectAllChanges())
        ], large: true, enabled: c => c.Revisions.Count > 0));
        changes.Items.Add(this.Button(OfficeIcon.Previous, S.PreviousChange, c => c.PreviousChange(), text: S.Previous, enabled: c => c.Revisions.Count > 0, viewOnly: true));
        changes.Items.Add(this.Button(OfficeIcon.Next, S.NextChange, c => c.NextChange(), text: S.Next, enabled: c => c.Revisions.Count > 0, viewOnly: true));
        tab.Groups.Add(changes);

        return tab;
    }

    // ---- View ----

    RibbonTab ViewTab()
    {
        var tab = new RibbonTab { Title = S.View, Key = "view" };

        var views = new RibbonGroup { Title = S.Views, Priority = 100 };
        views.Items.Add(this.Toggle(WordIcons.ReadMode, S.ReadMode, _ => this.ReadMode = !this.ReadMode, _ => this.ReadMode, text: S.ReadMode, large: true, viewOnly: true));
        views.Items.Add(this.Toggle(OfficeIcon.PrintLayout, S.PrintLayout, _ => this.editor.PageLayout = DocumentPageLayout.Print, _ => this.editor.PageLayout == DocumentPageLayout.Print, text: S.PrintLayout, large: true, viewOnly: true));
        views.Items.Add(this.Toggle(OfficeIcon.FitWidth, $"{S.WebLayout} — {S.WebLayoutDescription}", _ => this.editor.PageLayout = DocumentPageLayout.Reflow, _ => this.editor.PageLayout == DocumentPageLayout.Reflow, text: S.WebLayout, large: true, viewOnly: true));
        tab.Groups.Add(views);

        var show = new RibbonGroup { Title = S.Show, Priority = 90 };
        show.Items.Add(this.Toggle(WordIcons.NavigationPane, S.NavigationPane, _ => this.ShowNavigationPane = !this.ShowNavigationPane, _ => this.ShowNavigationPane, text: S.NavigationPane, viewOnly: true));
        show.Items.Add(this.Toggle(WordIcons.ShowMarks, S.FormattingMarks, c => c.ShowFormattingMarks = !c.ShowFormattingMarks, c => c.ShowFormattingMarks, text: S.FormattingMarks, viewOnly: true));
        tab.Groups.Add(show);

        // Minus, readout, plus - on one row, in that order.
        var zoom = new RibbonGroup { Title = S.Zoom, Priority = 80 };
        this.zoomLabel = new Label
        {
            FontSize = 13,
            MinimumWidthRequest = 42,
            HorizontalTextAlignment = Microsoft.Maui.TextAlignment.Center,
            VerticalTextAlignment = Microsoft.Maui.TextAlignment.Center
        };

        this.zoomLabel.SetDynamicResource(Label.TextColorProperty, Shiny.Maui.Controls.Themes.ShinyThemeKeys.Color.OnSurfaceVariant);

        zoom.Items.Add(OfficeRibbonItems.Row(
            this.Button(OfficeIcon.ZoomOut, S.ZoomOut, _ => this.StepZoom(-1), enabled: _ => this.editor.Zoom > ZoomStops[0] + 0.001, viewOnly: true),
            OfficeRibbonItems.Host(this.zoomLabel),
            this.Button(OfficeIcon.ZoomIn, S.ZoomIn, _ => this.StepZoom(1), enabled: _ => this.editor.Zoom < ZoomStops[^1] - 0.001, viewOnly: true)));

        zoom.Items.Add(OfficeRibbonItems.Row(
            this.Button(OfficeIcon.ZoomIn, "100%", _ => this.SetZoom(1.0), text: "100%", viewOnly: true),
            this.Button(OfficeIcon.FitWidth, S.FitPageToWindow, _ => this.FitToWidth(), text: S.FitPageWidth, viewOnly: true)));

        tab.Groups.Add(zoom);
        return tab;
    }

    // ---- Table (contextual) ----

    RibbonTab TableTab()
    {
        var tab = new RibbonTab { Title = S.Table, Key = "table", ContextTitle = S.TableTools, IsVisible = false };

        var rows = new RibbonGroup { Title = S.RowsAndColumns, Priority = 100 };
        rows.Items.Add(OfficeRibbonItems.Row(
            this.Button(OfficeIcon.InsertRow, S.InsertAbove, c => c.InsertTableRowAbove(), text: S.Above),
            this.Button(OfficeIcon.InsertRow, S.InsertBelow, c => c.InsertTableRowBelow(), text: S.Below)));
        rows.Items.Add(OfficeRibbonItems.Row(
            this.Button(OfficeIcon.InsertColumn, S.InsertLeft, c => c.InsertTableColumnLeft(), text: S.Left),
            this.Button(OfficeIcon.InsertColumn, S.InsertRight, c => c.InsertTableColumnRight(), text: S.Right)));
        rows.Items.Add(this.Menu(WordIcons.DeleteTable, S.Delete, S.Delete,
        [
            Entry(S.DeleteRows, c => c.DeleteTableRow()),
            Entry(S.DeleteColumns, c => c.DeleteTableColumn()),
            Entry(S.DeleteTable, c => c.DeleteTable())
        ], large: true));
        tab.Groups.Add(rows);

        var merge = new RibbonGroup { Title = S.Merge, Priority = 90 };
        merge.Items.Add(this.Button(WordIcons.MergeCells, $"{S.MergeCells} — {S.MergeCellsDescription}", c => c.MergeTableCells(), text: S.MergeCells, enabled: c => c.CanMergeTableCells));
        merge.Items.Add(this.Button(WordIcons.SplitCells, S.SplitCells, c => c.SplitTableCell(), text: S.SplitCells));
        tab.Groups.Add(merge);

        return tab;
    }

    // ---- zoom ----

    /// <summary>The zoom stops the buttons step through.</summary>
    static readonly double[] ZoomStops = [0.5, 0.75, 1.0, 1.25, 1.5, 2.0, 3.0];

    void StepZoom(int direction)
    {
        var current = this.editor.Zoom;

        var next = direction > 0
            ? ZoomStops.FirstOrDefault(z => z > current + 0.001, ZoomStops[^1])
            : ZoomStops.LastOrDefault(z => z < current - 0.001, ZoomStops[0]);

        this.SetZoom(next);
    }

    void SetZoom(double value)
    {
        this.Zoom = value;
        this.editor.Zoom = value;
        this.RefreshBar();
    }

    /// <summary>Sets the zoom so the page exactly spans the window. Only in print layout.</summary>
    void FitToWidth()
    {
        if (this.editor.Controller is not { IsPaginated: true } controller)
            return;

        var available = this.editor.Width;
        var page = controller.PageWidth;

        if (available <= 0 || page <= 0)
            return;

        this.SetZoom(available / page);
    }
}

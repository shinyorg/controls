using CommunityToolkit.Mvvm.ComponentModel;

namespace Sample;

/// <summary>One demo page: the Shell route, what it is called, its glyph and a one-line description.</summary>
public record CatalogItem(string Route, string Label, string Icon, string Blurb);

/// <summary>A group of demo pages, rendered as one block on the home page.</summary>
/// <remarks>
/// <paramref name="Accent"/> stays a hex string to match the Blazor catalogue, and is parsed once into
/// <see cref="AccentColor"/> — a binding won't run a type converter, so XAML needs the real thing.
/// </remarks>
public record CatalogSection(string Title, string Accent, CatalogItem[] Items)
{
    public Color AccentColor { get; } = Color.FromArgb(Accent);
}

/// <summary>One search hit, flattened so a DataTemplate can bind it without walking back to its section.</summary>
/// <remarks>
/// The accent is a real <see cref="Color"/> rather than the section's hex string, because a binding
/// does not run a type converter — the same reason <see cref="CatalogSection.AccentColor"/> exists.
/// </remarks>
public record CatalogHit(string Route, string Label, string Icon, string Blurb, Color AccentColor, string Section);

/// <summary>
/// The home page's result card for one demo, built once and then only shown, hidden and reordered.
/// </summary>
/// <remarks>
/// Rebuilding the result cards on every keystroke is what made search crawl on a phone: a single
/// letter matches nearly everything, so each key threw away and recreated ~100 native cards.
/// </remarks>
public partial class CatalogSearchCard(CatalogHit hit) : ObservableObject
{
    public CatalogHit Hit { get; } = hit;

    [ObservableProperty]
    public partial bool IsMatch { get; set; }

    /// <summary>The card's place in the ranked results, applied through <c>FlexLayout.Order</c>.</summary>
    [ObservableProperty]
    public partial int Order { get; set; }
}

/// <summary>
/// What the gallery contains, mirroring <c>Sample.Blazor.Catalog</c> so both samples present the same
/// catalogue in the same shape. The flyout in <c>AppShell.xaml</c> stays the navigation source of truth —
/// this drives the home page's browse grid, so the routes here must match the flyout's.
/// </summary>
public static class Catalog
{
    public static readonly CatalogSection[] Sections =
    [
        new("Layout & Collections", "#60A5FA",
        [
            new("expander", "Expander", "▾", "Animated disclosure panels and accordion lists"),
            new("flexlayout", "Flex Layout", "▥", "CSS flexbox wrapping, alignment and grow/shrink"),
            new("yogalayout", "Yoga Layout", "▥", "Full flexbox engine powered by Yoga"),
            new("carouselgallery", "Carousel Gallery", "◀", "Swipeable image gallery with indicators"),
            new("coverflow", "Cover Flow", "◫", "3D album-art carousel with tilted, stacked side items"),
            new("staggeredgrid", "Staggered Grid", "▦", "Pinterest-style masonry of variable-height items"),
            new("virtualizedgrid", "Virtualized Grid", "▣", "Windowed grid that stays smooth over huge lists"),
            new("parallaxcollectionview", "Parallax Collection", "▰", "Collection with a hero that scrolls at half speed"),
            new("treeview", "Tree View", "⎇", "Lazy-loaded hierarchy with drag-reorder"),
            new("datagrid", "Data Grid", "▩", "Sortable, templated columns over tabular data"),
            new("treedatagrid", "Tree Data Grid", "⊞", "A DataGrid whose rows expand into children"),
            new("datagridgrouping", "Grid Grouping", "▤", "Grouped rows with per-group and grand totals"),
            new("datagridformatting", "Grid Formatting", "◨", "Column presets, alignment and cell styling"),
            new("gantt", "Gantt", "▭", "Project timeline with dependencies, rollups and a critical path"),
            new("kanban", "Kanban", "◰", "Drag cards between columns with WIP limits and swimlanes"),
            new("diagram", "Diagram", "◇", "Hierarchies, decision trees and flowcharts on an editable surface"),
            new("floorplan", "Floor Plan", "⊞", "Rooms, walls and furniture on a pan/zoom drawing surface"),
            new("seatingchart", "Seating Chart", "⌗", "The same plan in view mode — tap a desk to see who sits there"),
            new("timeline", "Timeline", "⋮", "Vertical rail of markers with content beside each one"),
            new("docking", "Docking", "▨", "Visual-Studio-style tear-off tool windows"),
            new("resizable", "Resizable", "⇹", "Panels with draggable handles, nested and collapsible"),
            new("ribbon", "Ribbon", "☷", "Office-style tabbed command bar for desktop windows")
        ]),

        new("Table View", "#818CF8",
        [
            new("basic", "Basic", "☰", "Settings-style sectioned lists"),
            new("dynamic", "Dynamic", "☷", "Sections built and mutated at runtime"),
            new("dragsort", "Drag & Sort", "⇅", "Reorder rows by dragging"),
            new("picker", "Picker", "◎", "The picker cell types"),
            new("styling", "Styling", "◧", "Theming rows, sections and separators")
        ]),

        new("Office Documents", "#34D399",
        [
            new("spreadsheet", "Spreadsheet", "▩", "Open, edit and recalculate .xlsx workbooks"),
            new("documentviewer", "Document Viewer", "▤", "Read .docx with reflowed layout and an outline"),
            new("documenteditor", "Document Editor", "✎", "Edit .docx — bare surface or with the toolbar"),
            new("slideviewer", "Slide Viewer", "◳", "Read .pptx as fitted slides or a thumbnail grid"),
            new("slideeditor", "Slide Editor", "✦", "Edit .pptx — move shapes, edit their text"),
            new("notebook", "Notebook", "✒", "Free-form OneNote-style canvas — write, draw and arrange anywhere")
        ]),

        new("Panels & Overlays", "#22D3EE",
        [
            new("flyout", "Flyout", "◧", "Side panel that collapses to a rail and pushes or floats"),
            new("flyoutdrawer", "Flyout Drawer", "◨", "A drawer installed over every page from one declaration"),
            new("foldables", "Foldables", "◫", "Fold-aware panes, dialogs and panels on Pixel Fold and iPhone Duo, with a simulated fold"),
            new("tabbedpage", "Tabbed Page", "▤", "Tabs with motion icons, badges, transitions and a centre button"),
            new("sheet", "Floating Panel", "▣", "Bottom sheet with detents"),
            new("minimizedsheetstandalone", "Header Peek", "▤", "Collapsed sheet that peeks its header"),
            new("minimizedsheet", "Bottom Tabs", "▁", "A peeking panel over bottom tabs"),
            new("topsheet", "Top Panel", "▔", "A panel that drops from the top"),
            new("dualpanel", "Dual Panels", "◫", "Top and bottom panels together"),
            new("overlay", "Overlay", "▦", "Loading and blocking overlays over any content"),
            new("frostedglass", "Frosted Glass", "◇", "Native blur / glass effect behind content")
        ]),

        new("Input", "#34D399",
        [
            new("rangepickers", "Range Pickers", "📅", "Date, time and date/time range pickers with presets"),
            new("textentry", "Text Entry", "✏", "Floating-label entry with validation states"),
            new("autocomplete", "AutoComplete", "≣", "Type-ahead suggestions from any source"),
            new("colorpicker", "Color Picker", "◉", "Wheel, sliders and swatches"),
            new("countryaddress", "Country & Address", "⚑", "Country picker and structured address entry"),
            new("durationpicker", "Duration Picker", "◷", "Hours and minutes on a floating panel"),
            new("fontpicker", "Font Picker", "𝔸", "Family and size pickers, inline or popup"),
            new("slider", "Slider", "━", "Single-value slider with ticks and labels"),
            new("rangeslider", "Range Slider", "≡", "Two-thumb range selection"),
            new("tagentry", "Tag Entry", "🏷", "Free-text tags as removable chips in one box"),
            new("chipgroup", "Chip Group", "◍", "Bound chips with single or multiple selection"),
            new("securitypin", "Security Pin", "✱", "PIN entry with masking and shake-on-error"),
            new("passwordstrength", "Password Strength", "▓", "Password field with a live strength meter and rule checklist"),
            new("signaturepad", "Signature Pad", "✍", "Draw, clear and export a signature"),
            new("signatureview", "Signature View", "✒", "An inline signature surface for forms, cards and rows"),
            new("onscreenkeyboard", "On-Screen Keyboard", "⌨", "Desktop virtual keyboard for kiosks"),
            new("keyboardshortcuts", "Keyboard Shortcuts", "⌘", "Page, view and modal shortcuts, chords and push-to-talk"),
            new("gamepad", "Gamepad", "✚", "On-screen NES, SNES and Xbox/PlayStation controller that is a real Shiny.Gamepad IGamepad")
        ]),

        new("Actions & Navigation", "#2DD4BF",
        [
            new("walkthrough", "Walkthrough", "◎", "Guided tour that spotlights one control at a time"),
            new("tooltip", "Tooltip", "▣", "Themed bubble that points at its target and auto-flips"),
            new("buttons", "ShinyButton", "⬭", "States, icons, loading and long-press"),
            new("buttongroup", "Button Group", "▤", "Segmented control of joined buttons, with optional selection"),
            new("fab", "Fab & FabMenu", "➕", "Floating action button and expanding menu"),
            new("navigationpage", "Navigation Page", "▢", "A NavigationPage with items on both sides of the title"),
            new("pagetransitions", "Page Transitions", "⇄", "Per-page push and pop transitions for Shell and NavigationPage"),
            new("stateview", "State View", "⇄", "Named branches switched by one string"),
            new("wizard", "Wizard", "➤", "Multi-step flow with a pointed progress bar")
        ]),

        new("Status & Feedback", "#F472B6",
        [
            new("pills", "Pills", "●", "Status badges in a range of tones"),
            new("badge", "Badge", "◍", "Corner badge that wraps any content"),
            new("notch", "Notch", "▬", "Dynamic Island style surface that morphs to fit any content"),
            new("avatar", "Avatar & Group", "◉", "Picture, initials or silhouette, presence dot, and overlapping groups"),
            new("progressbar", "Progress Bar", "▤", "Determinate and indeterminate progress"),
            new("gauge", "Gauge", "◔", "Speedometer / tachometer dial whose needle springs to each value"),
            new("skeleton", "Skeleton", "☰", "Shimmering placeholders while content loads")
        ]),

        // Everything here is driven from code through an injected service rather than placed as markup
        new("Services", "#FB923C",
        [
            new("dialogs", "Dialogs", "❕", "Owned alert, confirm, prompt and action sheet"),
            new("toast", "Toast", "▬", "Queued toasts with progress and spinners"),
            new("progressline", "Progress Line", "▬", "Page-edge loading line, docked clear of the bars"),
            new("confetti", "Confetti", "🎉", "Confetti bursts on any tap, or from code"),
            new("feedback", "Feedback", "◈", "Haptics and system sounds"),
            new("mediaservice", "Media Service", "⚙", "Camera capture, gallery picks and barcode/OCR/document scans from one service"),
            new("quickentry", "Quick Entry", "⌨", "Assistant-style prompt popup with a screen-edge glow")
        ]),

        new("Animation", "#F59E0B",
        [
            new("keyframe", "Keyframe", "◐", "Seekable CSS-style keyframe animation in XAML"),
            new("motionicons", "Motion Icons", "✦", "42 animated icons on timer, hover, tap or command")
        ]),

        new("Media", "#C084FC",
        [
            new("musiclibrary", "Bottom Tabs", "▤", "Tabbed media browser over the shell\u0027s bottom tabs"),
            new("camera", "Camera", "◉", "Preview, capture and pluggable frame analysis"),
            new("longrangebarcode", "Long-Range Barcodes", "║", "Reads codes across a room, with auto-zoom on ones too small to read"),
            new("livevideo", "Live Video", "◎", "Camera frames encoded to JPEG or H.264 and drawn back, like a video call"),
            new("mediaelement", "Media Element", "▶", "Audio and video with a themed transport bar"),
            new("mediaanalysis", "Media Analysis", "⌘", "OCR, barcodes and live speech captions over a playing video"),
            new("rtspcamera", "RTSP Camera", "◉", "Live IP camera and NVR streams over RTSP"),
            new("videotext", "Video Text", "Ⓣ", "A looping video playing inside the letters"),
            new("documentsession", "Scanned Documents", "▧", "AI document scanning and extraction"),
            new("shinyimage", "Shiny Image", "▥", "Placeholder, download progress and error artwork"),
            new("imageviewer", "Image Viewer", "▣", "Pinch, pan and double-tap zoom"),
            new("zoompan", "Zoom Pan View", "⤢", "Pinch, pan and wheel zoom over any content"),
            new("floatingtoolbar", "Floating Toolbar", "⌸", "A toolbar that floats over a control like a tooltip"),
            new("imagegallery", "Image Gallery", "▦", "Paged gallery of zoomable images"),
            new("imageeditor", "Image Editor", "✎", "Crop, rotate, draw, text, undo and export"),
            new("mediapicker", "Media Picker", "◫", "Pick or capture photos and video")
        ]),

        new("Scheduler", "#F87171",
        [
            new("calendar", "Calendar", "□", "Month grid with custom event providers"),
            new("agenda", "Agenda", "≡", "Timeline of a single day"),
            new("agendacalendarpicker", "Calendar Picker", "◰", "Compact date picker over an agenda"),
            new("calendarlist", "Event List", "☷", "Grouped, scrollable list of upcoming events")
        ]),

        new("Communication", "#38BDF8",
        [
            new("chat", "Chat", "✉", "Bubbles, typing indicators, load-more and input bar"),
            new("chattemplates", "Chat Templates", "❏", "Per-message rendering with custom templates")
        ]),

        new("AI & Agents", "#F472B6",
        [
            new("agent-view", "Agent View", "✦", "An AG-UI conversation: streaming, tool cards, approvals, A2UI surfaces"),
            new("a2ui-gallery", "A2UI Gallery", "◩", "Agent-described UI rendered with native views and Shiny controls")
        ]),

        new("Content", "#A3E635",
        [
            new("markdownview", "Markdown Viewer", "↓", "Markdig-powered renderer"),
            new("markdowneditor", "Markdown Editor", "✍", "Toolbar editor with live preview"),
            new("marquee", "Marquee", "⇆", "Endless scrolling content - horizontal, vertical or any angle"),
            new("scratchcard", "Scratch Card", "✦", "Scratch a cover view away to reveal the view underneath"),
            new("borderanimations", "Border Animations", "▢", "Border beam and shine border - animated card outlines"),
            new("animatedbackgrounds", "Animated Backgrounds", "✺", "Aurora, particles, snow, rain, meteors, spotlight dots and more behind any content")
        ]),

        new("Diagrams", "#FBBF24",
        [
            new("flowchart", "Flowchart", "⬓", "Mermaid flowcharts rendered natively"),
            new("directions", "Directions", "⇉", "Every flow direction"),
            new("themes", "Themes", "◑", "Diagram theming"),
            new("subgraphs", "Subgraphs", "⊞", "Nested and grouped nodes"),
            new("editor", "Editor", "✍", "Live Mermaid editor with preview")
        ]),

        new("Barcodes", "#A78BFA",
        [
            new("qrcode", "QR Code", "▦", "QR rendering with sizing and error correction"),
            new("barcodegallery", "Barcode Gallery", "☰", "All 13 supported symbologies")
        ]),

        new("Desktop", "#94A3B8",
        [
            new("trayicon", "System Tray", "◭", "Tray icon with menu and balloon tips"),
            new("filedrop", "File Drop", "⇩", "Window-level file drop, over top of any web view")
        ])
    ];

    public static int TotalControls => Sections.Sum(s => s.Items.Length);



    /// <summary>
    /// Everything matching <paramref name="query"/>, best first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ranked rather than merely filtered. At this many demos an unranked <c>Contains</c> buries the
    /// obvious answer: typing "grid" matches a dozen blurbs, and the control actually called Data Grid
    /// has to come first or the search is worse than scrolling.
    /// </para>
    /// <para>
    /// Every term has to match <i>something</i> — the label, the blurb or the section — so two words
    /// narrow rather than widen, which is what anyone typing a second word means by it. The rank comes
    /// from the best thing any single term hit, so "office grid" still leads with the spreadsheet
    /// rather than being dragged down by the weaker half of the query.
    /// </para>
    /// <para>Mirrors <c>Sample.Blazor.Catalog.Search</c>, so both galleries rank the same way.</para>
    /// </remarks>
    public static IReadOnlyList<CatalogHit> Search(string? query)
    {
        var terms = (query ?? String.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (terms.Length == 0)
            return [];

        var hits = new List<(int Rank, string Label, CatalogHit Hit)>();

        foreach (var section in Sections)
        {
            foreach (var item in section.Items)
            {
                var rank = Rank(item, section.Title, terms);
                if (rank < 0)
                    continue;

                hits.Add((rank, item.Label, new CatalogHit(
                    item.Route, item.Label, item.Icon, item.Blurb, section.AccentColor, section.Title)));
            }
        }

        return
        [
            .. hits
                .OrderBy(x => x.Rank)
                .ThenBy(x => x.Label, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.Hit)
        ];
    }

    /// <summary>Lower is better; -1 means at least one term matched nothing at all.</summary>
    static int Rank(CatalogItem item, string section, string[] terms)
    {
        var best = Int32.MaxValue;

        foreach (var term in terms)
        {
            var rank =
                item.Label.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? 0 :
                item.Label.Contains(term, StringComparison.OrdinalIgnoreCase) ? 1 :
                section.Contains(term, StringComparison.OrdinalIgnoreCase) ? 2 :
                item.Blurb.Contains(term, StringComparison.OrdinalIgnoreCase) ? 3 :
                -1;

            // One term matching nothing rejects the item: a second word is there to narrow.
            if (rank < 0)
                return -1;

            best = Math.Min(best, rank);
        }

        return best;
    }
}

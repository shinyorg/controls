using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Themes;
namespace Shiny.Maui.Controls.Markdown;

public class MarkdownEditor : ContentView, IKeyboardAccessoryHost
{
    readonly Grid rootGrid;
    readonly Grid toolbarRow;
    readonly Editor editor;
    readonly ScrollView toolbarScroll;
    readonly HorizontalStackLayout toolbar;
    readonly MarkdownView previewView;
    readonly Grid editorContainer;
    readonly Button toggleButton;
    readonly BoxView toolbarSeparator;
    bool isPreviewMode;
    bool isUpdating;

    KeyboardAccessoryBinder? accessoryBinder;
    KeyboardAccessoryView? toolbarAccessory;

    public MarkdownEditor()
    {
        editor = new Editor
        {
            AutoSize = EditorAutoSizeOption.TextChanges,
            Placeholder = "Write markdown here...",
            FontFamily = "",
            FontSize = 15
        };
        editor.TextChanged += OnEditorTextChanged;

        toolbar = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        toolbarScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = toolbar,
            Padding = new Thickness(8, 0, 0, 0)
        };

        toggleButton = new Button
        {
            Text = "\uD83D\uDC41\uFE0F",
            WidthRequest = 40,
            HeightRequest = 40,
            Padding = 0,
            CornerRadius = 8,
            BackgroundColor = Colors.Transparent,
            FontSize = 18,
            VerticalOptions = LayoutOptions.Center
        }.Neutralize();
        toggleButton.Clicked += OnTogglePreview;
        SemanticProperties.SetDescription(toggleButton, ShowPreviewText);

        toolbarRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(48))
            },
            Padding = new Thickness(4, 6),
            ColumnSpacing = 0,
            HeightRequest = 52,
            Children = { toolbarScroll }
        };
        Grid.SetColumn(toggleButton, 1);
        toolbarRow.Children.Add(toggleButton);

        toolbarSeparator = new BoxView
        {
            HeightRequest = 1,
            HorizontalOptions = LayoutOptions.Fill
        };

        previewView = new MarkdownView
        {
            IsVisible = false
        };

        editorContainer = new Grid
        {
            Children = { new ScrollView { Content = editor } }
        };

        rootGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(new GridLength(1)),
                new RowDefinition(GridLength.Star)
            },
            Children = { toolbarRow }
        };
        Grid.SetRow(toolbarSeparator, 1);
        Grid.SetRow(editorContainer, 2);
        Grid.SetRow(previewView, 2);
        rootGrid.Children.Add(toolbarSeparator);
        rootGrid.Children.Add(editorContainer);
        rootGrid.Children.Add(previewView);

        Content = rootGrid;
        ApplyThemeColors();
        BuildToolbar(MarkdownToolbarItems.Default);
        SyncAccessory();
    }

    public static readonly BindableProperty MarkdownProperty = BindableProperty.Create(
        nameof(Markdown),
        typeof(string),
        typeof(MarkdownEditor),
        string.Empty,
        BindingMode.TwoWay,
        propertyChanged: (b, _, n) =>
        {
            var me = (MarkdownEditor)b;
            if (me.isUpdating) return;

            me.isUpdating = true;
            me.editor.Text = (string)n;
            me.isUpdating = false;

            if (me.isPreviewMode)
                me.previewView.Markdown = (string)n;
        });

    public string Markdown
    {
        get => (string)GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    public static readonly BindableProperty ThemeProperty = BindableProperty.Create(
        nameof(Theme),
        typeof(MarkdownTheme),
        typeof(MarkdownEditor),
        null,
        propertyChanged: (b, _, n) => ((MarkdownEditor)b).previewView.Theme = (MarkdownTheme?)n);

    public MarkdownTheme? Theme
    {
        get => (MarkdownTheme?)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder),
        typeof(string),
        typeof(MarkdownEditor),
        "Write markdown here...",
        propertyChanged: (b, _, n) => ((MarkdownEditor)b).editor.Placeholder = (string)n);

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>What a screen reader says for the preview toggle while editing. Default "Show preview".</summary>
    public static readonly BindableProperty ShowPreviewTextProperty = BindableProperty.Create(
        nameof(ShowPreviewText),
        typeof(string),
        typeof(MarkdownEditor),
        "Show preview",
        propertyChanged: (b, _, _) => ((MarkdownEditor)b).SetPreviewMode(((MarkdownEditor)b).isPreviewMode));

    /// <inheritdoc cref="ShowPreviewTextProperty"/>
    public string ShowPreviewText
    {
        get => (string)GetValue(ShowPreviewTextProperty);
        set => SetValue(ShowPreviewTextProperty, value);
    }

    /// <summary>What a screen reader says for the preview toggle while previewing. Default "Show editor".</summary>
    public static readonly BindableProperty ShowEditorTextProperty = BindableProperty.Create(
        nameof(ShowEditorText),
        typeof(string),
        typeof(MarkdownEditor),
        "Show editor",
        propertyChanged: (b, _, _) => ((MarkdownEditor)b).SetPreviewMode(((MarkdownEditor)b).isPreviewMode));

    /// <inheritdoc cref="ShowEditorTextProperty"/>
    public string ShowEditorText
    {
        get => (string)GetValue(ShowEditorTextProperty);
        set => SetValue(ShowEditorTextProperty, value);
    }

    public static readonly BindableProperty ToolbarItemsProperty = BindableProperty.Create(
        nameof(ToolbarItems),
        typeof(IReadOnlyList<MarkdownToolbarItem>),
        typeof(MarkdownEditor),
        null,
        propertyChanged: (b, _, n) =>
        {
            var me = (MarkdownEditor)b;
            me.BuildToolbar(n as IReadOnlyList<MarkdownToolbarItem> ?? MarkdownToolbarItems.Default);
            me.ResetToolbarAccessory();
        });

    public IReadOnlyList<MarkdownToolbarItem>? ToolbarItems
    {
        get => (IReadOnlyList<MarkdownToolbarItem>?)GetValue(ToolbarItemsProperty);
        set => SetValue(ToolbarItemsProperty, value);
    }

    public static readonly BindableProperty IsPreviewVisibleProperty = BindableProperty.Create(
        nameof(IsPreviewVisible),
        typeof(bool),
        typeof(MarkdownEditor),
        false,
        BindingMode.TwoWay,
        propertyChanged: (b, _, n) => ((MarkdownEditor)b).SetPreviewMode((bool)n));

    public bool IsPreviewVisible
    {
        get => (bool)GetValue(IsPreviewVisibleProperty);
        set => SetValue(IsPreviewVisibleProperty, value);
    }

    public static readonly BindableProperty ToolbarBackgroundColorProperty = BindableProperty.Create(
        nameof(ToolbarBackgroundColor),
        typeof(Color),
        typeof(MarkdownEditor),
        null,
        propertyChanged: (b, _, n) =>
        {
            if (n is Color c)
                ((MarkdownEditor)b).toolbarRow.BackgroundColor = c;
        });

    public Color? ToolbarBackgroundColor
    {
        get => (Color?)GetValue(ToolbarBackgroundColorProperty);
        set => SetValue(ToolbarBackgroundColorProperty, value);
    }

    public static readonly BindableProperty EditorBackgroundColorProperty = BindableProperty.Create(
        nameof(EditorBackgroundColor),
        typeof(Color),
        typeof(MarkdownEditor),
        null,
        propertyChanged: (b, _, n) =>
        {
            if (n is Color c)
                ((MarkdownEditor)b).editor.BackgroundColor = c;
        });

    public Color? EditorBackgroundColor
    {
        get => (Color?)GetValue(EditorBackgroundColorProperty);
        set => SetValue(EditorBackgroundColorProperty, value);
    }

    /// <summary>
    /// Repeats <see cref="ToolbarItems"/> as icons on a bar docked to the top of the soft keyboard
    /// while the editor has focus (iOS + Android; no-op everywhere else). On by default — on a phone
    /// the keyboard covers the toolbar at the exact moment you want it. Set <see cref="Accessory"/>
    /// to replace the generated bar with your own.
    /// </summary>
    public static readonly BindableProperty ShowToolbarInKeyboardProperty = BindableProperty.Create(
        nameof(ShowToolbarInKeyboard),
        typeof(bool),
        typeof(MarkdownEditor),
        true,
        propertyChanged: (b, _, _) => ((MarkdownEditor)b).SyncAccessory());

    public bool ShowToolbarInKeyboard
    {
        get => (bool)GetValue(ShowToolbarInKeyboardProperty);
        set => SetValue(ShowToolbarInKeyboardProperty, value);
    }

    /// <summary>
    /// Your own keyboard accessory bar, used instead of the one generated from
    /// <see cref="ToolbarItems"/>. Set this and <see cref="ShowToolbarInKeyboard"/> is ignored.
    /// </summary>
    public static readonly BindableProperty AccessoryProperty = BindableProperty.Create(
        nameof(Accessory),
        typeof(KeyboardAccessoryView),
        typeof(MarkdownEditor),
        null,
        propertyChanged: (b, _, _) => ((MarkdownEditor)b).SyncAccessory());

    public KeyboardAccessoryView? Accessory
    {
        get => (KeyboardAccessoryView?)GetValue(AccessoryProperty);
        set => SetValue(AccessoryProperty, value);
    }

    public event EventHandler<LinkTappedEventArgs>? LinkTapped
    {
        add => previewView.LinkTapped += value;
        remove => previewView.LinkTapped -= value;
    }

    public event EventHandler<TextChangedEventArgs>? TextChanged;

    public void InsertFormatting(MarkdownToolbarItem item)
    {
        var text = editor.Text ?? string.Empty;
        var cursorPos = editor.CursorPosition;
        var selLength = editor.SelectionLength;

        if (item.IsBlockLevel)
        {
            var selectedText = selLength > 0 ? text.Substring(cursorPos, selLength) : "";
            var newText = item.Prefix + selectedText + item.Suffix;

            isUpdating = true;
            editor.Text = text.Remove(cursorPos, selLength).Insert(cursorPos, newText);
            editor.CursorPosition = cursorPos + item.Prefix.Length + selectedText.Length;
            isUpdating = false;

            Markdown = editor.Text;
        }
        else
        {
            if (selLength > 0)
            {
                var selected = text.Substring(cursorPos, selLength);
                var wrapped = item.Prefix + selected + item.Suffix;

                isUpdating = true;
                editor.Text = text.Remove(cursorPos, selLength).Insert(cursorPos, wrapped);
                editor.CursorPosition = cursorPos + wrapped.Length;
                isUpdating = false;

                Markdown = editor.Text;
            }
            else
            {
                var inserted = item.Prefix + item.Suffix;
                isUpdating = true;
                editor.Text = text.Insert(cursorPos, inserted);
                editor.CursorPosition = cursorPos + item.Prefix.Length;
                isUpdating = false;

                Markdown = editor.Text;
            }
        }
    }

    /// <summary>
    /// Binds the toolbar chrome to the theme.
    /// </summary>
    /// <remarks>
    /// These were literals chosen from <c>RequestedTheme</c> when the editor was constructed, which
    /// was wrong twice: a theme pack restyled the editor and left its toolbar in the same two greys,
    /// and because the colour was read once the bar kept its old value when the appearance flipped -
    /// so a light editor could sit under a near-black formatting bar. A dynamic resource re-resolves
    /// on both, which is the pattern the rest of the control set already used.
    /// </remarks>
    void ApplyThemeColors()
    {
        toolbarRow.SetDynamicResource(BackgroundColorProperty, ShinyThemeKeys.Color.SurfaceContainer);
        toolbarSeparator.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.OutlineVariant);
        toggleButton.SetDynamicResource(Button.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
    }

    void BuildToolbar(IReadOnlyList<MarkdownToolbarItem> items)
    {
        toolbar.Children.Clear();

        string? lastGroup = null;

        foreach (var item in items)
        {
            var group = GetToolbarGroup(item);
            if (lastGroup != null && group != lastGroup)
            {
                var groupSeparator = new BoxView
                {
                    WidthRequest = 1,
                    HeightRequest = 24,
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(2, 0)
                };

                groupSeparator.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.OutlineVariant);
                toolbar.Children.Add(groupSeparator);
            }
            lastGroup = group;

            var button = new Button
            {
                Text = item.Icon,
                WidthRequest = 38,
                HeightRequest = 38,
                MinimumWidthRequest = 38,
                Padding = 0,
                CornerRadius = 8,
                BorderWidth = 0,
                FontSize = 14
            }.Neutralize();

            button.SetDynamicResource(BackgroundColorProperty, ShinyThemeKeys.Color.SurfaceContainerHigh);
            button.SetDynamicResource(Button.TextColorProperty, ShinyThemeKeys.Color.OnSurface);

            if (ReferenceEquals(item, MarkdownToolbarItems.Bold))
                button.FontAttributes = FontAttributes.Bold;
            else if (ReferenceEquals(item, MarkdownToolbarItems.Italic))
                button.FontAttributes = FontAttributes.Italic;

            var captured = item;
            button.Clicked += (_, _) => InsertFormatting(captured);
            toolbar.Children.Add(button);
        }
    }

    // ---- Keyboard accessory ---------------------------------------------------------------

    // Created on first use, so an editor with no accessory costs nothing. The binder subscribes to the
    // inner editor's handler/focus events itself, so creating it late is safe.
    KeyboardAccessoryBinder AccessoryBinder => accessoryBinder ??= new KeyboardAccessoryBinder(this, editor, this);

    // An explicit Accessory always wins; the generated bar is materialized once and cached, because on
    // iOS a UIView can only have one superview and rebuilding it per focus would churn it.
    void SyncAccessory()
    {
        var bar = Accessory;
        if (bar is null && ShowToolbarInKeyboard)
            bar = toolbarAccessory ??= BuildAccessory(ToolbarItems ?? MarkdownToolbarItems.Default);

        if (bar is null && accessoryBinder is null)
            return;

        AccessoryBinder.SetBar(bar);
    }

    void ResetToolbarAccessory()
    {
        toolbarAccessory = null;
        SyncAccessory();
    }

    // The bar is BarContent rather than Items because the accessory's own item row is a Grid of Auto
    // columns - a dozen format icons would be squeezed, not scrolled. So: a horizontal scroller for
    // the items, and a Done pinned outside it, which on a multi-line editor is the only way to put the
    // keyboard away (the return key inserts a newline).
    KeyboardAccessoryView BuildAccessory(IReadOnlyList<MarkdownToolbarItem> items)
    {
        var row = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Fill
        };

        string? lastGroup = null;
        foreach (var item in items)
        {
            var group = GetToolbarGroup(item);
            if (lastGroup is not null && group != lastGroup)
                row.Children.Add(BuildAccessorySeparator());

            lastGroup = group;
            row.Children.Add(BuildAccessoryItem(item));
        }

        var scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = row,
            VerticalOptions = LayoutOptions.Fill
        };

        var content = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 0
        };
        content.Add(scroll, 0, 0);
        content.Add(new KeyboardDismissItem(), 1, 0);

        return new KeyboardAccessoryView { BarContent = content };
    }

    KeyboardAccessoryItem BuildAccessoryItem(MarkdownToolbarItem item)
    {
        var tool = new KeyboardAccessoryItem
        {
            Text = item.Icon,
            Padding = new Thickness(6, 0),
            MinimumWidthRequest = 40,
            FontSize = 16
        };

        // The glyphs for bold and italic are just "B" and "I" - drawn in the regular face they read as
        // two random letters rather than as the thing they do.
        if (ReferenceEquals(item, MarkdownToolbarItems.Bold))
            tool.FontAttributes = FontAttributes.Bold;
        else if (ReferenceEquals(item, MarkdownToolbarItems.Italic))
            tool.FontAttributes = FontAttributes.Italic;

        // The label, not the glyph - a screen reader saying "H with subscript one" helps nobody.
        SemanticProperties.SetDescription(tool, item.Label);

        tool.Clicked += (_, _) => InsertFormatting(item);
        return tool;
    }

    static BoxView BuildAccessorySeparator()
    {
        var separator = new BoxView
        {
            WidthRequest = 1,
            HeightRequest = 22,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(4, 0)
        };
        separator.SetDynamicResource(BoxView.ColorProperty, Themes.ShinyThemeKeys.Color.OutlineVariant);
        return separator;
    }

    VisualElement IKeyboardAccessoryHost.NavigationElement => editor;

    void IKeyboardAccessoryHost.DismissKeyboard() => editor.Unfocus();

    static string GetToolbarGroup(MarkdownToolbarItem item)
    {
        if (ReferenceEquals(item, MarkdownToolbarItems.Bold) ||
            ReferenceEquals(item, MarkdownToolbarItems.Italic) ||
            ReferenceEquals(item, MarkdownToolbarItems.Strikethrough) ||
            ReferenceEquals(item, MarkdownToolbarItems.InlineCode))
            return "format";

        if (ReferenceEquals(item, MarkdownToolbarItems.H1) ||
            ReferenceEquals(item, MarkdownToolbarItems.H2) ||
            ReferenceEquals(item, MarkdownToolbarItems.H3))
            return "heading";

        if (ReferenceEquals(item, MarkdownToolbarItems.BulletList) ||
            ReferenceEquals(item, MarkdownToolbarItems.NumberedList) ||
            ReferenceEquals(item, MarkdownToolbarItems.TaskList))
            return "list";

        if (ReferenceEquals(item, MarkdownToolbarItems.Link) ||
            ReferenceEquals(item, MarkdownToolbarItems.Image) ||
            ReferenceEquals(item, MarkdownToolbarItems.Quote) ||
            ReferenceEquals(item, MarkdownToolbarItems.CodeBlock) ||
            ReferenceEquals(item, MarkdownToolbarItems.HorizontalRule))
            return "insert";

        return "other";
    }

    void OnEditorTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (isUpdating) return;

        isUpdating = true;
        Markdown = editor.Text ?? string.Empty;
        isUpdating = false;

        TextChanged?.Invoke(this, e);
    }

    void OnTogglePreview(object? sender, EventArgs e)
    {
        IsPreviewVisible = !isPreviewMode;
    }

    void SetPreviewMode(bool preview)
    {
        isPreviewMode = preview;

        if (preview)
        {
            previewView.Markdown = Markdown;
            previewView.IsVisible = true;
            editorContainer.IsVisible = false;
            toggleButton.Text = "\u270F\uFE0F";
            SemanticProperties.SetDescription(toggleButton, ShowEditorText);
        }
        else
        {
            previewView.IsVisible = false;
            editorContainer.IsVisible = true;
            toggleButton.Text = "\uD83D\uDC41\uFE0F";
            SemanticProperties.SetDescription(toggleButton, ShowPreviewText);
        }
    }
}

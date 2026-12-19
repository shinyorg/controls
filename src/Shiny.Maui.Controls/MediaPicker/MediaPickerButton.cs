using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
using Shiny.Maui.Controls.CarouselGallery;
using Shiny.Maui.Controls.Collections;
using Shiny.Maui.Controls.FloatingPanel;
using Shiny.Maui.Controls.ImageEditor;
using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Themes;
using ImageEditorControl = Shiny.Maui.Controls.ImageEditor.ImageEditor;

namespace Shiny.Maui.Controls.Media;

/// <summary>
/// A button that lets the user add photos from the gallery and/or camera (via the built-in
/// <see cref="Microsoft.Maui.Media.MediaPicker"/>), compresses/converts them, caps the count,
/// and shows the collected photos inline as a carousel (tap to view/edit) or via a pinch/zoom overlay.
/// </summary>
public class MediaPickerButton : ContentView
{
    /// <summary>Appended to the picker's own <see cref="Element.AutomationId"/> to name the add-photo tap target.</summary>
    public const string AddAutomationIdSuffix = "_Add";

    /// <summary>Names the label shown when camera or photo permission is denied.</summary>
    public const string PermissionAutomationIdSuffix = "_Permission";

    /// <summary>Names the inline carousel of photos.</summary>
    public const string CarouselAutomationIdSuffix = "_Carousel";

    /// <summary>Names each photo in the default carousel template, indexed in <see cref="Photos"/> order.</summary>
    public const string PhotoAutomationIdSuffix = "_Photo";

    /// <summary>Names each photo's remove (✕) button in the default carousel template, indexed in <see cref="Photos"/> order.</summary>
    public const string RemoveAutomationIdSuffix = "_Remove";

    /// <summary>Names the compact preview shown when <c>ShowAsCarouselInView</c> is off. Tapping it opens the viewer.</summary>
    public const string PreviewAutomationIdSuffix = "_Preview";

    /// <summary>
    /// Names the hidden <see cref="ImageViewer"/>, so its overlay is <c>&lt;id&gt;_Viewer_Popup</c> and its close
    /// button <c>&lt;id&gt;_Viewer_Close</c>.
    /// </summary>
    public const string ViewerAutomationIdSuffix = "_Viewer";

    /// <summary>Names the viewer's previous-photo button.</summary>
    public const string PreviousAutomationIdSuffix = "_Previous";

    /// <summary>Names the viewer's next-photo button.</summary>
    public const string NextAutomationIdSuffix = "_Next";

    /// <summary>Names the viewer's "2 / 5" position label.</summary>
    public const string PositionAutomationIdSuffix = "_Position";

    /// <summary>Names the viewer's edit button, shown when <see cref="AllowPhotoEdit"/> is on.</summary>
    public const string EditAutomationIdSuffix = "_Edit";

    /// <summary>
    /// Names the <see cref="ImageEditorControl"/> opened by the edit button, so its tools follow from it:
    /// <c>&lt;id&gt;_Editor_Save</c>, <c>&lt;id&gt;_Editor_Tool_Crop</c>.
    /// </summary>
    public const string EditorAutomationIdSuffix = "_Editor";

    /// <summary>Names the editor overlay's cancel (✕) button.</summary>
    public const string EditorCancelAutomationIdSuffix = "_EditorCancel";

    readonly VerticalStackLayout root;
    readonly ContentView displayHost;   // swaps between empty view / carousel / compact preview
    readonly ContentView addHost;       // the tap target; holds the default trigger or the AddButtonTemplate
    readonly Border addTrigger;
    readonly Label addTriggerLabel;
    readonly Label permissionLabel;
    readonly CarouselGallery.CarouselGallery carousel;
    readonly ImageViewer viewer;

    View? noImagesView;
    Label? navLabel;
    int currentIndex;
    Layout? editorOverlayParent;
    View? editorOverlay;

    // Rows the default carousel template has built. The native list does not re-bind a row whose
    // position shifted under it (a removal ahead of it), so UpdateView renumbers them all.
    readonly List<WeakReference<Border>> realizedItems = new();

    public MediaPickerButton()
    {
        this.carousel = new CarouselGallery.CarouselGallery
        {
            ItemHeight = 220,
            ItemWidth = 180,
            HeightRequest = 240
        };
        this.carousel.ItemSelected += OnCarouselItemSelected;

        this.displayHost = new ContentView();

        this.addTriggerLabel = new Label
        {
            Text = "➕  Add Photo",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        this.addTriggerLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);

        this.addTrigger = new Border
        {
            Padding = new Thickness(16, 12),
            StrokeDashArray = new DoubleCollection { 4, 2 },
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerMediumRadius),
            Content = this.addTriggerLabel,
            HorizontalOptions = LayoutOptions.Fill
        }.WithStrokeThickness(ShinyThemeKeys.Border.Thin);
        this.addTrigger.SetDynamicResource(Border.StrokeProperty, ShinyThemeKeys.Brush.OutlineVariant);

        this.addHost = new ContentView { Content = this.addTrigger };
        var addTap = new TapGestureRecognizer();
        addTap.Tapped += async (_, _) =>
        {
            // A discarded task swallowed every failure here, so a picker that threw looked like a button
            // that did nothing at all.
            try
            {
                await OnAddTappedAsync();
            }
            catch (Exception ex)
            {
                LogError("Adding a photo failed", ex);
            }
        };
        this.addHost.GestureRecognizers.Add(addTap);

        this.permissionLabel = new Label
        {
            IsVisible = false,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 4, 0, 0)
        };
        this.permissionLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.Error);

        // Shared, hidden viewer — it injects its full-screen overlay into the page host on open.
        this.viewer = new ImageViewer { IsVisible = false, OpenViewerOnTap = false };
        this.viewer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ImageViewer.IsOpen) && !this.viewer.IsOpen)
                this.viewer.Source = null;
        };

        this.root = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { this.displayHost, this.addHost, this.permissionLabel, this.viewer }
        };
        this.Content = this.root;

        this.Photos = new ObservableCollection<MediaPickerItem>();

        AutomationIds.Link(this, this.addHost, AddAutomationIdSuffix);
        AutomationIds.Link(this, this.permissionLabel, PermissionAutomationIdSuffix);
        AutomationIds.Link(this, this.carousel, CarouselAutomationIdSuffix);
        AutomationIds.Link(this, this.viewer, ViewerAutomationIdSuffix);

        // UpdateView names the preview and the carousel rows, so an id change just runs it again.
        AutomationIds.Track(this, UpdateView);

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(MediaPickerButton));
    }

    #region Bindable Properties

    public static readonly BindableProperty AllowGalleryProperty = BindableProperty.Create(
        nameof(AllowGallery), typeof(bool), typeof(MediaPickerButton), true);
    public bool AllowGallery
    {
        get => (bool)GetValue(AllowGalleryProperty);
        set => SetValue(AllowGalleryProperty, value);
    }

    public static readonly BindableProperty AllowCameraProperty = BindableProperty.Create(
        nameof(AllowCamera), typeof(bool), typeof(MediaPickerButton), true);
    public bool AllowCamera
    {
        get => (bool)GetValue(AllowCameraProperty);
        set => SetValue(AllowCameraProperty, value);
    }

    public static readonly BindableProperty AllowPhotoEditProperty = BindableProperty.Create(
        nameof(AllowPhotoEdit), typeof(bool), typeof(MediaPickerButton), false);
    public bool AllowPhotoEdit
    {
        get => (bool)GetValue(AllowPhotoEditProperty);
        set => SetValue(AllowPhotoEditProperty, value);
    }

    public static readonly BindableProperty PermissionDeniedTextProperty = BindableProperty.Create(
        nameof(PermissionDeniedText), typeof(string), typeof(MediaPickerButton),
        "Permission denied. Please enable access in Settings.");
    public string PermissionDeniedText
    {
        get => (string)GetValue(PermissionDeniedTextProperty);
        set => SetValue(PermissionDeniedTextProperty, value);
    }

    public static readonly BindableProperty NoImagesTemplateProperty = BindableProperty.Create(
        nameof(NoImagesTemplate), typeof(DataTemplate), typeof(MediaPickerButton), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).ApplyNoImagesTemplate();
            }));
    public DataTemplate? NoImagesTemplate
    {
        get => (DataTemplate?)GetValue(NoImagesTemplateProperty);
        set => SetValue(NoImagesTemplateProperty, value);
    }

    public static readonly BindableProperty ShowAsCarouselInViewProperty = BindableProperty.Create(
        nameof(ShowAsCarouselInView), typeof(bool), typeof(MediaPickerButton), true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).UpdateView();
            }));
    public bool ShowAsCarouselInView
    {
        get => (bool)GetValue(ShowAsCarouselInViewProperty);
        set => SetValue(ShowAsCarouselInViewProperty, value);
    }

    public static readonly BindableProperty MaxPhotosProperty = BindableProperty.Create(
        nameof(MaxPhotos), typeof(int), typeof(MediaPickerButton), 1,
        validateValue: (_, v) => (int)v >= 1,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).UpdateView();
            }));
    public int MaxPhotos
    {
        get => (int)GetValue(MaxPhotosProperty);
        set => SetValue(MaxPhotosProperty, value);
    }

    /// <summary>JPEG/PNG encoder quality as a percentage (1..100). Default 92.</summary>
    public static readonly BindableProperty CompressionQualityProperty = BindableProperty.Create(
        nameof(CompressionQuality), typeof(int), typeof(MediaPickerButton), 92,
        validateValue: (_, v) => (int)v is >= 1 and <= 100);
    public int CompressionQuality
    {
        get => (int)GetValue(CompressionQualityProperty);
        set => SetValue(CompressionQualityProperty, value);
    }

    /// <summary>If &gt; 0, the longest edge of each saved photo is capped to this many pixels.</summary>
    public static readonly BindableProperty MaxImageDimensionProperty = BindableProperty.Create(
        nameof(MaxImageDimension), typeof(int), typeof(MediaPickerButton), 0);
    public int MaxImageDimension
    {
        get => (int)GetValue(MaxImageDimensionProperty);
        set => SetValue(MaxImageDimensionProperty, value);
    }

    public static readonly BindableProperty OutputFormatProperty = BindableProperty.Create(
        nameof(OutputFormat), typeof(ImageExportFormat), typeof(MediaPickerButton), ImageExportFormat.Jpeg);
    public ImageExportFormat OutputFormat
    {
        get => (ImageExportFormat)GetValue(OutputFormatProperty);
        set => SetValue(OutputFormatProperty, value);
    }

    public static readonly BindableProperty PhotosProperty = BindableProperty.Create(
        nameof(Photos), typeof(IList<MediaPickerItem>), typeof(MediaPickerButton), null,
        BindingMode.TwoWay,
        propertyChanged: (b, o, n) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).OnPhotosChanged(o as IList<MediaPickerItem>, n as IList<MediaPickerItem>);
            }));
    public IList<MediaPickerItem> Photos
    {
        get => (IList<MediaPickerItem>)GetValue(PhotosProperty);
        set => SetValue(PhotosProperty, value);
    }

    /// <summary>Custom thumbnail template for the inline carousel (item = <see cref="MediaPickerItem"/>).</summary>
    public static readonly BindableProperty ItemTemplateProperty = BindableProperty.Create(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(MediaPickerButton), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).ApplyItemTemplate();
            }));
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// Replaces the dashed "Add Photo" trigger. The content is tapped as a whole, so keep it to
    /// visuals: a <see cref="Button"/> inside it swallows the tap and nothing opens.
    /// </summary>
    public static readonly BindableProperty AddButtonTemplateProperty = BindableProperty.Create(
        nameof(AddButtonTemplate), typeof(DataTemplate), typeof(MediaPickerButton), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).ApplyAddButtonTemplate();
            }));
    public DataTemplate? AddButtonTemplate
    {
        get => (DataTemplate?)GetValue(AddButtonTemplateProperty);
        set => SetValue(AddButtonTemplateProperty, value);
    }

    /// <summary>Space between thumbnails in the inline carousel.</summary>
    public static readonly BindableProperty ItemSpacingProperty = BindableProperty.Create(
        nameof(ItemSpacing), typeof(double), typeof(MediaPickerButton), 0.0,
        validateValue: (_, v) => (double)v >= 0,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).carousel.ItemSpacing = (double)n;
            }));
    public double ItemSpacing
    {
        get => (double)GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    public static readonly BindableProperty AddButtonTextProperty = BindableProperty.Create(
        nameof(AddButtonText), typeof(string), typeof(MediaPickerButton), "➕  Add Photo",
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                ((MediaPickerButton)b).addTriggerLabel.Text = (string)n;
            }));
    public string AddButtonText
    {
        get => (string)GetValue(AddButtonTextProperty);
        set => SetValue(AddButtonTextProperty, value);
    }

    /// <summary>The gallery choice in the Gallery / Camera action sheet. Default "Choose from Gallery".</summary>
    public static readonly BindableProperty GalleryActionTextProperty = BindableProperty.Create(
        nameof(GalleryActionText), typeof(string), typeof(MediaPickerButton), "Choose from Gallery");
    public string GalleryActionText
    {
        get => (string)GetValue(GalleryActionTextProperty);
        set => SetValue(GalleryActionTextProperty, value);
    }

    /// <summary>The camera choice in the Gallery / Camera action sheet. Default "Take Photo".</summary>
    public static readonly BindableProperty CameraActionTextProperty = BindableProperty.Create(
        nameof(CameraActionText), typeof(string), typeof(MediaPickerButton), "Take Photo");
    public string CameraActionText
    {
        get => (string)GetValue(CameraActionTextProperty);
        set => SetValue(CameraActionTextProperty, value);
    }

    /// <summary>
    /// The button that dismisses the Gallery / Camera action sheet without picking (shown when both
    /// <see cref="AllowGallery"/> and <see cref="AllowCamera"/> are on). Default "Cancel".
    /// </summary>
    public static readonly BindableProperty CancelActionTextProperty = BindableProperty.Create(
        nameof(CancelActionText), typeof(string), typeof(MediaPickerButton), "Cancel");
    public string CancelActionText
    {
        get => (string)GetValue(CancelActionTextProperty);
        set => SetValue(CancelActionTextProperty, value);
    }

    /// <summary>What the empty state says when there are no photos and no <see cref="NoImagesTemplate"/>. English unless the app passes its own.</summary>
    public static readonly BindableProperty NoPhotosTextProperty = BindableProperty.Create(
        nameof(NoPhotosText), typeof(string), typeof(MediaPickerButton), "No photos yet",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(MediaPickerButton), () =>
            {
                var picker = (MediaPickerButton)b;
                if (picker.NoImagesTemplate is null)
                    picker.ApplyNoImagesTemplate();
            }));
    public string NoPhotosText
    {
        get => (string)GetValue(NoPhotosTextProperty);
        set => SetValue(NoPhotosTextProperty, value);
    }

    /// <summary>What a screen reader says for a photo's remove (✕) button. English unless the app passes its own.</summary>
    public static readonly BindableProperty RemoveTextProperty = BindableProperty.Create(
        nameof(RemoveText), typeof(string), typeof(MediaPickerButton), "Remove photo");
    public string RemoveText
    {
        get => (string)GetValue(RemoveTextProperty);
        set => SetValue(RemoveTextProperty, value);
    }

    /// <summary>What a screen reader says for the viewer's previous-photo button. English unless the app passes its own.</summary>
    public static readonly BindableProperty PreviousTextProperty = BindableProperty.Create(
        nameof(PreviousText), typeof(string), typeof(MediaPickerButton), "Previous photo");
    public string PreviousText
    {
        get => (string)GetValue(PreviousTextProperty);
        set => SetValue(PreviousTextProperty, value);
    }

    /// <summary>What a screen reader says for the viewer's next-photo button. English unless the app passes its own.</summary>
    public static readonly BindableProperty NextTextProperty = BindableProperty.Create(
        nameof(NextText), typeof(string), typeof(MediaPickerButton), "Next photo");
    public string NextText
    {
        get => (string)GetValue(NextTextProperty);
        set => SetValue(NextTextProperty, value);
    }

    /// <summary>The viewer's position label, <c>{0}</c> the photo's number and <c>{1}</c> the count. Default "{0} / {1}".</summary>
    public static readonly BindableProperty PositionTextProperty = BindableProperty.Create(
        nameof(PositionText), typeof(string), typeof(MediaPickerButton), "{0} / {1}");
    public string PositionText
    {
        get => (string)GetValue(PositionTextProperty);
        set => SetValue(PositionTextProperty, value);
    }

    /// <summary>The viewer's edit button, after its ✎. English unless the app passes its own.</summary>
    public static readonly BindableProperty EditTextProperty = BindableProperty.Create(
        nameof(EditText), typeof(string), typeof(MediaPickerButton), "Edit");
    public string EditText
    {
        get => (string)GetValue(EditTextProperty);
        set => SetValue(EditTextProperty, value);
    }

    /// <summary>The editor's save button, after its ✓. English unless the app passes its own.</summary>
    public static readonly BindableProperty SaveTextProperty = BindableProperty.Create(
        nameof(SaveText), typeof(string), typeof(MediaPickerButton), "Save");
    public string SaveText
    {
        get => (string)GetValue(SaveTextProperty);
        set => SetValue(SaveTextProperty, value);
    }

    /// <summary>The editor's cancel (✕) button: what a screen reader says for it. English unless the app passes its own.</summary>
    public static readonly BindableProperty EditorCancelTextProperty = BindableProperty.Create(
        nameof(EditorCancelText), typeof(string), typeof(MediaPickerButton), "Cancel");
    public string EditorCancelText
    {
        get => (string)GetValue(EditorCancelTextProperty);
        set => SetValue(EditorCancelTextProperty, value);
    }

    /// <summary>
    /// Shows the Gallery / Camera menu: (page, cancel, buttons) to the choice, or null when dismissed.
    /// A seam for tests - an action sheet needs a real window to appear in.
    /// </summary>
    internal Func<Page, string, string[], Task<string?>> ShowActionSheet { get; set; }
        = (page, cancel, buttons) => page.DisplayActionSheetAsync(null, cancel, null, buttons);

    public static readonly BindableProperty UseFeedbackProperty = BindableProperty.Create(
        nameof(UseFeedback), typeof(bool), typeof(MediaPickerButton), true);
    public bool UseFeedback
    {
        get => (bool)GetValue(UseFeedbackProperty);
        set => SetValue(UseFeedbackProperty, value);
    }

    public static readonly BindableProperty PhotosChangedCommandProperty = BindableProperty.Create(
        nameof(PhotosChangedCommand), typeof(ICommand), typeof(MediaPickerButton), null);
    public ICommand? PhotosChangedCommand
    {
        get => (ICommand?)GetValue(PhotosChangedCommandProperty);
        set => SetValue(PhotosChangedCommandProperty, value);
    }

    #endregion

    #region Events

    public event EventHandler<MediaPickerItem>? PhotoAdded;
    public event EventHandler<MediaPickerItem>? PhotoRemoved;
    public event EventHandler? PhotosChanged;
    public event EventHandler<string>? PermissionDenied;

    #endregion

    #region Photos collection wiring

    IDisposable? photosSubscription;

    void OnPhotosChanged(IList<MediaPickerItem>? oldValue, IList<MediaPickerItem>? newValue)
    {
        // Weak: a bound collection can outlive the page.
        this.photosSubscription?.Dispose();
        this.photosSubscription = WeakEventSubscription.CollectionChanged(newValue, OnPhotosCollectionChanged);
        this.carousel.ItemsSource = newValue as System.Collections.IEnumerable;
        UpdateView();
    }

    void OnPhotosCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => OnPhotosCollectionChanged(sender, e));
            return;
        }
        RaisePhotosChanged();
        UpdateView();
    }

    void RaisePhotosChanged()
    {
        PhotosChanged?.Invoke(this, EventArgs.Empty);
        if (PhotosChangedCommand?.CanExecute(this.Photos) == true)
            PhotosChangedCommand.Execute(this.Photos);
    }

    #endregion

    #region Add / capture flow

    internal async Task OnAddTappedAsync()
    {
        HidePermissionMessage();

        if (this.Photos.Count >= this.MaxPhotos)
            return;

        if (this.UseFeedback)
            FeedbackHelper.Execute(this, "Add");

        var useCamera = false;
        if (this.AllowGallery && this.AllowCamera)
        {
            var page = GetPage();
            if (page == null)
                return;

            var choice = await this.ShowActionSheet(page, this.CancelActionText, [this.GalleryActionText, this.CameraActionText]);
            if (choice == this.CameraActionText)
                useCamera = true;
            else if (choice != this.GalleryActionText)
                return; // cancelled
        }
        else if (this.AllowCamera)
        {
            useCamera = true;
        }
        else if (!this.AllowGallery)
        {
            return; // neither source allowed
        }

        FileResult? file;
        try
        {
            // Single-pick is intentional — MaxPhotos is enforced by adding one at a time.
#pragma warning disable CS0618 // PickPhotoAsync is single-select, which is exactly what we want here
            file = useCamera
                ? await Microsoft.Maui.Media.MediaPicker.Default.CapturePhotoAsync()
                : await Microsoft.Maui.Media.MediaPicker.Default.PickPhotoAsync();
#pragma warning restore CS0618
        }
        catch (PermissionException)
        {
            ShowPermissionMessage();
            return;
        }
        catch (FeatureNotSupportedException)
        {
            ShowPermissionMessage();
            return;
        }

        if (file == null)
            return; // user cancelled

        await using var stream = await file.OpenReadStreamAsync();
        var quality = MediaImageProcessor.NormalizeQuality(this.CompressionQuality);
        var item = await MediaImageProcessor.ProcessAsync(stream, this.OutputFormat, quality, this.MaxImageDimension);
        if (item == null)
            return;

        this.Photos.Add(item);
        PhotoAdded?.Invoke(this, item);

        // Non-observable lists won't fire CollectionChanged; refresh explicitly.
        if (this.Photos is not INotifyCollectionChanged)
        {
            RaisePhotosChanged();
            UpdateView();
        }
    }

    void ShowPermissionMessage()
    {
        this.permissionLabel.Text = this.PermissionDeniedText;
        this.permissionLabel.IsVisible = true;
        PermissionDenied?.Invoke(this, this.PermissionDeniedText);
    }

    void HidePermissionMessage() => this.permissionLabel.IsVisible = false;

    #endregion

    #region Display

    void UpdateView()
    {
        var count = this.Photos?.Count ?? 0;

        if (count == 0)
        {
            this.displayHost.Content = ResolveNoImagesView();
        }
        else if (this.ShowAsCarouselInView)
        {
            EnsureCarouselTemplate();
            this.displayHost.Content = this.carousel;
        }
        else
        {
            this.displayHost.Content = BuildCompactPreview();
        }

        this.addHost.IsVisible = count < this.MaxPhotos;
        this.NameRealizedItems();
    }

    void ApplyAddButtonTemplate()
        => this.addHost.Content = this.AddButtonTemplate?.CreateContent() as View ?? this.addTrigger;

    View ResolveNoImagesView()
    {
        this.noImagesView ??= NoImagesTemplate?.CreateContent() as View ?? CreateDefaultNoImagesView();
        return this.noImagesView;
    }

    void ApplyNoImagesTemplate()
    {
        this.noImagesView = null;
        UpdateView();
    }

    View CreateDefaultNoImagesView()
    {
        var label = new Label
        {
            Text = this.NoPhotosText,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            Padding = new Thickness(0, 24)
        };
        label.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        return label;
    }

    void EnsureCarouselTemplate()
        => this.carousel.ItemTemplate = this.ItemTemplate ?? BuildDefaultItemTemplate();

    void ApplyItemTemplate()
    {
        if (this.ShowAsCarouselInView)
            EnsureCarouselTemplate();
    }

    DataTemplate BuildDefaultItemTemplate() => new(() =>
    {
        var image = new Image { Aspect = Aspect.AspectFill };
        image.SetBinding(Image.SourceProperty, static (MediaPickerItem i) => i.Thumbnail);

        var removeButton = new Button
        {
            Text = "✕",
            Padding = 0,
            WidthRequest = 28,
            HeightRequest = 28,
            CornerRadius = 14,
            BackgroundColor = Color.FromRgba(0, 0, 0, 0.5),
            TextColor = Colors.White,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(6)
        }.Neutralize().WithFontSize(ShinyThemeKeys.Type.BodyMediumSize);
        removeButton.SetBinding(IsVisibleProperty, static (MediaPickerItem i) => i.CanRemove);
        SemanticProperties.SetDescription(removeButton, this.RemoveText);
        removeButton.Clicked += (s, _) =>
        {
            if (((BindableObject)s!).BindingContext is MediaPickerItem item)
                RemovePhoto(item);
        };

        var border = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerMediumRadius),
            Content = new Grid { Children = { image, removeButton } }
        };
        this.realizedItems.Add(new WeakReference<Border>(border));
        border.BindingContextChanged += (_, _) => this.NameItem(border);
        return border;
    });

    void NameRealizedItems()
    {
        this.realizedItems.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var weak in this.realizedItems)
        {
            if (weak.TryGetTarget(out var border))
                this.NameItem(border);
        }
    }

    void NameItem(Border border)
    {
        var index = border.BindingContext is MediaPickerItem item && this.Photos is { } photos
            ? photos.IndexOf(item)
            : -1;

        AutomationIds.Set(border, index < 0 ? null : AutomationIds.For(this, PhotoAutomationIdSuffix, index));
        if (border.Content is Grid grid && grid.Children.Count > 1 && grid.Children[1] is Button remove)
            AutomationIds.Set(remove, index < 0 ? null : AutomationIds.For(this, RemoveAutomationIdSuffix, index));
    }

    View BuildCompactPreview()
    {
        var count = this.Photos.Count;
        var first = this.Photos[0];

        var image = new Image
        {
            Source = first.Thumbnail,
            Aspect = Aspect.AspectFill,
            HeightRequest = 120,
            WidthRequest = 120
        };

        var countBadge = new Border
        {
            Padding = new Thickness(8, 2),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerMediumRadius),
            BackgroundColor = Color.FromRgba(0, 0, 0, 0.6),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(6),
            IsVisible = count > 1,
            Content = new Label { Text = $"+{count - 1}", TextColor = Colors.White}.WithFontSize(ShinyThemeKeys.Type.BodySmallSize)
        };

        var border = new Border
        {
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Start,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerMediumRadius),
            Content = new Grid { Children = { image, countBadge } }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => OpenViewer(0);
        border.GestureRecognizers.Add(tap);
        AutomationIds.Set(border, AutomationIds.For(this, PreviewAutomationIdSuffix));
        return border;
    }

    #endregion

    #region Viewer / paging / edit

    void OnCarouselItemSelected(object? sender, CollectionItemEventArgs e) => OpenViewer(e.Index);

    void OpenViewer(int index)
    {
        if (this.Photos.Count == 0)
            return;

        this.currentIndex = Math.Clamp(index, 0, this.Photos.Count - 1);
        this.viewer.Source = this.Photos[this.currentIndex].Thumbnail;
        this.viewer.HeaderTemplate = this.Photos.Count > 1 ? BuildNavHeaderTemplate() : null;
        this.viewer.FooterTemplate = this.AllowPhotoEdit ? BuildEditFooterTemplate() : null;
        this.viewer.IsOpen = true;
    }

    DataTemplate BuildNavHeaderTemplate() => new(() =>
    {
        var prev = MakeChromeButton("‹");
        SemanticProperties.SetDescription(prev, this.PreviousText);
        prev.Clicked += (_, _) => Page(-1);
        AutomationIds.Set(prev, AutomationIds.For(this, PreviousAutomationIdSuffix));

        var next = MakeChromeButton("›");
        SemanticProperties.SetDescription(next, this.NextText);
        next.Clicked += (_, _) => Page(1);
        AutomationIds.Set(next, AutomationIds.For(this, NextAutomationIdSuffix));

        this.navLabel = new Label
        {
            Text = this.FormatPosition(),
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center
        };
        AutomationIds.Set(this.navLabel, AutomationIds.For(this, PositionAutomationIdSuffix));

        return new HorizontalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(16, 50, 16, 0),
            HorizontalOptions = LayoutOptions.Center,
            Children = { prev, this.navLabel, next }
        };
    });

    DataTemplate BuildEditFooterTemplate() => new(() =>
    {
        var edit = new Button
        {
            Text = "✎  " + this.EditText,
            CornerRadius = 20,
            HeightRequest = 44,
            Padding = new Thickness(20, 0),
            Margin = new Thickness(0, 0, 0, 40),
            HorizontalOptions = LayoutOptions.Center
        }.Neutralize();
        edit.SetDynamicResource(Button.BackgroundColorProperty, ShinyThemeKeys.Color.Primary);
        edit.SetDynamicResource(Button.TextColorProperty, ShinyThemeKeys.Color.OnPrimary);
        AutomationIds.Set(edit, AutomationIds.For(this, EditAutomationIdSuffix));
        edit.Clicked += (_, _) =>
        {
            this.viewer.IsOpen = false;
            OpenEditor(this.currentIndex);
        };
        return edit;
    });

    void Page(int delta)
    {
        if (this.Photos.Count == 0)
            return;

        this.currentIndex = (this.currentIndex + delta + this.Photos.Count) % this.Photos.Count;
        this.viewer.Source = this.Photos[this.currentIndex].Thumbnail;
        if (this.navLabel != null)
            this.navLabel.Text = this.FormatPosition();
    }

    string FormatPosition()
        => String.Format(System.Globalization.CultureInfo.CurrentCulture, this.PositionText, this.currentIndex + 1, this.Photos.Count);

    static Button MakeChromeButton(string text) => new Button
    {
        Text = text,
        WidthRequest = 44,
        HeightRequest = 44,
        Padding = 0,
        CornerRadius = 22,
        BackgroundColor = Color.FromRgba(0, 0, 0, 0.5),
        TextColor = Colors.White
    }.Neutralize().WithFontSize(ShinyThemeKeys.Type.TitleLargeSize);

    void OpenEditor(int index)
    {
        this.editorOverlayParent = FindOverlayParent();
        if (this.editorOverlayParent == null || index < 0 || index >= this.Photos.Count)
            return;

        var editor = new ImageEditorControl
        {
            Source = this.Photos[index].Thumbnail,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            SaveText = "✓ " + this.SaveText
        };
        editor.SaveCommand = new Command<EditedImage>(async edited => await ApplyEditAsync(index, edited));
        AutomationIds.Set(editor, AutomationIds.For(this, EditorAutomationIdSuffix));

        var cancel = MakeChromeButton("✕");
        SemanticProperties.SetDescription(cancel, this.EditorCancelText);
        cancel.Margin = new Thickness(0, 50, 16, 0);
        cancel.HorizontalOptions = LayoutOptions.End;
        cancel.VerticalOptions = LayoutOptions.Start;
        cancel.Clicked += (_, _) => CloseEditor();
        AutomationIds.Set(cancel, AutomationIds.For(this, EditorCancelAutomationIdSuffix));

        var backdrop = new BoxView();
        backdrop.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.Scrim);

        this.editorOverlay = new Grid
        {
            Children = { backdrop, editor, cancel }
        };
        this.editorOverlayParent.Children.Add(this.editorOverlay);
    }

    async Task ApplyEditAsync(int index, EditedImage edited)
    {
        var quality = MediaImageProcessor.NormalizeQuality(this.CompressionQuality);
        await using var stream = await edited.ToStreamAsync(this.OutputFormat, quality);
        var item = await MediaImageProcessor.ProcessAsync(stream, this.OutputFormat, quality, this.MaxImageDimension);
        CloseEditor();

        if (item == null || index < 0 || index >= this.Photos.Count)
            return;

        // An edited photo is still the same photo, locked or not.
        this.Photos[index] = item with { CanRemove = this.Photos[index].CanRemove };
        if (this.UseFeedback)
            FeedbackHelper.Execute(this, "Edited");

        if (this.Photos is not INotifyCollectionChanged)
        {
            RaisePhotosChanged();
            UpdateView();
        }
    }

    void CloseEditor()
    {
        if (this.editorOverlay != null)
        {
            this.editorOverlayParent?.Children.Remove(this.editorOverlay);
            this.editorOverlay = null;
        }
        this.editorOverlayParent = null;
    }

    void RemovePhoto(MediaPickerItem item)
    {
        var idx = this.Photos.IndexOf(item);
        if (idx < 0 || !item.CanRemove)
            return;

        this.Photos.RemoveAt(idx);
        PhotoRemoved?.Invoke(this, item);

        if (this.Photos is not INotifyCollectionChanged)
        {
            RaisePhotosChanged();
            UpdateView();
        }
    }

    #endregion

    #region Helpers

    void LogError(string message, Exception ex)
    {
        var services = this.Handler?.MauiContext?.Services ?? IPlatformApplication.Current?.Services;
        var logger = services?.GetService<Microsoft.Extensions.Logging.ILoggerFactory>()?.CreateLogger("Shiny.MediaPickerButton");
        if (logger is not null)
            Microsoft.Extensions.Logging.LoggerExtensions.LogError(logger, ex, "{Message}", message);
        else
            System.Diagnostics.Trace.TraceError($"[Shiny.MediaPickerButton] {message}: {ex}");
    }

    Page? GetPage()
    {
        Element? current = this.Parent;
        while (current != null)
        {
            if (current is Page page)
                return page;
            current = current.Parent;
        }
        return null;
    }

    Layout? FindOverlayParent()
    {
        Element? current = this.Parent;
        while (current != null)
        {
            if (current is OverlayHost host)
                return host;
            current = current.Parent;
        }

        current = this.Parent;
        while (current != null)
        {
            if (current is Page page)
            {
                if (page is ShinyContentPage scp)
                    return scp.OverlayHost;
                if (page is ContentPage cp && cp.Content is Grid grid)
                    return grid;
                break;
            }
            current = current.Parent;
        }
        return null;
    }

    #endregion
}

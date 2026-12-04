namespace Shiny.Maui.Controls.ImageEditor;

public sealed class EditedImage
{
    readonly Microsoft.Maui.Graphics.IImage image;
    readonly ImageEditorState state;

    internal EditedImage(Microsoft.Maui.Graphics.IImage image, ImageEditorState state)
    {
        this.image = image;
        this.state = state;
    }

    public Task<Stream> ToStreamAsync(ImageExportFormat format = ImageExportFormat.Png, float quality = 0.92f, int? width = null, int? height = null)
    {
        return Task.Run(() => Render(format, quality, width, height));
    }

    Stream Render(ImageExportFormat format, float quality, int? width, int? height)
    {
        var targetWidth = width ?? (int)image.Width;
        var targetHeight = height ?? (int)image.Height;

        var exportDrawable = new ImageEditorDrawable
        {
            Image = image,
            ToolMode = ImageEditorToolMode.Move
        };

        foreach (var action in state.Actions)
            exportDrawable.State.Push(action);

        // The app's IBitmapExportService when it has one (the browser host registers Skia), the
        // platform export context on iOS / Mac Catalyst / Android, and nothing elsewhere.
        using var context = Infrastructure.GraphicsServices.CreateBitmap(targetWidth, targetHeight);
        if (context is null)
            return Stream.Null;

        exportDrawable.Draw(context.Canvas, new RectF(0, 0, targetWidth, targetHeight));

        var rendered = context.Image;
        var result = rendered.AsStream(format.ToBitmapFormat(), quality);
        return result;
    }
}

internal static class ImageExportFormatExtensions
{
    public static Microsoft.Maui.Graphics.ImageFormat ToBitmapFormat(this ImageExportFormat format) => format switch
    {
        ImageExportFormat.Jpeg => Microsoft.Maui.Graphics.ImageFormat.Jpeg,
        ImageExportFormat.Png => Microsoft.Maui.Graphics.ImageFormat.Png,
        _ => Microsoft.Maui.Graphics.ImageFormat.Png
    };
}

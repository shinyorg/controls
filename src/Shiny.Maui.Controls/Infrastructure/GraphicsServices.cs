using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace Shiny.Maui.Controls.Infrastructure;

/// <summary>
/// Loads and renders bitmaps through MAUI's image services when the app has registered them, and through
/// <see cref="PlatformImage"/> / <see cref="PlatformBitmapExportContext"/> when it has not.
/// </summary>
/// <remarks>
/// The plain <c>net11.0</c> build of Microsoft.Maui.Graphics has no real codec: its
/// <see cref="PlatformImage"/> reads a PNG's size from the signature bytes and cannot decode, resize or
/// encode anything, and it has no bitmap export at all. A host that runs that build - Platform.Maui.Web
/// in the browser, for one - registers working <see cref="IImageLoadingService"/> and
/// <see cref="IBitmapExportService"/> implementations (Skia, there) instead. Going through them is what
/// lets the media picker and the image editor work on such a host; on iOS, Android and the other heads
/// nothing is registered by default and the platform types are used exactly as before.
/// </remarks>
static class GraphicsServices
{
    static IServiceProvider? Services => IPlatformApplication.Current?.Services;

    /// <summary>Decodes an image from a stream.</summary>
    public static IImage FromStream(Stream stream, ImageFormat format = ImageFormat.Png)
        => Services?.GetService<IImageLoadingService>() is { } loader
            ? loader.FromStream(stream, format)
            : PlatformImage.FromStream(stream, format);

    /// <summary>
    /// Reads the stream into memory asynchronously, then decodes it. Use this rather than
    /// <see cref="FromStream"/> for any stream that is not already in memory.
    /// </summary>
    /// <remarks>
    /// Decoders read synchronously, and Skia does it from native code calling back into .NET. A stream
    /// whose synchronous read has to wait on I/O - an HTTP response body, which is what an app package
    /// file is in the browser - then blocks inside that callback, and on WebAssembly the interpreter
    /// aborts the whole runtime. Buffering first means the decoder only ever reads memory.
    /// </remarks>
    public static async Task<IImage> FromStreamAsync(Stream stream, ImageFormat format = ImageFormat.Png, CancellationToken cancellationToken = default)
    {
        if (stream is MemoryStream)
            return FromStream(stream, format);

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        buffer.Position = 0;
        return FromStream(buffer, format);
    }

    /// <summary>
    /// A bitmap to draw into, or null when this platform can't make one (no export service registered,
    /// and no platform export context on this target).
    /// </summary>
    public static BitmapExportContext? CreateBitmap(int width, int height, float displayScale = 1f)
    {
        if (Services?.GetService<IBitmapExportService>() is { } export)
            return export.CreateContext(width, height, displayScale);

#if IOS || MACCATALYST || ANDROID
        return new PlatformBitmapExportContext(width, height, displayScale);
#else
        return null;
#endif
    }
}

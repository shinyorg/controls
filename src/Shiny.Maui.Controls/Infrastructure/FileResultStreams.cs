using Microsoft.Maui.Storage;

namespace Shiny.Maui.Controls.Infrastructure;

/// <summary>Opening a picked file on every head, including the ones MAUI Essentials has no build for.</summary>
static class FileResultStreams
{
    /// <summary>
    /// <see cref="FileBase.OpenReadAsync"/>, or the file at <see cref="FileBase.FullPath"/> when this
    /// build of Essentials can't open it.
    /// </summary>
    /// <remarks>
    /// The plain <c>net11.0</c> build of Essentials throws <c>NotImplementedInReferenceAssemblyException</c>
    /// from <c>OpenReadAsync</c>, and the method is not virtual, so a host that runs that build (the browser,
    /// through Platform.Maui.Essentials.Web) cannot supply it. Such a host writes the picked file to its own
    /// file system and puts the path in <see cref="FileBase.FullPath"/>, which is read here instead.
    /// </remarks>
    public static async Task<Stream> OpenReadStreamAsync(this FileBase file)
    {
        try
        {
            return await file.OpenReadAsync().ConfigureAwait(false);
        }
        // NotImplementedInReferenceAssemblyException, which is internal to MAUI, derives from this.
        catch (NotImplementedException) when (!String.IsNullOrEmpty(file.FullPath) && File.Exists(file.FullPath))
        {
            return File.OpenRead(file.FullPath);
        }
    }
}

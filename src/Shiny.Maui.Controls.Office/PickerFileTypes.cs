namespace Shiny.Maui.Controls.Office;

/// <summary>
/// The file filter to hand a picker, or none where MAUI can't build one.
/// </summary>
/// <remarks>
/// A MAUI head that runs on the package's <c>net11.0</c> build (the browser, through Platform.Maui.Web)
/// gets MAUI's reference-assembly Essentials, where <see cref="FilePickerFileType"/> can't be created:
/// its built-in types, and on Mono its type initializer, throw. The filter is only a convenience - what
/// comes back is still checked against what the editor can store - so there the picker shows every file
/// instead. The filter is passed as a factory so the type is never touched on that head.
/// </remarks>
static class PickerFileTypes
{
    public static FilePickerFileType? Or(Func<FilePickerFileType> create)
        => OperatingSystem.IsBrowser() ? null : create();
}

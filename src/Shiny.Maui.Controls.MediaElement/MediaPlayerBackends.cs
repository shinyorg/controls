namespace Shiny.Maui.Controls.Media;

/// <summary>
/// The hook every <see cref="MediaElement"/> uses to create its player.
/// </summary>
/// <remarks>
/// <para>
/// A static hook rather than DI because a <see cref="MediaElement"/> declared in XAML has no service
/// provider of its own, and because the GTK4 head has to replace the factory from a <i>different</i>
/// assembly (there is no Linux target framework, so the Linux backend can't live in this package).
/// </para>
/// <para>
/// <c>UseShinyMediaElement()</c> sets this to the platform backend, and <c>UseShinyMediaElementGtk()</c>
/// in the Linux package sets it to the GTK one. Assign it yourself to substitute a fake in tests or to
/// plug in a different player.
/// </para>
/// <para>
/// <see cref="Register{TSource}"/> gives one kind of <see cref="MediaSource"/> a player of its own, the way MAUI resolves
/// an image source service per <c>ImageSource</c> type. A <see cref="MediaElement"/> whose <see cref="MediaElement.Source"/>
/// changes to a source of another kind swaps its player for that kind's, keeping its surface and settings.
/// </para>
/// </remarks>
public static class MediaPlayerBackends
{
    /// <summary>
    /// Creates the backend for each <see cref="MediaElement"/>. <c>null</c> — the default until one of the
    /// <c>UseShinyMediaElement…</c> builder extensions runs — leaves the control inert rather than throwing,
    /// so a page still lays out on an unsupported host.
    /// </summary>
    public static Func<IMediaPlayerBackend>? Factory { get; set; }

    static readonly Dictionary<Type, Func<IMediaPlayerBackend>> bySourceType = [];

    /// <summary>Whether a backend is registered for this platform.</summary>
    public static bool IsSupported => Factory is not null;

    /// <summary>
    /// Play sources of type <typeparamref name="TSource"/> (and its subclasses) with the backend <paramref name="factory"/>
    /// creates, instead of the default <see cref="Factory"/>. Registering the same type again replaces the factory.
    /// </summary>
    /// <example>
    /// <code>
    /// MediaPlayerBackends.Register&lt;RtspMediaSource&gt;(() =&gt; new MyVlcBackend());
    /// MediaPlayerBackends.Register&lt;MjpegMediaSource&gt;(() =&gt; new MjpegBackend());
    /// </code>
    /// </example>
    public static void Register<TSource>(Func<IMediaPlayerBackend> factory) where TSource : MediaSource
    {
        ArgumentNullException.ThrowIfNull(factory);

        lock (bySourceType)
            bySourceType[typeof(TSource)] = factory;
    }

    /// <summary>Go back to the default <see cref="Factory"/> for <typeparamref name="TSource"/>. Returns whether one was registered.</summary>
    public static bool Unregister<TSource>() where TSource : MediaSource
    {
        lock (bySourceType)
            return bySourceType.Remove(typeof(TSource));
    }

    /// <summary>
    /// The factory that plays <paramref name="source"/>: the one registered for its type or the nearest base type, else
    /// the default <see cref="Factory"/>. <c>null</c> when nothing is registered.
    /// </summary>
    public static Func<IMediaPlayerBackend>? GetFactory(MediaSource? source)
    {
        lock (bySourceType)
        {
            var type = source?.GetType();
            while (type is not null && type != typeof(MediaSource))
            {
                if (bySourceType.TryGetValue(type, out var factory))
                    return factory;

                type = type.BaseType;
            }
        }

        return Factory;
    }

    internal static IMediaPlayerBackend? Create() => Factory?.Invoke();
}

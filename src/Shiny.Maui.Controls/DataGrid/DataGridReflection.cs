using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace Shiny.Maui.Controls.DataGrid;

/// <summary>
/// Reflection-based property access for string-path columns. This is the same trade-off MAUI's own
/// string-path bindings make. Consumers targeting full trimming / NativeAOT should set a column's
/// <c>ValueGetter</c>/<c>ValueSetter</c> to avoid reflection entirely.
/// </summary>
/// <remarks>
/// <para>
/// This is the <b>only</b> way a <c>PropertyName</c> is resolved - the cell text, sorting, the quick
/// filter, column filters, grouping, aggregates and editing all come through it (by way of
/// <see cref="DataGridColumn.GetCellValue"/>). The cell used to be a MAUI string binding instead, which
/// understood a different path language from this class: it walked <c>Address.City</c> and indexers
/// while this did not (so the cell showed a value that sorting and search saw as null), and it was
/// case-sensitive while this is not (so the cell was blank while sorting worked).
/// </para>
/// <para>
/// The path language is the useful subset of a binding path: dotted members (<c>Address.City</c>),
/// and indexers on a member or on their own (<c>Tags[0]</c>, <c>[Name]</c>, <c>Lines[2].Sku</c>).
/// Member names match case-insensitively. A null anywhere along the path yields null.
/// </para>
/// </remarks>
static class DataGridReflection
{
    const string Justification =
        "DataGrid binds to user model properties by name; set Column.ValueGetter for full-trim scenarios.";

    static readonly ConcurrentDictionary<(Type, string), PropertyInfo?> Cache = new();
    static readonly ConcurrentDictionary<string, PathSegment[]> Paths = new(StringComparer.Ordinal);

    /// <summary>One step of a path: a member, an indexer, or a member followed by an indexer.</summary>
    internal readonly record struct PathSegment(string? Member, string? Index);

    // Not a GetOrAdd lambda: the type would reach GetProperty through a tuple field, which the
    // analyzer reports separately (IL2080) and this method's suppression does not cover.
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = Justification)]
    static PropertyInfo? GetProperty(Type type, string name)
    {
        if (Cache.TryGetValue((type, name), out var cached))
            return cached;

        PropertyInfo? pi;
        try
        {
            pi = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        }
        catch (AmbiguousMatchException)
        {
            // "Name" and "name" both declared, or a property hidden with `new`: prefer the exact case,
            // then the most derived declaration - which is what a binding would pick.
            pi = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                ?? type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) && p.GetIndexParameters().Length == 0)
                    .OrderByDescending(p => Depth(p.DeclaringType))
                    .FirstOrDefault();
        }

        Cache[(type, name)] = pi;
        return pi;
    }

    static int Depth(Type? type)
    {
        var depth = 0;
        for (var t = type; t is not null; t = t.BaseType)
            depth++;
        return depth;
    }

    /// <summary>Splits a property path into its segments. Cached; an empty path has none.</summary>
    internal static PathSegment[] Parse(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Array.Empty<PathSegment>();

        return Paths.GetOrAdd(path, static p => ParseCore(p));
    }

    static PathSegment[] ParseCore(string path)
    {
        var segments = new List<PathSegment>();
        foreach (var raw in path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            AddSegments(raw, segments);
        return segments.ToArray();
    }

    // "Lines[2]" is a member then an indexer; "[a][b]" is two indexers. Each bracket pair becomes its
    // own segment so the walk below only ever does one thing per step.
    static void AddSegments(string raw, List<PathSegment> segments)
    {
        var open = raw.IndexOf('[');
        if (open < 0)
        {
            segments.Add(new PathSegment(raw, null));
            return;
        }

        if (open > 0)
            segments.Add(new PathSegment(raw[..open].Trim(), null));

        var rest = raw[open..];
        while (rest.Length > 0 && rest[0] == '[')
        {
            var close = rest.IndexOf(']');
            if (close < 0)
                break;
            segments.Add(new PathSegment(null, rest[1..close].Trim()));
            rest = rest[(close + 1)..];
        }
    }

    public static object? GetValue(object? item, string? propertyName)
    {
        // No path is no value - not the item itself.
        var segments = Parse(propertyName);
        if (segments.Length == 0)
            return null;

        var current = item;
        foreach (var segment in segments)
        {
            if (current is null)
                return null;
            current = Step(current, segment);
        }
        return current;
    }

    /// <summary>
    /// The objects along <paramref name="propertyName"/> that a change notification could come from,
    /// root first, each paired with the segment that is read from it. The leaf value itself is not
    /// included - it is what is being shown, not something that holds it.
    /// </summary>
    internal static IEnumerable<(object Source, PathSegment Segment)> Walk(object? item, string? propertyName)
    {
        var current = item;
        foreach (var segment in Parse(propertyName))
        {
            if (current is null)
                yield break;
            yield return (current, segment);
            current = Step(current, segment);
        }
    }

    static object? Step(object current, PathSegment segment)
        => segment.Member is not null
            ? GetProperty(current.GetType(), segment.Member)?.GetValue(current)
            : ReadIndex(current, segment.Index!);

    public static void SetValue(object? item, string? propertyName, object? value)
    {
        if (item is null)
            return;

        var segments = Parse(propertyName);
        if (segments.Length == 0)
            return;

        // Walk to the object that owns the last segment, then write that one step.
        var owner = item;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            owner = Step(owner, segments[i]);
            if (owner is null)
                return;
        }

        var last = segments[^1];
        if (last.Member is not null)
        {
            var pi = GetProperty(owner.GetType(), last.Member);
            if (pi is null || !pi.CanWrite)
                return;

            pi.SetValue(owner, ConvertValue(value, pi.PropertyType));
            return;
        }

        WriteIndex(owner, last.Index!, value);
    }

    /// <summary>True when <see cref="SetValue"/> would write something on an item of this type.</summary>
    public static bool CanWrite(Type itemType, string? propertyName)
    {
        var segments = Parse(propertyName);
        if (segments.Length == 0)
            return false;

        var type = itemType;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            var next = StepType(type, segments[i]);
            if (next is null)
                return false;
            type = next;
        }

        var last = segments[^1];
        if (last.Member is not null)
            return GetProperty(type, last.Member)?.CanWrite == true;

        // An indexer's writability depends on the instance (a read-only list, a fixed-size array), so
        // assume yes; WriteIndex ignores a write the instance refuses.
        return true;
    }

    public static Type GetPropertyType(Type itemType, string? propertyName)
    {
        var segments = Parse(propertyName);
        if (segments.Length == 0)
            return typeof(string);

        var type = itemType;
        foreach (var segment in segments)
        {
            var next = StepType(type, segment);
            if (next is null)
                return typeof(string);
            type = next;
        }

        return Nullable.GetUnderlyingType(type) ?? type;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = Justification)]
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = Justification)]
    static Type? StepType(Type type, PathSegment segment)
    {
        if (segment.Member is not null)
            return GetProperty(type, segment.Member)?.PropertyType;

        if (type.IsArray)
            return type.GetElementType();

        // The declared element type of an indexer, if it has one we can see; otherwise unknown.
        var indexer = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.GetIndexParameters().Length == 1);
        return indexer?.PropertyType;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = Justification)]
    static object? ReadIndex(object source, string index)
    {
        try
        {
            if (source is IList list && int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
                return i >= 0 && i < list.Count ? list[i] : null;

            if (source is IDictionary dictionary)
                return dictionary.Contains(index) ? dictionary[index] : null;

            var indexer = FindIndexer(source.GetType(), index, out var key);
            return indexer?.GetValue(source, new[] { key });
        }
        catch (TargetInvocationException)
        {
            // A missing key or an out-of-range index reads as no value, the way a binding treats it.
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = Justification)]
    static void WriteIndex(object owner, string index, object? value)
    {
        try
        {
            if (owner is IList list && int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                if (i >= 0 && i < list.Count && !list.IsReadOnly)
                    list[i] = value;
                return;
            }

            if (owner is IDictionary dictionary)
            {
                if (!dictionary.IsReadOnly)
                    dictionary[index] = value;
                return;
            }

            var indexer = FindIndexer(owner.GetType(), index, out var key);
            if (indexer is not null && indexer.CanWrite)
                indexer.SetValue(owner, ConvertValue(value, indexer.PropertyType), new[] { key });
        }
        catch (Exception ex) when (ex is TargetInvocationException or ArgumentException or NotSupportedException or InvalidCastException)
        {
            // Same as an unknown property: the write is dropped rather than tearing down the commit.
        }
    }

    // An int indexer for a numeric key, then a string one - the same preference a binding has.
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = Justification)]
    static PropertyInfo? FindIndexer(Type type, string index, out object? key)
    {
        var indexers = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 1)
            .ToList();

        if (int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            var byInt = indexers.FirstOrDefault(p => p.GetIndexParameters()[0].ParameterType == typeof(int));
            if (byInt is not null)
            {
                key = number;
                return byInt;
            }
        }

        key = index;
        return indexers.FirstOrDefault(p => p.GetIndexParameters()[0].ParameterType == typeof(string));
    }

    /// <summary>The type of the first non-null value <paramref name="read"/> returns over <paramref name="items"/>.</summary>
    internal static Type? SampleType(IEnumerable<object> items, Func<object, object?> read, int limit = 64)
    {
        foreach (var item in items.Take(limit))
        {
            var value = read(item);
            if (value is not null)
                return Nullable.GetUnderlyingType(value.GetType()) ?? value.GetType();
        }
        return null;
    }

    static object? ConvertValue(object? value, Type targetType)
    {
        if (value is null)
            return null;
        if (targetType.IsInstanceOfType(value))
            return value;

        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

        // An emptied editor means "no value" for a nullable target, not a parse failure.
        if (value is string blank && blank.Length == 0 && (Nullable.GetUnderlyingType(targetType) is not null || !targetType.IsValueType))
            return null;

        try
        {
            if (underlying.IsEnum)
                return value is string s ? Enum.Parse(underlying, s, true) : Enum.ToObject(underlying, value);
            return Convert.ChangeType(value, underlying, System.Globalization.CultureInfo.CurrentCulture);
        }
        catch
        {
            return value;
        }
    }
}

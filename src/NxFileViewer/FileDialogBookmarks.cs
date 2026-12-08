using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Avalonia;

namespace NxFileViewer.Avalonia;

internal static class FileDialogBookmarks
{
    private static IReadOnlyList<(string Path, string Label)> _bookmarks = [];

    internal static IReadOnlyList<(string Path, string Label)> Parse(string? value, Func<string, bool>? directoryExists = null)
    {
        directoryExists ??= Directory.Exists;
        if (string.IsNullOrWhiteSpace(value)) return [];

        var entries = new List<(string Path, string Label)>();
        foreach (var entry in value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split('|', 2, StringSplitOptions.TrimEntries);
            var path = parts[0];
            if (path.Length == 0 || !directoryExists(path) || entries.Any(existing => string.Equals(existing.Path, path, StringComparison.Ordinal))) continue;
            var label = parts.Length == 2 && parts[1].Length > 0 ? parts[1] : Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));
            entries.Add((path, string.IsNullOrWhiteSpace(label) ? path : label));
        }
        return entries;
    }

    internal static void ConfigureDockerQuickLinks()
    {
        if (!OperatingSystem.IsLinux()) return;
        var bookmarks = Parse(Environment.GetEnvironmentVariable("NXFV_BOOKMARKS"));
        if (bookmarks.Count == 0) return;

        // Avalonia's managed file chooser intentionally exposes its quick-link source
        // only internally. Configure that source by reflection so Docker mounts appear
        // in its existing left navigation without replacing the file chooser.
        try
        {
            var assembly = typeof(AvaloniaLocator).Assembly;
            var sourceType = assembly.GetType("Avalonia.Dialogs.Internal.ManagedFileChooserSources")
                ?? Type.GetType("Avalonia.Dialogs.Internal.ManagedFileChooserSources, Avalonia.Dialogs");
            var navigationType = sourceType?.Assembly.GetType("Avalonia.Dialogs.Internal.ManagedFileChooserNavigationItem");
            if (sourceType == null || navigationType == null) return;

            _bookmarks = bookmarks;
            var source = Activator.CreateInstance(sourceType) ?? throw new InvalidOperationException("Cannot create file chooser source.");
            var callback = typeof(FileDialogBookmarks).GetMethod(nameof(GetQuickLinks), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(sourceType, navigationType);
            var delegateType = typeof(Func<,>).MakeGenericType(sourceType, navigationType.MakeArrayType());
            sourceType.GetProperty("GetAllItemsDelegate")!.SetValue(source, Delegate.CreateDelegate(delegateType, callback));

            var locator = typeof(AvaloniaLocator).GetProperty("CurrentMutable", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
            var bind = locator.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Single(method => method.Name == "Bind" && method.IsGenericMethodDefinition && method.GetParameters().Length == 0)
                .MakeGenericMethod(sourceType).Invoke(locator, null)!;
            bind.GetType().GetMethod("ToConstant")!.MakeGenericMethod(sourceType).Invoke(bind, [source]);
        }
        catch (Exception) when (OperatingSystem.IsLinux())
        {
            // A future Avalonia version can change this internal extension point.
            // The normal file picker remains usable in that case.
        }
    }

    private static TNavigation[] GetQuickLinks<TSource, TNavigation>(TSource source)
    {
        var sourceType = typeof(TSource);
        var defaultItems = (TNavigation[]?)sourceType.GetMethod("DefaultGetAllItems", BindingFlags.Public | BindingFlags.Static)!
            .Invoke(null, [source]) ?? [];
        return [.. defaultItems, .. _bookmarks.Select(bookmark => CreateNavigationItem<TNavigation>(bookmark))];
    }

    private static TNavigation CreateNavigationItem<TNavigation>((string Path, string Label) bookmark)
    {
        var item = Activator.CreateInstance<TNavigation>();
        var type = typeof(TNavigation);
        type.GetProperty("DisplayName")!.SetValue(item, bookmark.Label);
        type.GetProperty("Path")!.SetValue(item, bookmark.Path);
        type.GetProperty("ItemType")!.SetValue(item, Enum.Parse(type.Assembly.GetType("Avalonia.Dialogs.Internal.ManagedFileChooserItemType")!, "Folder"));
        return item;
    }
}

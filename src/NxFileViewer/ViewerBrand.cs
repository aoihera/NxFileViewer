using System;
using System.Linq;
using System.Reflection;

namespace NxFileViewer.Avalonia;

internal static class ViewerBrand
{
    internal const string LegacyDataFolderName = "NxFileViewerFork-Daten";
    internal const string LegacyMacDataFolderName = "NxFileViewer Fork";
    internal const string LegacyLogPrefix = "NxFileViewer";

    private static readonly Assembly Assembly = typeof(ViewerBrand).Assembly;
    internal static string DisplayName { get; } = Assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product
        ?? LegacyMacDataFolderName;
    internal static string DataFolderName { get; } = GetMetadata("ViewerDataFolderName", LegacyDataFolderName);
    internal static string MacDataFolderName { get; } = GetMetadata("ViewerMacDataFolderName", LegacyMacDataFolderName);
    internal static string LogPrefix { get; } = GetMetadata("ViewerLogPrefix", LegacyLogPrefix);
    internal static bool IsNxForgeRelease { get; } = GetMetadata("ViewerReleaseSeries", "legacy") == "nxforge";

    private static string GetMetadata(string key, string fallback) =>
        Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == key)?.Value
        ?? fallback;

    internal static bool IsSessionLog(string fileName) =>
        fileName.EndsWith(".log", StringComparison.OrdinalIgnoreCase) &&
        (fileName.StartsWith(LogPrefix + "-", StringComparison.Ordinal) ||
            fileName.StartsWith(LegacyLogPrefix + "-", StringComparison.Ordinal));

    internal static string SessionLogOrder(string fileName) =>
        fileName[(fileName.StartsWith(LogPrefix + "-", StringComparison.Ordinal) ? LogPrefix.Length : LegacyLogPrefix.Length)..];
}

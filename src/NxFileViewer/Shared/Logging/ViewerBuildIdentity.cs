using System;
using System.Linq;
using System.Reflection;

namespace Emignatik.NxFileViewer.Logging;

internal static class ViewerBuildIdentity
{
    private static readonly Assembly Assembly = typeof(ViewerBuildIdentity).Assembly;
    private static string? ReadMetadata(string key) =>
        Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == key)?.Value;

    internal static string InformationalVersion { get; } =
        Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ??
        Assembly.GetName().Version?.ToString() ?? "unknown";
    internal static string SourceId { get; } = Shorten(ReadMetadata("ViewerSourceId"), 20);
    internal static string Commit { get; } = ReadMetadata("ViewerCommit") ?? "";
    internal static string State { get; } = ReadMetadata("ViewerSourceState") ?? "unknown";

    internal static string Display => SourceId.Length == 0 ? InformationalVersion :
        $"source:{SourceId} · commit:{(Commit.Length == 0 ? "—" : Shorten(Commit, 12))}" +
        (State == "dirty" ? " · dirty" : Commit.Length > 0 && State == "unknown" ? " · state:unknown" : "");

    internal static string ReportVersion => SourceId.Length == 0 ? InformationalVersion :
        InformationalVersion.Split('+')[0] + "+" + (Commit.Length == 0 ? "" : "commit." + Commit + ".") +
        "source." + SourceId + (State == "dirty" ? ".dirty" : Commit.Length > 0 && State == "unknown" ? ".state.unknown" : "");

    private static string Shorten(string? value, int length) =>
        value == null ? "" : value[..Math.Min(length, value.Length)];
}

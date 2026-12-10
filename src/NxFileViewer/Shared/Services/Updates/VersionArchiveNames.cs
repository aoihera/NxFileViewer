using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Emignatik.NxFileViewer.Services.Updates;

internal sealed record ArchivedRelease(string? Version, DateTimeOffset? ReleasedAt);

internal static class VersionArchiveNames
{
    internal static DateTimeOffset? ReleaseDate(JsonElement release)
    {
        foreach (var name in new[] { "published_at", "created_at" })
            if (release.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
                value.TryGetDateTimeOffset(out var date)) return date;
        return null;
    }

    internal static string AvailablePath(string directory, string name, string? version, DateTimeOffset date)
    {
        var cleanName = Regex.Replace(name, @"[^A-Za-z0-9._-]", "-").Trim('.', '-');
        if (cleanName.Length == 0) throw new ArgumentException("Missing archive name.", nameof(name));
        var normalized = version?.TrimStart('v', 'V');
        var suffix = normalized != null && normalized.Length <= 64 &&
            Regex.IsMatch(normalized, @"\A[0-9]{1,6}(?:\.[0-9]+)*(?:[-+][A-Za-z0-9.+-]{1,48})?\z")
            ? "-v" + normalized.Replace('+', '-') : "";
        var stem = cleanName + suffix + "-" + date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var path = Path.Combine(directory, stem + ".zip");
        for (var index = 2; File.Exists(path) || Directory.Exists(path); index++)
            path = Path.Combine(directory, stem + "-" + index.ToString(CultureInfo.InvariantCulture) + ".zip");
        return path;
    }
}

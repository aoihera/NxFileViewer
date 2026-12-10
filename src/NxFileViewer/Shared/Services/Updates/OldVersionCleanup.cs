using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Emignatik.NxFileViewer.Services.Updates;

public static class OldVersionCleanup
{
    internal const int BackupLimit = 3;
    private static string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    private static bool Inside(string path, string directory) => Full(path).StartsWith(Full(directory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    internal static bool NoLinks(string path)
    {
        for (var item = Full(path); !string.IsNullOrEmpty(item); item = Path.GetDirectoryName(item))
            if ((File.Exists(item) || Directory.Exists(item)) && (File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0) return false;
        return true;
    }

    internal static bool SafeTree(string directory, bool forDeletion = true)
    {
        if (!NoLinks(directory)) return false;
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0) return false;
            if ((attributes & FileAttributes.Directory) != 0) { if (!SafeTree(entry, forDeletion)) return false; }
            else if (forDeletion)
            {
                if (new FileInfo(entry).Length > 0 && (Path.GetExtension(entry).Equals(".keys", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(entry).Equals("keys.txt", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(entry).Equals("dev_keys.txt", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(entry).Equals("keys.dat", StringComparison.OrdinalIgnoreCase))) return false;
                try { using var probe = File.Open(entry, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
            }
        }
        return true;
    }

    public static IReadOnlyList<string> PluginVersions(string root, params string?[] protectedExecutables)
    {
        root = Full(root);
        if (!Directory.Exists(root) || !NoLinks(root) || protectedExecutables.Length == 0 ||
            string.IsNullOrWhiteSpace(protectedExecutables[0]) || !File.Exists(protectedExecutables[0])) return Array.Empty<string>();
        return Directory.EnumerateDirectories(root).Where(path =>
        {
            var name = Path.GetFileName(path);
            return name.StartsWith("version-", StringComparison.Ordinal) && Guid.TryParseExact(name[8..], "N", out _) &&
                !protectedExecutables.Where(value => !string.IsNullOrWhiteSpace(value)).Any(value => Inside(value!, path)) && SafeTree(path);
        }).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static void DeletePluginVersion(string root, string directory, params string?[] protectedExecutables)
    {
        root = Full(root); directory = Full(directory);
        if (!string.Equals(Path.GetDirectoryName(directory), root, StringComparison.OrdinalIgnoreCase) ||
            !PluginVersions(root, protectedExecutables).Contains(directory, StringComparer.OrdinalIgnoreCase))
            throw new IOException("The plugin version is active, protected, or no longer safe to remove: " + directory);
        Directory.Delete(directory, recursive: true);
    }

    public static IReadOnlyList<string> PackageEngineVersions(string root, string prefix, params string?[] protectedExecutables)
    {
        if (prefix is not ("Rust-" or "Kronos-" or "Desktop-")) throw new ArgumentException("Unknown package component.");
        root = Full(root);
        if (!Directory.Exists(root) || !NoLinks(root)) return Array.Empty<string>();
        return Directory.EnumerateDirectories(root).Where(path =>
        {
            var name = Path.GetFileName(path);
            return name.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(name[prefix.Length..], "N", out _) &&
                File.Exists(Path.Combine(path, "installation.json")) &&
                !protectedExecutables.Where(value => !string.IsNullOrWhiteSpace(value)).Any(value => Inside(value!, path)) && SafeTree(path);
        }).ToArray();
    }
    public static void DeletePackageEngineVersion(string root, string prefix, string path, params string?[] protectedExecutables)
    {
        root = Full(root); path = Full(path);
        if (!string.Equals(Path.GetDirectoryName(path), root, StringComparison.OrdinalIgnoreCase) ||
            !PackageEngineVersions(root, prefix, protectedExecutables).Contains(path, StringComparer.OrdinalIgnoreCase))
            throw new IOException("Package engine directory is active, in use or unsafe to remove.");
        Directory.Delete(path, true);
    }

    internal static IEnumerable<string> ExpiredBackups(IEnumerable<string> newestFirst, string? keep = null)
    {
        var remaining = BackupLimit - (Directory.Exists(keep) ? 1 : 0);
        var protectedPath = keep == null ? null : Full(keep);
        foreach (var backup in newestFirst)
        {
            if (string.Equals(Full(backup), protectedPath, StringComparison.OrdinalIgnoreCase)) continue;
            if (remaining > 0) remaining--;
            else yield return backup;
        }
    }

    internal static void TryTrimBackups(Action trim)
    {
        try { trim(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException)
        { Trace.TraceWarning("Could not remove an old update backup: {0}", error.Message); }
    }

    public static IReadOnlyList<string> ViewerUpdateDirectories(string applicationDirectory)
    {
        var root = Full(Path.Combine(applicationDirectory, "Updates"));
        if (!Directory.Exists(root) || !NoLinks(root)) return Array.Empty<string>();
        string target;
        try { target = Full(ViewerPackageLayout.InstalledExecutable(applicationDirectory)); }
        catch (Exception ex) when (ex is IOException or JsonException or ArgumentException) { return Array.Empty<string>(); }
        if (!File.Exists(target) || !NoLinks(target)) return Array.Empty<string>();
        var backups = new List<string>();
        foreach (var stage in Directory.EnumerateDirectories(root))
        {
            if (!Guid.TryParseExact(Path.GetFileName(stage), "N", out _) || !NoLinks(stage)) continue;
            var completed = Path.Combine(stage, "completed");
            var plan = Path.Combine(stage, "plan.json");
            if (!File.Exists(completed) || !File.Exists(plan) ||
                !SafeTree(stage) ||
                File.Exists(Path.Combine(stage, "error.txt")) || File.Exists(Path.Combine(stage, "new.exe")) ||
                File.GetLastWriteTimeUtc(completed) > DateTime.UtcNow.AddMinutes(-1)) continue;
            if (File.Exists(Path.Combine(stage, "journal.json")))
            {
                try
                {
                    var journal = ViewerRollback.ReadJournal(stage, applicationDirectory);
                    using var packagePlan = JsonDocument.Parse(File.ReadAllText(plan));
                    var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "completed", "install.ps1", "plan.json", "ready", "journal.json", "release.zip" };
                    var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "payload", "backup" };
                    void Allow(string relative)
                    {
                        allowed.Add(relative);
                        for (var parent = Path.GetDirectoryName(relative.Replace('/', Path.DirectorySeparatorChar)); !string.IsNullOrEmpty(parent); parent = Path.GetDirectoryName(parent))
                            directories.Add(parent.Replace('\\', '/'));
                    }
                    foreach (var file in packagePlan.RootElement.GetProperty("Files").EnumerateArray())
                        if (!file.TryGetProperty("Remove", out var remove) || !remove.GetBoolean()) Allow("payload/" + ViewerPackageLayout.Relative(file.GetProperty("Path").GetString()!));
                    if (packagePlan.RootElement.TryGetProperty("Directories", out var listedDirectories))
                        foreach (var value in listedDirectories.EnumerateArray())
                        {
                            var relative = "payload/" + ViewerPackageLayout.Relative(value.GetString()!);
                            directories.Add(relative); Allow(relative + "/.directory-marker"); allowed.Remove(relative + "/.directory-marker");
                        }
                    foreach (var file in journal.Entries.Where(e => e.Existed)) Allow("backup/" + ViewerPackageLayout.Relative(file.Path));
                    string RelativeToStage(string entry) => Path.GetRelativePath(stage, entry).Replace('\\', '/');
                    if (Directory.EnumerateFiles(stage, "*", SearchOption.AllDirectories).Any(file => !allowed.Contains(RelativeToStage(file))) ||
                        Directory.EnumerateDirectories(stage, "*", SearchOption.AllDirectories).Any(directory => !directories.Contains(RelativeToStage(directory)))) continue;
                    backups.Add(stage);
                }
                catch (Exception ex) when (ex is IOException or JsonException or ArgumentException or KeyNotFoundException or InvalidOperationException or UnauthorizedAccessException) { }
                continue;
            }
            var knownFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "completed", "install.ps1", "plan.json", "ready", "previous.exe", "release.zip" };
            if (Directory.EnumerateDirectories(stage).Any() || Directory.EnumerateFiles(stage).Any(file => !knownFiles.Contains(Path.GetFileName(file)))) continue;
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(plan));
                if (json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("Target", out var value) && value.ValueKind == JsonValueKind.String &&
                    string.Equals(Full(value.GetString()!), target, StringComparison.OrdinalIgnoreCase)) backups.Add(stage);
            }
            catch (JsonException) { }
            catch (ArgumentException) { }
        }
        return backups.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static void DeleteViewerUpdates(string applicationDirectory, IReadOnlyList<string> confirmedPaths)
    {
        foreach (var path in confirmedPaths)
        {
            // Recheck completion and exact paths immediately before each deletion.
            if (!ViewerUpdateDirectories(applicationDirectory).Contains(Full(path), StringComparer.OrdinalIgnoreCase))
                throw new IOException("The update directory is no longer safe to remove: " + path);
            Directory.Delete(Full(path), recursive: true);
        }
    }
}

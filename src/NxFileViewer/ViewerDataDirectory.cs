using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NxFileViewer.Avalonia.Updates;

namespace NxFileViewer.Avalonia;

internal static class ViewerDataDirectory
{
    internal static string DataFolderName => ViewerBrand.DataFolderName;
    internal const string UpdateRestartLocationVariable = "NXFILEVIEWER_UPDATE_DATA_DIRECTORY";

    private static string? AppImagePath => OperatingSystem.IsLinux() ? Environment.GetEnvironmentVariable("APPIMAGE") : null;
    private static readonly Lazy<string> DefaultRoot = new(() => AvaloniaAppUpdater.GetRunningMacBundle() != null
        ? GetMacBundleDataRoot()
        : ResolveRoot(OperatingSystem.IsLinux(), AppImagePath, AppContext.BaseDirectory, OperatingSystem.IsWindows()));

    internal static bool IsAppImage => !string.IsNullOrEmpty(AppImagePath);
    internal static bool HasDataDirectoryOverride => AppContext.GetData("NxFileViewer.DataDirectory") is string;
    private static string? _activeRoot;
    internal static string Root => AppContext.GetData("NxFileViewer.DataDirectory") as string ?? _activeRoot ?? DefaultRoot.Value;
    internal static string NewRoot => GetNewRoot(AppImagePath, AppContext.BaseDirectory);
    internal static string PortableRoot => AvaloniaAppUpdater.GetRunningMacBundle() is { } bundle
        ? Path.Combine(Path.GetDirectoryName(bundle)!, DataFolderName)
        : NewRoot;
    internal static string DocumentsRoot
    {
        get
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments,
                Environment.SpecialFolderOption.DoNotVerify);
            return Path.Combine(Path.IsPathFullyQualified(documents) ? documents :
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents"), DataFolderName);
        }
    }

    private static string LocalUserDirectory
    {
        get
        {
            var local = OperatingSystem.IsLinux() ? Environment.GetEnvironmentVariable("XDG_DATA_HOME") :
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                    Environment.SpecialFolderOption.DoNotVerify);
            if (!string.IsNullOrEmpty(local) && Path.IsPathFullyQualified(local)) return local;
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!Path.IsPathFullyQualified(home)) throw new IOException("The user folder could not be located.");
            return OperatingSystem.IsWindows() ? Path.Combine(home, "AppData", "Local") :
                Path.Combine(home, ".local", "share");
        }
    }

    internal static string UserDataRoot => OperatingSystem.IsMacOS() ? GetMacBundleDataRoot() :
        Path.Combine(LocalUserDirectory, DataFolderName);

    internal static (string Id, string Path)[] Locations =>
        [("portable", PortableRoot), ("documents", DocumentsRoot), ("local", UserDataRoot)];

    private static string[] LegacyLocations => Locations.Select(location => Path.Combine(
        Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(location.Path))!,
        location.Id == "local" && OperatingSystem.IsMacOS() ? ViewerBrand.LegacyMacDataFolderName : ViewerBrand.LegacyDataFolderName))
        .ToArray();

    private static StringComparer PathComparer => OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    internal static string[] ExistingLocations => Locations.Select(location => location.Path).Concat(LegacyLocations)
        .Distinct(PathComparer).Where(Directory.Exists).ToArray();

    internal static bool IsActiveLocation(string path) => PathsEqual(Root, path);

    internal static bool IsDedicatedLocation(string path) =>
        Locations.Any(location => PathsEqual(path, location.Path)) || LegacyLocations.Any(legacy => PathsEqual(path, legacy));

    internal static void RemoveUnselectedLocations(string selected, string[] paths)
    {
        var existing = ExistingLocations;
        if (!existing.Contains(selected, PathComparer)) throw new DirectoryNotFoundException(selected);
        foreach (var path in paths)
        {
            if (!existing.Contains(path, PathComparer) || PathsEqual(selected, path) ||
                ContainsPath(selected, path) || ContainsPath(path, selected) ||
                paths.Any(other => other != path && ContainsPath(path, other)))
                throw new IOException("Cannot safely remove data folder: " + path);
        }
        ViewerDataMigration.EnsureUnlinkedPath(selected);
        foreach (var path in paths)
            ViewerDataMigration.EnsureUnlinkedPath(path);
        foreach (var path in paths)
            Directory.Delete(path, recursive: true);
    }

    private static bool ContainsPath(string directory, string path)
    {
        if (OperatingSystem.IsMacOS())
        {
            directory = directory.ToUpperInvariant().Normalize();
            path = path.ToUpperInvariant().Normalize();
        }
        var relative = Path.GetRelativePath(directory, path);
        return !Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    private static string SelectionFile
    {
        get
        {
            var preferenceRoot = Path.Combine(Path.GetDirectoryName(PortableRoot)!, ViewerBrand.LegacyDataFolderName);
            var identity = OperatingSystem.IsWindows() ? preferenceRoot.ToUpperInvariant() : preferenceRoot;
            var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
            var preferences = OperatingSystem.IsMacOS()
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Preferences", "NxFileViewer Fork")
                : Path.Combine(LocalUserDirectory, "NxFileViewer Fork");
            return Path.Combine(preferences, "DataLocations", id + ".txt");
        }
    }

    private static string LegacyMacSelectionFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        "NxFileViewer Fork", "DataLocations", Path.GetFileName(SelectionFile));

    private static string PendingMoveFile
    {
        get
        {
            var path = SelectionFile + ".move";
            if (OperatingSystem.IsMacOS() && !File.Exists(path) && File.Exists(LegacyMacSelectionFile + ".move"))
                return LegacyMacSelectionFile + ".move";
            return path;
        }
    }

    internal static bool NeedsLocationChoice =>
        AppContext.GetData("NxFileViewer.DataDirectory") is not string &&
        ExistingLocations.Length > 1;

    internal static string? UpdateRestartLocation()
    {
        var previous = Environment.GetEnvironmentVariable(UpdateRestartLocationVariable);
        return previous == null ? null : ExistingLocations.FirstOrDefault(path => PathsEqual(path, previous));
    }

    private static string ResolveLocation(string id) =>
        Locations.FirstOrDefault(location => location.Id == id).Path ??
        throw new IOException("Invalid NxFileViewer data location preference.");

    private static string LocationId(string root) =>
        Locations.FirstOrDefault(location => PathsEqual(root, location.Path)).Id ??
        throw new IOException("Invalid NxFileViewer data folder: " + root);

    private static void WritePreference(string path, string value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, value);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    internal static bool HasPendingMove => File.Exists(PendingMoveFile);

    internal static void ScheduleMove(string destination) =>
        WritePreference(PendingMoveFile, JsonSerializer.Serialize(new PendingMove(Root, LocationId(destination), RemoveLegacy: true)));

    internal static void ScheduleLegacyMigration(string source, string destination, bool required = false)
    {
        if (PathsEqual(source, destination)) throw new IOException("Cannot migrate data to the same folder.");
        WritePreference(PendingMoveFile, JsonSerializer.Serialize(new PendingMove(source, LocationId(destination),
            RemoveLegacy: true, Merge: true, Required: required)));
    }

    private sealed record PendingMove(string Source, string Destination, bool RemoveLegacy = false, bool Merge = false, bool Required = false);
    internal static void CancelPendingMove() => File.Delete(PendingMoveFile);
    internal static bool PendingMoveRequired
    {
        get
        {
            try { return HasPendingMove && ReadPendingMove(PendingMoveFile).Required; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return false; }
        }
    }

    private static PendingMove ReadPendingMove(string file)
    {
        var saved = File.ReadAllText(file);
        return (saved.StartsWith('{') ? JsonSerializer.Deserialize<PendingMove>(saved) :
            new PendingMove(saved, PathsEqual(saved, PortableRoot) ? "documents" : "portable")) ??
            throw new IOException("Invalid NxFileViewer data move.");
    }

    internal enum MovePhase { Copying, RemovingOriginals, MovingFolder }
    internal sealed record MoveResult(string Destination, bool MovedFolder, int Copied, int Removed, int Retained);

    internal static MoveResult? ApplyPendingMove(Action<MovePhase> report)
    {
        if (AppContext.GetData("NxFileViewer.DataDirectory") is string || !HasPendingMove) return null;
        var pendingFile = PendingMoveFile;
        var move = ReadPendingMove(pendingFile);
        var source = move.Source;
        var destination = ResolveLocation(move.Destination);
        if (PathsEqual(source, destination) || ContainsPath(destination, source))
            throw new IOException("Cannot migrate data to the same folder.");
        var result = new MoveResult(destination, false, 0, 0, 0);
        if (Directory.Exists(source))
        {
            var dedicatedSource = IsDedicatedLocation(source) && !move.Merge;
            if (!move.Merge && Directory.Exists(destination) && (dedicatedSource || !ViewerDataMigration.WasCopied(source, destination)))
                throw new IOException("Destination already exists: " + destination);
            if (dedicatedSource)
            {
                report(MovePhase.MovingFolder);
                ViewerDataMigration.MoveDirectory(source, destination);
                result = result with { MovedFolder = true };
            }
            else
            {
                report(MovePhase.Copying);
                var (copied, _) = ViewerDataMigration.Copy(source, destination);
                result = result with { Copied = copied };
                if (move.RemoveLegacy)
                {
                    report(MovePhase.RemovingOriginals);
                    var (removed, retained) = ViewerDataMigration.RemoveMigratedFiles(source, destination);
                    result = result with { Removed = removed, Retained = retained };
                    if (IsDedicatedLocation(source) && !Directory.EnumerateFileSystemEntries(source).Any())
                        Directory.Delete(source);
                }
            }
        }
        else if (!Directory.Exists(destination)) throw new DirectoryNotFoundException(source);
        MigratedDataPaths.Repair(destination, [source]);
        if (move.Merge && move.RemoveLegacy) ViewerDataMigration.RecordCleanup(source, destination);
        File.Delete(pendingFile);
        return result;
    }

    internal static string GetMacBundleDataRoot()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Path.IsPathFullyQualified(home)) throw new IOException("The macOS user folder could not be located.");
        return Path.Combine(home, "Library", "Application Support", ViewerBrand.MacDataFolderName);
    }

    internal static void InitializeData(string? choice)
    {
        if (AppContext.GetData("NxFileViewer.DataDirectory") is string) return;
        var bundle = AvaloniaAppUpdater.GetRunningMacBundle();
        var existing = choice ?? ExistingLocations.FirstOrDefault();
        var root = existing ?? (IsInstalledMacBundle(bundle) ? DocumentsRoot :
            OperatingSystem.IsMacOS() ? PortableRoot : DefaultRoot.Value);
        if (choice != null && !Directory.Exists(root))
            throw new DirectoryNotFoundException(root);
        if (existing == null && IsDedicatedLocation(root))
        {
            foreach (var candidate in new[] { root, DocumentsRoot, UserDataRoot }.Distinct(PathComparer))
            {
                try
                {
                    EnsureWritable(candidate);
                    root = candidate;
                    break;
                }
                catch (Exception error) when ((error is IOException or UnauthorizedAccessException) &&
                    !PathsEqual(candidate, UserDataRoot))
                {
                    // A fresh location can fall back to user storage.
                }
            }
        }
        if (bundle != null)
            MigrateMacBundleData(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), root);
        else Directory.CreateDirectory(root);
        MigratedDataPaths.Repair(root, Locations.Select(location => location.Path).Concat(LegacyLocations)
            .Append(Path.GetDirectoryName(PortableRoot)!)
            .Append(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))
            .Where(path => !PathsEqual(path, root)).Distinct(PathComparer).ToArray());
        Emignatik.NxFileViewer.Services.TitleDbSources.MigrateLegacyCatalogs(
            Emignatik.NxFileViewer.Services.ApplicationDataPaths.TitleDb(root));
        Emignatik.NxFileViewer.Services.UsageStatisticsService.MigrateLocalState(root);
        foreach (var plugin in Emignatik.NxFileViewer.Services.Updates.PluginVersionStorage.ManagedComponents(root))
            Emignatik.NxFileViewer.Services.Updates.OldVersionCleanup.TryTrimBackups(plugin.RemoveObsoletePointers);
        _activeRoot = root;
    }

    private static void EnsureWritable(string root)
    {
        Directory.CreateDirectory(root);
        using var probe = new FileStream(Path.Combine(root, ".write-" + Guid.NewGuid().ToString("N")),
            FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
    }

    private static bool IsInstalledMacBundle(string? bundle)
    {
        if (bundle == null) return false;
        var parent = Path.GetDirectoryName(bundle)!;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return PathsEqual(parent, "/Applications") || PathsEqual(parent, Path.Combine(home, "Applications"));
    }

    internal static void MigrateMacBundleData(string source, string destination)
    {
        if (ViewerDataMigration.HasData(source) && !ViewerDataMigration.WasCopied(source, destination))
            ViewerDataMigration.Copy(source, destination);
        Directory.CreateDirectory(destination);
    }

    internal static string ResolveRoot(bool isLinux, string? appImagePath, string programDirectory, bool isWindows = false)
    {
        if (!isLinux && !isWindows) return programDirectory;
        var destination = GetNewRoot(isLinux ? appImagePath : null, programDirectory);
        var legacy = Path.Combine(Path.GetDirectoryName(destination)!, ViewerBrand.LegacyDataFolderName);
        if (!Directory.Exists(destination) && Directory.Exists(legacy)) return legacy;
        return !Directory.Exists(destination) && ViewerDataMigration.HasData(Path.GetDirectoryName(destination)!)
            ? Path.GetDirectoryName(destination)!
            : destination;
    }

    private static string GetNewRoot(string? appImagePath, string programDirectory)
    {
        var directory = appImagePath != null && Path.IsPathFullyQualified(appImagePath)
            ? Path.GetDirectoryName(appImagePath) ?? programDirectory
            : programDirectory;
        return Path.Combine(directory, DataFolderName);
    }

    internal static string? MigrationSource(bool forStartup = false)
    {
        if ((!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()) ||
            AppContext.GetData("NxFileViewer.DataDirectory") is string) return null;
        if (!PathsEqual(Root, PortableRoot) && IsDedicatedLocation(Root)) return null;

        var program = Path.GetDirectoryName(NewRoot)!;
        if (!PathsEqual(Root, NewRoot) && Eligible(Root)) return Root;
        if (Eligible(program)) return program;
        if (!OperatingSystem.IsLinux()) return null;

        var home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        return new[] { Path.Combine(home, DataFolderName), Path.Combine(home, "NxFileViewerFork") }
            .FirstOrDefault(source => !PathsEqual(source, NewRoot) && Eligible(source));

        bool Eligible(string source) => ViewerDataMigration.HasData(source) &&
            (!forStartup || !Locations.Any(location => ViewerDataMigration.WasCleaned(source, location.Path)));
    }

    private static bool PathsEqual(string left, string right) => PathComparer.Equals(
        Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right));
}

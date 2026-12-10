using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace Emignatik.NxFileViewer.Services.Updates;

public sealed partial class PluginVersionStorage
{
    private sealed record Archive(string File, string Entry, PluginInstallation Installation, DateTimeOffset SavedAt, string? Sha256 = null);
    private sealed record ComponentVersions(string Active, PluginInstallation Installation, Archive[] Backups);
    private sealed record Catalog(int SchemaVersion, Dictionary<string, ComponentVersions> Plugins);

    private string Owner => Path.GetDirectoryName(Pointer)!;
    private string Active => Path.Combine(Owner, "active");
    private string Backups => Path.Combine(Owner, "Backups");
    private string Component => Path.GetRelativePath(CatalogDirectory, Owner).Replace('\\', '/');
    private string CatalogPath => Path.Combine(CatalogDirectory, "plugin-versions.json");
    private string CatalogDirectory
    {
        get
        {
            for (var directory = new DirectoryInfo(Owner); directory != null; directory = directory.Parent)
                if (directory.Name.Equals("Plugins", StringComparison.OrdinalIgnoreCase)) return directory.FullName;
            return Root;
        }
    }

    private Catalog ReadCatalog()
    {
        if (!File.Exists(CatalogPath)) return new(1, new(StringComparer.Ordinal));
        if (!OldVersionCleanup.NoLinks(CatalogPath)) throw new IOException("Linked plugin catalog is not supported.");
        var catalog = JsonSerializer.Deserialize<Catalog>(File.ReadAllText(CatalogPath));
        return catalog is { SchemaVersion: 1, Plugins: not null } ? catalog : throw new InvalidDataException("Invalid plugin catalog.");
    }

    private FileStream LockCatalog()
    {
        Directory.CreateDirectory(CatalogDirectory);
        var file = Path.Combine(CatalogDirectory, ".plugin-versions.lock");
        if (!OldVersionCleanup.NoLinks(file)) throw new IOException("Linked plugin catalog is not supported.");
        return new(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private string ResolveCatalogPath(string relative) => Inside(Path.GetFullPath(relative, CatalogDirectory));
    private string CatalogRelativePath(string path) => Path.GetRelativePath(CatalogDirectory, path).Replace('\\', '/');
    private string ResolveArchive(Archive archive)
    {
        var path = ResolveCatalogPath(archive.File);
        if (!string.Equals(Path.GetDirectoryName(path), Backups, StringComparison.OrdinalIgnoreCase) ||
            !Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase) ||
            !OldVersionCleanup.NoLinks(path)) throw new InvalidDataException("Invalid plugin backup path.");
        return path;
    }

    private string InstallationDirectory(string entry)
    {
        var path = Inside(entry);
        if (IsInside(path, Active)) return Active;
        var name = Path.GetRelativePath(Root, path).Split(Path.DirectorySeparatorChar, 2)[0];
        return Path.Combine(Root, name);
    }

    private static bool IsInside(string path, string folder) =>
        string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    internal bool IsLegacyManagedPath(string selected)
    {
        if (!Path.IsPathFullyQualified(selected)) return false;
        var full = Path.GetFullPath(selected);
        if (!IsInside(full, Root) || full == Root || IsInside(full, Active)) return false;
        var name = Path.GetFileName(InstallationDirectory(full));
        var prefix = Owner == Root ? "version-" : Path.GetFileName(Owner) + "-";
        return name.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(name[prefix.Length..], "N", out _);
    }

    internal bool HasArchivedBackup()
    {
        var catalog = ReadCatalog();
        return catalog.Plugins.TryGetValue(Component, out var current) && current.Backups.Any(archive => File.Exists(ResolveArchive(archive)));
    }

    internal string[] ArchivedBackups()
    {
        var catalog = ReadCatalog();
        return catalog.Plugins.TryGetValue(Component, out var current)
            ? current.Backups.Select(ResolveArchive).Where(File.Exists).ToArray() : [];
    }

    internal bool IsModern => ReadCatalog().Plugins.ContainsKey(Component);

    internal void RemoveObsoletePointers()
    {
        if (!File.Exists(Pointer) && (Owner == Root || !File.Exists(LegacyPointer))) return;
        if (!IsModern || Read() is not { } current ||
            (!File.Exists(current.Current) && !Directory.Exists(current.Current))) return;
        using var locked = LockCatalog();
        RemoveLegacyPointers();
    }

    private void RemoveLegacyPointers()
    {
        if (File.Exists(Pointer) && OldVersionCleanup.NoLinks(Pointer)) File.Delete(Pointer);
        if (Owner == Root) return;
        if (File.Exists(LegacyPointer) && OldVersionCleanup.NoLinks(LegacyPointer)) File.Delete(LegacyPointer);
    }

    private string LegacyPointer => Path.Combine(Root, Path.GetFileName(Owner) + "-active.json");

    internal static IEnumerable<PluginVersionStorage> ManagedComponents(string dataRoot)
    {
        var plugins = Path.Combine(dataRoot, "Plugins");
        foreach (var name in new[] { "NSZ", "NxNandManager", "NXPress" })
        {
            var root = Path.Combine(plugins, name);
            yield return new(root, Path.Combine(root, "active.json"));
        }
        var engines = Path.Combine(plugins, "PackageEngines");
        foreach (var name in new[] { "Rust", "Kronos", "Desktop" })
            yield return new(engines, Path.Combine(engines, name, "active.json"));
    }

    internal bool CanMigrateLegacyInstallation()
    {
        if (IsModern || ReadLegacyCandidate() is not { } candidate || !IsLegacyManagedPath(candidate.Paths.Current)) return false;
        var current = candidate.Paths.Current;
        return (File.Exists(current) || Directory.Exists(current)) &&
            (EntryMetadata(current) != null || LegacyRepository() != null);
    }

    internal string? RelocatedLegacyPath(string path)
    {
        if (!IsLegacyManagedPath(path) || !Directory.Exists(Active)) return null;
        var relative = Path.GetRelativePath(InstallationDirectory(path), path);
        var replacement = Path.GetFullPath(relative, Active);
        return IsInside(replacement, Active) && (File.Exists(replacement) || Directory.Exists(replacement)) ? replacement : null;
    }

    internal string Publish(string entry, PluginInstallation installation)
    {
        using var locked = LockCatalog();
        return PublishLocked(ReadCatalog(), entry, installation);
    }

    private string PublishLocked(Catalog catalog, string entry, PluginInstallation installation, Archive? restored = null,
        PluginVersionPointers? legacyState = null)
    {
        var staged = InstallationDirectory(entry);
        var relativeEntry = Path.GetRelativePath(staged, Inside(entry));
        var activeEntry = Path.GetFullPath(relativeEntry, Active);
        if (!IsInside(activeEntry, Active) || (!File.Exists(entry) && !Directory.Exists(entry)) ||
            !Directory.Exists(staged) || !OldVersionCleanup.SafeTree(staged, forDeletion: false))
            throw new IOException("The staged plugin path is missing or contains a symbolic link.");
        var stagingTimestamp = Directory.GetLastWriteTimeUtc(staged);
        var previous = legacyState ?? Read();
        catalog.Plugins.TryGetValue(Component, out var existing);
        var archives = new List<Archive>(existing?.Backups ?? []);
        var remove = new List<string>();
        var previousDirectory = previous == null ? null : InstallationDirectory(previous.Current);
        var retired = Path.Combine(Owner, ".previous-" + Guid.NewGuid().ToString("N"));
        var liveMoved = false;
        var stageMoved = false;
        try
        {
            if (previousDirectory != null && previousDirectory != staged && Directory.Exists(previousDirectory))
            {
                var previousInstallation = EntryMetadata(previous!.Current) ?? new PluginInstallation(installation.Repository);
                var backup = CreateArchive(previousDirectory, previous.Current, previousInstallation);
                archives.Insert(0, backup);
                remove.Add(ResolveArchive(backup));
            }
            if (existing == null && previous?.Previous is { } legacy && Directory.Exists(InstallationDirectory(legacy)) &&
                InstallationDirectory(legacy) != staged && InstallationDirectory(legacy) != previousDirectory)
            {
                var backup = CreateArchive(InstallationDirectory(legacy), legacy,
                    EntryMetadata(legacy) ?? new PluginInstallation(installation.Repository));
                archives.Add(backup);
                remove.Add(ResolveArchive(backup));
            }
            if (staged != Active)
            {
                Directory.CreateDirectory(Owner);
                if (Directory.Exists(Active))
                {
                    if (previousDirectory != Active) throw new IOException("The active plugin directory is already occupied.");
                    Directory.Move(Active, retired);
                    liveMoved = true;
                }
                MoveIntoActiveDirectory(staged);
                stageMoved = true;
            }
            catalog.Plugins[Component] = new(CatalogRelativePath(activeEntry), installation,
                archives.Where(archive => archive != restored).ToArray());
            AtomicWrite(CatalogPath, catalog);
        }
        catch
        {
            if (stageMoved) Directory.Move(Active, staged);
            if (liveMoved) Directory.Move(retired, Active);
            foreach (var archive in remove) OldVersionCleanup.TryTrimBackups(() => File.Delete(archive));
            throw;
        }

        if (liveMoved) DeleteVersion(retired);
        else if (previousDirectory != null && previousDirectory != staged && previousDirectory != Active) DeleteVersion(previousDirectory);
        if (existing == null && previous?.Previous is { } prior)
        {
            var folder = InstallationDirectory(prior);
            if (folder != staged && folder != Active && folder != previousDirectory && Directory.Exists(folder)) DeleteVersion(folder);
        }
        OldVersionCleanup.TryTrimBackups(() => ArchiveLegacyVersions(catalog, relativeEntry, installation, stagingTimestamp));
        if (restored != null) OldVersionCleanup.TryTrimBackups(() => File.Delete(ResolveArchive(restored)));
        OldVersionCleanup.TryTrimBackups(() => LimitArchives(catalog));
        OldVersionCleanup.TryTrimBackups(RemoveLegacyPointers);
        return activeEntry;
    }

    private void MoveIntoActiveDirectory(string staged)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                Directory.Move(staged, Active);
                return;
            }
            catch (Exception error) when (OperatingSystem.IsWindows() && attempt < 4 &&
                (error is UnauthorizedAccessException || error is IOException && (error.HResult & 0xFFFF) is 5 or 32 or 33) &&
                Directory.Exists(staged) && !Directory.Exists(Active) && !File.Exists(Active))
            {
                Thread.Sleep(150 * (attempt + 1));
            }
        }
    }

    private static PluginInstallation? EntryMetadata(string entry) =>
        Metadata(Directory.Exists(entry) ? entry : Path.GetDirectoryName(entry)!);

    private Archive CreateArchive(string folder, string entry, PluginInstallation installation)
    {
        if (!OldVersionCleanup.SafeTree(folder)) throw new IOException("Plugin backup contains linked, locked or private files: " + folder);
        Directory.CreateDirectory(Backups);
        if (!OldVersionCleanup.NoLinks(Backups)) throw new IOException("Linked plugin backup directory is not supported.");
        var date = installation.ReleasedAt ?? new DateTimeOffset(Directory.GetLastWriteTimeUtc(folder));
        var file = VersionArchiveNames.AvailablePath(Backups, Path.GetFileName(Owner), installation.Version, date);
        try
        {
            ZipFile.CreateFromDirectory(folder, file, CompressionLevel.Fastest, includeBaseDirectory: false);
            using var zip = ZipFile.OpenRead(file);
            var relative = Path.GetRelativePath(folder, entry);
            if (relative != "." && zip.GetEntry(relative.Replace('\\', '/')) == null)
                throw new InvalidDataException("The plugin backup ZIP is missing its executable.");
            using var input = File.OpenRead(file);
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
            return new(CatalogRelativePath(file), relative.Replace('\\', '/'), installation, DateTimeOffset.UtcNow, hash);
        }
        catch { File.Delete(file); throw; }
    }

    private void ArchiveLegacyVersions(Catalog catalog, string entry, PluginInstallation active, DateTime activeTimestamp)
    {
        var component = catalog.Plugins[Component];
        var prefix = Owner == Root ? "version-" : Path.GetFileName(Owner) + "-";
        foreach (var directory in Directory.EnumerateDirectories(Root, prefix + "*").OrderByDescending(Directory.GetLastWriteTimeUtc))
        {
            var name = Path.GetFileName(directory);
            if (!Guid.TryParseExact(name[prefix.Length..], "N", out _) ||
                Directory.GetLastWriteTimeUtc(directory) >= activeTimestamp || !OldVersionCleanup.SafeTree(directory)) continue;
            var oldEntry = Path.GetFullPath(entry, directory);
            var metadata = EntryMetadata(oldEntry);
            if (metadata?.Repository != active.Repository || (!File.Exists(oldEntry) && !Directory.Exists(oldEntry))) continue;
            var archive = CreateArchive(directory, oldEntry, metadata);
            component = component with { Backups = [.. component.Backups, archive] };
            catalog.Plugins[Component] = component;
            try { AtomicWrite(CatalogPath, catalog); }
            catch { File.Delete(ResolveArchive(archive)); throw; }
            DeleteVersion(directory);
        }
    }

    private void LimitArchives(Catalog catalog)
    {
        var state = catalog.Plugins[Component];
        var kept = state.Backups.Where(archive => File.Exists(ResolveArchive(archive))).ToList();
        foreach (var backup in kept.Skip(OldVersionCleanup.BackupLimit).ToArray())
            OldVersionCleanup.TryTrimBackups(() =>
            {
                File.Delete(ResolveArchive(backup));
                kept.Remove(backup);
            });
        catalog.Plugins[Component] = state with { Backups = kept.ToArray() };
        AtomicWrite(CatalogPath, catalog);
    }

    private static void DeleteVersion(string directory) => OldVersionCleanup.TryTrimBackups(() =>
    {
        if (OldVersionCleanup.SafeTree(directory)) Directory.Delete(directory, recursive: true);
    });

    internal string RestoreArchivedBackup()
    {
        using var locked = LockCatalog();
        var catalog = ReadCatalog();
        if (!catalog.Plugins.TryGetValue(Component, out var current)) throw new InvalidDataException("No plugin backup available.");
        var backup = current.Backups.FirstOrDefault(item => File.Exists(ResolveArchive(item))) ??
            throw new InvalidDataException("No plugin backup available.");
        var staged = Path.Combine(Root, ".restore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staged);
        try
        {
            var path = ResolveArchive(backup);
            if (backup.Sha256 != null)
            {
                using var archive = File.OpenRead(path);
                if (Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(archive)) != backup.Sha256)
                    throw new InvalidDataException("Plugin backup ZIP SHA-256 mismatch.");
            }
            ZipFile.ExtractToDirectory(path, staged);
            var entry = Path.GetFullPath(backup.Entry, staged);
            if (!IsInside(entry, staged) || (!File.Exists(entry) && !Directory.Exists(entry)))
                throw new InvalidDataException("Invalid plugin backup executable.");
            if (File.Exists(entry))
            {
                VerifyExecutable(entry);
                var fingerprint = backup.Installation.ExecutableDigest ?? backup.Installation.Sha256;
                if (!string.IsNullOrEmpty(fingerprint))
                {
                    if (fingerprint.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) fingerprint = fingerprint[7..];
                    using var executable = File.OpenRead(entry);
                    var actual = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(executable));
                    if (!actual.Equals(fingerprint, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Plugin backup executable SHA-256 mismatch.");
                }
            }
            return PublishLocked(catalog, entry, backup.Installation, restored: backup);
        }
        finally
        {
            if (Directory.Exists(staged)) DeleteVersion(staged);
        }
    }

    internal bool RemoveArchivedBackup(string path)
    {
        using var locked = LockCatalog();
        var catalog = ReadCatalog();
        if (!catalog.Plugins.TryGetValue(Component, out var current)) return false;
        var backup = current.Backups.FirstOrDefault(item => string.Equals(ResolveArchive(item), path, StringComparison.OrdinalIgnoreCase));
        if (backup == null) return false;
        File.Delete(ResolveArchive(backup));
        catalog.Plugins[Component] = current with { Backups = current.Backups.Where(item => item != backup).ToArray() };
        AtomicWrite(CatalogPath, catalog);
        return true;
    }

    internal void MigrateLegacyInstallation()
    {
        using var locked = LockCatalog();
        if (!CanMigrateLegacyInstallation() || ReadLegacyCandidate() is not { } candidate) return;
        var state = candidate.Paths;
        var metadata = EntryMetadata(state.Current) ?? new PluginInstallation(LegacyRepository()!, candidate.Version,
            ReleasedAt: Directory.GetLastWriteTimeUtc(InstallationDirectory(state.Current)));
        if (File.Exists(state.Current)) EnsureMetadata(state.Current, metadata);
        if (state.Previous is { } previous && File.Exists(previous) && EntryMetadata(previous) == null)
            EnsureMetadata(previous, new(metadata.Repository, candidate.PreviousVersion));
        PublishLocked(ReadCatalog(), state.Current, metadata, legacyState: state);
    }

    private string? LegacyRepository() => Path.GetFileName(Owner) switch
    {
        "NSZ" => ExternalSources.Current.NszRepository,
        "NxNandManager" => ExternalSources.Current.NandRepository,
        "NXPress" => ExternalSources.Current.NxPressRepository,
        "Rust" => ExternalSources.Current.RustPackageRepository,
        "Kronos" => ExternalSources.Current.KronosPackageRepository,
        "Desktop" => ExternalSources.Current.RustDesktopRepository,
        _ => null
    };

    private sealed record LegacyCandidate(PluginVersionPointers Paths, string? Version, string? PreviousVersion);

    private LegacyCandidate? ReadLegacyCandidate()
    {
        var file = File.Exists(Pointer) ? Pointer : LegacyPointer;
        if (!File.Exists(file) || !OldVersionCleanup.NoLinks(file)) return null;
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (root.TryGetProperty("SchemaVersion", out _))
            return Read() is { } paths ? new(paths, null, null) : null;
        var current = Text("Executable") ?? Text("Current");
        var previous = Text("PreviousExecutable") ?? Text("Previous");
        if (string.IsNullOrWhiteSpace(current)) return null;
        return new(new(Inside(Path.GetFullPath(current, Root)),
            previous == null ? null : Inside(Path.GetFullPath(previous, Root))), Text("Version"), Text("PreviousVersion"));

        string? Text(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;
    }
}

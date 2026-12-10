using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Emignatik.NxFileViewer.Services.Updates;

namespace NxFileViewer.Avalonia.Updates;

internal static partial class AvaloniaAppUpdater
{
    private const string BackupManifest = "backup-pending.json";
    private const string CompletedBackup = "backup-complete.json";
    private static readonly string[] UpdateExecutables =
        ["NxFileViewer", "NxFileViewer.exe", "NxFileViewerFork.Avalonia", "NxFileViewerFork.Avalonia.exe", "NxFileViewerFork", "NxFileViewerFork.exe"];
    private static string[] UpdateNames(string executable) => IsAppImageName(executable) ? [executable] : [executable, ManifestName, LegacyManifestName, "LICENSE.txt", "start.sh", "install-shortcut.sh", "nxfv-icon.png", "nxfileviewer-package.json"];
    private static string NewStagePath(string root) => Path.Combine(root, "update-" + Guid.NewGuid().ToString("N"));
    private static bool IsStageName(string path) => Regex.IsMatch(Path.GetFileName(path), @"\A(?:update|avalonia)-[a-f0-9]{32}\z");
    private static FileStream OpenUpdateLock(string updates) =>
        new(Path.Combine(updates, "update.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    private static string UpdateDirectory(string install, string? dataRoot)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(install));
        if (dataRoot == null || SameUpdatePath(path, dataRoot)) return Path.Combine(path, "Updates");
        var identity = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path;
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        return Path.Combine(Path.GetFullPath(dataRoot), "Updates", id);
    }

    private static bool SameUpdatePath(string first, string second) => string.Equals(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    private static IEnumerable<string> UpdateDirectories(string install, string? dataRoot)
    {
        var legacy = UpdateDirectory(install, null);
        var current = UpdateDirectory(install, dataRoot);
        yield return current;
        if (!SameUpdatePath(current, legacy)) yield return legacy;
    }

    internal static string[] CompletedStages(string install, string? dataRoot = null) =>
        UpdateDirectories(install, dataRoot).SelectMany(CompletedStagesIn)
            .OrderByDescending(Directory.GetLastWriteTimeUtc).ThenBy(path => path, StringComparer.Ordinal).ToArray();

    private static string[] CompletedStagesIn(string updates)
    {
        if (!Directory.Exists(updates)) return [];
        CheckDirectory(updates);
        return Directory.EnumerateDirectories(updates)
            .Where(path => IsStageName(path) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0 &&
                !File.Exists(Path.Combine(path, "update-error.txt")) &&
                (File.Exists(Path.Combine(path, CompletedBackup)) || File.Exists(Path.Combine(path, "ready"))))
            .ToArray();
    }

    internal static void RelocateCompletedStages(string install, string dataRoot)
    {
        var legacy = UpdateDirectory(install, null);
        var current = UpdateDirectory(install, dataRoot);
        if (SameUpdatePath(legacy, current) || !Directory.Exists(legacy)) return;
        CheckDirectory(legacy);
        using var legacyLock = OpenUpdateLock(legacy);
        var stages = CompletedStagesIn(legacy);
        if (stages.Length == 0) return;
        Directory.CreateDirectory(current);
        CheckDirectory(current);
        using var currentLock = OpenUpdateLock(current);
        foreach (var stage in stages)
        {
            var destination = Path.Combine(current, Path.GetFileName(stage));
            if (Directory.Exists(destination)) continue;
            var completed = Directory.GetLastWriteTimeUtc(stage);
            if (OperatingSystem.IsMacOS())
            {
                var previous = Path.Combine(stage, "previous.app");
                if (Directory.Exists(previous))
                {
                    CheckDirectory(previous);
                    var archive = Path.Combine(stage, "previous.app.zip");
                    var temporary = archive + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        RunDitto("-c", "-k", "--sequesterRsrc", "--keepParent", previous, temporary);
                        File.Move(temporary, archive, overwrite: true);
                        Directory.Delete(previous, recursive: true);
                    }
                    finally { File.Delete(temporary); }
                }
            }
            ViewerDataMigration.MoveDirectory(stage, destination);
            Directory.SetLastWriteTimeUtc(destination, completed);
        }
    }

    internal static void TrimCompletedStages(string install, string? dataRoot, string? currentStage = null)
    {
        var legacy = UpdateDirectory(install, null);
        var current = UpdateDirectory(install, dataRoot);
        using var legacyLock = !SameUpdatePath(legacy, current) ? OpenExistingLock(legacy) : null;
        using var currentLock = OpenExistingLock(current);
        var backups = CompletedStages(install, dataRoot)
            .Where(stage => File.Exists(Path.Combine(stage, CompletedBackup)) ||
                (File.Exists(Path.Combine(stage, "job.json")) &&
                 !File.Exists(Path.Combine(stage, BackupManifest)) &&
                 (Directory.Exists(Path.Combine(stage, "backup")) || Directory.Exists(Path.Combine(stage, "previous.app")) ||
                  File.Exists(Path.Combine(stage, "previous.app.zip")) || File.Exists(Path.Combine(stage, ProgramArchiveReceipt)))));
        foreach (var stage in OldVersionCleanup.ExpiredBackups(backups, currentStage))
            OldVersionCleanup.TryTrimBackups(() =>
            {
                if (OldVersionCleanup.SafeTree(stage)) Directory.Delete(stage, recursive: true);
            });

        static FileStream? OpenExistingLock(string path)
        {
            if (!Directory.Exists(path)) return null;
            CheckDirectory(path);
            return OpenUpdateLock(path);
        }
    }

    internal static (string Stage, UpdateBackup Backup, string? LegacyExecutable)? FindRollback(string currentExecutable, string? dataRoot = null)
    {
        var install = Path.GetDirectoryName(currentExecutable)!;
        if (!File.Exists(currentExecutable)) return null;
        foreach (var stage in CompletedStages(install, dataRoot))
        {
            try
            {
                var receipt = Path.Combine(stage, CompletedBackup);
                var (backup, legacyExecutable) = ReadBackup(stage, receipt, install);
                if (backup == null || (!UpdateExecutables.Contains(backup.Executable) && !(IsAppImageName(backup.Executable) && backup.Executable == Path.GetFileName(currentExecutable))) ||
                    backup.InstalledExecutable != Path.GetFileName(currentExecutable) ||
                    !ValidFiles(backup.InstalledFiles, backup.InstalledExecutable, install) ||
                    !ValidProgramBackupFiles(stage, backup, legacyExecutable))
                    continue;
                return (stage, backup, legacyExecutable);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
        }
        return null;
    }

    private static (UpdateBackup? Backup, string? LegacyExecutable) ReadBackup(string stage, string receipt, string install)
    {
        if (File.Exists(receipt))
        {
            CheckFile(receipt);
            return (JsonSerializer.Deserialize<UpdateBackup>(File.ReadAllText(receipt)), null);
        }
        // Older successful updates have a job and a backup, but no receipt.
        if (File.Exists(Path.Combine(stage, BackupManifest)) || File.Exists(Path.Combine(stage, "update-error.txt"))) return default;
        var jobPath = Path.Combine(stage, "job.json");
        CheckFile(jobPath);
        var job = JsonSerializer.Deserialize<UpdateJob>(File.ReadAllText(jobPath));
        if (job?.PreviousSha256 == null || !UpdateExecutables.Contains(job.Executable) ||
            !UpdateExecutables.Contains(job.PreviousExecutable)) return default;
        var root = Path.Combine(stage, "backup");
        CheckDirectory(root);
        var saved = Directory.GetFiles(root).Select(path =>
        {
            CheckFile(path);
            return new UpdateFile(Path.GetFileName(path), Hash(path));
        }).ToArray();
        string? legacyExecutable = null;
        if (job.Executable != job.PreviousExecutable && saved.All(file => file.Name != job.PreviousExecutable))
        {
            // Versions before the receipt kept the renamed executable in the installation directory.
            var path = Path.Combine(install, job.PreviousExecutable);
            CheckFile(path);
            if (Hash(path) != job.PreviousSha256) return default;
            legacyExecutable = path;
            saved = [.. saved, new(job.PreviousExecutable, job.PreviousSha256)];
        }
        return saved.Any(file => file.Name == job.PreviousExecutable && file.Sha256 == job.PreviousSha256)
            ? (new(job.PreviousExecutable, job.Executable, saved, job.Files), legacyExecutable) : default;
    }

    private static bool ValidFiles(UpdateFile[] files, string executable, string root, string? legacyExecutable = null)
    {
        CheckDirectory(root);
        return files is { Length: > 0 } && files.Length <= UpdateNames(executable).Length && files.Any(file => file.Name == executable) &&
            files.Select(file => file.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == files.Length &&
            files.All(file =>
            {
                if (Path.GetFileName(file.Name) != file.Name || !UpdateNames(executable).Contains(file.Name)) return false;
                var path = file.Name == executable && legacyExecutable != null
                    ? legacyExecutable : Path.Combine(root, file.Name);
                CheckFile(path);
                return Hash(path) == file.Sha256;
            });
    }

    internal static string PrepareRollback(string currentExecutable, string? workerExecutable = null, string? dataRoot = null)
    {
        var install = Path.GetDirectoryName(currentExecutable)!;
        var (previous, backup, legacyExecutable) = FindRollback(currentExecutable, dataRoot) ?? throw new IOException("No matching update backup is available.");
        var updates = UpdateDirectory(install, dataRoot);
        Directory.CreateDirectory(updates);
        CheckDirectory(updates);
        using var updateLock = OpenUpdateLock(updates);
        var stage = NewStagePath(updates);
        var payload = Path.Combine(stage, "payload");
        Directory.CreateDirectory(payload);
        try
        {
            foreach (var file in backup.Files)
                CopyProgramBackupFile(previous, file, backup.Executable, legacyExecutable, Path.Combine(payload, file.Name));
            if (!ValidFiles(backup.Files, backup.Executable, payload)) throw new InvalidDataException("Update backup changed.");
            if (ReadProgramArchive(previous) is { } archive)
                PluginVersionStorage.AtomicWrite(Path.Combine(stage, "incoming-release.json"), archive.Release);
            var remove = backup.InstalledFiles.Where(file => !backup.Files.Any(saved => saved.Name == file.Name)).ToArray();
            return CreateJob(stage, currentExecutable, backup.Executable, remove, backup.InstalledFiles, workerExecutable);
        }
        catch { Directory.Delete(stage, true); throw; }
    }

    internal static void CleanCompletedStages(string install, IReadOnlyCollection<string> selected, string? dataRoot = null)
    {
        foreach (var updates in UpdateDirectories(install, dataRoot))
        {
            if (!Directory.Exists(updates)) continue;
            CheckDirectory(updates);
            using var updateLock = OpenUpdateLock(updates);
            foreach (var stage in CompletedStagesIn(updates).Where(selected.Contains))
                Directory.Delete(stage, recursive: true);
        }
    }
}

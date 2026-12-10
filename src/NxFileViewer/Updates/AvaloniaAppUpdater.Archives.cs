using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Emignatik.NxFileViewer.Services.Updates;

namespace NxFileViewer.Avalonia.Updates;

internal static partial class AvaloniaAppUpdater
{
    private const string ProgramArchiveReceipt = "backup-archive.json";
    private sealed record ProgramArchive(string File, ArchivedRelease Release);

    private static ArchivedRelease? ReadReleaseStamp(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<ArchivedRelease>(File.ReadAllText(path)) : null;

    private static void RecordPreviousProgramRelease(string stage, string executable)
    {
        var root = Path.GetDirectoryName(stage)!;
        var version = typeof(AvaloniaAppUpdater).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion.Split('+')[0];
        var stamp = ReadReleaseStamp(Path.Combine(root, "current-release.json"));
        var recorded = stamp != null && string.Equals(stamp.Version?.TrimStart('v', 'V'), version, StringComparison.OrdinalIgnoreCase);
        PluginVersionStorage.AtomicWrite(Path.Combine(stage, "backup-release.json"),
            new ArchivedRelease(version, recorded ? stamp!.ReleasedAt ?? File.GetLastWriteTimeUtc(executable) : File.GetLastWriteTimeUtc(executable)));
    }

    private static void CommitIncomingProgramRelease(string stage)
    {
        if (ReadReleaseStamp(Path.Combine(stage, "incoming-release.json")) is { } release)
            PluginVersionStorage.AtomicWrite(Path.Combine(Path.GetDirectoryName(stage)!, "current-release.json"), release);
    }

    private static ProgramArchive? ReadProgramArchive(string stage)
    {
        var receipt = Path.Combine(stage, ProgramArchiveReceipt);
        if (!File.Exists(receipt)) return null;
        CheckFile(receipt);
        var archive = JsonSerializer.Deserialize<ProgramArchive>(File.ReadAllText(receipt));
        if (archive == null || string.IsNullOrEmpty(archive.File) || Path.GetFileName(archive.File) != archive.File ||
            archive.File.Contains('\\') || !archive.File.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Invalid update archive receipt.");
        CheckFile(Path.Combine(stage, archive.File));
        return archive;
    }

    internal static void ArchiveCompletedProgramBackups(string install, string dataRoot)
    {
        foreach (var updates in UpdateDirectories(install, dataRoot))
        {
            if (!Directory.Exists(updates)) continue;
            CheckDirectory(updates);
            using var updateLock = OpenUpdateLock(updates);
            foreach (var stage in CompletedStagesIn(updates))
                OldVersionCleanup.TryTrimBackups(() =>
                {
                    ArchiveProgramBackup(stage, install);
                    CleanArchivedStage(stage);
                });
        }
    }

    internal static async Task CleanArchivedStageAfterWorkerAsync(string readyFile, string install, string dataRoot)
    {
        var stage = Path.GetDirectoryName(readyFile)!;
        var updates = Path.GetDirectoryName(stage)!;
        for (var attempt = 0; attempt < 60 && Directory.Exists(stage); attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
            try
            {
                CheckDirectory(stage);
                using var updateLock = OpenUpdateLock(updates);
                if (!File.Exists(Path.Combine(stage, "update-error.txt")))
                {
                    ArchiveProgramBackup(stage, install);
                    CleanArchivedStage(stage);
                    var worker = WorkerDirectory(stage, dataRoot);
                    if (ReadProgramArchive(stage) != null && Directory.Exists(worker))
                    {
                        if (!OldVersionCleanup.SafeTree(worker)) continue;
                        Directory.Delete(worker, recursive: true);
                    }
                }
                return;
            }
            catch (IOException) { }
            catch (Exception error) when (error is JsonException or UnauthorizedAccessException or InvalidDataException)
            {
                Trace.TraceWarning("Could not clean the completed update: {0}", error.Message);
                return;
            }
        }
    }

    private static void CleanArchivedStage(string stage)
    {
        if (ReadProgramArchive(stage) == null) return;
        var completed = Directory.GetLastWriteTimeUtc(stage);
        foreach (var name in new[] { "backup", "payload", "bundle", "worker" })
        {
            var path = Path.Combine(stage, name);
            if (Directory.Exists(path) && OldVersionCleanup.SafeTree(path)) Directory.Delete(path, recursive: true);
        }
        foreach (var name in new[] { "package.zip", "package.AppImage", "package.dmg" })
        {
            var path = Path.Combine(stage, name);
            if (!File.Exists(path)) continue;
            CheckFile(path);
            File.Delete(path);
        }
        Directory.SetLastWriteTimeUtc(stage, completed);
    }

    private static void ArchiveProgramBackup(string stage, string install)
    {
        if (File.Exists(Path.Combine(stage, BackupManifest)) || ReadProgramArchive(stage) != null) return;
        var folder = Path.Combine(stage, "backup");
        var macArchive = Path.Combine(stage, "previous.app.zip");
        var macBundle = Path.Combine(stage, "previous.app");
        var saveBundle = OperatingSystem.IsMacOS() && Directory.Exists(macBundle);
        if (!Directory.Exists(folder) && !File.Exists(macArchive) && !saveBundle) return;
        var release = ReadReleaseStamp(Path.Combine(stage, "backup-release.json"));
        if (release == null)
        {
            string? version = null;
            var old = Directory.Exists(folder) ? Directory.EnumerateFiles(folder)
                .FirstOrDefault(path => UpdateExecutables.Contains(Path.GetFileName(path)) || IsAppImageName(Path.GetFileName(path))) : null;
            if (old != null)
            {
                CheckFile(old);
                version = FileVersionInfo.GetVersionInfo(old).ProductVersion?.Split('+')[0];
            }
            release = ReadArchivedMacRelease(macBundle, macArchive) ?? new(version, Directory.GetLastWriteTimeUtc(stage));
        }
        var archive = VersionArchiveNames.AvailablePath(stage, "NxFileViewerFork", release.Version,
            release.ReleasedAt ?? Directory.GetLastWriteTimeUtc(stage));
        var completed = Directory.GetLastWriteTimeUtc(stage);
        if (File.Exists(macArchive) || saveBundle)
        {
            var oldZip = File.Exists(macArchive);
            if (oldZip)
            {
                CheckFile(macArchive);
                File.Move(macArchive, archive);
            }
            else
            {
                CheckDirectory(macBundle);
                if (!OldVersionCleanup.SafeTree(macBundle)) return;
                try { RunDitto("-c", "-k", "--sequesterRsrc", "--keepParent", macBundle, archive); }
                catch { File.Delete(archive); throw; }
            }
            try { WriteReceipt(); }
            catch
            {
                if (oldZip) File.Move(archive, macArchive);
                else File.Delete(archive);
                throw;
            }
            if (saveBundle) Directory.Delete(macBundle, recursive: true);
        }
        else
        {
            var (backup, legacyExecutable) = ReadBackup(stage, Path.Combine(stage, CompletedBackup), install);
            if (backup == null || !ValidFiles(backup.Files, backup.Executable, folder, legacyExecutable)) return;
            if (!OldVersionCleanup.SafeTree(folder)) return;
            try
            {
                using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
                    foreach (var file in backup.Files)
                        zip.CreateEntryFromFile(file.Name == backup.Executable && legacyExecutable != null
                            ? legacyExecutable : Path.Combine(folder, file.Name), file.Name);
                using (var zip = ZipFile.OpenRead(archive))
                    if (!CheckArchivedFiles(zip, backup.Files)) throw new InvalidDataException("Invalid program backup ZIP.");
                if (!File.Exists(Path.Combine(stage, CompletedBackup)))
                    PluginVersionStorage.AtomicWrite(Path.Combine(stage, CompletedBackup), backup);
                WriteReceipt();
            }
            catch { File.Delete(archive); throw; }
            Directory.Delete(folder, recursive: true);
        }
        Directory.SetLastWriteTimeUtc(stage, completed);

        void WriteReceipt() => PluginVersionStorage.AtomicWrite(Path.Combine(stage, ProgramArchiveReceipt),
            new ProgramArchive(Path.GetFileName(archive), release));
    }

    private static ArchivedRelease? ReadArchivedMacRelease(string bundle, string archive)
    {
        try
        {
            if (File.Exists(archive))
            {
                CheckFile(archive);
                using var zip = ZipFile.OpenRead(archive);
                var plist = zip.Entries.FirstOrDefault(entry => entry.FullName.EndsWith(".app/Contents/Info.plist", StringComparison.Ordinal));
                if (plist == null || plist.Length > 65536) return null;
                using var stream = plist.Open();
                return ReadPlist(stream, plist.LastWriteTime);
            }
            var file = Path.Combine(bundle, "Contents", "Info.plist");
            if (!File.Exists(file) || new FileInfo(file).Length > 65536) return null;
            CheckFile(file);
            using var input = File.OpenRead(file);
            return ReadPlist(input, File.GetLastWriteTimeUtc(file));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or XmlException) { return null; }

        static ArchivedRelease ReadPlist(Stream stream, DateTimeOffset date)
        {
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
            var document = XDocument.Load(reader);
            var key = document.Root?.Element("dict")?.Elements("key")
                .FirstOrDefault(element => element.Value == "CFBundleShortVersionString");
            return new(key?.ElementsAfterSelf().FirstOrDefault()?.Value, date);
        }
    }

    private static bool ValidProgramBackupFiles(string stage, UpdateBackup backup, string? legacyExecutable)
    {
        var archive = ReadProgramArchive(stage);
        if (archive == null) return ValidFiles(backup.Files, backup.Executable, Path.Combine(stage, "backup"), legacyExecutable);
        if (backup.Files is not { Length: > 0 } || backup.Files.Length > UpdateNames(backup.Executable).Length || !backup.Files.Any(file => file.Name == backup.Executable) ||
            backup.Files.Select(file => file.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != backup.Files.Length ||
            backup.Files.Any(file => Path.GetFileName(file.Name) != file.Name || !UpdateNames(backup.Executable).Contains(file.Name))) return false;
        using var zip = ZipFile.OpenRead(Path.Combine(stage, archive.File));
        return CheckArchivedFiles(zip, backup.Files);
    }

    private static bool CheckArchivedFiles(ZipArchive zip, UpdateFile[] files)
    {
        if (zip.Entries.Count != files.Length) return false;
        foreach (var file in files)
        {
            using var input = zip.GetEntry(file.Name)?.Open();
            if (input == null || !Convert.ToHexString(SHA256.HashData(input)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    private static void CopyProgramBackupFile(string stage, UpdateFile file, string executable, string? legacyExecutable, string target)
    {
        var archive = ReadProgramArchive(stage);
        if (archive == null)
        {
            File.Copy(file.Name == executable && legacyExecutable != null ? legacyExecutable : Path.Combine(stage, "backup", file.Name), target);
            return;
        }
        using var zip = ZipFile.OpenRead(Path.Combine(stage, archive.File));
        var entry = zip.GetEntry(file.Name) ?? throw new InvalidDataException("Missing file in program backup ZIP.");
        entry.ExtractToFile(target);
    }
}

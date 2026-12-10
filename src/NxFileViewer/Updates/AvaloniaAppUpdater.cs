using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Emignatik.NxFileViewer.Services.Updates;

namespace NxFileViewer.Avalonia.Updates;

internal sealed record AvaloniaRelease(string Version, string AssetName, string DownloadUrl, string? Digest, bool RequiresManifest,
    bool HasReleaseManifest = false, DateTimeOffset? ReleasedAt = null, bool IsNxForge = false);
internal sealed record UpdateFile(string Name, string Sha256);
internal sealed record UpdateJob(int ParentId, long ParentStarted, string Executable, string PreviousExecutable, UpdateFile[] Files, string? PreviousSha256 = null, UpdateFile[]? Remove = null, UpdateFile[]? ExpectedInstalled = null, string? MacBundle = null);
internal sealed record UpdateBackup(string Executable, string InstalledExecutable, UpdateFile[] Files, UpdateFile[] InstalledFiles);
internal sealed record AvaloniaPackage(int SchemaVersion, string Framework, string Version, string RuntimeIdentifier, bool SelfContained, string Executable);

internal static partial class AvaloniaAppUpdater
{
    internal static ViewerVersion? ParseVersion(string value) => ViewerVersion.TryParse(Regex.Replace(value, @"-beta(?=\d+(?:\+|$))", "-beta."), out var parsed) ? parsed : null;
    private const string NxForgeTagPrefix = "nxforge-";
    internal static bool IsNxForgeTag(string tag) => tag.StartsWith(NxForgeTagPrefix, StringComparison.Ordinal);
    internal static string VersionFromTag(string tag) => IsNxForgeTag(tag) ? tag[NxForgeTagPrefix.Length..] : tag;

    internal static bool MeetsInstalledVersion(string installed, string latest, bool installedIsNxForge, bool latestIsNxForge, bool allowSame = false)
    {
        if (ParseVersion(installed) is not { } before || ParseVersion(latest) is not { } after) return false;
        if (latestIsNxForge != installedIsNxForge) return latestIsNxForge;
        var comparison = after.CompareTo(before);
        return comparison > 0 || (allowSame && comparison == 0);
    }

    internal static bool IsNewer(string installed, string latest) => MeetsInstalledVersion(installed,
        VersionFromTag(latest), ViewerBrand.IsNxForgeRelease, IsNxForgeTag(latest));

    private const long MaximumBytes = 512L * 1024 * 1024;
    internal const string ManifestName = "nxfileviewer-viewer.json";
    private const string LegacyManifestName = "nxfileviewer-avalonia.json";
    private static readonly string[] PackageMetadataNames = [ManifestName, LegacyManifestName, ViewerPackageLayout.ManifestName];
    private const string ReleaseManifestName = "nxfileviewer-update.json";

    internal static AvaloniaRelease? SelectX64SwitchRelease(IEnumerable<JsonElement> eligibleReleases, string repository, string installed, bool selfContained)
    {
        return eligibleReleases
            .Select(release => SelectRelease(release, repository, "win-x64", selfContained))
            .OfType<AvaloniaRelease>()
            .Where(release => MeetsInstalledVersion(installed, release.Version, ViewerBrand.IsNxForgeRelease, release.IsNxForge, allowSame: true))
            .OrderByDescending(release => release.IsNxForge)
            .ThenByDescending(release => ParseVersion(release.Version))
            .FirstOrDefault();
    }

    internal static AvaloniaRelease? SelectRelease(JsonElement release, string repository, string rid, bool selfContained, bool appImage = false, bool macBundle = false)
    {
        var tag = release.GetProperty("tag_name").GetString()!;
        var isNxForge = IsNxForgeTag(tag);
        var versionTag = VersionFromTag(tag);
        if (!ViewerVersion.TryParse(versionTag, out _)) return null;
        var releasedAt = VersionArchiveNames.ReleaseDate(release);
        var suffix = rid.StartsWith("win-", StringComparison.Ordinal) ? rid[4..] : rid;
        var runtime = selfContained ? "_self-contained" : "";
        var assets = release.GetProperty("assets").EnumerateArray().ToArray();
        var hasReleaseManifest = assets.Any(a => a.GetProperty("name").GetString() == ReleaseManifestName);
        var variant = selfContained ? "with-net" : "without-net";
        if (appImage || macBundle)
        {
            if (!rid.StartsWith(appImage ? "linux-" : "osx-", StringComparison.Ordinal)) return null;
            var version = versionTag.TrimStart('v', 'V');
            var nativeName = $"v{version}_{rid}-{variant}";
            var extensions = appImage ? new[] { ".AppImage.zip", ".AppImage" } : new[] { ".dmg", ".app.zip" };
            foreach (var extension in extensions)
            foreach (var name in new[] { "NxFileViewerFork_" + nativeName + extension, nativeName + extension })
            {
                var asset = assets.FirstOrDefault(item => item.GetProperty("name").GetString() == name);
                if (asset.ValueKind == JsonValueKind.Undefined) continue;
                var url = $"https://github.com/{repository}/releases/download/{Uri.EscapeDataString(tag)}/{Uri.EscapeDataString(name)}";
                var digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
                return new(versionTag, name, url, digest, false, ReleasedAt: releasedAt, IsNxForge: isNxForge);
            }
            return null;
        }
        var platformName = $"v{versionTag.TrimStart('v', 'V')}_{rid}-{variant}.zip";
        foreach (var currentName in new[] { "NxFileViewerFork_" + platformName, platformName })
        {
            var currentAsset = assets.FirstOrDefault(a => a.GetProperty("name").GetString() == currentName);
            if (currentAsset.ValueKind == JsonValueKind.Undefined) continue;
            var url = $"https://github.com/{repository}/releases/download/{Uri.EscapeDataString(tag)}/{Uri.EscapeDataString(currentName)}";
            var digest = currentAsset.TryGetProperty("digest", out var value) ? value.GetString() : null;
            return new(versionTag, currentName, url, digest, true, hasReleaseManifest, releasedAt, isNxForge);
        }
        foreach (var prefix in new[] { "NxFileViewerFork_Avalonia", "NxFileViewerFork" })
        {
            var name = $"{prefix}_v{versionTag.TrimStart('v', 'V')}{runtime}_{suffix}.zip";
            var generic = prefix == "NxFileViewerFork";
            // Generic Windows release names may still belong to WPF. Require an explicit marker.
            if (generic && !assets.Any(a => a.GetProperty("name").GetString() is { } assetName &&
                (assetName == name + ".viewer.json" || assetName == name + ".avalonia.json" || assetName == "nxfileviewer-packages.json"))) continue;
            var asset = assets.FirstOrDefault(a => a.GetProperty("name").GetString() == name);
            if (asset.ValueKind == JsonValueKind.Undefined) continue;
            var url = $"https://github.com/{repository}/releases/download/{Uri.EscapeDataString(tag)}/{Uri.EscapeDataString(name)}";
            var digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
            return new(versionTag, name, url, digest, generic, hasReleaseManifest, releasedAt, isNxForge);
        }
        return null;
    }

    internal static async Task<string> DownloadAsync(HttpClient client, AvaloniaRelease release, string install, string rid, bool selfContained, CancellationToken cancellation, string? appImageName = null, bool macBundle = false, string? dataRoot = null)
    {
        CheckDirectory(install);
        var updates = UpdateDirectory(install, dataRoot);
        Directory.CreateDirectory(updates); CheckDirectory(updates);
        var stage = NewStagePath(updates);
        Directory.CreateDirectory(stage);
        var diskImage = macBundle && release.AssetName.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase);
        var appImageZip = appImageName != null && release.AssetName.EndsWith(".AppImage.zip", StringComparison.OrdinalIgnoreCase);
        var zipPath = Path.Combine(stage, appImageName != null && !appImageZip ? "package.AppImage" : diskImage ? "package.dmg" : "package.zip");
        try
        {
            PluginVersionStorage.AtomicWrite(Path.Combine(stage, "incoming-release.json"), new ArchivedRelease(release.Version, release.ReleasedAt));
            var expected = release.Digest;
            if (string.IsNullOrWhiteSpace(expected) && release.HasReleaseManifest)
            {
                var url = release.DownloadUrl[..(release.DownloadUrl.LastIndexOf('/') + 1)] + ReleaseManifestName;
                using var response = await client.GetAsync(url, cancellation);
                if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
                {
                    response.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await ReadLimitedAsync(await response.Content.ReadAsStreamAsync(cancellation), 65536, cancellation));
                    if (json.RootElement.TryGetProperty("AvaloniaPackages", out var packages))
                    {
                        if (json.RootElement.GetProperty("SchemaVersion").GetInt32() != 1 ||
                            json.RootElement.GetProperty("ApplicationId").GetString() != "NxFileViewerFork")
                            throw new InvalidDataException("Invalid release manifest.");
                        var matches = packages.EnumerateArray().Where(p => p.GetProperty("AssetName").GetString() == release.AssetName).ToArray();
                        if (matches.Length != 1) throw new InvalidDataException("Package missing or duplicated in release manifest.");
                        expected = ReadChecksum(matches[0], release.AssetName);
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(expected))
            {
                var indexUrl = release.DownloadUrl[..(release.DownloadUrl.LastIndexOf('/') + 1)] + "nxfileviewer-packages.json";
                using var indexResponse = await client.GetAsync(indexUrl, cancellation);
                if (indexResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    using var metadata = await client.GetAsync(release.DownloadUrl + ".viewer.json", cancellation);
                    using var legacyMetadata = metadata.StatusCode == System.Net.HttpStatusCode.NotFound
                        ? await client.GetAsync(release.DownloadUrl + ".avalonia.json", cancellation) : null;
                    var selectedMetadata = legacyMetadata ?? metadata;
                    selectedMetadata.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await ReadLimitedAsync(await selectedMetadata.Content.ReadAsStreamAsync(cancellation), 16384, cancellation));
                    expected = ReadChecksum(json.RootElement, release.AssetName);
                }
                else
                {
                    indexResponse.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await ReadLimitedAsync(await indexResponse.Content.ReadAsStreamAsync(cancellation), 262144, cancellation));
                    if (json.RootElement.GetProperty("SchemaVersion").GetInt32() != 1) throw new InvalidDataException("Unsupported package index.");
                    var matches = json.RootElement.GetProperty("Packages").EnumerateArray().Where(p => p.GetProperty("AssetName").GetString() == release.AssetName).ToArray();
                    if (matches.Length != 1) throw new InvalidDataException("Package missing or duplicated in release index.");
                    expected = ReadChecksum(matches[0], release.AssetName);
                }
            }
            if (!Regex.IsMatch(expected ?? "", @"\Asha256:[a-fA-F0-9]{64}\z")) throw new InvalidDataException("The release has no SHA-256 checksum. Update manually.");
            using (var response = await client.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellation))
            {
                response.EnsureSuccessStatusCode();
                await using var source = await response.Content.ReadAsStreamAsync(cancellation);
                await using var output = File.Create(zipPath);
                var buffer = new byte[81920]; long total = 0; int count;
                while ((count = await source.ReadAsync(buffer, cancellation)) > 0)
                {
                    total += count; if (total > MaximumBytes) throw new InvalidDataException("Update archive is too large.");
                    await output.WriteAsync(buffer.AsMemory(0, count), cancellation);
                }
            }
            if (!Hash(zipPath).Equals(expected![7..], StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Update checksum mismatch.");
            if (macBundle)
            {
                var bundle = Path.Combine(stage, "bundle");
                if (diskImage) await ExtractMacDiskImageAsync(zipPath, bundle, rid, cancellation);
                else
                {
                    using var bundleArchive = File.OpenRead(zipPath);
                    ExtractMacBundle(bundleArchive, bundle, rid, cancellation);
                }
                return stage;
            }
            if (appImageName != null)
            {
                if (!IsAppImageName(appImageName)) throw new InvalidDataException("Invalid AppImage filename.");
                var payload = Directory.CreateDirectory(Path.Combine(stage, "payload")).FullName;
                var target = Path.Combine(payload, appImageName);
                if (appImageZip)
                    await ExtractAppImageZipAsync(zipPath, target, cancellation);
                else
                    File.Move(zipPath, target);
                ValidateAppImage(target, rid);
                return stage;
            }
            using var archive = File.OpenRead(zipPath);
            await Task.Run(() => ExtractCore(archive, Path.Combine(stage, "payload"), release, rid, selfContained, cancellation), cancellation);
            return stage;
        }
        catch { Directory.Delete(stage, true); throw; }
    }

    private static async Task ExtractAppImageZipAsync(string path, string target, CancellationToken cancellation)
    {
        using var archive = ZipFile.OpenRead(path);
        if (archive.Entries.Count != 1 || archive.Entries[0] is not { FullName: "NxFileViewerFork.AppImage" } entry ||
            entry.Length <= 0 || entry.Length > MaximumBytes || ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
            throw new InvalidDataException("Expected a ZIP containing only NxFileViewerFork.AppImage.");

        await using var input = entry.Open();
        await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        var buffer = new byte[81920];
        long total = 0;
        int count;
        while ((count = await input.ReadAsync(buffer, cancellation)) > 0)
        {
            total += count;
            if (total > entry.Length) throw new InvalidDataException("AppImage exceeds its declared size.");
            await output.WriteAsync(buffer.AsMemory(0, count), cancellation);
        }
        if (total != entry.Length) throw new InvalidDataException("Incomplete AppImage.");
    }

    private static string ReadChecksum(JsonElement package, string name)
    {
        if (package.GetProperty("Framework").GetString() != "Avalonia" || package.GetProperty("AssetName").GetString() != name)
            throw new InvalidDataException("Invalid Avalonia update metadata.");
        return "sha256:" + package.GetProperty("Sha256").GetString();
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream input, int limit, CancellationToken cancellation)
    {
        using var output = new MemoryStream(); var buffer = new byte[4096]; int count;
        while ((count = await input.ReadAsync(buffer, cancellation)) > 0)
        {
            if (output.Length + count > limit) throw new InvalidDataException("Update metadata too large.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }

    internal static AvaloniaPackage Extract(Stream source, string destination, AvaloniaRelease release, string rid, bool selfContained) =>
        ExtractCore(source,destination,release,rid,selfContained,CancellationToken.None);

    private static AvaloniaPackage ExtractCore(Stream source, string destination, AvaloniaRelease release, string rid, bool selfContained, CancellationToken cancellation)
    {
        using var zip = new ZipArchive(source, ZipArchiveMode.Read, true);
        if (zip.Entries.Count > 16) throw new InvalidDataException("Unexpected update archive contents.");
        var windows = rid.StartsWith("win-", StringComparison.Ordinal);
        var defaultExe = "NxFileViewerFork.Avalonia" + (windows ? ".exe" : "");
        var entry = zip.GetEntry(ManifestName) ?? zip.GetEntry(LegacyManifestName);
        AvaloniaPackage package;
        if (entry is not null)
        {
            if (entry.Length > 16384) throw new InvalidDataException("Package metadata too large.");
            using var stream = entry.Open();
            package = JsonSerializer.Deserialize<AvaloniaPackage>(stream) ?? throw new InvalidDataException("Missing package metadata.");
            if (package.SchemaVersion != 1 || package.Framework != "Avalonia" || package.Version != release.Version.TrimStart('v', 'V') ||
                package.RuntimeIdentifier != rid || package.SelfContained != selfContained ||
                package.Executable != defaultExe && package.Executable != "NxFileViewerFork" + (windows ? ".exe" : "") &&
                package.Executable != "NxFileViewer" + (windows ? ".exe" : ""))
                throw new InvalidDataException("Update package does not match this Avalonia installation.");
        }
        else
        {
            if (release.RequiresManifest) throw new InvalidDataException("A generic package must explicitly identify itself as Avalonia.");
            package = new(1, "Avalonia", release.Version.TrimStart('v', 'V'), rid, selfContained, defaultExe);
        }
        var allowed = new HashSet<string>(StringComparer.Ordinal) { package.Executable, ManifestName, LegacyManifestName, "LICENSE.txt", "start.sh", "install-shortcut.sh", "nxfv-icon.png" };
        if (windows) allowed.Add("nxfileviewer-package.json");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); long total = 0;
        Directory.CreateDirectory(destination);
        foreach (var file in zip.Entries)
        {
            cancellation.ThrowIfCancellationRequested();
            var debugSymbols = Regex.IsMatch(file.FullName, @"\A[A-Za-z0-9_-][A-Za-z0-9._-]*\.pdb\z", RegexOptions.IgnoreCase);
            var fileName = file.FullName == LegacyManifestName ? ManifestName : file.FullName;
            if ((!allowed.Contains(file.FullName) && !debugSymbols) || !seen.Add(fileName) || ((file.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new InvalidDataException("Unsafe or unexpected update path: " + file.FullName);
            total += file.Length; if (total > MaximumBytes || file.Length < 0) throw new InvalidDataException("Unpacked update too large.");
            if (debugSymbols) continue;
            var path = Path.Combine(destination, fileName);
            using var input = file.Open(); using var output = File.Create(path);
            var buffer = new byte[81920]; long written = 0; int count;
            while ((count = input.Read(buffer)) > 0)
            {
                cancellation.ThrowIfCancellationRequested();
                written += count; if (written > file.Length) throw new InvalidDataException("Invalid archive entry length.");
                output.Write(buffer, 0, count);
            }
            if (written != file.Length) throw new InvalidDataException("Incomplete archive entry.");
        }
        var exe = Path.Combine(destination, package.Executable);
        if (!File.Exists(exe)) throw new InvalidDataException("Update executable missing.");
        ValidateNativeExecutable(exe, rid);
        return package;
    }

    internal static void ValidateNativeExecutable(string path, string rid)
    {
        using var input = File.OpenRead(path); using var reader = new BinaryReader(input);
        if (rid.StartsWith("win-", StringComparison.Ordinal))
        {
            using var pe = new System.Reflection.PortableExecutable.PEReader(input);
            var machine = (int)pe.PEHeaders.CoffHeader.Machine;
            var expected = rid == "win-x64" ? 0x8664 : rid == "win-arm64" ? 0xaa64 : 0x14c;
            if (machine != expected || pe.PEHeaders.CorHeader is not null) throw new InvalidDataException("Wrong update executable architecture.");
        }
        else
        {
            var header = reader.ReadBytes(32);
            if (header.Length < 32) throw new InvalidDataException("Invalid native executable.");
            if (rid.StartsWith("linux-", StringComparison.Ordinal))
            {
                var machine = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(18));
                var (elfClass, expectedMachine) = rid switch
                {
                    "linux-arm" => (1, 40),
                    "linux-arm64" => (2, 183),
                    "linux-x64" => (2, 62),
                    _ => throw new InvalidDataException("Unsupported Linux update architecture.")
                };
                if (header[0] != 0x7f || header[1] != 'E' || header[2] != 'L' || header[3] != 'F' ||
                    header[4] != elfClass || header[5] != 1 || machine != expectedMachine)
                    throw new InvalidDataException("Wrong Linux update architecture.");
            }
            else
            {
                var magic = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header);
                var cpu = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
                if (magic != 0xfeedfacf || cpu != (rid == "osx-arm64" ? 0x100000cU : 0x1000007U)) throw new InvalidDataException("Wrong macOS update architecture.");
            }
        }
    }

    internal static string CreateJob(string stage, string currentExecutable, string? rollbackExecutable = null, UpdateFile[]? remove = null, UpdateFile[]? expectedInstalled = null, string? workerExecutable = null)
    {
        var payload = Path.Combine(stage, "payload");
        var manifestPath = Path.Combine(payload, ManifestName);
        if (!File.Exists(manifestPath)) manifestPath = Path.Combine(payload, LegacyManifestName);
        var package = File.Exists(manifestPath) ? JsonSerializer.Deserialize<AvaloniaPackage>(File.ReadAllText(manifestPath)) : null;
        var executable = rollbackExecutable ?? package?.Executable ?? Path.GetFileName(currentExecutable);
        var process = Process.GetCurrentProcess();
        var files = Directory.GetFiles(payload)
            .Where(p => rollbackExecutable != null || !PackageMetadataNames.Contains(Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
            .Select(p => new UpdateFile(Path.GetFileName(p), Hash(p))).ToArray();
        var job = new UpdateJob(process.Id, process.StartTime.ToUniversalTime().Ticks, executable, Path.GetFileName(currentExecutable), files, Hash(currentExecutable), remove, expectedInstalled);
        var worker = Path.Combine(stage, "worker"); Directory.CreateDirectory(worker);
        var workerExe = Path.Combine(worker, Path.GetFileName(workerExecutable ?? currentExecutable));
        File.Copy(workerExecutable ?? currentExecutable, workerExe);
        MakeExecutable(workerExe);
        var path = Path.Combine(stage, "job.json"); File.WriteAllText(path, JsonSerializer.Serialize(job));
        return path;
    }

    internal static void StartWorker(string jobPath, string install, string dataRoot)
    {
        var stage = Path.GetDirectoryName(jobPath)!;
        var source = Path.Combine(stage, "worker");
        var name = Path.GetFileName(Directory.GetFiles(source).Single());
        var cache = WorkerDirectory(stage, dataRoot);
        var cacheRoot = Path.GetDirectoryName(cache)!;
        Directory.CreateDirectory(cacheRoot);
        CheckDirectory(cacheRoot);
        CheckDirectory(source);
        Directory.Move(source, cache);
        try
        {
            var start = new ProcessStartInfo(Path.Combine(cache, name)) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = cache };
            start.Environment[ViewerDataDirectory.UpdateRestartLocationVariable] = dataRoot;
            start.Environment.Remove("APPIMAGE"); start.Environment.Remove("APPDIR");
            start.ArgumentList.Add("--apply-avalonia-update"); start.ArgumentList.Add(jobPath);
            start.ArgumentList.Add(Path.GetFullPath(install)); start.ArgumentList.Add(Path.GetFullPath(dataRoot));
            using var process = Process.Start(start) ?? throw new IOException("Could not start the update worker.");
        }
        catch
        {
            Directory.Move(cache, source);
            throw;
        }
    }

    private static string WorkerDirectory(string stage, string dataRoot) =>
        Path.Combine(Path.GetFullPath(dataRoot), "Temp", "UpdateWorkers", Path.GetFileName(stage));

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint mode);

    internal static int RunWorker(string jobPath, string? installDirectory = null, string? dataRoot = null)
    {
        // A background updater must not wait for native loader/WER error dialogs.
        if (OperatingSystem.IsWindows()) SetErrorMode(0x8003);

        string? stage = null;
        string? install = null;
        UpdateJob? job = null;
        ReadySignal? signal = null;
        var trustedStage = false;
        try
        {
            stage = Path.GetDirectoryName(Path.GetFullPath(jobPath))!;
            if (!IsStageName(stage) ||
                (!SameUpdatePath(AppContext.BaseDirectory, Path.Combine(stage, "worker")) &&
                 (dataRoot == null || !SameUpdatePath(AppContext.BaseDirectory, WorkerDirectory(stage, dataRoot)))))
                throw new InvalidDataException("Invalid update job location.");
            var updates = Path.GetDirectoryName(stage)!;
            install = Path.GetFullPath(installDirectory ?? Path.GetDirectoryName(updates)!);
            if (!SameUpdatePath(updates, UpdateDirectory(install, dataRoot)) || Path.GetFileName(jobPath) != "job.json")
                throw new InvalidDataException("Invalid update stage.");
            CheckDirectory(install); CheckDirectory(updates); CheckDirectory(stage); CheckFile(jobPath);
            trustedStage = true;
            job = JsonSerializer.Deserialize<UpdateJob>(File.ReadAllText(jobPath)) ?? throw new InvalidDataException("Missing update job.");
            var previousExecutable = job.MacBundle != null ? GetMacBundleExecutable(install, job) :
                UpdateExecutables.Contains(job.PreviousExecutable) || IsAppImageName(job.PreviousExecutable)
                    ? Path.Combine(install, job.PreviousExecutable) : null;
            if (previousExecutable == null || !File.Exists(previousExecutable))
                throw new InvalidDataException("Invalid update installation target.");
            CheckFile(previousExecutable);
            if (job.PreviousSha256 != null && Hash(previousExecutable) != job.PreviousSha256)
                throw new InvalidDataException("The installed application changed since the update was prepared.");
            using var updateLock = OpenUpdateLock(updates);
            try
            {
                using var parent = Process.GetProcessById(job.ParentId);
                if (!parent.HasExited && parent.StartTime.ToUniversalTime().Ticks == job.ParentStarted && !parent.WaitForExit(120000)) throw new IOException("The app did not close in time.");
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            RecordPreviousProgramRelease(stage, previousExecutable);
            var ready = Path.Combine(stage,"ready");
            if (File.Exists(ready)) File.Delete(ready);
            signal = new ReadySignal(stage, install);
            void Launch(ProcessStartInfo start)
            {
                start.ArgumentList.Add("--avalonia-update-ready"); start.ArgumentList.Add(signal.LaunchPath);
                start.Environment[UpdateReadyFileVariable] = ready;
                using var app = Process.Start(start) ?? throw new IOException("Restart failed.");
                try
                {
                    try
                    {
                        File.WriteAllText(Path.Combine(stage, "started-process.json"),
                            JsonSerializer.Serialize(new { app.Id, Started = app.StartTime.ToUniversalTime().Ticks }));
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        Trace.TraceWarning("Could not save update process details: {0}", error.Message);
                    }
                    for (var i = 0; i < 1200; i++)
                    {
                        if (File.Exists(ready)) return;
                        if (File.Exists(signal.LaunchPath))
                        {
                            File.WriteAllText(ready, "ready");
                            return;
                        }
                        if (app.HasExited) throw new IOException("The updated app exited before opening its window.");
                        Thread.Sleep(100);
                    }
                    throw new IOException("The updated app did not open its window.");
                }
                catch
                {
                    if (!app.HasExited)
                    {
                        app.Kill(entireProcessTree: true);
                        app.WaitForExit();
                    }
                    throw;
                }
            }
            if (job.MacBundle != null)
            {
                if (!OperatingSystem.IsMacOS()) throw new InvalidDataException("App bundle updates require macOS.");
                var rid = "osx-" + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
                ApplyMacBundle(stage, install, job, rid, Launch, dataRoot);
            }
            else Apply(stage, install, job, Launch);
            OldVersionCleanup.TryTrimBackups(() => ArchiveProgramBackup(stage, install));
            OldVersionCleanup.TryTrimBackups(() => CommitIncomingProgramRelease(stage));
            OldVersionCleanup.TryTrimBackups(() => CleanArchivedStage(stage));
        }
        catch (Exception error)
        {
            if (trustedStage && stage is not null)
            {
                File.WriteAllText(Path.Combine(stage, "update-error.txt"), error.ToString());
                // Restart only an intact previous executable after rollback.
                var previousPath = install == null || job == null ? null : job.MacBundle == null
                    ? Path.Combine(install, job.PreviousExecutable) : GetMacBundleExecutable(install, job);
                if (previousPath != null && job?.PreviousSha256 is { } previousHash &&
                    File.Exists(previousPath) && Hash(previousPath) == previousHash)
                {
                    try
                    {
                        var restart=new ProcessStartInfo(previousPath){UseShellExecute=false,WorkingDirectory=install!};
                        restart.ArgumentList.Add("--avalonia-update-ready"); restart.ArgumentList.Add(Path.Combine(stage,"ready"));
                        using var previous=Process.Start(restart);
                        if(previous is not null) File.WriteAllText(Path.Combine(stage,"started-process.json"),JsonSerializer.Serialize(new { previous.Id, Started=previous.StartTime.ToUniversalTime().Ticks }));
                    }
                    catch (Exception restartError) when (restartError is IOException or System.ComponentModel.Win32Exception) { }
                }
            }
            return 1;
        }
        finally { signal?.Dispose(); }
        OldVersionCleanup.TryTrimBackups(() => TrimCompletedStages(install!, dataRoot, stage));
        return 0;
    }

    internal static void Apply(string stage, string install, UpdateJob job, Action<ProcessStartInfo> launch)
    {
        var appImage = IsAppImageName(job.Executable) && job.PreviousExecutable == job.Executable;
        var allowed = UpdateNames(job.Executable);
        if ((!appImage && (!UpdateExecutables.Contains(job.Executable) || !UpdateExecutables.Contains(job.PreviousExecutable))) ||
            (appImage && (job.Files.Length != 1 || job.Remove is { Length: > 0 })) || job.Files.Length < 1 || job.Files.Length > allowed.Length ||
            !job.Files.Any(f => f.Name == job.Executable) || job.Files.Select(f=>f.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=job.Files.Length)
            throw new InvalidDataException("Invalid update file list.");
        var rollback = job.Remove != null;
        var files = rollback ? job.Files : job.Files
            .Where(file => !PackageMetadataNames.Contains(file.Name, StringComparer.OrdinalIgnoreCase)).ToArray();
        var removals = job.Remove ?? [];
        CheckDirectory(install); CheckDirectory(stage); CheckDirectory(Path.Combine(stage,"payload"));
        if (rollback && (job.ExpectedInstalled == null || !ValidFiles(job.ExpectedInstalled, job.PreviousExecutable, install)))
            throw new InvalidDataException("Installed files changed since the rollback was prepared.");
        foreach (var file in job.Files)
        {
            if (!allowed.Contains(file.Name) || Path.GetFileName(file.Name)!=file.Name || !Regex.IsMatch(file.Sha256,@"\A[A-Fa-f0-9]{64}\z")) throw new InvalidDataException("Unsafe update file.");
            var source = Path.Combine(stage,"payload",file.Name); CheckFile(source);
            if (Hash(source) != file.Sha256) throw new InvalidDataException("Staged update changed.");
            var target = Path.Combine(install,file.Name); if(File.Exists(target)) CheckFile(target);
        }
        if (job.Executable != job.PreviousExecutable && File.Exists(Path.Combine(install, job.Executable)) &&
            (!rollback || Hash(Path.Combine(install, job.Executable)) != job.Files.Single(file => file.Name == job.Executable).Sha256))
            throw new IOException("The new executable name is already occupied by another installation.");
        if (removals.Length > UpdateNames(job.PreviousExecutable).Length || removals.Select(file => file.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != removals.Length)
            throw new InvalidDataException("Invalid rollback removal list.");
        foreach (var file in removals)
        {
            if (!UpdateNames(job.PreviousExecutable).Contains(file.Name) || job.Files.Any(payload => string.Equals(payload.Name, file.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Unsafe rollback removal.");
            var target = Path.Combine(install, file.Name);
            CheckFile(target);
            if (Hash(target) != file.Sha256) throw new InvalidDataException("Installed file changed since update.");
        }
        var obsoleteMetadata = !rollback && !appImage ? PackageMetadataNames.Where(name => File.Exists(Path.Combine(install, name))).ToArray() : [];
        foreach (var name in obsoleteMetadata) CheckFile(Path.Combine(install, name));
        if (appImage)
        {
            var image = Path.Combine(install, job.Executable);
            CheckFile(image);
            if (job.PreviousSha256 == null || !Hash(image).Equals(job.PreviousSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The installed AppImage changed since the update was prepared.");
            ValidateAppImage(image, RuntimeAppImageRid());
            ValidateAppImage(Path.Combine(stage, "payload", job.Executable), RuntimeAppImageRid());
        }
        var backup = Path.Combine(stage,"backup"); Directory.CreateDirectory(backup); CheckDirectory(backup);
        var changed = new List<(string Name,bool Existed)>();
        try
        {
            if (!rollback && job.Executable != job.PreviousExecutable)
            {
                var previous = Path.Combine(install, job.PreviousExecutable);
                CheckFile(previous);
                File.Copy(previous, Path.Combine(backup, job.PreviousExecutable));
            }
            foreach (var file in files)
            {
                var target = Path.Combine(install,file.Name); var existed = File.Exists(target);
                if(existed) File.Copy(target,Path.Combine(backup,file.Name));
                ReplaceProgramFile(Path.Combine(stage, "payload", file.Name), target,
                    file.Name == job.Executable || file.Name.EndsWith(".sh", StringComparison.Ordinal));
                changed.Add((file.Name, existed));
            }
            foreach (var name in removals.Select(file => file.Name).Concat(obsoleteMetadata))
            {
                var target = Path.Combine(install, name);
                File.Copy(target, Path.Combine(backup, name));
                changed.Add((name, true));
                File.Delete(target);
            }
            var receipt = Path.Combine(stage, BackupManifest);
            var saved = Directory.GetFiles(backup).Select(path => new UpdateFile(Path.GetFileName(path), Hash(path))).ToArray();
            File.WriteAllText(receipt, JsonSerializer.Serialize(new UpdateBackup(job.PreviousExecutable, job.Executable, saved, files)));
            launch(new ProcessStartInfo(Path.Combine(install,job.Executable)){UseShellExecute=false,WorkingDirectory=install});
            File.Move(receipt, Path.Combine(stage, CompletedBackup));
        }
        catch
        {
            foreach (var file in changed.AsEnumerable().Reverse())
            {
                var target=Path.Combine(install,file.Name);
                if (file.Existed) ReplaceProgramFile(Path.Combine(backup, file.Name), target,
                    file.Name == job.PreviousExecutable || file.Name.EndsWith(".sh", StringComparison.Ordinal));
                else File.Delete(target);
            }
            throw;
        }
    }

    internal static string Hash(string path) { using var stream=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(stream)); }
    private static void CheckFile(string path) { if ((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new IOException("Symbolic links are not allowed in update paths."); }
    private static void CheckDirectory(string path) { for(var directory=new DirectoryInfo(Path.GetFullPath(path));directory is not null;directory=directory.Parent) CheckFile(directory.FullName); }
    private static void MakeExecutable(string path) { if(!OperatingSystem.IsWindows()) File.SetUnixFileMode(path,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute|UnixFileMode.GroupRead|UnixFileMode.GroupExecute|UnixFileMode.OtherRead|UnixFileMode.OtherExecute); }
}

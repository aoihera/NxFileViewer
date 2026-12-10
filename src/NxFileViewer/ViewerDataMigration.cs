using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace NxFileViewer.Avalonia;

internal static class ViewerDataMigration
{
    private const string ReceiptName = ".migration-source.json";
    private const string CompletedReceiptName = ".migration-cleanup.json";
    private static readonly string[] FileNames =
        [ViewerPreferences.FileName, "NxFileViewer.settings.json", "NxFileViewerFork.Avalonia.settings.json", "prod.keys", "title.keys"];
    private static readonly string[] DirectoryNames = ["History", "Logs", "Plugins", "Cache", "UsageStatistics"];

    internal static bool HasData(string source) =>
        FileNames.Any(name => File.Exists(Path.Combine(source, name))) ||
        DirectoryNames.Any(name => Directory.Exists(Path.Combine(source, name)));

    internal static bool WasCopied(string source, string destination) => HasReceipt(source, destination, ReceiptName);
    internal static bool WasCleaned(string source, string destination) => HasReceipt(source, destination, CompletedReceiptName);

    private static bool HasReceipt(string source, string destination, string name)
    {
        try
        {
            var receipt = Path.Combine(destination, name);
            return File.Exists(receipt) && ReadSources(receipt).Contains(source, StringComparer.Ordinal);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return false; }
    }

    private static string[] ReadSources(string receipt) =>
        File.Exists(receipt) ? JsonSerializer.Deserialize<string[]>(File.ReadAllText(receipt)) ?? [] : [];

    internal static void RecordCleanup(string source, string destination)
    {
        var receipt = Path.Combine(destination, CompletedReceiptName);
        if (File.Exists(receipt)) EnsureLocal(receipt);
        Emignatik.NxFileViewer.Services.Updates.PluginVersionStorage.AtomicWrite(receipt,
            ReadSources(receipt).Append(source).Distinct(StringComparer.Ordinal).ToArray());
    }

    internal static (int Copied, int Conflicts) Copy(string source, string destination)
    {
        if (Directory.Exists(destination)) return CopyIntoExisting(source, destination);
        var stage = destination + ".migration-" + Guid.NewGuid().ToString("N");
        try
        {
            var result = CopyIntoExisting(source, stage);
            Directory.Move(stage, destination);
            return result;
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        }
    }

    internal static (int Removed, int Retained) RemoveMigratedFiles(string source, string destination)
    {
        EnsureUnlinkedPath(source);
        EnsureUnlinkedPath(destination);
        var removed = 0;
        var retained = 0;
        foreach (var name in FileNames)
            RemoveMatchingFile(Path.Combine(source, name), Path.Combine(destination, name));
        foreach (var name in DirectoryNames)
            RemoveMatchingDirectory(Path.Combine(source, name), Path.Combine(destination, name));
        return (removed, retained);

        void RemoveMatchingDirectory(string input, string output)
        {
            if (!Directory.Exists(input)) return;
            EnsureLocal(input);
            if (Directory.Exists(output)) EnsureLocal(output);
            foreach (var file in Directory.GetFiles(input))
                RemoveMatchingFile(file, Path.Combine(output, Path.GetFileName(file)));
            foreach (var directory in Directory.GetDirectories(input))
                RemoveMatchingDirectory(directory, Path.Combine(output, Path.GetFileName(directory)));
            if (!Directory.EnumerateFileSystemEntries(input).Any()) Directory.Delete(input);
        }

        void RemoveMatchingFile(string input, string output)
        {
            if (!File.Exists(input)) return;
            EnsureLocal(input);
            if (!File.Exists(output) || !FilesMatch(input, output))
            {
                retained++;
                return;
            }
            File.Delete(input);
            removed++;
        }
    }

    private static bool FilesMatch(string source, string destination)
    {
        EnsureLocal(destination);
        if (new FileInfo(source).Length != new FileInfo(destination).Length) return false;
        using var target = File.OpenRead(destination);
        using var original = File.OpenRead(source);
        return SHA256.HashData(original).AsSpan().SequenceEqual(SHA256.HashData(target));
    }

    internal static void EnsureUnlinkedPath(string path)
    {
        for (var directory = new DirectoryInfo(path); directory != null; directory = directory.Parent)
            EnsureLocal(directory.FullName);
    }

    internal static void MoveDirectory(string source, string destination)
    {
        EnsureLocal(source);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        try { Directory.Move(source, destination); return; }
        catch (IOException) when (!Directory.Exists(destination) && !File.Exists(destination))
        {
            // Directory.Move cannot move a directory across volumes.
        }

        var id = Guid.NewGuid().ToString("N");
        var staging = destination + ".migration-" + id;
        var retired = source + ".migration-" + id;
        try
        {
            CopyTree(source, staging);
            Directory.Move(source, retired);
            try { Directory.Move(staging, destination); }
            catch
            {
                Directory.Move(retired, source);
                throw;
            }
            try { Directory.Delete(retired, recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine(error.Message);
            }
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        }
    }

    private static void CopyTree(string source, string destination)
    {
        EnsureLocal(source);
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            EnsureLocal(file);
            var target = Path.Combine(destination, Path.GetFileName(file));
            File.Copy(file, target);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(target, File.GetUnixFileMode(file));
        }
        foreach (var directory in Directory.EnumerateDirectories(source))
            CopyTree(directory, Path.Combine(destination, Path.GetFileName(directory)));
        Directory.SetLastWriteTimeUtc(destination, Directory.GetLastWriteTimeUtc(source));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(destination, File.GetUnixFileMode(source));
    }

    private static (int Copied, int Conflicts) CopyIntoExisting(string source, string destination)
    {
        var copied = 0;
        var conflicts = 0;
        Directory.CreateDirectory(destination);
        EnsureLocal(destination);
        EnsureLocal(source);
        foreach (var name in FileNames)
        {
            var path = Path.Combine(source, name);
            if (File.Exists(path)) CopyFile(path, Path.Combine(destination, name));
        }
        foreach (var name in DirectoryNames)
        {
            var path = Path.Combine(source, name);
            if (Directory.Exists(path)) CopyDirectory(path, Path.Combine(destination, name));
        }
        var receipt = Path.Combine(destination, ReceiptName);
        if (File.Exists(receipt)) EnsureLocal(receipt);
        var sources = ReadSources(receipt).Append(source).Distinct(StringComparer.Ordinal).ToArray();
        var receiptTemporary = receipt + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(receiptTemporary, JsonSerializer.Serialize(sources));
            File.Move(receiptTemporary, receipt, overwrite: true);
        }
        finally { File.Delete(receiptTemporary); }
        return (copied, conflicts);

        void CopyDirectory(string input, string output)
        {
            EnsureLocal(input);
            if (File.Exists(output)) { conflicts++; return; }
            Directory.CreateDirectory(output);
            EnsureLocal(output);
            foreach (var file in Directory.EnumerateFiles(input))
                CopyFile(file, Path.Combine(output, Path.GetFileName(file)));
            foreach (var directory in Directory.EnumerateDirectories(input))
                CopyDirectory(directory, Path.Combine(output, Path.GetFileName(directory)));
        }

        void CopyFile(string input, string output)
        {
            EnsureLocal(input);
            if (File.Exists(output) || Directory.Exists(output)) { conflicts++; return; }
            var temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(input, temporary);
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(temporary, File.GetUnixFileMode(input));
                File.Move(temporary, output, overwrite: false);
                copied++;
            }
            finally { File.Delete(temporary); }
        }
    }

    private static void EnsureLocal(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Data migration does not follow links: " + path);
    }
}

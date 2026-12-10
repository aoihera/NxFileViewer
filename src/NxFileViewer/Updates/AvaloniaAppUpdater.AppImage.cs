using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace NxFileViewer.Avalonia.Updates;

internal static partial class AvaloniaAppUpdater
{
    internal static bool IsAppImageName(string name) => name.Length > ".AppImage".Length &&
        name == Path.GetFileName(name) && !name.Contains('\\') && !name.Contains(':') &&
        name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase);

    internal static string? GetRunningAppImage()
    {
        if (!OperatingSystem.IsLinux()) return null;
        var path = Environment.GetEnvironmentVariable("APPIMAGE");
        return path != null && Path.IsPathFullyQualified(path) && IsAppImageName(Path.GetFileName(path))
            ? Path.GetFullPath(path) : null;
    }

    private static string RuntimeAppImageRid() =>
        "linux-" + RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

    internal static void ValidateAppImage(string path, string rid)
    {
        ValidateNativeExecutable(path, rid);
        using var input = File.OpenRead(path);
        input.Position = 8;
        if (input.ReadByte() != 'A' || input.ReadByte() != 'I' || input.ReadByte() != 2)
            throw new InvalidDataException("The update is not a Type 2 AppImage.");
    }

    private static void ReplaceProgramFile(string source, string destination, bool executable)
    {
        var staged = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(source, staged);
            if (executable) MakeExecutable(staged);
            for (var attempt = 0; ; attempt++)
            {
                try { File.Move(staged, destination, overwrite: true); return; }
                catch (Exception error) when (OperatingSystem.IsWindows() && attempt < 4 &&
                    (error is UnauthorizedAccessException || error is IOException && (error.HResult & 0xFFFF) is 5 or 32 or 33))
                {
                    Thread.Sleep(150 * (attempt + 1));
                }
            }
        }
        finally { File.Delete(staged); }
    }

    internal static bool IsNativePackageReadyPath(string fullPath, string package) =>
        IsReadyPath(fullPath, Path.GetDirectoryName(package)!, null);

    internal static bool IsReadyPath(string fullPath, string install, string? dataRoot)
    {
        var stage = Path.GetDirectoryName(fullPath);
        if (stage == null || !IsStageName(stage) || Path.GetDirectoryName(stage) is not { } updates ||
            (!SameUpdatePath(updates, UpdateDirectory(install, dataRoot)) && !SameUpdatePath(updates, UpdateDirectory(install, null))) ||
            Path.GetFileName(fullPath) != "ready") return false;
        CheckDirectory(stage);
        if (File.Exists(fullPath)) CheckFile(fullPath);
        return true;
    }
}

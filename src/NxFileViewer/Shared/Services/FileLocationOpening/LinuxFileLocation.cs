using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Emignatik.NxFileViewer.Services.FileLocationOpening;

internal static class LinuxFileLocation
{
    internal static async Task<bool> RevealAsync(string path)
    {
        // GDBus takes the URI array as one GVariant argument.
        var uri = new Uri(Path.GetFullPath(path)).AbsoluteUri.Replace("'", "%27", StringComparison.Ordinal);
        var command = Start("gdbus", "call", "--session", "--timeout", "3", "--dest", "org.freedesktop.FileManager1",
            "--object-path", "/org/freedesktop/FileManager1", "--method", "org.freedesktop.FileManager1.ShowItems",
            $"['{uri}']", "");
        using var process = command;
        if (process == null) return false;
        await process.WaitForExitAsync();
        return process.ExitCode == 0;
    }

    internal static bool OpenDockerDirectory(string path)
    {
        using var process = Start("thunar", Path.GetFullPath(path));
        return process != null;
    }

    private static Process? Start(string executable, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
        try { return Process.Start(startInfo); }
        catch (Win32Exception error) when (error.NativeErrorCode == 2) { return null; }
    }
}

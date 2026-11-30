using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Emignatik.NxFileViewer.Services.BackgroundTask;
using Emignatik.NxFileViewer.Services.Updates;

namespace Emignatik.NxFileViewer.Services.PackageOperations;

internal sealed class NxPressPlugin(string root)
{
    private PluginVersionStorage Storage => new(root, Path.Combine(root, "active.json"));

    public string? Executable => Storage.Read()?.Current;
    public bool CanRollback => File.Exists(Storage.Read()?.Previous);

    public async Task UpdateAsync(IProgressReporter progress, CancellationToken token)
    {
        var current = Storage.Read();
        var installer = new PackageEngineInstaller(rootDirectory: root);
        var installed = await installer.InstallNxPressAsync(current?.Current, progress, token).ConfigureAwait(false);
        if (installed == current?.Current) return;
        try
        {
            token.ThrowIfCancellationRequested();
            Storage.Write(installed, current?.Current);
        }
        catch
        {
            try { Directory.Delete(Path.GetDirectoryName(installed)!, recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    public void Rollback()
    {
        var state = Storage.Read();
        if (state?.Previous is not { } previous || !File.Exists(previous))
            throw new InvalidDataException("No previous NXPress installation.");
        Storage.VerifyExecutable(previous);
        Storage.Write(previous, state.Current);
    }

    public IReadOnlyList<string> OldVersions()
    {
        var state = Storage.Read();
        return OldVersionCleanup.PluginVersions(root, state?.Current, state?.Previous);
    }

    public void RemoveOldVersions(IReadOnlyList<string> paths)
    {
        var state = Storage.Read();
        foreach (var path in paths)
            OldVersionCleanup.DeletePluginVersion(root, path, state?.Current, state?.Previous);
    }

    public static IEnumerable<string> PackageArguments(PackageOperation operation, IReadOnlyList<string> sources,
        string output, string type, string keys)
    {
        var command = operation switch
        {
            PackageOperation.Merge => new[] { "--pack", Path.Combine(output, "Combined." + type) },
            PackageOperation.Split => new[] { "--split" },
            PackageOperation.Convert when type == "xci" => new[] { "--convert", "--to-xci" },
            PackageOperation.Convert => new[] { "--convert" },
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        return command.Concat(["--keys", keys, "-o", output]).Concat(sources);
    }
}

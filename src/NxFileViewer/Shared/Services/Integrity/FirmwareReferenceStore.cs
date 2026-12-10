using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Emignatik.NxFileViewer.Services.Integrity;

public static class FirmwareReferenceStore
{
    public static void Save(IReadOnlyDictionary<string, string> manifests, string applicationDirectory, CancellationToken token)
    {
        FirmwareComparison.ValidateManifests(manifests.Values);
        foreach (var name in manifests.Keys)
            if (Path.GetFileName(name) != name || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Invalid firmware manifest filename.");

        var root = Path.GetFullPath(Path.Combine(applicationDirectory, "Plugins"));
        Directory.CreateDirectory(root);
        var target = Path.Combine(root, "fwhashes");
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
            (Directory.Exists(target) && (File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0))
            throw new IOException("Firmware references must be in the program directory.");
        var stage = Path.Combine(root, ".fwhashes-stage-" + Guid.NewGuid().ToString("N"));
        var rollback = Path.Combine(root, ".fwhashes-replace-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            foreach (var manifest in manifests)
            {
                token.ThrowIfCancellationRequested();
                File.WriteAllText(Path.Combine(stage, manifest.Key), manifest.Value);
            }
            token.ThrowIfCancellationRequested();
            var lockPath = Path.Combine(root, ".fwhashes.lock");
            if (File.Exists(lockPath) && (File.GetAttributes(lockPath) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The firmware update lock must not be a symbolic link.");
            using var updateLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            token.ThrowIfCancellationRequested();
            var replacing = Directory.Exists(target);
            if (replacing) Directory.Move(target, rollback);
            try { Directory.Move(stage, target); }
            catch
            {
                if (replacing && !Directory.Exists(target)) Directory.Move(rollback, target);
                throw;
            }
            if (replacing)
            {
                try { Directory.Delete(rollback, recursive: true); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                { throw new IOException("Firmware references were updated, but the temporary previous set could not be removed.", error); }
            }
        }
        finally
        {
            // This unique directory was created here, and stays under the fixed Plugins root.
            if (Path.GetFullPath(stage).StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Directory.Exists(stage))
                Directory.Delete(stage, recursive: true);
        }
    }
}

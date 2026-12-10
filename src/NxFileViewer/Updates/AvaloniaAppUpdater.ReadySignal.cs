using System;
using System.IO;
using Emignatik.NxFileViewer.Services.Updates;

namespace NxFileViewer.Avalonia.Updates;

internal static partial class AvaloniaAppUpdater
{
    internal const string UpdateReadyFileVariable = "NXFV_UPDATE_READY_FILE";

    internal sealed class ReadySignal : IDisposable
    {
        private readonly string? _compatibilityDirectory;
        private readonly string? _createdUpdatesDirectory;
        public string LaunchPath { get; }

        internal ReadySignal(string stage, string install)
        {
            var legacyUpdates = UpdateDirectory(install, null);
            if (SameUpdatePath(Path.GetDirectoryName(stage)!, legacyUpdates))
            {
                LaunchPath = Path.Combine(stage, "ready");
                return;
            }

            // Older versions only acknowledge readiness below the program's Updates directory.
            if (!Directory.Exists(legacyUpdates))
            {
                Directory.CreateDirectory(legacyUpdates);
                _createdUpdatesDirectory = legacyUpdates;
            }
            CheckDirectory(legacyUpdates);
            _compatibilityDirectory = NewStagePath(legacyUpdates);
            Directory.CreateDirectory(_compatibilityDirectory);
            LaunchPath = Path.Combine(_compatibilityDirectory, "ready");
        }

        public void Dispose()
        {
            if (_compatibilityDirectory == null) return;
            OldVersionCleanup.TryTrimBackups(() =>
            {
                CheckDirectory(_compatibilityDirectory);
                File.Delete(LaunchPath);
                Directory.Delete(_compatibilityDirectory);
                if (_createdUpdatesDirectory != null && Directory.GetFileSystemEntries(_createdUpdatesDirectory).Length == 0)
                    Directory.Delete(_createdUpdatesDirectory);
            });
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Emignatik.NxFileViewer.FileLoading;
using Emignatik.NxFileViewer.Services.Nsz;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private enum NxPressArchiveAction { PackNup, UnpackNup, NupToNx, NxToNup }

    private bool NupToolsAvailable => !_closed && _preferences.SharedSettings.EnableNup &&
        _batchCancellation == null && _mtpCancellation == null && _fileVerificationCancellation == null;

    private string NxPressText(string english, string german, string french, string spanish) =>
        _preferences.Language.Split('-', '_')[0].ToLowerInvariant() switch
        {
            "de" => german,
            "fr" => french,
            "es" => spanish,
            _ => english
        };

    private void RefreshNupTools()
    {
        NupToolsButton.IsVisible = _preferences.SharedSettings.EnableNup;
        NupToolsButton.IsEnabled = NupToolsAvailable;
        NupToNxMenu.IsEnabled = UnpackNupMenu.IsEnabled = _overviewPackage?.Type == "NUP" && File.Exists(_overviewPackage.Path);
        PackNupMenu.Header = NxPressText("Pack dump folder…", "Dump-Ordner packen…",
            "Créer un NUP depuis un dossier…", "Empaquetar carpeta de volcado…");
        UnpackNupMenu.Header = NxPressText("Unpack opened NUP…", "Geöffnete NUP-Datei entpacken…",
            "Extraire le NUP ouvert…", "Extraer el NUP abierto…");
    }

    private async void PackNupClicked(object? sender, RoutedEventArgs e) => await RunNupToolAsync(NxPressArchiveAction.PackNup);

    private async void UnpackNupClicked(object? sender, RoutedEventArgs e) => await RunNupToolAsync(NxPressArchiveAction.UnpackNup);

    private async void NupToNxClicked(object? sender, RoutedEventArgs e) => await RunNupToolAsync(NxPressArchiveAction.NupToNx);

    private async void NxToNupClicked(object? sender, RoutedEventArgs e) => await RunNupToolAsync(NxPressArchiveAction.NxToNup);

    private async Task RunNupToolAsync(NxPressArchiveAction action)
    {
        if (!NupToolsAvailable) return;
        var executable = ResolveNxPressExecutable(_preferences.NxPressPath);
        if (!File.Exists(executable))
        {
            StatusText.Text = $"NXPress · {_text.Component_NotInstalled}";
            return;
        }

        var source = _overviewPackage?.Path;
        if (action == NxPressArchiveAction.PackNup)
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = PackNupMenu.Header?.ToString(),
                SuggestedStartLocation = await GetStartFolderAsync(source)
            });
            source = folders.FirstOrDefault()?.TryGetLocalPath();
        }
        else if (action == NxPressArchiveAction.NxToNup)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "NX → NUP",
                SuggestedStartLocation = await GetStartFolderAsync(source),
                FileTypeFilter = [new FilePickerFileType("NXFormat") { Patterns = ["*.nx"] }]
            });
            source = files.FirstOrDefault()?.TryGetLocalPath();
        }

        if (source == null || !NupToolsAvailable) return;
        var validSource = action switch
        {
            NxPressArchiveAction.PackNup => Directory.Exists(source),
            NxPressArchiveAction.NxToNup => File.Exists(source) && string.Equals(Path.GetExtension(source), ".nx", StringComparison.OrdinalIgnoreCase),
            _ => File.Exists(source) && NupReader.IsNup(source)
        };
        if (!validSource) return;

        var destinationFolders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = _text.Output_Title,
            SuggestedStartLocation = await GetStartFolderAsync(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(source)))
        });
        if (!NupToolsAvailable || destinationFolders.FirstOrDefault()?.TryGetLocalPath() is not { } destination)
            return;

        using var workspace = LockWorkspace(FileTab);
        using var cancellation = new CancellationTokenSource();
        _batchCancellation = cancellation;
        SetBatchBusy(true);
        FilePackageCancelButton.IsVisible = true;
        RefreshFilePackageActions();
        StatusText.Text = $"NXPress · {Path.GetFileName(Path.TrimEndingDirectorySeparator(source))}";
        try
        {
            var result = await Task.Run(() => RunNupJob(executable, source, destination, action, cancellation.Token),
                cancellation.Token);
            if (!_closed)
            {
                StatusText.Text = $"{_text.Status_Ready} · {result}";
                LogSession("INFO", StatusText.Text, "NXPRESS");
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            if (!_closed) StatusText.Text = _text.Log_SaveFileCanceled;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
            System.ComponentModel.Win32Exception or ZstdSharp.ZstdException)
        {
            if (!_closed)
            {
                StatusText.Text = $"NXPress · {error.Message}";
                LogSession("ERROR", error.Message, "NXPRESS");
            }
        }
        finally
        {
            _batchCancellation = null;
            if (!_closed)
            {
                SetBatchBusy(false);
                FilePackageCancelButton.IsVisible = false;
                RefreshFilePackageActions();
            }
        }
    }

    private string RunNupJob(string executable, string source, string destination, NxPressArchiveAction action, CancellationToken token)
    {
        var staging = Path.Combine(destination, ".nxfv-nup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var command = action switch
            {
                NxPressArchiveAction.UnpackNup => "-D",
                NxPressArchiveAction.NupToNx => "--to-nx",
                _ => "--nup"
            };
            NszProcess.Run(executable, [command, "-o", staging, source], staging, token,
                onDiagnostic: line => QueuePluginLog("DEBUG", "NXPRESS", line), toolName: "NXPress");
            token.ThrowIfCancellationRequested();

            var outputs = Directory.GetFileSystemEntries(staging);
            var outputIsDirectory = action == NxPressArchiveAction.UnpackNup;
            var expectedExtension = action == NxPressArchiveAction.NupToNx ? ".nx" : ".nup";
            if (outputs.Length != 1 || (outputIsDirectory
                ? !Directory.Exists(outputs[0])
                : !File.Exists(outputs[0]) || !string.Equals(Path.GetExtension(outputs[0]), expectedExtension, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException(NxPressText("NXPress produced no usable output.",
                    "NXPress hat keine verwendbare Ausgabe erzeugt.", "NXPress n’a produit aucun résultat utilisable.",
                    "NXPress no produjo un resultado utilizable."));

            var output = outputs[0];
            var published = Path.Combine(destination, Path.GetFileName(output));
            token.ThrowIfCancellationRequested();
            if (outputIsDirectory) Directory.Move(output, published);
            else File.Move(output, published);
            return published;
        }
        finally
        {
            try { Directory.Delete(staging, recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                QueuePluginLog("WARN", "NXPRESS", error.Message);
            }
        }
    }
}

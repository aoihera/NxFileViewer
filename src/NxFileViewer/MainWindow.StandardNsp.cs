using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using global::Avalonia.Threading;
using LibHac.Common;
using LibHac.Common.Keys;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private static string StandardNspText(string german, string english) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? german : english;

    private async void CheckStandardNspClicked(object? sender, RoutedEventArgs e) => await RunStandardNsp(false);

    private async void RebuildStandardNspClicked(object? sender, RoutedEventArgs e) => await RunStandardNsp(true);

    private async Task RunStandardNsp(bool rebuild)
    {
        if (_openedPath is not { } path || _overviewPackage?.Type != "NSP" || _workspaceJobs.Count > 0) return;
        if (_keysPath is not { } keys)
        {
            StatusText.Text = StandardNspText("StandardNSP benötigt prod.keys.", "StandardNSP requires prod.keys.");
            return;
        }

        using var job = LockWorkspace(FileTab);
        using var cancellation = new CancellationTokenSource();
        var version = _openVersion;
        _fileVerificationCancellation = cancellation;
        StandardNspButton.IsEnabled = VerifyFileButton.IsEnabled = false;
        VerifyFileCancelButton.IsVisible = VerifyFileCancelButton.IsEnabled = true;
        try
        {
            string? output = null;
            if (rebuild)
            {
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = StandardNspText("StandardNSP speichern", "Save StandardNSP"),
                    SuggestedFileName = Path.GetFileNameWithoutExtension(path) + ".standard.nsp",
                    DefaultExtension = "nsp",
                    FileTypeChoices = [new FilePickerFileType("NSP") { Patterns = ["*.nsp"] }]
                });
                output = file?.TryGetLocalPath();
                if (output == null) return;
                if (File.Exists(output)) throw new IOException(StandardNspText(
                    "Für den Neuaufbau einen freien Dateinamen wählen.", "Choose an unused filename for the rebuilt NSP."));
            }

            StatusText.Text = StandardNspText("StandardNSP wird geprüft…", "Checking StandardNSP…");
            FileStatusProgress.IsIndeterminate = FileStatusProgress.IsVisible = true;
            var progress = new Progress<string>(name =>
            {
                if (!_closed && version == _openVersion && ReferenceEquals(_fileVerificationCancellation, cancellation))
                    StatusText.Text = $"StandardNSP · {name}";
            });
            Task<string?> SelectReference(bool signedTicket) => Dispatcher.UIThread.InvokeAsync(async () =>
            {
                cancellation.Token.ThrowIfCancellationRequested();
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = signedTicket
                        ? StandardNspText("Referenz-NSP mit signiertem Update-Ticket auswählen", "Select reference NSP with signed update ticket")
                        : StandardNspText("StandardNSP oder Common-Zertifikat auswählen", "Select a StandardNSP or common certificate"),
                    FileTypeFilter = signedTicket ? [new FilePickerFileType("NSP") { Patterns = ["*.nsp"] }]
                        : [new FilePickerFileType("NSP / CERT") { Patterns = ["*.nsp", "*.cert"] }]
                });
                var reference = files.FirstOrDefault()?.TryGetLocalPath();
                if (reference == null) cancellation.Cancel();
                return reference;
            });
            var result = await Task.Run(() => StandardNsp.Run(path, keys, output, cancellation.Token, progress, SelectReference));
            if (_closed || version != _openVersion) return;

            var summary = result.Differences.Count == 0
                ? StandardNspText("StandardNSP-konform", "StandardNSP compliant")
                : StandardNspText("StandardNSP-Abweichungen (normalisierbar)", "StandardNSP differences (can be normalized)");
            StatusText.Text = result.OutputHash == null
                ? (result.Differences.Count == 0 ? summary : $"{summary} · {result.Differences[0]}")
                : $"{StandardNspText("StandardNSP gespeichert", "StandardNSP saved")} · SHA-256 {result.OutputHash}";
            LogFileSection(_openedDisplayPath ?? path, new[] { ("INFO", summary) }
                .Concat(result.Differences.Select(message => ("WARN", message)))
                .Concat(result.OutputHash == null ? [] : new[] { ("INFO", $"{output} · SHA-256 {result.OutputHash}") }));
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            if (!_closed && version == _openVersion) StatusText.Text = _text.Log_NcasIntegrityCanceled;
        }
        catch (Exception error) when (IsContentError(error) || error is OverflowException)
        {
            if (_closed || version != _openVersion) return;
            var summary = error is MissingKeyException
                ? StandardNspText("StandardNSP unvollständig geprüft", "StandardNSP check incomplete")
                : StandardNspText("StandardNSP-Prüfung fehlgeschlagen", "StandardNSP check failed");
            StatusText.Text = $"{summary} · {error.Message}";
            LogFileSection(_openedDisplayPath ?? path, [("ERROR", StatusText.Text)]);
        }
        finally
        {
            _fileVerificationCancellation = null;
            if (!_closed)
            {
                StandardNspButton.IsEnabled = true;
                VerifyFileButton.IsEnabled = _openedPath != null && _overviewPackage is { Type: not "NRO" };
                VerifyFileCancelButton.IsVisible = VerifyFileCancelButton.IsEnabled = false;
                FileStatusProgress.IsVisible = false;
            }
        }
    }
}

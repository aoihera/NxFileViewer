using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Emignatik.NxFileViewer.Services.Nsz;
using Emignatik.NxFileViewer.Services.PackageOperations;
using Emignatik.NxFileViewer.Settings;
namespace NxFileViewer.Avalonia;
public partial class MainWindow
{
    internal delegate void PackageProgress(string message, double? fraction = null);

    private async void RunOpenedPackageAction(object? sender, RoutedEventArgs e)
    {
        if (_fileVerificationCancellation != null || _overviewPackage is not { } package ||
            sender is not Button { Tag: string action } button) return;
        await RunPackageActionAsync(action, [package.Path], _openedDisplayPath?.Split(" :: ", 2)[0] ?? package.Path,
            button.Content?.ToString(), workspace: FileTab);
    }

    private async void RunBatchPackageAction(object? sender, RoutedEventArgs e)
    {
        if (_batchCancellation != null || (sender as Button)?.Tag is not string action) return;

        var rows = FilteredBatchRows().DistinctBy(row => row.Path).Where(row => !Emignatik.NxFileViewer.Services.Mtp.MtpDirectSource.IsDirect(row.Path)).Where(row => !row.HasError && row.RawFileType is "NSP" or "NSZ" or "XCI" or "XCZ").ToArray();
        rows = action switch { "Compress" => rows.Where(row => row.RawFileType is "NSP" or "XCI").ToArray(), "Decompress" => rows.Where(row => row.RawFileType is "NSZ" or "XCZ").ToArray(), "Split" => rows.Where(row => row.HasMultiplePackages).ToArray(), "Merge" when rows.Length < 2 => [], _ => rows };
        if (_preferences.PackageEngines().FirstOrDefault(PackageEngine.None) == PackageEngine.NxPress)
            rows = action switch
            {
                "Nsp" => rows.Where(row => row.RawFileType is "XCI" or "XCZ").ToArray(),
                "Xci" => rows.Where(row => row.RawFileType is "NSP" or "NSZ").ToArray(),
                _ => rows
            };
        await RunPackageActionAsync(action, rows.Select(row => row.Path).ToArray(),
            rows.FirstOrDefault()?.DisplayPath.Split(" :: ")[0], (sender as Button)?.Content?.ToString());
    }

    internal static string[][] GroupBatchPackageInputs(string action, string[] paths) =>
        action == "Merge" ? [paths] : paths.Select(path => new[] { path }).ToArray();

    private async Task RunPackageActionAsync(string action, string[] paths, string? firstDisplayPath, string? title, string? targetType = null, TabItem? workspace = null)
    {
        if (_batchCancellation != null || _mtpCancellation != null || paths.Length == 0) return;
        if (action is "Compress" or "Decompress" ? !_preferences.NszActive : !_preferences.PackageOperationsActive)
        {
            StatusText.Text = action is "Compress" or "Decompress" ? _text.Features_PluginsDisabled : _text.Features_PackageOperationsDisabled;
            return;
        }
        var preferences = _preferences;
        var compression = action is "Compress" or "Decompress";
        var executable = PackageEnginePaths.ResolveRust(preferences.RustBackendPath ?? "");
        var kronos = ResolvePackageKronosDirectory(preferences);
        var engines = preferences.PackageEngines();
        var engineAvailable = compression
            ? preferences.CompressionEngines().Any(engine => File.Exists(CompressionExecutable(engine, executable, preferences)))
            : engines.Any(engine => PackageEngineAvailable(engine, executable, kronos, ResolveNxPressExecutable(preferences.NxPressPath)));
        if (!File.Exists(_keysPath) || !engineAvailable)
        {
            StatusText.Text = !File.Exists(_keysPath) ? _text.Nsz_KeysMissing : _text.Package_Missing;
            return;
        }
        var outputMode = _preferences.OutputModes?.GetValueOrDefault(action, 1) ?? 1;
        SinglePackageOutput? singleOutput = null;
        string destination;
        if (workspace == FileTab && compression)
        {
            singleOutput = await ChooseSinglePackageOutputAsync(paths[0], firstDisplayPath ?? paths[0], action, outputMode);
            if (singleOutput == null || _closed || _openedPath != paths[0]) return;
            destination = Path.GetDirectoryName(singleOutput.Path)!;
        }
        else
        {
            var initialFolder = outputMode == 2 ? _preferences.CustomOutputFolder : Path.GetDirectoryName(firstDisplayPath ?? paths[0]);
            var suggested = await GetStartFolderAsync(initialFolder);
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title, SuggestedStartLocation = suggested });
            if (folders.FirstOrDefault()?.TryGetLocalPath() is not { } folder || _closed) return;
            destination = outputMode == 1 ? Path.Combine(folder, action) : folder;
        }
        using var workspaceJob = LockWorkspace(workspace ?? BatchTab);
        using var cancellation = new CancellationTokenSource(); _batchCancellation = cancellation; SetBatchBusy(true);
        FilePackageCancelButton.IsVisible = workspace == FileTab;
        RefreshFilePackageActions();
        var keys = Path.GetFullPath(_keysPath!);
        var label = (title ?? action).TrimEnd('.', '…');
        var groups = GroupBatchPackageInputs(action, paths);
        string? verifiedOutput = null;
        var logPlugin = "PACKAGE";
        try
        {
            for (var index = 0; index < groups.Length; index++)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                var sources = groups[index];
                var groupLabel = groups.Length > 1 ? $"{label} {index + 1}/{groups.Length}" : label;
                var active = true;
                IProgress<(string Message, double? Fraction)> updates = new Progress<(string Message, double? Fraction)>(update =>
                {
                    if (_closed || !active || !ReferenceEquals(_batchCancellation, cancellation)) return;
                    StatusText.Text = $"{groupLabel} · {update.Message}";
                    BatchProgress.IsIndeterminate = update.Fraction == null;
                    if (update.Fraction is { } fraction) BatchProgress.Value = fraction * 100;
                });
                BatchProgress.Maximum = 100;
                BatchProgress.IsIndeterminate = true;
                StatusText.Text = groupLabel;
                string result;
                long? outputSize;
                try
                {
                    (result, outputSize) = await Task.Run(() =>
                    {
                        var physicalSources = sources.Select(source => MaterializeBatchSource(source, cancellation.Token)).ToArray();
                        var published = RunPackageJob(action, physicalSources, destination, executable, kronos, keys, preferences,
                            (message, fraction) => updates.Report((message, fraction)), cancellation.Token, targetType, singleOutput,
                            plugin => logPlugin = plugin);
                        try
                        {
                            return (published, (long?)(File.Exists(published) ? new FileInfo(published).Length :
                                Directory.EnumerateFiles(published, "*", SearchOption.AllDirectories).Sum(path => new FileInfo(path).Length)));
                        }
                        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                        { return (published, (long?)null); }
                    });
                }
                finally { active = false; }
                if (_closed) return;
                if (workspace == null || workspace == BatchTab)
                {
                    for (var rowIndex = 0; rowIndex < _batchRows.Count; rowIndex++)
                        if (sources.Contains(_batchRows[rowIndex].Path))
                            _batchRows[rowIndex] = _batchRows[rowIndex] with { OutputPath = result, OutputSize = outputSize, ConversionStatus = _text.Status_Ready };
                    RefreshBatchFilter();
                }
                if (singleOutput != null) verifiedOutput = result;
                StatusText.Text = $"{_text.Nsz_Verified} · {result}";
                LogSession("INFO", StatusText.Text, logPlugin);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { if (!_closed) StatusText.Text = _text.Log_SaveFileCanceled; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or LibHac.Common.LibHacException or LibHac.NSZ.NczFormatException or ZstdSharp.ZstdException or System.ComponentModel.Win32Exception)
        { if (!_closed) { StatusText.Text = $"{_text.BatchIntegrity_Error} · {ex.Message}"; LogSession("ERROR", ex.Message, logPlugin); } }
        finally
        {
            _batchCancellation = null;
            ClearBatchExtraction();
            if (_closed) ResetBatchWorkingFiles();
            if (!_closed)
            {
                SetBatchBusy(false);
                FilePackageCancelButton.IsVisible = false;
                RefreshFilePackageActions();
            }
        }
        if (_closed || verifiedOutput == null) return;
        workspaceJob.Dispose();
        if (await ConfirmPluginCleanupAsync(label, $"{_text.Nsz_Verified}{Environment.NewLine}{verifiedOutput}", _text.MenuItem_Open))
        {
            await OpenFileAsync(verifiedOutput);
            if (!_closed && _openedPath == verifiedOutput && _fileVerificationCancellation == null)
            {
                OverviewIntegrity.Text = _text.NcasIntegrity_Original;
                ApplyIntegrityColor(OverviewIntegrity);
                StatusText.Text = $"{_text.Nsz_Verified} · {verifiedOutput}";
            }
        }
    }
    private static PackageFile VerifyPackageJobFile(string path, string keys, CancellationToken token, Action<string, int, int, bool>? hashProgress = null)
    {
        var checks = new List<NcaHashResult>();
        var package = PackageFile.Read(path, keys, checks, token, includeDetails: false, hashProgress: hashProgress);
        if (package.MetadataError != null || package.Titles.Count == 0 || checks.Count == 0 || checks.Any(check => check.Matches != true || check.Signature != LibHac.Common.Validity.Valid || check.Error != null))
            throw new InvalidDataException("Package integrity verification failed: " + path);
        if (package.Type == "XCI") XciPartitionIntegrity.Verify(path, token);
        return package;
    }
    internal string RunPackageJob(string action, string[] sources, string destination, string executable, string kronos, string keys, ViewerPreferences preferences, PackageProgress progress, CancellationToken token, string? targetType, SinglePackageOutput? singleOutput, Action<string> selectLogPlugin)
    {
        var job = Path.Combine(Path.GetFullPath(destination), ".nxfv-package-" + Guid.NewGuid().ToString("N"));
        var output = Path.Combine(job, "output"); Directory.CreateDirectory(output);
        var locks = new List<FileStream>();
        try
        {
            var before = new List<PackageFile>(); var prepared = new List<string>();
            var titleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var expectedTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var expectedContents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var compression = action is "Compress" or "Decompress";
            PackageFile Verify(string path, string phase, int index, int count)
            {
                var current = $"{phase} {index}/{count} · {Path.GetFileName(path)}";
                progress(current);
                return VerifyPackageJobFile(path, keys, token, (name, position, total, completed) =>
                    progress($"{current} · {string.Format(_text.NcaHash_ProgressText, position, total)} {name}",
                        (double)(position - (completed ? 0 : 1)) / total));
            }

            foreach (var source in sources)
            {
                token.ThrowIfCancellationRequested(); locks.Add(new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read));
                var package = Verify(source, _text.Nsz_PhaseSource, before.Count + 1, sources.Length);
                before.Add(package);
                AddPackageInputIdentity(package, () => PackageFile.ContentDigests(source, !compression, token),
                    titleIds, expectedTitles, expectedContents);
                var input = source;
                if (!compression && package.Type is "NSZ" or "XCZ")
                {
                    var folder = Path.Combine(job, "inputs", prepared.Count.ToString()); Directory.CreateDirectory(folder);
                    var compressionEngines = preferences.CompressionEngines();
                    var packageEngines = preferences.PackageEngines();
                    if (packageEngines.FirstOrDefault(PackageEngine.None) == PackageEngine.NxPress)
                        compressionEngines = [NszCompressionEngine.NxPress, .. compressionEngines.Where(engine => engine != NszCompressionEngine.NxPress)];
                    else if (packageEngines.Contains(PackageEngine.NxPress) && !compressionEngines.Contains(NszCompressionEngine.NxPress))
                        compressionEngines = [.. compressionEngines, NszCompressionEngine.NxPress];
                    RunCompressionEngine(source, folder, executable, keys, NszOperation.Decompress, preferences, progress,
                        token, selectLogPlugin, engines: compressionEngines);
                    input = Directory.GetFiles(folder).Single(); Verify(input, _text.Nsz_PhaseSource, before.Count, sources.Length);
                }
                prepared.Add(input);
            }
            if (action == "Split" && before.Single().Titles.Count <= 1) throw new InvalidDataException("The source contains only one title.");

            if (compression)
            {
                RunCompressionEngine(sources.Single(), output, executable, keys, action == "Compress" ? NszOperation.Compress : NszOperation.Decompress, preferences, progress, token, selectLogPlugin, ValidateOutputs);
            }
            else
            {
                selectLogPlugin("PACKAGE");
                var operation = action == "Merge" ? PackageOperation.Merge : action == "Split" ? PackageOperation.Split : PackageOperation.Convert;
                var nxPressCardMerge = operation == PackageOperation.Merge &&
                    preferences.PackageEngines().FirstOrDefault(PackageEngine.None) == PackageEngine.NxPress &&
                    prepared.Any(path => Path.GetExtension(path).Equals(".xci", StringComparison.OrdinalIgnoreCase));
                var type = targetType ?? (action == "Xci" || nxPressCardMerge ? "xci" : "nsp");
                output = RunPackageEngines(preferences.PackageEngines(), operation, prepared, type,
                    executable, kronos, keys, job, ValidateOutputs, progress, token, targetType != null, selectLogPlugin, ResolveNxPressExecutable(preferences.NxPressPath));
            }

            void ValidateOutputs(string candidate)
            {
                var outputs = Directory.GetFiles(candidate, "*", SearchOption.AllDirectories);
                if (outputs.Length == 0 || action != "Split" && outputs.Length != 1) throw new InvalidDataException("Unexpected package output count.");
                var actualTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var actualContents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var index = 0; index < outputs.Length; index++)
                {
                    var path = outputs[index];
                    var package = Verify(path, _text.Nsz_PhaseOutput, index + 1, outputs.Length);
                    if (action == "Split" && package.Titles.Count != 1) throw new InvalidDataException("Split output contains multiple titles.");
                    foreach (var title in package.Titles) if (!actualTitles.Add(title.TitleId + ":" + title.Version.Version)) throw new InvalidDataException("Duplicate output title.");
                    foreach (var entry in PackageFile.ContentDigests(path, !compression, token))
                    {
                        if (actualContents.TryGetValue(entry.Key, out var previous) && previous != entry.Value) throw new InvalidDataException("Conflicting output contents.");
                        actualContents[entry.Key] = entry.Value;
                    }
                }
                if (!expectedTitles.SetEquals(actualTitles) || expectedContents.Count != actualContents.Count || expectedContents.Any(entry => !actualContents.TryGetValue(entry.Key, out var hash) || hash != entry.Value))
                    throw new InvalidDataException("The output does not preserve the source contents and title versions.");
            }
            progress(_text.Nsz_PhasePublish);
            return PublishPackageOutput(output, destination, action, singleOutput, token);
        }
        finally
        {
            foreach (var handle in locks) handle.Dispose();
            try { if (Directory.Exists(job)) Directory.Delete(job, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
    internal static void AddPackageInputIdentity(PackageFile package, Func<IReadOnlyDictionary<string, string>> readContents,
        HashSet<string> titleIds, HashSet<string> expectedTitles, Dictionary<string, string> expectedContents)
    {
        foreach (var title in package.Titles)
        {
            if (!titleIds.Add(title.TitleId))
                throw new InvalidDataException("Duplicate title/version: " + title.TitleId);
            expectedTitles.Add(title.TitleId + ":" + title.Version.Version);
        }
        foreach (var (name, digest) in readContents())
        {
            if (expectedContents.TryGetValue(name, out var previous) && previous != digest)
                throw new InvalidDataException("Conflicting contents: " + name);
            expectedContents[name] = digest;
        }
    }

    internal static string PublishPackageOutput(string output, string destination, string action,
        SinglePackageOutput? singleOutput, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (singleOutput != null)
        {
            File.Move(Directory.GetFiles(output).Single(), singleOutput.Path, overwrite: singleOutput.Replace);
            return singleOutput.Path;
        }

        var published = Path.Combine(Path.GetFullPath(destination),
            "NxFileViewer-" + action + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.Move(output, published);
        return published;
    }

    private void RunCompressionEngine(string source, string output, string executable, string keys, NszOperation operation,
        ViewerPreferences preferences, PackageProgress progress, CancellationToken token, Action<string> selectLogPlugin,
        Action<string>? validateOutput = null, NszCompressionEngine[]? engines = null)
    {
        RunCompressionAttempts(engines ?? preferences.CompressionEngines(), output, RunStage, validateOutput, selectLogPlugin,
            (plugin, fallback) =>
            {
                progress(fallback);
                QueuePluginLog("WARN", plugin, fallback);
            }, token);

        void RunStage(NszCompressionEngine selection, string attempt)
        {
            var plugin = CompressionPlugin(selection);
            var engine = CompressionExecutable(selection, executable, preferences);
            if (string.IsNullOrWhiteSpace(engine) || !File.Exists(engine))
                throw new FileNotFoundException("Compression engine not installed.", engine);

            if (selection == NszCompressionEngine.NxPress)
            {
                var extension = (operation, Path.GetExtension(source).ToLowerInvariant()) switch
                {
                    (NszOperation.Compress, ".xci") => ".xcz",
                    (NszOperation.Compress, _) => ".nsz",
                    (NszOperation.Decompress, ".xcz") => ".xci",
                    _ => ".nsp"
                };
                var args = NszCommandArguments.BuildArguments(source, attempt, keys, operation,
                    Math.Min(preferences.CompressionLevel, 19), (NszCompressionMode)preferences.CompressionMode);
                RunNxPress(engine, args, attempt, $"{operation} · {Path.GetFileName(source)}", progress, token);
                var target = Path.Combine(attempt, Path.GetFileNameWithoutExtension(source) + extension);
                if (!File.Exists(target))
                    throw new InvalidDataException("Unexpected NXPress compression output.");
                if (extension is ".xci" or ".xcz")
                    PreserveXciLayout(source, target, operation, progress, token);
                return;
            }

            var useNsz = selection == NszCompressionEngine.Nsz;
            using (var alias = new NszInputAlias(source, attempt, keys, token))
            {
                var args = useNsz
                    ? NszCommandArguments.BuildArguments(alias.SourceArgument, ".", alias.KeysArgument, operation,
                        preferences.CompressionLevel, (NszCompressionMode)preferences.CompressionMode,
                        preferences.CompressionBlockSize, useRelativePaths: true)
                    : NszCommandArguments.BuildRustArguments(alias.SourceArgument, ".", alias.KeysArgument,
                        preferences.CompressionLevel, operation);
                var phase = $"{(useNsz ? "nicoboss/nsz" : "nscb_rust")} · {Path.GetFileName(source)}";
                progress(phase);
                QueuePluginLog("INFO", plugin, phase);
                NszProcess.Run(Path.GetFullPath(engine), args, attempt, token,
                    update => progress($"{phase} · {update.Details}", update.Fraction),
                    onDiagnostic: line => QueuePluginLog("DEBUG", plugin, line));
                alias.RestoreOutputName(operation);
            }
            if (Path.GetExtension(source).ToLowerInvariant() is ".xci" or ".xcz")
            {
                var extension = operation == NszOperation.Compress ? ".xcz" : ".xci";
                var target = Path.Combine(attempt, Path.GetFileNameWithoutExtension(source) + extension);
                PreserveXciLayout(source, target, operation, progress, token);
            }
        }
    }

    private void PreserveXciLayout(string source, string target, NszOperation operation, PackageProgress progress, CancellationToken token)
    {
        progress($"{_text.Nsz_PhaseLayout} · {Path.GetFileName(source)}");
        XciPartitionIntegrity.PreserveStagedPrefix(source, target, token);
        if (operation == NszOperation.Decompress)
        {
            XciPartitionIntegrity.CorrectStagedLayout(source, target, token);
            XciPartitionIntegrity.NormalizeStagedGamecardHeader(target, token);
        }
    }

    private static string? CompressionExecutable(NszCompressionEngine engine, string rust, ViewerPreferences preferences) =>
        engine switch
        {
            NszCompressionEngine.Nsz => preferences.NszCliPath,
            NszCompressionEngine.NxPress => ResolveNxPressExecutable(preferences.NxPressPath),
            _ => rust
        };

    private static string CompressionPlugin(NszCompressionEngine engine) => engine switch
    {
        NszCompressionEngine.Nsz => "NSZ",
        NszCompressionEngine.NxPress => "NXPRESS",
        _ => "PACKAGE"
    };

    private static string CompressionEngineName(NszCompressionEngine engine) => engine switch
    {
        NszCompressionEngine.Nsz => "nicoboss/nsz",
        NszCompressionEngine.NxPress => "NXPress",
        _ => "nscb_rust"
    };

    internal static void RunCompressionAttempts(NszCompressionEngine[] attempts, string output, Action<NszCompressionEngine, string> runStage,
        Action<string>? validateOutput, Action<string> selectLogPlugin, Action<string, string> reportFallback, CancellationToken token)
    {
        if (attempts.Length == 0) throw new InvalidDataException("No compression engine selected.");
        for (var index = 0; index < attempts.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            var plugin = CompressionPlugin(attempts[index]);
            selectLogPlugin(plugin);
            var attempt = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, ".nxfv-engine-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(attempt);
            try
            {
                runStage(attempts[index], attempt);
                var files = Directory.GetFiles(attempt);
                if (files.Length != 1) throw new InvalidDataException("Unexpected compression output count.");
                validateOutput?.Invoke(attempt);
                token.ThrowIfCancellationRequested();
                File.Move(files[0], Path.Combine(output, Path.GetFileName(files[0])), false);
                return;
            }
            catch (Exception error) when (index + 1 < attempts.Length && !token.IsCancellationRequested &&
                error is IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or LibHac.Common.LibHacException or LibHac.NSZ.NczFormatException or ZstdSharp.ZstdException)
            {
                reportFallback(plugin, error.Message + " · Backup: " + CompressionEngineName(attempts[index + 1]));
            }
            finally { if (Directory.Exists(attempt)) Directory.Delete(attempt, true); }
        }
    }
}

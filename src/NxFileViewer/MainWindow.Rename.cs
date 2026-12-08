using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LibHac.Ncm;
using Emignatik.NxFileViewer.Services.FileRenaming;
using Emignatik.NxFileViewer.Services.FileRenaming.Models.PatternParts;
using Emignatik.NxFileViewer.Utils.CustomAttributes;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private string? _renameSource;
    private int _renameVersion;
    private sealed record RenamePresetChoiceRow(string Name, string Pattern)
    {
        public override string ToString() => Name;
    }

    private void LoadRenamePresets()
    {
        using var resource = typeof(MainWindow).Assembly.GetManifestResourceStream("Viewer.NamingPresets.json")
            ?? throw new InvalidDataException("Naming presets missing.");
        using var catalog = JsonDocument.Parse(resource);
        var language = _text.CultureName.Split('-')[0];
        var choices = new List<RenamePresetChoiceRow>();
        foreach (var section in new[] { "Application", "Patch", "Addon", "Combined", "MultiPackage" })
        {
            var label = section switch
            {
                "Application" => _text.RenamingTool_ApplicationPattern,
                "Patch" => _text.RenamingTool_PatchPattern,
                "Addon" => _text.RenamingTool_AddonPattern,
                "Combined" => _text.RenamingTool_SuperPattern,
                _ => _text.RenamingTool_MultiPattern
            };
            foreach (var preset in catalog.RootElement.GetProperty(section).GetProperty("Presets").EnumerateArray())
            {
                var pattern = preset.GetProperty("Pattern").GetString()!;

                var names = preset.GetProperty("Names");
                var name = names.TryGetProperty(language, out var localized) ? localized.GetString() : names.GetProperty("en").GetString();
                choices.Add(new RenamePresetChoiceRow(label + " · " + name, pattern));
            }
        }
        RenamePresetChoice.ItemsSource = choices;
        RenamePresetChoice.SelectedIndex = choices.Count > 0 ? 0 : -1;
    }

    private void RenamePresetSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (RenamePresetChoice.SelectedItem is not RenamePresetChoiceRow preset) return;
        ++_renameVersion;
        RenamePattern.Text = preset.Pattern;
    }

    private async void SuggestRename(object? sender, RoutedEventArgs e)
    {
        if (_renameSource is not { } source) return;
        var version = ++_renameVersion;
        var keysPath = _keysPath;
        var pattern = RenamePattern.Text;
        try
        {
            var suggestion = await Task.Run(() => CreateRenameName(source, keysPath, pattern));
            if (_closed || version != _renameVersion || source != _renameSource) return;
            RenameTargetName.Text = suggestion;
            RenameStatus.Text = _text.RenamingTool_StatusSimulation;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
            ArgumentException or LibHac.Common.LibHacException or LibHac.NSZ.NczFormatException or ZstdSharp.ZstdException or OverflowException)
        {
            if (!_closed && version == _renameVersion)
                RenameStatus.Text = ex.Message;
        }
    }

    private static readonly Lazy<IReadOnlyDictionary<string, string>> DefaultRenamePatterns = new(() =>
    {
        using var resource = typeof(MainWindow).Assembly.GetManifestResourceStream("Viewer.NamingPresets.json")
            ?? throw new InvalidDataException("Naming presets missing.");
        using var catalog = JsonDocument.Parse(resource);
        return catalog.RootElement.EnumerateObject().Where(section => section.Value.ValueKind == JsonValueKind.Object &&
            section.Value.TryGetProperty("Presets", out _))
            .ToDictionary(section => section.Name, section =>
            {
                var presets = section.Value.GetProperty("Presets").EnumerateArray().ToArray();
                var preferred = presets.FirstOrDefault(item => item.GetProperty("Id").GetString() == "offline");
                return (preferred.ValueKind == JsonValueKind.Undefined
                    ? presets.First(item => item.GetProperty("Id").GetString() == "default") : preferred).GetProperty("Pattern").GetString()!;
            });
    });

    internal string CreateRenameName(string source, string? keysPath, string? customPattern,
        PackageFile? existingPackage = null, Func<string, string?>? lookup = null, System.Threading.CancellationToken token = default)
    {
        if (Emignatik.NxFileViewer.Services.Mtp.MtpDirectSource.IsDirect(source)) throw new IOException("MTP direct sources cannot be renamed.");
        var package = existingPackage ?? PackageFile.Read(source, keysPath, null, token, includeDetails: false);
        if (package.Titles.Count == 0)
            throw new InvalidDataException(package.MetadataError ?? "No title metadata available.");

        var content = package.Titles.FirstOrDefault(title => title.Type == ContentMetaType.Application)
            ?? package.Titles[0];
        if (content.DetailsError != null) throw new InvalidDataException(content.DetailsError);
        var section = content.Type switch
        {
            ContentMetaType.Application => "Application",
            ContentMetaType.Patch => "Patch",
            ContentMetaType.AddOnContent => "Addon",
            _ => throw new InvalidDataException("Unsupported content type.")
        };
        if (package.Titles.Count > 1)
            section = package.Titles.Select(title => title.ApplicationTitleId).Distinct().Count() > 1
                ? "MultiPackage" : "Combined";

        var pattern = !string.IsNullOrWhiteSpace(customPattern) ? customPattern :
            _namingPatterns.TryGetValue(section, out var configured) && !string.IsNullOrWhiteSpace(configured)
                ? configured : DefaultRenamePatterns.Value[section];

        var titleName = content.NacpData?.Titles.FirstOrDefault(title => !string.IsNullOrWhiteSpace(title?.Name))?.Name ?? Path.GetFileNameWithoutExtension(source).Split('[')[0].Trim();
        token.ThrowIfCancellationRequested();
        lookup ??= LookupTitleName;
        var webTitle = pattern.Contains("{WTitle", StringComparison.OrdinalIgnoreCase) ? lookup(content.TitleId) : null;
        var webBase = pattern.Contains("{WAppTitle", StringComparison.OrdinalIgnoreCase)
            ? (content.ApplicationTitleId == content.TitleId && webTitle != null ? webTitle : lookup(content.ApplicationTitleId))
            : null;
        if (_preferences.SharedSettings.TitleInfoProvider == Emignatik.NxFileViewer.Settings.TitleInfoProvider.Tinfoil)
        {
            if (webTitle != null) webTitle = FileNameTextNormalizer.RestoreMissingWordSeparators(webTitle);
            if (webBase != null) webBase = FileNameTextNormalizer.RestoreMissingWordSeparators(webBase);
        }
        var values = new System.Collections.Generic.Dictionary<string, string>
        {
            ["Title"] = titleName,
            ["WTitle"] = webTitle ?? titleName,
            ["WAppTitle"] = webBase ?? titleName,
            ["TitleId"] = content.TitleId,
            ["AppId"] = content.ApplicationTitleId,
            ["PatchId"] = content.PatchTitleId,
            ["PatchNum"] = content.PatchNumber.ToString(),
            ["VerDsp"] = content.NacpData?.DisplayVersion ?? "NO_VERSION",
            ["VerNum"] = content.Version.Version.ToString(),
            ["Ext"] = package.Type,
            ["GameCount"] = package.Titles.Count(title => title.Type == ContentMetaType.Application).ToString(),
            ["UpdateCount"] = package.Titles.Count(title => title.Type == ContentMetaType.Patch).ToString(),
            ["DlcCount"] = package.Titles.Count(title => title.Type == ContentMetaType.AddOnContent).ToString(),
            ["PackageVerNum"] = package.Titles.Where(title => title.Type is ContentMetaType.Application or ContentMetaType.Patch)
                .Select(title => title.Version.Version).DefaultIfEmpty(content.Version.Version).Max().ToString()
        };
        var preferences = _preferences;
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var parser = new NamingPatternsParser();
        Emignatik.NxFileViewer.Services.FileRenaming.Models.Pattern parsed;
        try { parsed = section switch { "Application" => parser.ParseApplicationPattern(pattern), "Patch" => parser.ParsePatchPattern(pattern), "Addon" => parser.ParseAddonPattern(pattern), "Combined" => parser.ParseSuperPattern(pattern), _ => parser.ParseMultiPattern(pattern) }; }
        catch (Exception ex) when (ex.GetType().Namespace == "Emignatik.NxFileViewer.Services.FileRenaming.Exceptions" || ex.GetType().Namespace == "Emignatik.NxFileViewer.Tools.DelimitedTextParsing") { throw new ArgumentException(ex.Message, ex); }
        var result = string.Concat(parsed.Select(part => {
            if (part is StaticTextPatternPart literal) return ReplaceCharacters(literal.Text, isPatternLiteral: true);
            var dynamicPart = (DynamicTextPatternPart)part;
            var keyword = SerializedValueAttributeHelper.GetSerializedValue(dynamicPart.Keyword)!;
            if (!values.TryGetValue(keyword, out var value)) throw new ArgumentException("Unsupported naming keyword: " + keyword);
            value = dynamicPart.StringOperator switch { StringOperator.ToLower => value.ToLowerInvariant(), StringOperator.ToUpper => value.ToUpperInvariant(), _ => value };
            return ReplaceCharacters(value, isPatternLiteral: false);
        }));
        return result;

        string ReplaceCharacters(string value, bool isPatternLiteral)
        {
            var name = new StringBuilder(value.Length);
            foreach (var character in value)
            {
                if (isPatternLiteral && character is '/' or '\\')
                {
                    // A separator written into a template creates a subfolder.
                    name.Append(character);
                    continue;
                }

                if (FileNameCharacterRule.CompatibilityReplacements.ContainsKey(character))
                {
                    var compatibilityRule = preferences.GetFileNameCharacterRule(character);
                    if (compatibilityRule.Enabled)
                    {
                        name.Append(compatibilityRule.Replacement);
                        continue;
                    }
                }

                if (FileNameCharacterRule.PortableInvalidCharacters.Contains(character) || char.IsWhiteSpace(character))
                {
                    var rule = preferences.GetFileNameCharacterRule(char.IsWhiteSpace(character) ? ' ' : character);
                    if (rule.Enabled)
                    {
                        name.Append(rule.Replacement);
                        continue;
                    }
                    if (character is '/' or '\\')
                        throw new ArgumentException(_text.RenamingTool_NewName);
                }

                if (!isPatternLiteral && invalidCharacters.Contains(character) &&
                    !FileNameCharacterRule.PortableInvalidCharacters.Contains(character))
                    name.Append(preferences.InvalidFileNameCharsReplacement);
                else
                    name.Append(character);
            }
            return name.ToString();
        }
    }

    private async void ChooseRenameFile(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = _text.MenuItem_Open });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path) return;

        _renameSource = Path.GetFullPath(path);
        ++_renameVersion;
        RenameSourceText.Text = _renameSource;
        RenameTargetName.Text = Path.GetFileName(_renameSource);
        RenameStatus.Text = "";
        UpdateRenamePreview();
    }

    private void RenameNameChanged(object? sender, TextChangedEventArgs e)
    {
        ++_renameVersion;
        if (RenameApply != null) UpdateRenamePreview();
    }

    private string GetRenameDestination()
    {
        return GetRenameDestination(_renameSource, RenameTargetName.Text ?? "");
    }

    private string GetRenameDestination(string? source, string name, string? targetDirectory = null)
    {
        if (source == null || string.IsNullOrWhiteSpace(name) || Path.IsPathRooted(name)) throw new ArgumentException(_text.RenamingTool_NewName);
        var parts = name.Split(new[] { '/', '\\' }, StringSplitOptions.None);
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part) || part is "." or ".." || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.EndsWith('.') || part.EndsWith(' ')) throw new ArgumentException(_text.RenamingTool_NewName);
            var stem = part.Split('.')[0];
            if (new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" }.Contains(stem, StringComparer.OrdinalIgnoreCase) || (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || stem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) && stem[3] is >= '1' and <= '9')) throw new ArgumentException(_text.RenamingTool_NewName);
        }
        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(targetDirectory) ? Path.GetDirectoryName(source)! : targetDirectory);
        var destination = Path.GetFullPath(Path.Combine(root, Path.Combine(parts)));
        if (!destination.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(_text.RenamingTool_NewName);
        EnsureRenameDirectoryIsLocal(destination);
        return destination;
    }
    private static void EnsureRenameDirectoryIsLocal(string destination)
    {
        for (var directory = new DirectoryInfo(Path.GetDirectoryName(destination)!); directory != null; directory = directory.Parent)
            if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Target directory contains a symbolic link or junction.");
    }

    private void UpdateRenamePreview()
    {
        RenameApply.IsEnabled = false;
        try
        {
            var destination = GetRenameDestination();
            var changed = !string.Equals(destination, _renameSource, StringComparison.OrdinalIgnoreCase);
            var occupied = changed && (File.Exists(destination) || Directory.Exists(destination));
            RenamePreview.Text = occupied
                ? destination + Environment.NewLine + _text.RenamingTool_DestinationExists
                : destination;
            RenameApply.IsEnabled = changed && !occupied;
        }
        catch (ArgumentException)
        {
            RenamePreview.Text = "";
        }
    }

    private async void ApplyRename(object? sender, RoutedEventArgs e)
    {
        if (_renameSource is not { } source) return;
        string? destination = null;
        try
        {
            destination = GetRenameDestination();
            EnsureRenameDirectoryIsLocal(destination);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Move(source, destination, overwrite: false);
            LogSession("INFO", $"{source} -> {destination} : {_text.RenamingTool_StatusRenamed}");
            ++_renameVersion;
            _renameSource = destination;
            RenameSourceText.Text = destination;
            RenameStatus.Text = _text.RenamingTool_StatusRenamed;
            UpdateRenamePreview();
            if (string.Equals(_openedPath, source, StringComparison.OrdinalIgnoreCase))
                await OpenFileAsync(destination);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            RenameStatus.Text = ex.Message;
            LogSession("WARN", $"{source} -> {destination} : {ex.Message}");
            UpdateRenamePreview();
        }
    }
}

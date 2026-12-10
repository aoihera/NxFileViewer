using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Emignatik.NxFileViewer.Services.Updates;

namespace NxFileViewer.Avalonia;

internal static class MigratedDataPaths
{
    private static readonly string[] SettingsPaths =
    [
        "NszGuiPath", "NszCliPath", "NszExecutablePath", "NandGuiPath", "NandExecutablePath", "NandBisKeysPath",
        "RustDesktopPath", "RustBackendPath", "RustDesktopExecutablePath", "RustPackageExecutablePath",
        "KronosGuiPath", "KronosPackageDirectory", "NxPressPath",
        "ProdKeysPath", "TitleKeysPath", "ProdKeysFilePath", "TitleKeysFilePath"
    ];
    private static readonly string[] PluginPaths = ["Current", "Previous", "Executable", "PreviousExecutable"];
    private static readonly string[] SettingsFiles =
        [ViewerPreferences.FileName, "NxFileViewer.settings.json", "NxFileViewerFork.Avalonia.settings.json"];

    internal static void Repair(string destination, string[] sources)
    {
        if (sources.Length == 0) return;
        foreach (var name in SettingsFiles)
            RepairFile(Path.Combine(destination, name), SettingsPaths);

        var plugins = Path.Combine(destination, "Plugins");
        foreach (var component in new[] { "NSZ", "NxNandManager", "NXPress" })
            RepairFile(Path.Combine(plugins, component, "active.json"), PluginPaths);
        var engines = Path.Combine(plugins, "PackageEngines");
        foreach (var component in new[] { "Rust", "Kronos", "Desktop" })
        {
            RepairFile(Path.Combine(engines, component, "active.json"), PluginPaths);
            RepairFile(Path.Combine(engines, component + "-active.json"), PluginPaths);
        }

        void RepairFile(string file, string[] fields)
        {
            if (!File.Exists(file) || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) return;
            JsonObject? root;
            try { root = JsonNode.Parse(File.ReadAllText(file)) as JsonObject; }
            catch (JsonException) { return; }
            if (root == null) return;
            var changed = Rebase(root, fields);
            if (root["AvaloniaPreferences"] is JsonObject preferences) changed |= Rebase(preferences, fields);
            if (root["SharedSettings"] is JsonObject shared) changed |= Rebase(shared, fields);
            if (!changed) return;
            ViewerDataMigration.EnsureUnlinkedPath(Path.GetDirectoryName(file)!);
            PluginVersionStorage.AtomicWrite(file, root);
        }

        bool Rebase(JsonObject document, string[] fields)
        {
            var changed = false;
            foreach (var property in document.ToArray())
            {
                if (!fields.Contains(property.Key, StringComparer.OrdinalIgnoreCase) ||
                    property.Value is not JsonValue json || !json.TryGetValue<string>(out var path) ||
                    string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) ||
                    File.Exists(path) || Directory.Exists(path)) continue;
                var normalized = PluginVersionStorage.ManagedComponents(destination)
                    .Select(component => component.RelocatedLegacyPath(path)).FirstOrDefault(candidate => candidate != null);
                if (normalized != null)
                {
                    document[property.Key] = normalized;
                    changed = true;
                    continue;
                }
                foreach (var source in sources)
                {
                    var relative = Path.GetRelativePath(source, path);
                    var component = relative.Split(Path.DirectorySeparatorChar, 2)[0];
                    if (!component.Equals("Plugins", StringComparison.OrdinalIgnoreCase) &&
                        relative is not ("prod.keys" or "title.keys")) continue;
                    var replacement = Path.Combine(destination, relative);
                    if (!File.Exists(replacement) && !Directory.Exists(replacement)) continue;
                    document[property.Key] = replacement;
                    changed = true;
                    break;
                }
            }
            return changed;
        }
    }
}

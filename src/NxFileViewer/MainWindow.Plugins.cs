using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Emignatik.NxFileViewer.Services;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private static string? ResolveNxPressExecutable(string? configuredPath) =>
        string.IsNullOrWhiteSpace(configuredPath) ? ManagedNxPress().Executable : configuredPath.Trim();

    private static string? EffectivePluginPath(TextBox box) =>
        string.IsNullOrWhiteSpace(box.Text) ? box.PlaceholderText : box.Text.Trim();

    private TextBox PluginPathBox(object? sender) => ((sender as Button)?.Tag as string) switch
    {
        "NSZ" => NszGuiPath,
        "NAND" => NandGuiPath,
        "Rust" => RustDesktopPath,
        "Backend" => RustBackendPath,
        "Kronos" => KronosGuiPath,
        "NXPress" => NxPressPath,
        _ => throw new ArgumentException("Unknown plugin.")
    };

    private async void BrowsePlugin(object? sender, RoutedEventArgs e)
    {
        var nand = sender is Button { Tag: "NAND" };
        var nxPress = sender is Button { Tag: "NXPress" };
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _text.Workspace_Plugins,
            FileTypeFilter = nxPress && !OperatingSystem.IsWindows()
                ? [FilePickerFileTypes.All]
                : [new FilePickerFileType("Windows") { Patterns = nand || nxPress ? ["*.exe"] : ["*.exe", "*.bat"] }]
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
            PluginPathBox(sender).Text = path;
    }

    private async void BrowseNandBisKeys(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _text.Nand_BisKeys,
            FileTypeFilter = [FilePickerFileTypes.All]
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
            NandBisKeysPath.Text = path;
    }

    private async void LaunchPlugin(object? sender, RoutedEventArgs e)
    {
        try
        {
            var plugin = (sender as Button)?.Tag as string;
            var selected = sender switch
            {
                _ when ReferenceEquals(sender, HomeNandLaunch) => _preferences.NandGuiPath,
                _ when ReferenceEquals(sender, HomeNxPressLaunch) => _preferences.NxPressPath,
                _ => EffectivePluginPath(PluginPathBox(sender))
            };
            if (plugin == "NXPress") selected = ResolveNxPressExecutable(selected);
            if (string.IsNullOrWhiteSpace(selected)) throw new FileNotFoundException(_text.Workspace_Plugins);
            var path = Path.GetFullPath(selected);
            if (!File.Exists(path))
                throw new FileNotFoundException(path);
            var keys = _keysPath;
            if (plugin == "NAND")
            {
                var bis = ReferenceEquals(sender, OpenNandPluginButton) ? NandBisKeysPath.Text : _preferences.SharedSettings.NandBisKeysPath;
                if (!string.IsNullOrWhiteSpace(bis))
                {
                    if (!File.Exists(bis.Trim())) throw new FileNotFoundException(_text.Nand_KeysMissing);
                    keys = Path.GetFullPath(bis.Trim());
                }
            }
            var backend = EffectivePluginPath(RustBackendPath);
            if (sender is Button button) button.IsEnabled = false;
            try
            {
                await System.Threading.Tasks.Task.Run(() =>
                {
                    switch (plugin)
                    {
                        case "NXPress":
                            Process.Start(PluginGuiLauncher.CreateStartInfo(path, nand: false))?.Dispose();
                            break;
                        case "NSZ":
                            PluginGuiLauncher.Open(path, false, keys);
                            break;
                        case "NAND":
                            PluginGuiLauncher.Open(path, true, keys);
                            break;
                        case "Rust":
                            if (string.IsNullOrWhiteSpace(backend) || !File.Exists(backend))
                                throw new FileNotFoundException("Rust Backend");
                            PluginGuiLauncher.OpenDesktop(path, Path.GetFullPath(backend), keys);
                            break;
                        case "Kronos":
                            PluginGuiLauncher.OpenKronos(Path.GetDirectoryName(path)!, keys);
                            break;
                    }
                });
            }
            finally
            {
                if (!_closed && sender is Button launchButton) launchButton.IsEnabled = true;
            }
            if (_closed) return;
            PluginStatus.Text = path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or Win32Exception)
        {
            PluginStatus.Text = ex.Message;
        }
    }
}

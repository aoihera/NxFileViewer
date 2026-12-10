using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Emignatik.NxFileViewer.Localization.Keys;
using Emignatik.NxFileViewer.Services.Updates;
using NxFileViewer.Avalonia.Updates;

namespace NxFileViewer.Avalonia;

internal sealed partial class App
{
    private bool _startupMigrationHandled;
    private bool _pluginMigrationHandled;
    private ViewerDataDirectory.MoveResult? _migrationResult;

    internal static void RestartForMigration(IClassicDesktopStyleApplicationLifetime desktop, string language)
    {
        var executable = AvaloniaAppUpdater.GetRunningAppImage() ??
            Environment.ProcessPath ?? throw new IOException("Executable path unavailable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            var application = Path.Combine(AppContext.BaseDirectory, typeof(App).Assembly.GetName().Name + ".dll");
            if (!File.Exists(application)) throw new FileNotFoundException("Application DLL unavailable for restart.", application);
            start.ArgumentList.Add(application);
        }
        start.ArgumentList.Add("--restart-for-data-migration");
        start.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add(language);
        using var child = Process.Start(start) ?? throw new IOException("Could not restart NxFileViewer.");
        desktop.Shutdown();
    }

    private static bool WaitForMigrationParent(string value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var pid) ||
            pid <= 0 || pid == Environment.ProcessId) return false;
        try
        {
            using var parent = Process.GetProcessById(pid);
            return parent.WaitForExit(60_000);
        }
        catch (ArgumentException) { return true; }
        catch (InvalidOperationException) { return true; }
    }

    private Window CreateMigrationOfferWindow(IClassicDesktopStyleApplicationLifetime desktop, string source)
    {
        var (window, panel, message) = CreateMigrationWindow();
        var destination = new DataLocationPicker(_startupText, ViewerDataDirectory.NewRoot);
        panel.Children.Add(destination);
        var migrate = new Button();
        void RefreshLanguage()
        {
            window.Title = _startupText.DataMigrationTitle;
            message.Text = _startupText.DataLocation_StartupOffer + Environment.NewLine + Environment.NewLine + source;
            destination.ApplyLanguage(_startupText);
            migrate.Content = _startupText.DataMigrationTitle;
        }
        panel.Children.Insert(0, CreateStartupLanguagePicker(RefreshLanguage));
        panel.Children.Add(migrate);
        void RefreshDestination() => migrate.IsEnabled = destination.SelectedPath is { } path &&
            !string.Equals(path, source, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        destination.SelectionChanged += RefreshDestination;
        RefreshDestination();
        RefreshLanguage();
        migrate.Click += (_, _) =>
        {
            if (destination.SelectedPath is not string path) return;
            try { ViewerDataDirectory.ScheduleLegacyMigration(source, path, required: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                message.Text = error.Message;
                return;
            }
            _startupMigrationHandled = true;
            ReplaceStartupWindow(desktop, window, null);
        };
        return window;
    }

    private Window CreateMigrationProgressWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        _startupMigrationHandled = true;
        var (window, panel, message) = CreateMigrationWindow();
        var progress = new ProgressBar { IsIndeterminate = true };
        ViewerDataDirectory.MovePhase? currentPhase = null;
        void RefreshLanguage()
        {
            window.Title = _startupText.DataMigrationTitle;
            message.Text = currentPhase switch
            {
                ViewerDataDirectory.MovePhase.Copying => _startupText.DataLocation_Copying,
                ViewerDataDirectory.MovePhase.RemovingOriginals => _startupText.DataLocation_Cleaning,
                ViewerDataDirectory.MovePhase.MovingFolder => _startupText.DataLocation_Moving,
                _ => _startupText.DataLocation_Preparing
            };
        }
        panel.Children.Insert(0, CreateStartupLanguagePicker(RefreshLanguage));
        panel.Children.Add(progress);
        RefreshLanguage();
        var working = true;
        window.Closing += (_, args) => args.Cancel = working;
        window.Opened += async (_, _) =>
        {
            try
            {
                _migrationResult = await Task.Run(() => ViewerDataDirectory.ApplyPendingMove(phase =>
                    Dispatcher.UIThread.Post(() =>
                    {
                        currentPhase = phase;
                        RefreshLanguage();
                    })));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                working = false;
                var failure = CreateMigrationErrorWindow(desktop, error, null);
                desktop.MainWindow = failure;
                failure.Show();
                window.Close();
                return;
            }
            working = false;
            ReplaceStartupWindow(desktop, window, null);
        };
        return window;
    }

    private static (Window Window, StackPanel Panel, TextBlock Message) CreateMigrationWindow()
    {
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 12, Children = { message } };
        return (new Window
        {
            Width = 560, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Content = panel
        }, panel, message);
    }

    private static PluginVersionStorage[] PendingPluginLayoutMigration() =>
        PluginVersionStorage.ManagedComponents(ViewerDataDirectory.Root).Where(storage =>
        {
            try { return storage.CanMigrateLegacyInstallation(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            { return false; }
        }).ToArray();

    private Window CreatePluginLayoutMigrationWindow(IClassicDesktopStyleApplicationLifetime desktop, string? choice,
        string[]? toDelete, PluginVersionStorage[] components)
    {
        var (window, panel, message) = CreateMigrationWindow();
        var migrate = new Button();
        var progress = new ProgressBar { IsIndeterminate = true, IsVisible = false };
        var working = false;
        string? failure = null;
        void Refresh()
        {
            window.Title = _startupText.PluginLayout_Title;
            message.Text = failure ?? (working ? _startupText.PluginLayout_Progress : _startupText.PluginLayout_Offer);
            migrate.Content = failure == null ? _startupText.PluginLayout_Title : _startupText.DataLocation_Retry;
            progress.IsVisible = working;
            migrate.IsEnabled = !working;
        }
        panel.Children.Insert(0, CreateStartupLanguagePicker(Refresh));
        panel.Children.Add(progress);
        panel.Children.Add(migrate);
        window.Closing += (_, args) => args.Cancel = working;
        migrate.Click += async (_, _) =>
        {
            working = true;
            failure = null;
            Refresh();
            try
            {
                await Task.Run(() =>
                {
                    foreach (var component in components) component.MigrateLegacyInstallation();
                });
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                failure = error.Message;
                working = false;
                Refresh();
                return;
            }
            working = false;
            Continue();
        };
        void Continue()
        {
            _pluginMigrationHandled = true;
            ReplaceStartupWindow(desktop, window, choice, toDelete);
        }
        Refresh();
        return window;
    }

    private StackPanel CreateStartupLanguagePicker(Action languageChanged)
    {
        var label = new TextBlock { Text = _startupText.SettingsView_Title_Language, VerticalAlignment = VerticalAlignment.Center };
        var picker = new ComboBox();
        foreach (var language in LocalizationCatalog.All)
        {
            var item = new ComboBoxItem { Content = language.DisplayName, Tag = language };
            picker.Items.Add(item);
            if (ReferenceEquals(language, _startupText)) picker.SelectedItem = item;
        }
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedItem is not ComboBoxItem { Tag: ILocalizationKeys language }) return;
            _startupText = language;
            label.Text = language.SettingsView_Title_Language;
            languageChanged();
        };
        return new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right, Orientation = Orientation.Horizontal,
            Spacing = 8, Children = { label, picker }
        };
    }
}

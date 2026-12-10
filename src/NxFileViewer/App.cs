using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Emignatik.NxFileViewer.Localization.Keys;
using Emignatik.NxFileViewer.Services.FileAssociations;
using NxFileViewer.Avalonia.Updates;

namespace NxFileViewer.Avalonia;

internal sealed partial class App(ExplorerInstance? instance, ExplorerLaunchRequest? request, string? readyFile, string? startupError,
    string startupLanguage = "en-US") : Application
{
    private bool _dataReady;
    private ILocalizationKeys _startupText = LocalizationCatalog.Resolve(startupLanguage);

    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--apply-avalonia-update", var job])
        {
            Environment.ExitCode = Updates.AvaloniaAppUpdater.RunWorker(job);
            return;
        }
        if (args is ["--apply-avalonia-update", var stagedJob, var install, var dataRoot])
        {
            Environment.ExitCode = AvaloniaAppUpdater.RunWorker(stagedJob, install, dataRoot);
            return;
        }
        var language = "en-US";
        if (args.Length is 2 or 3 && args[0] == "--restart-for-data-migration")
        {
            if (!WaitForMigrationParent(args[1])) return;
            if (args.Length == 3) language = args[2];
            args = [];
        }
        var readyFile = args is ["--avalonia-update-ready", var ready] ? ready : null;
        ExplorerLaunchRequest? request = null;
        string? startupError = null;
        if (readyFile == null)
        {
            try { request = ExplorerLaunchRequest.Parse(args); }
            catch (Exception error) when (error is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
            { startupError = error.Message; }
        }
        if (OperatingSystem.IsWindows())
        {
            using var instance = new ExplorerInstance(Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable."));
            if (!instance.IsPrimary)
            {
                try
                {
                    if (request == null) throw new InvalidOperationException(startupError ?? "Another instance is using this installation.");
                    instance.Forward(request).GetAwaiter().GetResult();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or OperationCanceledException)
                {
                    Console.Error.WriteLine(error.Message);
                    Environment.ExitCode = 1;
                }
                return;
            }
            App? windowsApp = null;
            AppBuilder.Configure(() => windowsApp = new App(instance, request, readyFile, startupError, language)).UsePlatformDetect().StartWithClassicDesktopLifetime(args);
            if (windowsApp?._dataReady == true) Emignatik.NxFileViewer.Services.EmptyDirectoryCleanup.Clean(ViewerDataDirectory.Root);
            return;
        }
        App? app = null;
        AppBuilder.Configure(() => app = new App(null, request, readyFile, startupError, language)).UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        if (app?._dataReady == true) Emignatik.NxFileViewer.Services.EmptyDirectoryCleanup.Clean(ViewerDataDirectory.Root);
    }

    public override void Initialize() { Styles.Add(new FluentTheme()); Styles.Add(new global::Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://NxFileViewerFork/")) { Source = new Uri("avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml") }); }

    public override void OnFrameworkInitializationCompleted()
    {
        FileDialogBookmarks.ConfigureDockerQuickLinks();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = CreateStartupWindow(desktop);
        base.OnFrameworkInitializationCompleted();
    }

    private Window CreateStartupWindow(IClassicDesktopStyleApplicationLifetime desktop, string? choice = null, string[]? toDelete = null)
    {
        try
        {
            if (ViewerDataDirectory.HasPendingMove && !ViewerDataDirectory.HasDataDirectoryOverride)
                return CreateMigrationProgressWindow(desktop);
            if (choice == null && readyFile == null && !_startupMigrationHandled &&
                ViewerDataDirectory.MigrationSource(forStartup: true) is { } source)
                return CreateMigrationOfferWindow(desktop, source);
            if (choice == null && readyFile == null && ViewerDataDirectory.NeedsLocationChoice)
                return CreateLocationChoiceWindow(desktop);
            ViewerDataDirectory.InitializeData(choice ?? (readyFile == null ? null : ViewerDataDirectory.UpdateRestartLocation()));
            if (readyFile == null && !ViewerDataDirectory.HasDataDirectoryOverride && !_pluginMigrationHandled &&
                PendingPluginLayoutMigration() is { Length: > 0 } plugins)
                return CreatePluginLayoutMigrationWindow(desktop, choice, toDelete, plugins);
            return CreateMainWindow();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        { return CreateMigrationErrorWindow(desktop, error, choice); }
    }

    private Window CreateLocationChoiceWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        var prompt = new TextBlock { TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        var window = new Window
        {
            Title = ViewerBrand.DisplayName, Width = 650, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Content = panel
        };
        var choices = ViewerDataDirectory.ExistingLocations;
        var location = new ComboBox { ItemsSource = choices, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch };
        var delete = new CheckBox();
        var warning = new TextBlock { TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        var open = new Button { IsEnabled = false };
        void RefreshDeleteWarning()
        {
            warning.IsVisible = delete.IsChecked == true && location.SelectedItem is string;
            if (!warning.IsVisible) return;
            warning.Text = _startupText.DataLocation_DeleteDetails +
                Environment.NewLine + string.Join(Environment.NewLine, choices.Where(path => path != location.SelectedItem as string));
        }
        location.SelectionChanged += (_, _) =>
        {
            delete.IsChecked = false;
            open.IsEnabled = delete.IsEnabled = location.SelectedItem is string;
            RefreshDeleteWarning();
        };
        delete.IsEnabled = false;
        delete.IsCheckedChanged += (_, _) => RefreshDeleteWarning();
        warning.IsVisible = false;
        open.Click += (_, _) =>
        {
            if (location.SelectedItem is not string path) return;
            var toDelete = delete.IsChecked == true ? choices.Where(candidate => candidate != path).ToArray() : [];
            ReplaceStartupWindow(desktop, window, path, toDelete);
        };
        void RefreshLanguage()
        {
            prompt.Text = _startupText.DataLocation_Choose;
            delete.Content = _startupText.DataLocation_DeleteOthers;
            open.Content = _startupText.MenuItem_Open;
            RefreshDeleteWarning();
        }
        panel.Children.Add(CreateStartupLanguagePicker(RefreshLanguage));
        panel.Children.Add(prompt);
        panel.Children.Add(location);
        panel.Children.Add(delete);
        panel.Children.Add(warning);
        panel.Children.Add(open);
        RefreshLanguage();
        return window;
    }

    private void ReplaceStartupWindow(IClassicDesktopStyleApplicationLifetime desktop, Window previous, string? choice, string[]? toDelete = null)
    {
        var next = CreateStartupWindow(desktop, choice, toDelete);
        if (next is MainWindow main && choice != null && toDelete is { Length: > 0 })
        {
            try { ViewerDataDirectory.RemoveUnselectedLocations(choice, toDelete); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                var message = _startupText.DataLocation_DeleteFailed;
                main.Opened += (_, _) => main.ReportExplorerRequestError(message + " " + error.Message);
            }
        }
        desktop.MainWindow = next;
        next.Show();
        previous.Close();
    }

    private MainWindow CreateMainWindow()
    {
        AppContext.SetData("NxFileViewer.NczCacheDirectory", Path.Combine(ViewerDataDirectory.Root, "Temp", "NCZ"));
        _dataReady = true;
        var window = new MainWindow();
        if (OperatingSystem.IsWindows())
        {
            try { ForkAssociationLauncher.RefreshInstalled(); }
            catch (Exception error) { window.ReportExplorerRequestError(error.Message); }
        }
        if (readyFile != null)
        {
            var full = Path.GetFullPath(readyFile);
            var install = (AvaloniaAppUpdater.GetRunningAppImage() ?? AvaloniaAppUpdater.GetRunningMacBundle()) is { } package
                ? Path.GetDirectoryName(package)! : AppContext.BaseDirectory;
            if (AvaloniaAppUpdater.IsReadyPath(full, install, ViewerDataDirectory.Root))
                window.Opened += (_, _) =>
                {
                    var dataRoot = ViewerDataDirectory.Root;
                    var stageReady = Environment.GetEnvironmentVariable(AvaloniaAppUpdater.UpdateReadyFileVariable);
                    var signal = stageReady != null && Path.IsPathFullyQualified(stageReady) &&
                        AvaloniaAppUpdater.IsReadyPath(stageReady, install, dataRoot) ? stageReady : full;
                    File.WriteAllText(signal, "ready");
                    _ = AvaloniaAppUpdater.CleanArchivedStageAfterWorkerAsync(signal, install, dataRoot);
                };
        }
        window.InitializeExplorerQueue(request, startupError);
        if (_migrationResult is { } migration)
            window.Opened += (_, _) => window.ReportDataMigration(migration);
        if (OperatingSystem.IsWindows() && instance != null)
            instance.Listen(incoming => Dispatcher.UIThread.Post(() => window.EnqueueExplorerRequest(incoming)),
                error => Dispatcher.UIThread.Post(() => window.ReportExplorerRequestError(error.Message)));
        return window;
    }

    private Window CreateMigrationErrorWindow(IClassicDesktopStyleApplicationLifetime desktop, Exception error, string? choice)
    {
        var message = new TextBlock { TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        var retry = new Button();
        Button? cancel = null;
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        var failureMessage = error.Message;
        void RefreshLanguage()
        {
            message.Text = _startupText.DataLocation_Error + "\n\n" + failureMessage;
            retry.Content = _startupText.DataLocation_Retry;
            if (cancel != null) cancel.Content = ViewerDataDirectory.PendingMoveRequired
                ? _startupText.DataLocation_Destination : _startupText.DataLocation_CancelMove;
        }
        panel.Children.Add(CreateStartupLanguagePicker(RefreshLanguage));
        panel.Children.Add(message);
        panel.Children.Add(retry);
        var window = new Window
        {
            Title = ViewerBrand.DisplayName, Width = 570, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Content = panel
        };
        retry.Click += (_, _) => ReplaceStartupWindow(desktop, window, choice);
        if (ViewerDataDirectory.HasPendingMove)
        {
            cancel = new Button();
            cancel.Click += (_, _) =>
            {
                var required = ViewerDataDirectory.PendingMoveRequired;
                try { ViewerDataDirectory.CancelPendingMove(); }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    failureMessage = failure.Message;
                    RefreshLanguage();
                    return;
                }
                if (required) _startupMigrationHandled = false;
                ReplaceStartupWindow(desktop, window, null);
            };
            panel.Children.Add(cancel);
        }
        RefreshLanguage();
        return window;
    }
}

using System;
using System.ComponentModel;
using System.IO;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private void AddDataLocationSettings()
    {
        var title = _text.DataLocation_Title;
        var group = ProgramGroup(title);
        group.Children.Add(new SelectableTextBlock { Text = ViewerDataDirectory.Root, TextWrapping = TextWrapping.Wrap });
        if (ViewerDataDirectory.HasDataDirectoryOverride) return;

        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var action = new Button { Content = _text.DataLocation_Move, IsEnabled = !ViewerDataDirectory.HasPendingMove };
        if (!action.IsEnabled) status.Text = _text.Features_Restart;
        action.Click += async (_, _) =>
        {
            if (_workspaceJobs.Count != 0 || ViewerDataDirectory.HasPendingMove) return;
            using var job = LockWorkspace(SettingsTab);
            var source = ViewerDataDirectory.Root;
            var legacySource = !ViewerDataDirectory.IsDedicatedLocation(source);
            var location = new DataLocationPicker(_text, source, showActive: true);
            var hint = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var details = new StackPanel { Spacing = 6, Children = { location, hint } };

            void ConfigureConfirmation(Button confirm)
            {
                void Refresh()
                {
                    var target = location.SelectedPath;
                    var available = target != null && !ViewerDataDirectory.IsActiveLocation(target);
                    var occupied = available && Directory.Exists(target);
                    confirm.IsEnabled = available && (legacySource || !occupied);
                    hint.Text = occupied && !legacySource ? _text.DataLocation_ExistingAtStartup : "";
                    hint.IsVisible = !string.IsNullOrEmpty(hint.Text);
                }
                location.SelectionChanged += Refresh;
                Refresh();
            }

            var prompt = legacySource ? _text.DataLocation_RestartMerge : _text.DataLocation_RestartMove;
            if (!await ConfirmPluginCleanupAsync(_text.DataLocation_Destination, prompt,
                    _text.SettingsView_Button_Apply, details: details, configureConfirm: ConfigureConfirmation) ||
                location.SelectedPath is not string destination) return;
            try
            {
                if (legacySource) ViewerDataDirectory.ScheduleLegacyMigration(source, destination);
                else ViewerDataDirectory.ScheduleMove(destination);
                action.IsEnabled = false;
                status.Text = _text.Features_Restart;
                RestartForDataMigration();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
            { status.Text = error.Message; }
        };
        group.Children.Add(action);
        group.Children.Add(status);
    }

    private void RefreshDataMigration()
    {
        var source = ViewerDataDirectory.HasPendingMove ? null : ViewerDataDirectory.MigrationSource();
        MigrateDataButton.Content = _text.DataMigrationTitle + "…";
        MigrateDataButton.IsVisible = source != null;
    }

    private async void MigrateData(object? sender, RoutedEventArgs e)
    {
        if (_workspaceJobs.Count != 0 || ViewerDataDirectory.HasPendingMove || ViewerDataDirectory.MigrationSource() is not { } source)
            return;
        using var job = LockWorkspace(SettingsTab);
        var destination = new DataLocationPicker(_text, ViewerDataDirectory.NewRoot);
        if (!await ConfirmPluginCleanupAsync(_text.DataMigrationTitle,
            _text.DataLocation_RestartMerge + Environment.NewLine + source, details: destination) ||
            destination.SelectedPath is not string path) return;
        try
        {
            ViewerDataDirectory.ScheduleLegacyMigration(source, path);
            RefreshDataMigration();
            UpdateStatus.Text = _text.Features_Restart;
            RestartForDataMigration();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            if (!_closed) UpdateStatus.Text = error.Message;
        }
    }

    private void RestartForDataMigration()
    {
        if (global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            App.RestartForMigration(desktop, _text.CultureName);
    }

    internal void ReportDataMigration(ViewerDataDirectory.MoveResult result)
    {
        var message = result.MovedFolder
            ? string.Format(_text.DataLocation_Moved, result.Destination)
            : string.Format(_text.DataLocation_Complete, result.Copied, result.Removed, result.Retained);
        StatusText.Text = UpdateStatus.Text = message;
        LogSession("INFO", message);
    }

}

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private bool _dataMigrationCompleted;

    private void RefreshDataMigration()
    {
        var source = _dataMigrationCompleted ? null : ViewerDataDirectory.MigrationSource();
        MigrateDataButton.Content = _text.DataMigrationTitle + "…";
        MigrateDataButton.IsVisible = source != null;
    }

    private async void MigrateData(object? sender, RoutedEventArgs e)
    {
        if (_workspaceJobs.Count != 0 || _dataMigrationCompleted || ViewerDataDirectory.MigrationSource() is not { } source)
            return;
        var destination = ViewerDataDirectory.NewRoot;
        using var job = LockWorkspace(SettingsTab);
        if (!await ConfirmPluginCleanupAsync(
            _text.DataMigrationTitle,
            _text.DataMigrationConfirm +
            Environment.NewLine + source + Environment.NewLine + destination)) return;
        try
        {
            var result = await Task.Run(() => ViewerDataMigration.Copy(source, destination));
            if (_closed) return;
            _dataMigrationCompleted = true;
            RefreshDataMigration();
            UpdateStatus.Text = string.Format(_text.DataMigrationComplete, result.Copied, result.Conflicts);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            if (!_closed) UpdateStatus.Text = error.Message;
        }
    }

}

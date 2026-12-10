using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Emignatik.NxFileViewer.Localization.Keys;

namespace NxFileViewer.Avalonia;

internal sealed class DataLocationPicker : StackPanel
{
    private sealed record Choice(string Id, string Path);
    internal string? SelectedPath => (Children.OfType<RadioButton>().FirstOrDefault(button => button.IsChecked == true)?.Tag as Choice)?.Path;
    internal event Action? SelectionChanged;
    private readonly bool _showActive;

    internal DataLocationPicker(ILocalizationKeys text, string initialPath, bool showActive = false)
    {
        _showActive = showActive;
        Spacing = 4;
        var group = Guid.NewGuid().ToString("N");
        foreach (var (id, path) in ViewerDataDirectory.Locations)
        {
            var button = new RadioButton
            {
                GroupName = group, Tag = new Choice(id, path),
                IsChecked = SelectedPath == null && string.Equals(initialPath, path,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
                Content = new TextBlock { TextWrapping = TextWrapping.Wrap }
            };
            button.IsCheckedChanged += (_, _) =>
            {
                if (button.IsChecked == true) Dispatcher.UIThread.Post(() => SelectionChanged?.Invoke());
            };
            Children.Add(button);
        }
        if (SelectedPath == null && Children[0] is RadioButton first) first.IsChecked = true;
        ApplyLanguage(text);
    }

    internal void ApplyLanguage(ILocalizationKeys text)
    {
        foreach (var button in Children.OfType<RadioButton>())
        {
            if (button.Tag is not Choice choice || button.Content is not TextBlock label) continue;
            var title = choice.Id switch
            {
                "portable" => text.DataLocation_Portable,
                "documents" => text.DataLocation_Documents,
                _ => OperatingSystem.IsWindows() ? "AppData (Local)" :
                    OperatingSystem.IsMacOS() ? "Application Support" : text.DataLocation_Local
            };
            if (_showActive && ViewerDataDirectory.IsActiveLocation(choice.Path))
                title += $" ({text.DataLocation_Active})";
            label.Text = title + Environment.NewLine + choice.Path;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
namespace NxFileViewer.Avalonia;
public partial class MainWindow
{
    private IReadOnlyDictionary<string, string> _namingPatterns = new Dictionary<string, string>();
    private readonly Dictionary<string, TextBox> _patternEditors = new();
    private bool _verifyOnOpen;
    private readonly Dictionary<char, (CheckBox Enabled, TextBox Replacement)> _fileNameCharacterEditors = new();
    private void LoadNamingSettings(ViewerPreferences preferences)
    {
        _namingPatterns = preferences.NamingPatterns ?? new Dictionary<string, string>();
        _patternEditors.Clear(); NamingSettingsHost.Children.Clear();
        using var stream = typeof(MainWindow).Assembly.GetManifestResourceStream("Viewer.NamingPresets.json")!;
        using var catalog = JsonDocument.Parse(stream);
        var language = _text.CultureName.Split('-')[0];
        foreach (var section in new[] { "Application", "Patch", "Addon", "Combined", "MultiPackage" })
        {
            var label = section switch { "Application" => _text.RenamingTool_ApplicationPattern, "Patch" => _text.RenamingTool_PatchPattern, "Addon" => _text.RenamingTool_AddonPattern, "Combined" => _text.RenamingTool_SuperPattern, _ => _text.RenamingTool_MultiPattern };
            var choices = catalog.RootElement.GetProperty(section).GetProperty("Presets").EnumerateArray()
                .Select(preset => { var names = preset.GetProperty("Names"); return new RenamePresetChoiceRow(names.TryGetProperty(language, out var name) ? name.GetString()! : names.GetProperty("en").GetString()!, preset.GetProperty("Pattern").GetString()!); }).ToArray();
            var selected = _namingPatterns.TryGetValue(section, out var pattern) ? pattern : choices.FirstOrDefault()?.Pattern ?? "";
            var title = new TextBlock { Text = label, FontWeight = global::Avalonia.Media.FontWeight.Bold };
            title.Classes.Add("overview-label"); NamingSettingsHost.Children.Add(title);
            var tip = section switch { "Application" => _text.RenamingTool_ToolTip_BasePattern, "Patch" => _text.RenamingTool_ToolTip_PatchPattern, "Addon" => _text.RenamingTool_ToolTip_AddonPattern, "Combined" => _text.RenamingTool_ToolTip_SuperPattern, _ => _text.RenamingTool_ToolTip_MultiPattern };
            ToolTip.SetTip(title, tip);
            var editor = new TextBox { Text = selected, FontFamily = new global::Avalonia.Media.FontFamily("Consolas") }; ToolTip.SetTip(editor, tip);
            var combo = new ComboBox { ItemsSource = choices, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch };
            ToolTip.SetTip(combo, tip);
            combo.SelectedItem = choices.FirstOrDefault(choice => choice.Pattern == selected);
            combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is RenamePresetChoiceRow choice) editor.Text = choice.Pattern; };
            var selector = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 4 };
            selector.Children.Add(combo);
            var help = new Button { Content = "?", Padding = new Thickness(6, 0), MinWidth = 24 };
            ToolTip.SetTip(help, tip); Grid.SetColumn(help, 1); selector.Children.Add(help);
            help.Click += async (_, _) => {
                var edited = await NamingPatternWindow.Edit(this, section, label, editor.Text ?? "", _text);
                if (edited != null) editor.Text = edited;
            };
            NamingSettingsHost.Children.Add(selector); NamingSettingsHost.Children.Add(editor); _patternEditors[section] = editor;
            if (section is "Combined" or "MultiPackage") NamingSettingsHost.Children.Add(new TextBlock { Text = tip, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) });
        }
        NamingSettingsHost.Children.Add(new TextBlock { Text = _text.RenamingTool_Miscellaneous, FontWeight = global::Avalonia.Media.FontWeight.Bold });
        _fileNameCharacterEditors.Clear();
        AddCharacterReplacementRow(preferences, "Windows", FileNameCharacterRule.WindowsOnly);
        AddCharacterReplacementRow(preferences, "Windows, Linux, macOS", "/");
        AddCharacterReplacementRow(preferences, "Windows, macOS", ":");
        AddCharacterReplacementRow(preferences, _text.RenamingTool_Whitespace, " ");
        var compatibilityLabel = _text.RenamingTool_CompatibilityReplacements;
        NamingSettingsHost.Children.Add(new Expander
        {
            Header = compatibilityLabel,
            Content = CreateCharacterReplacementEditors(
                preferences, compatibilityLabel, FileNameCharacterRule.CompatibilityReplacements.Keys, 64)
        });
    }

    private void AddCharacterReplacementRow(ViewerPreferences preferences, string label, string characters)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("158,*"), ColumnSpacing = 8 };
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        var editors = CreateCharacterReplacementEditors(preferences, label, characters, 36);
        Grid.SetColumn(editors, 1);
        row.Children.Add(editors);
        NamingSettingsHost.Children.Add(row);
    }

    private WrapPanel CreateCharacterReplacementEditors(ViewerPreferences preferences, string label,
        IEnumerable<char> characters, int replacementWidth)
    {
        var editors = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var character in characters)
        {
            var rule = preferences.GetFileNameCharacterRule(character);
            var characterLabel = character switch
            {
                ' ' or '\u3000' => "␣",
                '\u00A0' => "⍽",
                _ => character.ToString()
            };
            var enabled = new CheckBox
            {
                IsChecked = rule.Enabled, MinWidth = 0, Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            var symbol = new TextBlock
            {
                Text = characterLabel, TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var replacement = new TextBox
            {
                Text = rule.Replacement, IsEnabled = rule.Enabled, MinWidth = 0,
                TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(4, 2)
            };
            var replacementPreview = new TextBlock
            {
                IsHitTestVisible = false, Margin = new Thickness(4, 0), TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
            };
            void RefreshReplacementPreview()
            {
                var text = replacement.Text ?? "";
                replacementPreview.Text = text.Length == 0 ? "∅" : text.Replace(' ', '␣');
                replacementPreview.IsVisible = !replacement.IsFocused && text.All(character => character == ' ');
                replacementPreview.Opacity = replacement.IsEnabled ? 1 : 0.5;
            }

            var replacementField = new Grid { Children = { replacement, replacementPreview } };
            ToolTip.SetTip(replacementField, _text.RenamingTool_ReplacementSymbolsTip);
            replacement.TextChanged += (_, _) => RefreshReplacementPreview();
            replacement.GotFocus += (_, _) => RefreshReplacementPreview();
            replacement.LostFocus += (_, _) => RefreshReplacementPreview();
            var characterDescription = $"{characterLabel} (U+{(int)character:X4})";
            ToolTip.SetTip(symbol, characterDescription);
            global::Avalonia.Automation.AutomationProperties.SetName(enabled, $"{label} · {characterDescription}");
            global::Avalonia.Automation.AutomationProperties.SetName(replacement, $"{characterLabel} →");
            enabled.IsCheckedChanged += (_, _) =>
            {
                replacement.IsEnabled = enabled.IsChecked == true;
                RefreshReplacementPreview();
            };
            RefreshReplacementPreview();
            var editor = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions($"20,14,{replacementWidth}"),
                ColumnSpacing = 6, Margin = new Thickness(0, 0, 16, 0)
            };
            Grid.SetColumn(symbol, 1);
            Grid.SetColumn(replacementField, 2);
            editor.Children.Add(enabled);
            editor.Children.Add(symbol);
            editor.Children.Add(replacementField);
            editors.Children.Add(editor);
            _fileNameCharacterEditors.Add(character, (enabled, replacement));
        }
        return editors;
    }
}

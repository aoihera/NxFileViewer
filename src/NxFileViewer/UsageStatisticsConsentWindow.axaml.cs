using Emignatik.NxFileViewer.Localization.Keys;
using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;

namespace NxFileViewer.Avalonia;

public partial class UsageStatisticsConsentWindow : Window
{
    private bool _answered;

    public bool StatisticsEnabled { get; private set; } = true;

    public UsageStatisticsConsentWindow() : this(false, LocalizationCatalog.Resolve("")) { }
    public UsageStatisticsConsentWindow(bool enabledByDefault, ILocalizationKeys text)
    {
        StatisticsEnabled = enabledByDefault;
        InitializeComponent();
        WpfTheme.Apply(this);
        Title = text.SystemReport_Title;
        Heading.Text = text.SystemReport_Heading;
        Explanation.Text = text.SystemReport_Explanation;
        ClosingHint.Text = text.SystemReport_ClosingHint;
        KeepEnabledButton.Content = text.SystemReport_Enable;
        DisableButton.Content = text.SystemReport_Disable;
        KeepEnabledButton.IsDefault = false;
        DisableButton.IsDefault = false;
        Opened += (_, _) =>
        {
            var screen = Screens.ScreenFromWindow(this);
            if (screen != null) MaxHeight = Math.Max(200, screen.WorkingArea.Height / screen.Scaling - 48);
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) e.Handled = true; };
        Closing += (_, e) => e.Cancel = !_answered;
    }

    private void KeepEnabled_Click(object sender, RoutedEventArgs e)
    {
        _answered = true;
        StatisticsEnabled = true;
        Close(true);
    }

    private void Disable_Click(object sender, RoutedEventArgs e)
    {
        _answered = true;
        StatisticsEnabled = false;
        Close(false);
    }
}

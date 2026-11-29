using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Controls;
using Emignatik.NxFileViewer.Localization.Keys;
using NxFileViewer.Avalonia;
using Xunit;

namespace Emignatik.NxFileViewer.Test.Views;

[Collection("Avalonia desktop")]
public sealed class CommunityLanguageTest
{
    [Theory]
    [InlineData("de", "de-DE")]
    [InlineData("fr-CA", "fr-FR")]
    [InlineData("es-ES", "es-ES")]
    [InlineData("zz", "en-US")]
    public void SelectsDiscoveredTranslations(string language, string expected)
    {
        var keys = LocalizationCatalog.Resolve(language);
        Assert.Equal(expected, keys.CultureName);
        Assert.Contains(keys, LocalizationCatalog.All);
    }

    [Theory]
    [InlineData("de-DE", "en", "Polls", "Report a bug / request a feature", "System report")]
    [InlineData("en-US", "de", "Umfragen", "Fehler / Funktionswunsch melden", "Systembericht")]
    [InlineData("de-DE", "fr", "Sondages", "Signaler un bug ou demander une fonctionnalité", "Rapport système")]
    [InlineData("de-DE", "es", "Encuestas", "Informar de un error o solicitar una función", "Informe del sistema")]
    public Task SelectedLanguageOverridesWindowsLanguage(string systemLanguage, string appLanguage, string pollsTitle, string feedbackTitle, string reportTitle) =>
        AvaloniaWorkspace.RunAsync(() =>
        {
            var previous = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(systemLanguage);
                (ViewerPreferences.Load() with { Language = appLanguage }).Save();
                var main = new MainWindow();
                try
                {
                    var polls = main.CreatePollsWindow();
                    try { Assert.Equal(pollsTitle, polls.Title); }
                    finally { polls.Close(); }
                    var keys = Assert.IsAssignableFrom<ILocalizationKeys>(main.DataContext);
                    var feedback = new FeedbackWindow(keys, new() { ReportEndpoint = "" }, "");
                    try { Assert.Equal(feedbackTitle, feedback.Title); }
                    finally { feedback.Close(); }
                    var report = new UsageStatisticsConsentWindow(false, keys);
                    Assert.Equal(reportTitle, report.Title);
                    report.FindControl<Button>("DisableButton")!.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                }
                finally { main.Close(); }
            }
            finally { CultureInfo.CurrentUICulture = previous; }
        }, TestContext.Current.CancellationToken);
}

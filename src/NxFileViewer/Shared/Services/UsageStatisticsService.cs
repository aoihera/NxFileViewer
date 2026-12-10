using System;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Emignatik.NxFileViewer.Services.Updates;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Emignatik.NxFileViewer.Logging;

namespace Emignatik.NxFileViewer.Services;

internal static partial class UsageStatisticsService
{
    private const int ReportIntervalDays = 7;

    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    internal static string BuildVersion => ViewerBuildIdentity.ReportVersion;

    internal static async Task SendStartupAsync(Settings.IAppSettings settings, Action<string>? reportIssue = null)
    {
        try
        {
            var report = CommunityPollService.Endpoint(settings.ReportEndpoint);
            if (report is null)
            {
                reportIssue?.Invoke("Usage statistics were not sent because the report endpoint is invalid.");
                return;
            }
            var participant = SupportIdentityClient.Participant();
            var buildVersion = BuildVersion;
            var directory = ApplicationDataPaths.UpdateCache(global::NxFileViewer.Avalonia.ViewerDataDirectory.Root);
            var day = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var endpoint = new Uri(report, "usage.php").AbsoluteUri;
            var environment = SessionEnvironment.Capture();
            var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
            { environment.Platform, environment.ProcessArchitecture, environment.OsArchitecture, environment.UiFramework, environment.Distribution, environment.ProgramDelivery })));
            var enabled = settings.UsageStatisticsChoiceConfirmed && settings.SendAnonymousUsageStatistics;
            await SendOnceAsync(directory, new UsageState(day, buildVersion, endpoint, participant, fingerprint, enabled), async kind =>
            {
                var payload = new { participant, version = buildVersion.Split('+')[0], buildVersion, environment,
                    reportType = kind, systemReportsEnabled = enabled };
                using var response = await Client.PostAsJsonAsync(endpoint, payload);
                response.EnsureSuccessStatusCode();
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or
                                      OperationCanceledException or JsonException or System.Security.SecurityException)
        {
            // Reporting must never interrupt application startup.
            reportIssue?.Invoke("Usage statistics report failed: " + error.Message);
        }
    }

    internal static void MigrateLocalState(string applicationDirectory)
    {
        var legacy = Path.Combine(applicationDirectory, "UsageStatistics");
        if (!Directory.Exists(legacy)) return;
        var directory = ApplicationDataPaths.UpdateCache(applicationDirectory);
        var formerState = Path.Combine(legacy, "usage-statistics.json");
        var formerLock = Path.Combine(legacy, "usage-statistics.lock");
        var state = Path.Combine(directory, "usage-statistics.json");
        var currentLock = Path.Combine(directory, "usage-statistics.lock");
        try
        {
            if (!OldVersionCleanup.NoLinks(legacy) || !OldVersionCleanup.NoLinks(formerState) ||
                !OldVersionCleanup.NoLinks(formerLock) || !OldVersionCleanup.NoLinks(state) ||
                !OldVersionCleanup.NoLinks(currentLock)) return;
            Directory.CreateDirectory(directory);
            using (new FileStream(currentLock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            using (new FileStream(formerLock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                if (File.Exists(formerState))
                {
                    if (!File.Exists(state) || File.GetLastWriteTimeUtc(formerState) > File.GetLastWriteTimeUtc(state))
                        File.Move(formerState, state, overwrite: true);
                    else File.Delete(formerState);
                }
            }
            File.Delete(formerLock);
            if (Directory.GetFileSystemEntries(legacy).Length == 0) Directory.Delete(legacy);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { System.Diagnostics.Trace.TraceWarning("Could not move usage statistics state: {0}", error.Message); }
    }

    internal static async Task SendOnceAsync(string directory, UsageState attempt, Func<string, Task> send)
    {
        Directory.CreateDirectory(directory);
        using var gate = new FileStream(Path.Combine(directory, "usage-statistics.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var statePath = Path.Combine(directory, "usage-statistics.json");
        UsageState? previous = null;
        try
        {
            if (File.Exists(statePath))
                previous = JsonSerializer.Deserialize<UsageState>(await File.ReadAllTextAsync(statePath));
        }
        catch (JsonException) { }
        var changed = previous is null || previous.Endpoint != attempt.Endpoint || previous.Participant != attempt.Participant ||
            previous.EnvironmentFingerprint != attempt.EnvironmentFingerprint || previous.BuildVersion != attempt.BuildVersion ||
            previous.SystemReportsEnabled != attempt.SystemReportsEnabled;
        var weeklyDue = attempt.SystemReportsEnabled && (previous?.LastSystemDay is null ||
            !DateOnly.TryParseExact(previous.LastSystemDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var lastDay) ||
            !DateOnly.TryParseExact(attempt.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var today) ||
            today.DayNumber - lastDay.DayNumber >= ReportIntervalDays);
        if (!changed && !weeklyDue) return;
        await send(changed ? "standard" : "system");
        var saved = attempt with { LastSystemDay = attempt.SystemReportsEnabled ? attempt.Day : null };

        var temporary = Path.Combine(directory, "usage-statistics-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(saved));
            File.Move(temporary, statePath, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    internal static bool IsUpgrade(string previous, string current)
    {
        // Published previews use beta4, beta5, etc. Compare the suffix as a number.
        static string Normalize(string? version) => Regex.Replace(version ?? "", @"-beta(?=\d+(?:\+|$))", "-beta.");
        return ViewerVersion.TryParse(Normalize(previous), out var before) &&
            ViewerVersion.TryParse(Normalize(current), out var after) && after.CompareTo(before) > 0;
    }

    internal sealed record UsageState(string Day, string BuildVersion, string Endpoint, string Participant, string? EnvironmentFingerprint,
        bool SystemReportsEnabled = false, string? LastSystemDay = null);
}

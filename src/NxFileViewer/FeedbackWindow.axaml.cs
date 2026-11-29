using Emignatik.NxFileViewer.Localization.Keys;
using System;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Emignatik.NxFileViewer.Settings;
using Emignatik.NxFileViewer.Logging;
using Emignatik.NxFileViewer.Services;

namespace NxFileViewer.Avalonia;

public partial class FeedbackWindow : Window
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    private readonly CancellationTokenSource _lifetime = new();
    private readonly Uri? _endpoint;
    private readonly ILocalizationKeys _text;
    private Uri? _issue;
    private bool _submitted;
    private bool _sending;
    private bool _signInCanceledByUser;
    private CancellationTokenSource? _signInCancellation;
    private string? _signInTicket;
    private DateTime _signInExpires;
    private readonly LogAnonymizer _logAnonymizer = new();

    public FeedbackWindow() : this(LocalizationCatalog.Resolve(""), new AppSettings { ReportEndpoint = "" }, "") { }
    private readonly AppSettings _settings;
    private readonly string _sessionLogPath;
    public FeedbackWindow(ILocalizationKeys text, AppSettings settings, string sessionLogPath)
    {
        _settings = settings; _sessionLogPath = sessionLogPath;
        _text = text;
        InitializeComponent();
        WpfTheme.Apply(this);
        SupportIdText.Text = _text.Info_SupportId + ": " + SupportIdentityState.Cached(settings);
        Title = _text.Feedback_Title;
        Notice.Text = _text.Feedback_Notice;
        GitHubStatus.Text = _text.Feedback_SignInNotice;
        DisplayNameLabel.Content = _text.Feedback_DisplayName;
        DisplayNameHint.Text = _text.Feedback_DisplayNameHint;
        DisplayName.Text = _settings.ReportDisplayName;
        TitleLabel.Content = _text.Feedback_Subject;
        DescriptionLabel.Content = _text.Feedback_Description;
        SignInGitHub.Content = _text.Feedback_SignIn;
        WithGitHub.Content = _text.Feedback_SendSignedIn;
        GitHubAccountDescription.Text = _text.Feedback_AccountDescription;
        WithGitHub.IsEnabled = false;
        WithoutGitHub.Content = _text.Feedback_SendAnonymous;
        IncludeLog.Content = _text.Feedback_IncludeLog;
        PrivateLog.Content = _text.Feedback_PrivateLog;
        PrivateLogHint.Text = _text.Feedback_PrivateLogHint;
        LogPreviewLabel.Content = _text.Feedback_LogPreview;
        var endpoint = _settings.ReportEndpoint;
        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var url) &&
            url.Scheme == Uri.UriSchemeHttps && url.UserInfo.Length == 0 &&
            url.Query.Length == 0 && url.Fragment.Length == 0)
            _endpoint = url;
        else if (!string.IsNullOrWhiteSpace(endpoint))
            Status.Text = _text.Feedback_InvalidServiceUrl;

        if (_endpoint is null)
        {
            SignInGitHub.IsEnabled = false;
            WithGitHub.IsEnabled = false;
            WithoutGitHub.IsEnabled = false;
            PrivateLog.IsEnabled = false;
            if (string.IsNullOrEmpty(Status.Text))
                Status.Text = _text.Feedback_ServiceRequired;
        }
        Closed += (_, _) => _lifetime.Cancel();
        Opened += async (_, _) =>
        {
            if (Screens.ScreenFromWindow(this) is { } screen) MaxHeight = screen.WorkingArea.Height / screen.Scaling - 32;
            if (_endpoint == null) return;
            try
            {
                await SupportIdentityState.RefreshAsync(_settings, _lifetime.Token);
                if (!_lifetime.IsCancellationRequested) SupportIdText.Text = _text.Info_SupportId + ": " + SupportIdentityState.Cached(_settings);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or OperationCanceledException or JsonException)
            {
                if (!_lifetime.IsCancellationRequested)
                    SupportIdText.Text = _text.Info_SupportId + ": " + SupportIdentityState.Cached(_settings) + "\n" +
                        _text.Feedback_IdLoadFailed + error.GetBaseException().Message;
            }
        };
    }

    internal static void OpenBrowser(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private async void SignInGitHub_Click(object sender, RoutedEventArgs e)
    {
        if (_submitted || _sending || _endpoint is null) return;
        _signInCanceledByUser = false;
        Status.Text = "";
        GitHubUser.Text = "";
        _signInTicket = null;
        SignInGitHub.IsEnabled = WithGitHub.IsEnabled = false;
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            _signInCancellation = deadline;
            deadline.CancelAfter(TimeSpan.FromMinutes(10));
            using var response = await PostAsync(new { mode = "signin" }, deadline.Token);
            var result = response.RootElement;
            var authorization = result.GetProperty("authorization").GetString();
            var ticket = result.GetProperty("ticket").GetString();
            if (ticket is null || !System.Text.RegularExpressions.Regex.IsMatch(ticket, "\\A[a-f0-9]{64}\\z") ||
                !Uri.TryCreate(authorization, UriKind.Absolute, out var url) ||
                url.GetLeftPart(UriPartial.Path) != "https://github.com/login/oauth/authorize" || url.UserInfo.Length != 0)
                throw new JsonException();
            OpenBrowser(url.AbsoluteUri);
            GitHubStatus.Text = _text.Feedback_ConfirmInBrowser;
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(3), deadline.Token);
                using var status = await PostAsync(new { mode = "signin_status", ticket }, deadline.Token);
                deadline.Token.ThrowIfCancellationRequested();
                var state = status.RootElement.GetProperty("status").GetString();
                if (state is "pending" or "processing") continue;
                if (state != "authorized") throw new InvalidOperationException();
                // Older service versions confirm authorization without returning a login name.
                var login = status.RootElement.TryGetProperty("login", out var loginValue) && loginValue.ValueKind == JsonValueKind.String
                    ? loginValue.GetString() : null;
                GitHubUser.Text = !string.IsNullOrWhiteSpace(login) ? string.Format(_text.Feedback_AccountName, login)
                    : _text.Feedback_AccountNameUnavailable;
                if (string.IsNullOrWhiteSpace(login))
                    Status.Text = _text.Feedback_UpdateAccountService;
                _signInTicket = ticket;
                _signInExpires = DateTime.UtcNow.AddMinutes(9);
                GitHubStatus.Text = _text.Feedback_SignInSucceeded;
                break;
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested || _signInCanceledByUser) { }
        catch (HttpRequestException error) when (error.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed)
        {
            GitHubStatus.Text = _text.Feedback_SignInUnsupported;
            Status.Text = _text.Feedback_DeployService;
        }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.TooManyRequests)
        {
            GitHubStatus.Text = _text.Feedback_SignInRateLimited;
            Status.Text = _text.Feedback_NotSent;
        }

        catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException or JsonException or
                                      InvalidOperationException or System.Collections.Generic.KeyNotFoundException or Win32Exception)
        {
            GitHubStatus.Text = _text.Feedback_SignInFailed;
            Status.Text = _text.Feedback_CheckSignIn;
        }
        finally
        {
            _signInCancellation = null;
            SignInGitHub.IsEnabled = WithoutGitHub.IsEnabled = !_submitted && !_sending;
            WithGitHub.IsEnabled = !_submitted && !_sending && _signInTicket is not null && DateTime.UtcNow < _signInExpires;
        }
    }

    private async void WithGitHub_Click(object sender, RoutedEventArgs e) => await SubmitAsync("github");

    private async void WithoutGitHub_Click(object sender, RoutedEventArgs e)
    {
        _signInCanceledByUser = true;
        _signInCancellation?.Cancel();
        await SubmitAsync("anonymous");
    }

    private void IssueLink_Click(object sender, RoutedEventArgs e)
    {
        try { OpenBrowser(_issue!.AbsoluteUri); }
        catch (Win32Exception) { Status.Text = _issue!.AbsoluteUri; }
    }

    private void IncludeLog_Click(object sender, RoutedEventArgs e)
    {
        if (IncludeLog.IsChecked != true)
        {
            LogPreview.IsVisible = false;
            return;
        }

        try
        {
            if (!LogPreview.IsVisible && string.IsNullOrEmpty(LogExcerpt.Text))
            {
                var path = _sessionLogPath;
                if (path is null)
                    throw new FileNotFoundException();

                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var length = (int)Math.Min(stream.Length, 4096);
                var offset = stream.Seek(-length, SeekOrigin.End);
                var bytes = new byte[length];
                stream.ReadExactly(bytes);
                var firstLineEnd = offset > 0 ? Array.IndexOf(bytes, (byte)'\n') : -1;
                var start = offset > 0 && firstLineEnd < 0 ? length : firstLineEnd + 1;
                LogExcerpt.Text = _logAnonymizer.Anonymize(Encoding.UTF8.GetString(bytes, start, length - start));
            }

            LogPreview.IsVisible = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            IncludeLog.IsChecked = false;
            Status.Text = _text.Feedback_ReadSessionLogFailed;
        }
    }

    private async Task SubmitAsync(string mode)
    {
        if (_submitted || _sending || _endpoint is null) return;
        if (mode == "github" && (_signInTicket is null || DateTime.UtcNow >= _signInExpires))
        {
            _signInTicket = null;
            GitHubUser.Text = "";
            WithGitHub.IsEnabled = false;
            GitHubStatus.Text = _text.Feedback_SignInFirst;
            return;
        }
        var title = (IssueTitle.Text ?? "").Trim();
        var description = (Description.Text ?? "").Trim();
        if (title.Length == 0 || description.Length == 0)
        {
            Status.Text = _text.Feedback_FieldsRequired;
            return;
        }

        var displayName = mode == "anonymous" ? (DisplayName.Text ?? "").Trim() : "";
        if (displayName.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(
                displayName, @"\A[\p{L}\p{N} ._-]{1,40}\z"))
        {
            Status.Text = _text.Feedback_InvalidDisplayName;
            return;
        }
        if (mode == "anonymous") _settings.ReportDisplayName = displayName;

        string participant;
        try { participant = Emignatik.NxFileViewer.Services.SupportIdentityClient.Participant(); }
        catch (IOException)
        {
            Status.Text = _text.Feedback_SystemIdUnavailable;
            return;
        }

        var body = description;
        var log = _logAnonymizer.Anonymize(LogExcerpt.Text ?? "").TrimEnd();
        LogExcerpt.Text = log;
        if (IncludeLog.IsChecked == true && log.Length > 0)
        {
            var codeBlock = log.ReplaceLineEndings("\n").Replace("\n", "\n    ");
            body += $"\n\n### {_text.Feedback_LogExcerpt}\n\n    {codeBlock}";
        }

        var submission = JsonSerializer.SerializeToUtf8Bytes(new { mode, title, body, displayName, participant });
        if (submission.Length > 32768 || Encoding.UTF8.GetByteCount(body) > 24000)
        {
            Status.Text = _text.Feedback_ReportTooLong;
            return;
        }
        var includePrivateLog = PrivateLog.IsChecked == true;
        _sending = true;
        SignInGitHub.IsEnabled = WithGitHub.IsEnabled = WithoutGitHub.IsEnabled = false;
        PrivateLog.IsEnabled = false;
        IncludeLog.IsEnabled = false;
        DisplayName.IsReadOnly = true;
        IssueTitle.IsReadOnly = Description.IsReadOnly = LogExcerpt.IsReadOnly = true;
        var cancellation = _lifetime.Token;
        string? savedReceipt = null;
        try
        {
            Status.Text = _text.Feedback_Preparing;
            PrivateLogPayload? privateLog = null;
            if (includePrivateLog)
            {
                try { privateLog = await Task.Run(ReadPrivateSessionLog, cancellation); }
                catch (InvalidDataException)
                {
                    Status.Text = _text.Feedback_OriginalLogTooLarge;
                    return;
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    Status.Text = _text.Feedback_OriginalLogUnreadable;
                    return;
                }
            }
            var fingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(submission));
            if (_submissionFingerprint != fingerprint)
            {
                _submissionId = Guid.NewGuid().ToString("N");
                _submissionFingerprint = fingerprint;
            }
            var payload = new { mode, title, body, displayName, participant, privateLog, submissionId = _submissionId, signinTicket = mode == "github" ? _signInTicket : null };
            if (JsonSerializer.SerializeToUtf8Bytes(payload).Length > 8 * 1024 * 1024)
            {
                Status.Text = _text.Feedback_ReportWithLogTooLarge;
                return;
            }
            Status.Text = _text.Feedback_Sending;
            using var response = await PostAsync(payload, cancellation);
            var result = response.RootElement;
            if (result.TryGetProperty("receipt", out var receiptValue)) savedReceipt = receiptValue.GetString();
            var privateLogConfirmed = !includePrivateLog ||
                (result.TryGetProperty("privateLogStored", out var stored) && stored.ValueKind == JsonValueKind.True);
            if (mode == "github" && !privateLogConfirmed)
            {
                Status.Text = _text.Feedback_PrivateLogUnsupported;
                return;
            }
            if (ShowStoredReport(result)) return;
            ShowIssue(result);
            if (!privateLogConfirmed)
                Status.Text += _text.Feedback_PrivateLogUnconfirmed;

        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (HttpRequestException error) when (mode == "github" && error.StatusCode == HttpStatusCode.Unauthorized)
        {
            _signInTicket = null;
            GitHubUser.Text = "";
            GitHubStatus.Text = _text.Feedback_SignInExpired;
            Status.Text = _text.Feedback_NotAccepted;
        }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.TooManyRequests)
        {
            Status.Text = _text.Feedback_ReportRateLimited;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException or JsonException or
                                      InvalidOperationException or System.Collections.Generic.KeyNotFoundException or Win32Exception)
        {
            if (savedReceipt is not null)
            {
                _submitted = true;
                Status.Text = string.Format(_text.Feedback_SavedConfirmationIncomplete, savedReceipt);
                GitHubStatus.Text = _text.Feedback_ConfirmationPending;
            }
            else
                Status.Text = _text.Feedback_CreationUnconfirmed;
        }
        finally
        {
            _sending = false;
            SignInGitHub.IsEnabled = !_submitted;
            WithGitHub.IsEnabled = !_submitted && _signInTicket is not null && DateTime.UtcNow < _signInExpires;
            WithoutGitHub.IsEnabled = !_submitted;
            IncludeLog.IsEnabled = !_submitted;
            PrivateLog.IsEnabled = !_submitted;
            DisplayName.IsReadOnly = _submitted;

            IssueTitle.IsReadOnly = Description.IsReadOnly = LogExcerpt.IsReadOnly = _submitted;
        }
    }

    private PrivateLogPayload ReadPrivateSessionLog()
    {
        var path = _sessionLogPath;
        if (path is null) throw new FileNotFoundException();
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return CompressPrivateLog(stream);
    }

    private static PrivateLogPayload CompressPrivateLog(Stream stream)
    {
        var length = stream.Length;
        if (length > 5 * 1024 * 1024) throw new InvalidDataException();
        var bytes = new byte[(int)length];
        stream.ReadExactly(bytes);
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
            gzip.Write(bytes);
        return new PrivateLogPayload(Convert.ToBase64String(buffer.ToArray()), bytes.Length);
    }

    private sealed record PrivateLogPayload(string GzipBase64, int Size);

    private string? _submissionFingerprint;
    private string _submissionId = Guid.NewGuid().ToString("N");

    private bool ShowStoredReport(JsonElement result)
    {
        if (!result.TryGetProperty("status", out var state) || state.GetString() is "created" or "pending")
            return false;
        if (!result.TryGetProperty("receipt", out var value)) return false;
        var receipt = value.GetString();
        _submitted = true;
        Status.Text = string.Format(_text.Feedback_SavedDeliveryPending, receipt);
        if (state.GetString() == "needs_auth")
            Status.Text += _text.Feedback_AuthorizationIncomplete;
        else if (state.GetString() is "review" or "blocked")
            Status.Text += _text.Feedback_DeliveryReview;
        return true;
    }

    private async Task<JsonDocument> PostAsync<T>(T data, CancellationToken cancellation)
    {
        using var response = await Client.PostAsJsonAsync(_endpoint, data, cancellation);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
    }

    private void ShowIssue(JsonElement result)
    {
        var number = result.GetProperty("number").GetInt32();
        if (number <= 0) throw new JsonException();
        _submitted = true;
        _issue = new Uri($"{ExternalSources.Current.ProjectGitHubUrl}/issues/{number}");
        Status.Text = _text.Feedback_IssueCreated;
        IssueLink.Content = $"GitHub #{number}";
        IssueLink.IsVisible = true;
    }
}

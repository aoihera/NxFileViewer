using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NxFileViewer.Avalonia;

namespace Emignatik.NxFileViewer.Logging;

/// <summary>One flushed log per launch with configurable session retention.</summary>
public sealed class SessionFileLog : IDisposable
{
    private readonly object _gate = new();
    private StreamWriter? _writer;
    private readonly string _directory;
    private static readonly Regex KeyValue = new(
        @"(?i)(\b(?:[a-z_]+key[a-z_0-9]*|[0-9a-f]{32})\s*[=|]\s*)[0-9a-f]{32,}",
        RegexOptions.Compiled);

    internal string? FilePath { get; }

    public SessionFileLog(string directory, int retentionCount = 5)
    {
        _directory = directory;
        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, $"{ViewerBrand.LogPrefix}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.log");
            _writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
            FilePath = path;
            Write(LogLevel.Information, CreateStartupMessage());
            Trim(retentionCount);
        }
        catch (IOException) { Dispose(); }
        catch (UnauthorizedAccessException) { Dispose(); }
    }

    public void Trim(int retentionCount)
    {
        lock (_gate)
        {
            try
            {
                foreach (var old in Directory.EnumerateFiles(_directory, "*.log")
                             .Where(path => ViewerBrand.IsSessionLog(Path.GetFileName(path)))
                             .OrderByDescending(path => ViewerBrand.SessionLogOrder(Path.GetFileName(path)), StringComparer.Ordinal)
                             .Skip(Math.Max(1, retentionCount)))
                {
                    try { File.Delete(old); }
                    catch (IOException) { /* Another running instance may still own this log. */ }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal static string RedactSecrets(string message) => KeyValue.Replace(message, "$1[REDACTED]");

    internal static string CreateStartupMessage()
    {
        var assembly = typeof(SessionFileLog).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString() ?? "unknown";
        return $"{ViewerBrand.DisplayName} session started. Version: {version}; Assembly: {assembly.GetName().Version}; Build: {ViewerBuildIdentity.ReportVersion}. {SessionEnvironment.Describe()}";
    }

    public void Write(LogLevel level, string message)
    {
        lock (_gate)
        {
            try
            {
                _writer?.WriteLine($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] [{level}] {RedactSecrets(message)}");
            }
            catch (IOException) { Dispose(); }
            catch (UnauthorizedAccessException) { Dispose(); }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            var writer = _writer;
            _writer = null;
            try { writer?.Dispose(); }
            catch (IOException) { }
        }
    }
}

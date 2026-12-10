using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Emignatik.NxFileViewer.Services.KeysManagement;

public enum TicketKeySaveResult { Added, AlreadyPresent, Conflict }

public static class TicketKeyStore
{
    private static readonly object Sync = new();
    public static TicketKeySaveResult AddMissing(string path, string rightsId, string key)
    {
        if (!Regex.IsMatch(rightsId, "\\A[0-9a-fA-F]{32}\\z") || !Regex.IsMatch(key, "\\A[0-9a-fA-F]{32}\\z"))
            throw new ArgumentException("Invalid ticket key format.");
        lock (Sync)
        {
            var text = File.Exists(path) ? File.ReadAllText(path) : "";
            var found = false;
            foreach (var line in text.Split('\n'))
            {
                var data = line.Split('#')[0].Split('=');
                if (data.Length != 2 || !data[0].Trim().Equals(rightsId, StringComparison.OrdinalIgnoreCase)) continue;
                if (!data[1].Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) return TicketKeySaveResult.Conflict;
                found = true;
            }
            if (found) return TicketKeySaveResult.AlreadyPresent;
            AppendEntries(path, text, [FormatEntry(rightsId, key)]);
            return TicketKeySaveResult.Added;
        }
    }

    internal static (int Added, int Invalid) ImportMissing(TextReader source, string destination)
    {
        lock (Sync)
        {
            var text = File.ReadAllText(destination);
            var knownIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLine in text.Split('\n'))
            {
                var line = KeyFileValidator.StripComment(rawLine);
                var separator = line.IndexOf('=');
                if (separator >= 0)
                    knownIds.Add(line[..separator].Trim());
            }

            var entries = new List<string>();
            var invalid = 0;
            while (source.ReadLine() is { } rawLine)
            {
                var line = KeyFileValidator.StripComment(rawLine).Trim();
                if (line.Length == 0) continue;

                var match = KeyFileValidator.MatchTitleKey(line);
                if (!match.Success)
                {
                    invalid++;
                    continue;
                }

                var rightsId = match.Groups[1].Value;
                if (knownIds.Add(rightsId))
                    entries.Add(FormatEntry(rightsId, match.Groups[2].Value));
            }

            if (entries.Count > 0)
                AppendEntries(destination, text, entries, createBackup: true);
            return (entries.Count, invalid);
        }
    }

    private static string FormatEntry(string rightsId, string key) =>
        rightsId.ToLowerInvariant() + " = " + key.ToLowerInvariant();

    private static void AppendEntries(string path, string text, IReadOnlyList<string> entries, bool createBackup = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var newline = text.Contains("\r\n") ? "\r\n" : Environment.NewLine;
            var separator = text.Length > 0 && !text.EndsWith('\n') ? newline : "";
            File.WriteAllText(temporary, text + separator + string.Join(newline, entries) + newline, new UTF8Encoding(false));
            if (createBackup)
                SharedKeyFiles.ReplaceWithBackup(temporary, path);
            else
                File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

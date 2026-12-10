using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Emignatik.NxFileViewer.Services.Updates;

namespace Emignatik.NxFileViewer.Services;

public sealed record PluginPlatform(string Asset, string? FallbackAsset = null);

public sealed record ExternalSourceConfiguration(int SchemaVersion, GitHubContentLocation FirmwareHashes, GitHubContentLocation TitleDb,
    string NszRepository, string NandRepository, string ExplorerRepository,
    string TitlePageUrl, string TitleInfoApiUrl, string NLibApiUrl, string NxContentPageUrl)
{
    public Dictionary<string, Dictionary<string, PluginPlatform>> PluginPlatforms { get; init; } = new();
    public GitHubContentLocation[] TitleDbAlternatives { get; init; } = Array.Empty<GitHubContentLocation>();
    public string NxPressRepository { get; init; } = "DeLFuS77/NXPress";
    public string RustDesktopRepository { get; init; } = "cxfcxf/nscb-desktop";
    public string RustPackageRepository { get; init; } = "cxfcxf/nscb_rust";
    public string KronosPackageRepository { get; init; } = "Kronos2308/NSC_BUILDER";
    public string[] ExplorerSources { get; init; } = Array.Empty<string>();
    public string? ProjectRepository { get; init; }
    public string? DiscordUrl { get; init; }
    public string? BuyMeACoffeeUrl { get; init; }
    public string? PayPalUrl { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string ProjectGitHubUrl => "https://github.com/" + (ProjectRepository ?? ExplorerRepository);
    [System.Text.Json.Serialization.JsonIgnore]
    public string[] ExplorerSourceSpecs => ExplorerSources.Length > 0 ? ExplorerSources : new[] { "github:" + ExplorerRepository };
}

/// <summary>Build-time defaults embedded from src/config/external-sources.json, never loaded from the network.</summary>
public static class ExternalSources
{
    private static readonly Lazy<ExternalSourceConfiguration> Embedded = new(() => {
        using var stream = typeof(ExternalSources).Assembly.GetManifestResourceStream("Viewer.ExternalSources.json")
            ?? throw new InvalidDataException("Embedded external source configuration missing.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return Read(bytes.ToArray());
    });
    public static ExternalSourceConfiguration Current => Embedded.Value;
    internal static PluginPlatform? PluginPackage(string plugin, string? runtime = null)
    {
        runtime ??= (OperatingSystem.IsWindows() ? "win-" : OperatingSystem.IsLinux() ? "linux-" :
            OperatingSystem.IsMacOS() ? "osx-" : "") + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
        return Current.PluginPlatforms.TryGetValue(plugin, out var platforms) && platforms.TryGetValue(runtime, out var package)
            ? package : null;
    }
    public static string ReleaseApi(string repository) => "https://api.github.com/repos/" + ViewerUpdateMetadata.Repository(repository) + "/releases/latest";
    public static string ReleaseDownloadPrefix(string repository) => "/" + ViewerUpdateMetadata.Repository(repository) + "/releases/download/";

    public static void ValidateRepositories(string[] sources)
    {
        if (sources == null || sources.Length is < 1 or > 8) throw new InvalidDataException("Expected 1 to 8 repository sources.");
        foreach (var spec in sources)
            if (ViewerUpdateSource.Parse(spec).Kind == ViewerUpdateSourceKind.Manifest) throw new InvalidDataException("Expected GitHub, GitLab or Forgejo repository.");
    }
    public static ExternalSourceConfiguration Read(byte[] bytes)
    {
        if (bytes.Length > 65536) throw new InvalidDataException("External source configuration too large.");
        var config = JsonSerializer.Deserialize<ExternalSourceConfiguration>(bytes) ?? throw new InvalidDataException("External sources missing.");
        if (config.SchemaVersion != 1) throw new InvalidDataException("Unsupported external source schema.");
        if (config.PluginPlatforms == null) throw new InvalidDataException("Invalid plugin platforms.");
        foreach (var (plugin, platforms) in config.PluginPlatforms)
        {
            if (plugin is not ("Nsz" or "Nand" or "Rust" or "Desktop" or "Kronos" or "NxPress") || platforms == null)
                throw new InvalidDataException("Unknown plugin platform configuration.");
            foreach (var (runtime, package) in platforms)
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(runtime, @"\A(?:win|linux|osx)-(?:x86|x64|arm|arm64)\z") || package == null ||
                    (plugin is "Nand" or "Kronos" && !runtime.StartsWith("win-", StringComparison.Ordinal)) ||
                    !IsPluginAssetName(package.Asset, plugin is "Nand" or "NxPress" ? "{tag}" : plugin == "Kronos" ? "{version}" : "") ||
                    (package.FallbackAsset != null && (plugin != "Nsz" || !runtime.StartsWith("win-", StringComparison.Ordinal) || !IsPluginAssetName(package.FallbackAsset, ""))))
                    throw new InvalidDataException("Invalid plugin runtime or release asset.");
            }
        }
        if (config.TitleDbAlternatives == null || config.TitleDbAlternatives.Length > 7)
            throw new InvalidDataException("Expected at most seven TitleDB alternatives.");
        foreach (var location in new[] { config.FirmwareHashes, config.TitleDb }.Concat(config.TitleDbAlternatives))
        {
            if (location == null || string.IsNullOrWhiteSpace(location.Ref) || location.Ref.Length > 256 ||
                location.Ref.Any(char.IsControl) || location.Ref.Contains('\\') || location.Path == null || location.Path.Length > 1024 ||
                location.Path.Length > 0 && location.Path.Split('/').Any(part => string.IsNullOrWhiteSpace(part) || part is "." or ".." || part.Any(c => char.IsControl(c) || c is '\\' or '?' or '#')))
                throw new InvalidDataException("Invalid GitHub content location.");
            if (location.Sources == null) throw new InvalidDataException("Firmware sources cannot be null.");
            _ = ViewerUpdateMetadata.Repository(location.Repository);
            ValidateRepositories(location.SourceSpecs);
        }
        foreach (var repository in new[] { config.NszRepository, config.NandRepository, config.ExplorerRepository, config.RustPackageRepository, config.KronosPackageRepository, config.RustDesktopRepository, config.NxPressRepository }) _ = ViewerUpdateMetadata.Repository(repository);
        if (config.ExplorerSources == null) throw new InvalidDataException("Explorer sources cannot be null.");
        ValidateRepositories(config.ExplorerSourceSpecs);
        if (config.ProjectRepository != null) _ = ViewerUpdateMetadata.Repository(config.ProjectRepository);
        foreach (var link in new[] { config.DiscordUrl, config.BuyMeACoffeeUrl, config.PayPalUrl })
            if (link != null) _ = ViewerUpdateSource.Https(link);
        var titleSources = config.TitleDbAlternatives.Prepend(config.TitleDb).ToArray();
        if (titleSources.Any(source => source.Sources.Length != 0) ||
            titleSources.Select(source => source.Repository).Distinct(StringComparer.OrdinalIgnoreCase).Count() != titleSources.Length)
            throw new InvalidDataException("Expected unique TitleDB GitHub repositories.");
        foreach (var template in new[] { config.TitlePageUrl, config.TitleInfoApiUrl, config.NLibApiUrl, config.NxContentPageUrl })
        {
            if (template == null || !template.Contains("{TitleId}", StringComparison.Ordinal)) throw new InvalidDataException("URL template requires {TitleId}.");
            var url = template.Replace("{TitleId}", "0100000000000000").Replace("{Language}", "en");
            if (url.Contains('{') || url.Contains('}')) throw new InvalidDataException("Unknown URL placeholder.");
            _ = ViewerUpdateSource.Https(url);
        }
        return config;
    }

    private static bool IsPluginAssetName(string? value, string placeholder) =>
        !string.IsNullOrEmpty(value) && value.Length <= 200 &&
        System.Text.RegularExpressions.Regex.IsMatch(placeholder.Length == 0 ? value : value.Replace(placeholder, "1"),
            @"\A[A-Za-z0-9][A-Za-z0-9._-]*\z");
}

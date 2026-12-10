using Emignatik.NxFileViewer.Localization.Keys;
using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Media.Imaging;
using Emignatik.NxFileViewer.FileLoading.QuickFileInfoLoading;
using Emignatik.NxFileViewer.Models.Overview;
using Emignatik.NxFileViewer.Services.PackageAnalysis;
using Emignatik.NxFileViewer.Utils;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    internal sealed record OverviewLanguage(string Name, string AppName, string Publisher, byte[]? Icon,
        Emignatik.NxFileViewer.Services.Integrity.BatchIconReference? IconReference = null,
        [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        bool IsFallbackArtwork = false)
    {
        public override string ToString() => Name;
    }

    private Bitmap? _overviewBitmap;
    private PackageFile? _overviewPackage;
    private Content? _overviewContent;
    private sealed record OverviewPackageOption(Content Content, string Label)
    {
        public override string ToString() => Label;
    }

    private static OverviewPackageOption[] GetOverviewPackageOptions(PackageFile package) =>
        package.Titles.Select((content, index) => new OverviewPackageOption(content,
            FormatContentLabel(index + 1,
                Emignatik.NxFileViewer.Services.Integrity.BatchContentMetadata.Types([content.Type]),
                content.TitleId, GetContentTitle(content) ?? "—"))).ToArray();

    private static string? GetContentTitle(Content content) =>
        content.NacpData?.Titles.FirstOrDefault(title => !string.IsNullOrWhiteSpace(title?.Name))?.Name;

    private static string FormatContentLabel(int number, string type, string titleId, string title) =>
        $"{number}. {type} · {titleId} · {title}";

    private void UpdateOverview(PackageFile package)
    {
        _overviewPackage = package;
        OverviewPackageFields.IsVisible = OverviewSecurityFields.IsVisible = package.Homebrew == null;
        OverviewPresentationHeading.Text = package.Homebrew == null ? _text.Presentation_Title : "Homebrew (NRO)";
        OverviewMissingKeys.Content = null;
        OverviewMissingKeys.Content = CreateMissingKeysWarning(package.MissingKeys);
        OverviewMissingKeys.IsVisible = OverviewMissingKeys.Content != null;
        RefreshStatusKeyWarning();
        var multiPackage = package.IsMultiPackage;
        OverviewType.Text = package.DisplayType;
        OverviewStructure.Text = PackageStructureAnalyzer.GetDisplayName(package.Structure.ToString(), _text);
        OverviewSize.Text = package.Size.ToFileSize();
        OverviewCompression.Text = package.Compression ?? (package.Type is "NSZ" or "XCZ" or "NCZ" ? "NCZ" : "None");
        OverviewRatio.Text = package.UncompressedSize is > 0 and var original
            ? $"{(double)package.Size / original:P1} ({original.ToFileSize()})" : "—";
        OverviewSignature.Text = _text.Signature_Unchecked;
        ApplyIntegrityColor(OverviewSignature);
        OverviewIntegrity.Text = _text.NcasIntegrity_Unchecked;
        ApplyIntegrityColor(OverviewIntegrity);
        OverviewPackageChoice.ItemsSource = GetOverviewPackageOptions(package);
        OverviewMultiPackage.IsVisible = multiPackage;
        ToolTip.SetTip(OverviewMultiPackageTip, string.Format(_text.MultiContentPackageToolTip, OverviewType.Text));
        OverviewPackageChoice.SelectedIndex = package.Titles.Count > 0 ? 0 : -1;
        SetOverviewContent(package.Titles.FirstOrDefault());
        if (package.Homebrew is { } homebrew)
        {
            OverviewStructure.Text = _text.PackageStructure_Homebrew;
            OverviewDisplayVersion.Text = homebrew.DisplayVersion;
            OverviewHomebrewBuildId.Text = homebrew.BuildId;
            var languages = GetHomebrewLanguages(homebrew);
            OverviewLanguages.ItemsSource = languages;
            OverviewLanguages.SelectedIndex = languages.Length > 0 ? 0 : -1;
            SetOverviewLanguage(languages.FirstOrDefault() ?? new OverviewLanguage("", "", "", homebrew.Icon));
        }
        OverviewHomebrewBuild.IsVisible = package.Homebrew != null;
        RefreshFilePackageActions();
    }

    private void OverviewPackageSelected(object? sender, SelectionChangedEventArgs e)
    {
        SetOverviewContent((OverviewPackageChoice.SelectedItem as OverviewPackageOption)?.Content);
    }

    private void SetOverviewContent(Content? content)
    {
        if (OverviewContentType == null) return;
        _overviewContent = content;
        UpdateSelectedContentVerification();
        OverviewContentType.Text = content?.Type.ToString() ?? "—";
        OverviewTitleId.Text = content?.TitleId ?? "—";
        var isSinglePackage = _overviewPackage?.Titles.Count == 1;
        FileTitlePageButton.IsVisible = content != null && isSinglePackage;
        OverviewTitlePageButton.IsVisible = content != null && OverviewMultiPackage.IsVisible;
        OverviewVersion.Text = content?.Version?.Version.ToString() ?? "—";
        OverviewSystemVersion.Text = content?.MinimumSystemVersion?.ToString() ?? "—";
        OverviewBaseId.Text = content?.ApplicationTitleId ?? "—";
        OverviewMasterKey.Text = content?.KeyGeneration is { } generation ? generation == 0 ? "MasterKey 0 (master_key_00, Key Generation 0)" : $"MasterKey {generation - 1} (master_key_{generation - 1:x2}, Key Generation {generation})" : "—";
        OverviewMinApp.Text = content?.Type == LibHac.Ncm.ContentMetaType.AddOnContent ? content.MinimumApplicationVersion?.ToString() ?? "—" : "—";
        OverviewDistribution.Text = content?.Distribution ?? "—";
        OverviewBuildId.Text = content?.BuildId ?? "—";
        OverviewDemo.IsChecked = content?.NacpData?.IsDemo == true;
        OverviewPermissions.Text = content?.FileSystemPermissions is { } permissions ? $"0x{permissions:X16}" : "—";
        OverviewAcid.Text = content?.AcidSignature ?? _text.Signature_Unchecked;
        OverviewSecurity.Text = content?.SecurityLevel switch
        {
            "Safe" => _text.Security_Safe,
            "Unsafe" => _text.Security_Unsafe,
            "Dangerous" => _text.Security_Dangerous,
            _ => _text.Security_Unavailable
        };
        ApplySecurityColor(OverviewSecurity);
        OverviewDisplayVersion.Text = content?.NacpData?.DisplayVersion ?? "—";
        var languages = GetOverviewLanguages(content);
        OverviewLanguages.ItemsSource = languages;
        OverviewLanguages.SelectedIndex = PreferredLanguageIndex(languages);
        SetOverviewLanguage(OverviewLanguages.SelectedItem as OverviewLanguage);
    }

    private static int PreferredLanguageIndex(OverviewLanguage[] languages)
    {
        if (languages.Length == 0) return -1;
        var index = Array.FindIndex(languages, language =>
            !string.IsNullOrWhiteSpace(language.AppName) || !string.IsNullOrWhiteSpace(language.Publisher));
        return Math.Max(0, index);
    }

    private OverviewLanguage[] GetHomebrewLanguages(Emignatik.NxFileViewer.Models.TreeItems.Impl.NroFileItem homebrew) =>
        homebrew.Titles.Select(title => new OverviewLanguage(
            OverviewLanguageName(title.Language), title.AppName, title.Publisher, title.Icon)).ToArray();

    private OverviewLanguage[] GetOverviewLanguages(Content? content) =>
        content?.NacpData?.Titles.Select((title, index) => (title, index))
            .Where(item => item.title != null)
            .Select(item =>
            {
                var name = OverviewLanguageName((NacpLanguage)item.index);
                return new OverviewLanguage(name, item.title!.Name, item.title.Publisher, item.title.Icon);
            }).ToArray() ?? Array.Empty<OverviewLanguage>();
    private string OverviewLanguageName(NacpLanguage language) =>
        _text.TryGetValue("Lng_" + language, out var translated) ? translated : language.ToString();

    internal sealed record MissingKeysWarning(string Heading, string Entries, string Help, string CopyLabel, string KeyNames);

    private MissingKeysWarning? CreateMissingKeysWarning(string[] names) => CreateMissingKeysWarning(names, _text);

    internal static MissingKeysWarning? CreateMissingKeysWarning(string[] names, ILocalizationKeys text)
    {
        if (names.Length == 0) return null;
        var titleKeyCount = names.Count(IsTitleKeyName);
        var hasSystemKeys = names.Length > titleKeyCount;
        var heading = hasSystemKeys ? text.File_MissingKeysHeader : text.File_MissingTitleKeysHeading;
        var entries = string.Join(Environment.NewLine, names.Select(name =>
            "• " + (IsTitleKeyName(name) ? string.Format(text.File_MissingTitleKeyEntry, name.ToUpperInvariant()) : name)));
        var help = string.Join(Environment.NewLine + Environment.NewLine, new[]
        {
            titleKeyCount > 0 ? text.File_MissingTitleKeysHelp : "",
            hasSystemKeys ? text.File_MissingSystemKeysHelp : ""
        }.Where(value => value.Length > 0));
        return new MissingKeysWarning(heading, entries, help, text.File_CopyMissingKeys, string.Join(Environment.NewLine, names));
    }

    private async void CopyOverviewMissingKeys(object? sender, RoutedEventArgs e)
    {
        if (Clipboard != null && sender is Button { DataContext: MissingKeysWarning warning })
            await Clipboard.SetTextAsync(warning.KeyNames);
    }

    private static bool IsTitleKeyName(string name) => name.Length == 32 && name.All(Uri.IsHexDigit);

    private async void CopyOverviewIcon(object? sender, RoutedEventArgs e)
    {
        if (Clipboard != null && OverviewIcon.Source is Bitmap bitmap)
            await Clipboard.SetBitmapAsync(bitmap);
    }

    private async void SaveOverviewIcon(object? sender, RoutedEventArgs e)
    {
        if (OverviewIcon.Source is not Bitmap bitmap) return;
        using var buffer = new MemoryStream();
        bitmap.Save(buffer, PngBitmapEncoderOptions.Default);
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = _text.ContextMenu_SaveImage, SuggestedFileName = "title.png", DefaultExtension = "png",
            ShowOverwritePrompt = true, FileTypeChoices = [new FilePickerFileType("PNG") { Patterns = ["*.png"] }]
        });
        if (file?.TryGetLocalPath() is not { } path) return;
        try { await File.WriteAllBytesAsync(path, buffer.ToArray()); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { StatusText.Text = error.Message; }
    }

    private void OverviewLanguageSelected(object? sender, SelectionChangedEventArgs e) =>
        SetOverviewLanguage(OverviewLanguages.SelectedItem as OverviewLanguage);

    private void SetOverviewLanguage(OverviewLanguage? language)
    {
        OverviewTitleName.Text = language?.AppName ?? "—";
        OverviewPublisher.Text = language?.Publisher ?? "—";
        OverviewIcon.Source = null;
        _overviewBitmap?.Dispose();
        _overviewBitmap = null;
        if (TrySetOverviewIcon(language?.Icon) || _overviewContent == null) return;
        foreach (var fallback in _overviewContent.Icons)
        {
            if (!ReferenceEquals(fallback, language?.Icon) && TrySetOverviewIcon(fallback)) break;
        }
    }

    private bool TrySetOverviewIcon(byte[]? bytes)
    {
        _overviewBitmap = DecodeOverviewIcon(bytes);
        OverviewIcon.Source = _overviewBitmap;
        return _overviewBitmap != null;
    }

    private static Bitmap? DecodeOverviewIcon(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 }) return null;
        try
        {
            using var stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    private void ClearOverview()
    {
        _overviewPackage = null;
        OverviewPackageFields.IsVisible = OverviewSecurityFields.IsVisible = true;
        OverviewHomebrewBuild.IsVisible = false;
        OverviewPresentationHeading.Text = _text.Presentation_Title;
        OverviewMissingKeys.Content = null;
        OverviewMissingKeys.IsVisible = false;
        RefreshStatusKeyWarning();
        OverviewMultiPackage.IsVisible = false;
        OverviewPackageChoice.ItemsSource = null;
        SetOverviewContent(null);
        RefreshFilePackageActions();
    }

    private void RefreshFilePackageActions()
    {
        var supported = _preferences.NszActive && _overviewPackage is { } package &&
            !Emignatik.NxFileViewer.Services.Mtp.MtpDirectSource.IsDirect(package.Path);
        StandardNspButton.IsVisible = _openedPath != null && _overviewPackage?.Type == "NSP";
        CheckStandardNspMenu.Header = StandardNspText("StandardNSP prüfen", "Check StandardNSP");
        RebuildStandardNspMenu.Header = StandardNspText("Als StandardNSP neu bauen…", "Rebuild as StandardNSP…");
        FileCompressButton.IsVisible = supported && _overviewPackage?.Type is "NSP" or "XCI";
        FileDecompressButton.IsVisible = supported && _overviewPackage?.Type is "NSZ" or "XCZ";
        FileCompressButton.IsEnabled = FileCompressButton.IsVisible && _batchCancellation == null;
        FileDecompressButton.IsEnabled = FileDecompressButton.IsVisible && _batchCancellation == null;
        RefreshNupTools();
    }
}

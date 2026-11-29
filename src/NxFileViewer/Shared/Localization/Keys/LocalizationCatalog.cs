using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Emignatik.NxFileViewer.Localization.Keys;

internal static class LocalizationCatalog
{
    private static readonly Lazy<ILocalizationKeys[]> Catalog = new(() =>
        typeof(ILocalizationKeys).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.Name.StartsWith("LocalizationKeys_", StringComparison.Ordinal) &&
                typeof(ILocalizationKeys).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null)
            .Select(type => (ILocalizationKeys)Activator.CreateInstance(type)!)
            .OrderBy(keys => keys.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray());

    internal static IReadOnlyList<ILocalizationKeys> All => Catalog.Value;

    internal static ILocalizationKeys Resolve(string language)
    {
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        var exact = All.FirstOrDefault(keys => keys.CultureName.Equals(language, StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact;

        var prefix = language.Split('-')[0] + "-";
        return All.FirstOrDefault(keys => keys.IsFallback && keys.CultureName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            ?? All.First(keys => keys is LocalizationKeys_EN);
    }
}

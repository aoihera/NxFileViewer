using System.Collections.Generic;

namespace NxFileViewer.Avalonia;

internal sealed record FileNameCharacterRule(bool Enabled, string Replacement)
{
    internal const string WindowsOnly = "<>\\|?*\"";
    internal const string PortableInvalidCharacters = WindowsOnly + "/:";
    internal const string DefaultReplacement = "_";

    internal static IReadOnlyDictionary<char, string> CompatibilityReplacements { get; } = new Dictionary<char, string>
    {
        ['®'] = "", ['™'] = "TM", ['©'] = "(C)",
        ['Σ'] = "Sigma", ['Ω'] = "Omega", ['α'] = "alpha",
        ['ä'] = "ae", ['ö'] = "oe", ['ü'] = "ue", ['ß'] = "ss", ['é'] = "e",
        ['Ä'] = "Ae", ['Ö'] = "Oe", ['Ü'] = "Ue", ['ẞ'] = "SS", ['É'] = "E",
        ['–'] = "-", ['—'] = "-", ['…'] = "...", ['’'] = "'",
        ['：'] = " - ", ['（'] = "(", ['）'] = ")", ['！'] = "!", ['＆'] = "&", ['＋'] = "+",
        ['\u3000'] = " ", ['\u00A0'] = " ",
        ['“'] = "'", ['”'] = "'", ['„'] = "'", ['«'] = "'", ['»'] = "'",
        ['ó'] = "o", ['í'] = "i", ['è'] = "e", ['á'] = "a", ['ñ'] = "n",
        ['Ó'] = "O", ['Í'] = "I", ['È'] = "E", ['Á'] = "A", ['Ñ'] = "N"
    };
}

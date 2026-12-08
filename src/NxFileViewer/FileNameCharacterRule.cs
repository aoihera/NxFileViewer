namespace NxFileViewer.Avalonia;

internal sealed record FileNameCharacterRule(bool Enabled, string Replacement)
{
    internal const string WindowsOnly = "<>\\|?*\"";
    internal const string PortableInvalidCharacters = WindowsOnly + "/:";
    internal const string DefaultReplacement = "_";
}

using NxFileViewer.Avalonia;
using Xunit;

namespace Emignatik.NxFileViewer.Test.Views;

public sealed class FileDialogBookmarksTest
{
    [Fact]
    public void ParsesExistingBookmarksWithLabelsAndSkipsMissingOrDuplicatePaths()
    {
        var entries = FileDialogBookmarks.Parse("/data|Daten;/games|Games;/missing|Fehlt;/games|Doppelt", path => path != "/missing");

        Assert.Collection(entries,
            first => Assert.Equal(("/data", "Daten"), first),
            second => Assert.Equal(("/games", "Games"), second));
    }

    [Fact]
    public void UsesFolderNameWhenNoLabelIsConfigured()
    {
        var entry = Assert.Single(FileDialogBookmarks.Parse("/firmware", _ => true));

        Assert.Equal(("/firmware", "firmware"), entry);
    }
}

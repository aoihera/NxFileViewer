using System;
using System.IO;
using Emignatik.NxFileViewer.Services.KeysManagement;
using Emignatik.NxFileViewer.Settings;
using Xunit;

namespace Emignatik.NxFileViewer.Test.Services.KeysManagement;

public sealed class TicketKeyStoreTest : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "TicketKeyStore-" + Guid.NewGuid());
    private const string Id = "00000000000000000000000000000001";
    private const string Key = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    [Fact]
    public void CreatesFileAndDoesNotDuplicateExistingEntry()
    {
        var path = Path.Combine(_root, "title.keys");
        Assert.Equal(TicketKeySaveResult.Added, TicketKeyStore.AddMissing(path, Id, Key));
        var text = File.ReadAllText(path);
        Assert.Equal(TicketKeySaveResult.AlreadyPresent, TicketKeyStore.AddMissing(path, Id, Key.ToUpperInvariant()));
        Assert.Equal(text, File.ReadAllText(path));
    }
    [Fact]
    public void PreservesCommentsExistingContentAndConflictingKey()
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "title.keys");
        var text = "# comment\r\n" + Id + " = " + Key + " # source";
        File.WriteAllText(path, text);
        Assert.Equal(TicketKeySaveResult.Conflict, TicketKeyStore.AddMissing(path, Id, new string('b', 32)));
        Assert.Equal(text, File.ReadAllText(path));
        Assert.Equal(TicketKeySaveResult.Added, TicketKeyStore.AddMissing(path, new string('2', 32), Key));
        Assert.StartsWith(text + "\r\n", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(_root));
    }
    [Fact]
    public void ImportAddsOnlyMissingValidRightsIdsAndCanBeRepeated()
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "title.keys");
        var existingId = new string('a', 32);
        var newId = new string('b', 32);
        var original = $"# existing\r\n{existingId} = {Key}";
        File.WriteAllText(path, original);
        var incoming = $"# incoming\n{existingId.ToUpperInvariant()} = {newId}\n"
            + $"{newId.ToUpperInvariant()} = {Key} # valid\n{newId} = {newId}\n{Id} = invalid\n";

        using var source = new StringReader(incoming);
        Assert.Equal((1, 1), TicketKeyStore.ImportMissing(source, path));
        var expected = original + $"\r\n{newId} = {Key}\r\n";
        Assert.Equal(expected, File.ReadAllText(path));
        var backup = path + ".bak";
        Assert.Equal(original, File.ReadAllText(backup));

        using var retry = new StringReader(incoming);
        Assert.Equal((0, 1), TicketKeyStore.ImportMissing(retry, path));
        Assert.Equal(expected, File.ReadAllText(path));
        Assert.Equal(original, File.ReadAllText(backup));

        using var next = new StringReader($"{Id} = {Key}");
        Assert.Equal((1, 0), TicketKeyStore.ImportMissing(next, path));
        Assert.Equal(expected, File.ReadAllText(backup));
        Assert.Equal(2, Directory.GetFiles(_root).Length);
    }

    [Fact]
    public void DisabledByDefaultAndRejectsMalformedKeyWithoutWriting()
    {
        Assert.False(new AppSettings().SaveTicketKeys);
        Assert.Throws<ArgumentException>(() => TicketKeyStore.AddMissing(Path.Combine(_root, "title.keys"), Id, "invalid"));
        Assert.False(Directory.Exists(_root));
    }
    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}

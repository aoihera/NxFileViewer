using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Emignatik.NxFileViewer.Settings;
using NxFileViewer.Avalonia;
using Xunit;

namespace Emignatik.NxFileViewer.Test.Services.Nsz;

public sealed class NszFallbackTest : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("nx-nsz-fallback-");

    [Theory]
    [InlineData(2, null, NszCompressionEngine.Rust, NszCompressionEngine.Nsz, "process")]
    [InlineData(3, null, NszCompressionEngine.Nsz, NszCompressionEngine.Rust, "missing")]
    [InlineData(2, null, NszCompressionEngine.Rust, NszCompressionEngine.Nsz, "invalid")]
    [InlineData(4, NszCompressionEngine.Rust, NszCompressionEngine.NxPress, NszCompressionEngine.Rust, "process")]
    [InlineData(1, NszCompressionEngine.NxPress, NszCompressionEngine.Nsz, NszCompressionEngine.NxPress, "invalid")]
    public void BackupUsesCleanStagingAndOnlyMovesValidatedOutput(int mode, NszCompressionEngine? backup, NszCompressionEngine primary, NszCompressionEngine secondary, string failure)
    {
        var output = _root.CreateSubdirectory("output").FullName;
        var source = Path.Combine(_root.FullName, "game.nsp");
        File.WriteAllText(source, "source");
        var calls = new List<NszCompressionEngine>();
        var messages = new List<string>();
        MainWindow.RunCompressionAttempts(new ViewerPreferences { CompressionEngine = mode, CompressionBackupEngine = backup }.CompressionEngines(), output, (engine, stage) =>
        {
            Assert.Empty(Directory.GetFiles(stage));
            calls.Add(engine);
            if (calls.Count == 1)
            {
                if (failure == "process") { File.WriteAllText(Path.Combine(stage, "partial"), "incomplete"); throw new IOException("engine failed"); }
                if (failure == "missing") return;
            }
            File.WriteAllText(Path.Combine(stage, "game.nsz"), calls.Count == 1 ? "bad" : "validated");
        }, stage =>
        {
            if (File.ReadAllText(Path.Combine(stage, "game.nsz")) != "validated")
                throw new InvalidDataException("Content differs");
        }, _ => { }, (_, report) => messages.Add(report), TestContext.Current.CancellationToken);

        Assert.Equal(new[] { primary, secondary }, calls);
        Assert.Single(messages);
        Assert.Equal("validated", File.ReadAllText(Path.Combine(output, "game.nsz")));
        Assert.Equal("source", File.ReadAllText(source));
        Assert.Single(_root.GetDirectories());
    }

    [Fact]
    public void CancellationNeverStartsBackupOrMovesAnOutput()
    {
        var output = _root.CreateSubdirectory("output").FullName;
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var calls = 0;
        Assert.ThrowsAny<OperationCanceledException>(() =>
            MainWindow.RunCompressionAttempts([NszCompressionEngine.NxPress, NszCompressionEngine.Rust], output, (_, stage) =>
            {
                calls++;
                File.WriteAllText(Path.Combine(stage, "game.nsz"), "partial");
                cancel.Cancel();
            }, null, _ => { }, (_, _) => Assert.Fail("Cancellation started a backup."), cancel.Token));
        Assert.Equal(1, calls);
        Assert.Empty(Directory.GetFiles(output));
        Assert.Single(_root.GetDirectories());
    }

    [Theory]
    [InlineData(PackageEngine.RustWithKronosBackup, null, PackageEngine.Rust, PackageEngine.Kronos)]
    [InlineData(PackageEngine.Kronos, PackageEngine.NxPress, PackageEngine.Kronos, PackageEngine.NxPress)]
    [InlineData(PackageEngine.NxPress, PackageEngine.Rust, PackageEngine.NxPress, PackageEngine.Rust)]
    public void PackageEnginesPreserveLegacyAndNewBackupOrder(PackageEngine selection, PackageEngine? backup,
        PackageEngine primary, PackageEngine secondary)
    {
        var preferences = new ViewerPreferences { SharedSettings = new AppSettings { PackageEngine = selection }, PackageBackupEngine = backup };
        Assert.Equal(new[] { primary, secondary }, preferences.PackageEngines());
    }

    [Fact]
    public void NoneAllowsOnlyTheSelectedBackupOrDisablesTheEngine()
    {
        var preferences = new ViewerPreferences
        {
            CompressionEngine = 5,
            SharedSettings = new AppSettings { PackageEngine = PackageEngine.None }
        };
        Assert.Empty(preferences.CompressionEngines());
        Assert.Empty(preferences.PackageEngines());

        preferences = preferences with
        {
            CompressionBackupEngine = NszCompressionEngine.NxPress,
            PackageBackupEngine = PackageEngine.NxPress
        };
        Assert.Equal(NszCompressionEngine.NxPress, Assert.Single(preferences.CompressionEngines()));
        Assert.Equal(PackageEngine.NxPress, Assert.Single(preferences.PackageEngines()));
    }

    public void Dispose() => _root.Delete(recursive: true);
}

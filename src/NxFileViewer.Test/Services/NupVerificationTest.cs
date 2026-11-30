using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using Emignatik.NxFileViewer.FileLoading;
using Xunit;
using ZstdSharp;

namespace Emignatik.NxFileViewer.Test.Services;

public sealed class NupVerificationTest
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ChecksExeFsSegmentBoundsEvenWithMatchingHashes(bool compressed, bool truncated)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".nup");
        try
        {
            File.WriteAllBytes(path, CreateNup(compressed, truncated));
            var token = TestContext.Current.CancellationToken;
            if (truncated)
            {
                var error = Assert.Throws<InvalidDataException>(() => NupReader.Verify(path, token, _ => { }));
                Assert.Contains("(main): NSO segment #1", error.Message);
            }
            else
            {
                NupReader.Verify(path, token, _ => { });
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static byte[] CreateNup(bool compressed, bool truncated)
    {
        var module = new byte[0x110];
        "NSO0"u8.CopyTo(module);
        Write32(module, 0x10, 0x100);
        Write32(module, 0x18, truncated ? 17u : 16u);

        using var compressor = new Compressor();
        var payload = compressed ? compressor.Wrap(module).ToArray() : module;

        const int package = 48;
        const int directory = package + 64;
        const int file = directory + 24;
        const int child = file + 80;
        const int pool = child + 4;
        var toc = new byte[pool + 4];
        const int headerSize = 128;
        var blob = (headerSize + toc.Length + 15) & ~15;

        "TOC\u0001"u8.CopyTo(toc);
        Write32(toc, 4, 1);
        Write64(toc, 8, 1);
        Write64(toc, 16, 1);
        Write64(toc, 24, pool);
        Write64(toc, 32, 4);
        Write32(toc, package + 16, uint.MaxValue);
        Write32(toc, directory + 12, 1);
        Write32(toc, file + 4, 4);
        Write64(toc, file + 8, (ulong)module.Length);
        Write64(toc, file + 16, (ulong)blob);
        Write64(toc, file + 24, (ulong)payload.Length);
        SHA256.HashData(module).CopyTo(toc, file + 32);
        toc[file + 64] = compressed ? (byte)1 : (byte)0;
        Write32(toc, child, 1);
        "main"u8.CopyTo(toc.AsSpan(pool));

        var nup = new byte[blob + payload.Length];
        "NUP\u0001"u8.CopyTo(nup);
        Write32(nup, 4, (1u << 16) | headerSize);
        Write64(nup, 8, headerSize);
        Write64(nup, 16, (ulong)toc.Length);
        SHA256.HashData(toc).CopyTo(nup, 24);
        Write64(nup, 56, (ulong)blob);
        Write64(nup, 64, (ulong)nup.Length);
        Write32(nup, 72, 1);
        toc.CopyTo(nup, headerSize);
        payload.CopyTo(nup, blob);
        return nup;
    }

    private static void Write32(byte[] data, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), value);

    private static void Write64(byte[] data, int offset, ulong value) =>
        BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(offset), value);
}

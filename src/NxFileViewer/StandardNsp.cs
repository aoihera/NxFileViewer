using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Emignatik.NxFileViewer.Services.Mtp;
using Emignatik.NxFileViewer.Utils.LibHacExtensions;
using LibHac.Common;
using LibHac.Tools.Es;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;
using LibHac.Tools.Fs;
using LibHac.Tools.FsSystem.NcaUtils;
using ContentType = LibHac.Ncm.ContentType;
using ContentMetaType = LibHac.Ncm.ContentMetaType;

namespace NxFileViewer.Avalonia;

internal static class StandardNsp
{
    private const string CommonCertificateHash = "3C4F20DCA231655E90C75B3E9689E4DD38135401029AB1F2EA32D1C2573F1DFE";
    private const int TicketSize = 0x2c0;
    private const int CommonCertificateSize = 0x700;
    private const ContentMetaType DataPatch = (ContentMetaType)0x84;
    private sealed record Entry(DirectoryEntryEx? Source, string Name, byte[]? Replacement = null)
    {
        internal long Size => Replacement?.Length ?? Source!.Size;
    }

    internal sealed record Result(IReadOnlyList<string> Differences, string? OutputHash);

    internal static async Task<Result> Run(string input, string keysPath, string? output, CancellationToken token, IProgress<string>? progress = null,
        Func<bool, Task<string?>>? selectReference = null)
    {
        if (output != null && File.Exists(output)) throw new IOException("The output file already exists.");
        using var storage = MtpDirectSource.OpenStorage(input);
        using var partition = storage.LoadPartition();
        var files = partition.EnumerateEntries().ToDictionary(entry => entry.Name, StringComparer.OrdinalIgnoreCase);
        if (files.Values.Any(entry => entry.Name.EndsWith(".ncz", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("StandardNSP requires an uncompressed NSP.");

        var metadata = partition.FindCnmtEntries().RequireSingle("Expected exactly one CNMT NCA.");
        var keys = PackageFile.LoadKeys(keysPath);
        var rightsIds = new Dictionary<string, byte>(StringComparer.Ordinal);
        var metaName = metadata.Name.ToLowerInvariant();
        var metaId = metaName[..^9];
        if (metaId.Length != 32 || !metaId.All(Uri.IsHexDigit))
            throw new InvalidDataException("Invalid CNMT NCA filename.");
        await CheckNca(metadata, metaId, prefix: true, NcaContentType.Meta);

        var cnmt = partition.LoadCnmts(metadata, keys).RequireSingle("Expected exactly one CNMT record.");
        var entries = new List<Entry>();
        var indexedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { metadata.Name };
        foreach (var content in cnmt.ContentEntries)
        {
            var name = Convert.ToHexStringLower(content.NcaId) + ".nca";
            if (!indexedNames.Add(name))
                throw new InvalidDataException($"Duplicate CNMT entry: {name}");
            if (content.Type == ContentType.DeltaFragment && !files.ContainsKey(name)) continue;
            if (!files.TryGetValue(name, out var entry) || entry.Size != content.Size)
                throw new InvalidDataException($"Missing NCA or incorrect CNMT size: {name}");
            var expectedType = content.Type switch
            {
                ContentType.Program => NcaContentType.Program,
                ContentType.Control => NcaContentType.Control,
                ContentType.HtmlDocument => NcaContentType.Manual,
                ContentType.LegalInformation => NcaContentType.Manual,
                ContentType.Data => NcaContentType.PublicData,
                ContentType.DeltaFragment => NcaContentType.Data,
                _ => throw new InvalidDataException($"Unsupported CNMT content type: {content.Type}")
            };
            await CheckNca(entry, Convert.ToHexString(content.Hash), prefix: false, expectedType,
                includeRights: content.Type != ContentType.DeltaFragment);
            if (content.Type != ContentType.DeltaFragment) entries.Add(new Entry(entry, name));
        }

        entries.Add(new Entry(metadata, metaName));
        if (rightsIds.Count > 1) throw new InvalidDataException("Multiple NCA rights IDs are unsupported.");
        var differences = new List<string>();
        if (rightsIds.Count == 1)
        {
            var (rightsId, keyGeneration) = rightsIds.Single();
            var ticketName = rightsId + ".tik";
            var certName = rightsId + ".cert";
            if (!files.TryGetValue(ticketName, out var ticket))
                throw new InvalidDataException("The ticket required by the NCAs is missing.");

            var original = ReadTicket(partition, ticket);
            var rightsBytes = Convert.FromHexString(rightsId);
            if (BinaryPrimitives.ReadUInt32LittleEndian(original) != 0x10004 || original[0x280] != 2 ||
                original[0x281] > 1 || !original.AsSpan(0x2a0, 16).SequenceEqual(rightsBytes))
                throw new InvalidDataException("Unsupported ticket format or mismatched rights ID.");

            var personalized = original[0x281] == 1;
            var signedUpdate = cnmt.Type is ContentMetaType.Patch or DataPatch;
            if (personalized && signedUpdate)
                throw new InvalidDataException("This update requires a signed common ticket.");

            var cryptoType = keyGeneration < 3 ? (byte)0 : rightsBytes[^1];
            var normalized = NormalizeTicket(original, cryptoType);
            if (personalized)
            {
                using var ticketStream = new MemoryStream(original, writable: false);
                byte[]? titleKey;
                try
                {
                    titleKey = new Ticket(ticketStream).GetTitleKey(keys);
                }
                catch (CryptographicException)
                {
                    throw new InvalidDataException("The personalized ticket needs the eTicket RSA keypair from the source console.");
                }
                if (titleKey is not { Length: 16 })
                    throw new InvalidDataException("The personalized ticket needs the eTicket RSA keypair from the source console.");
                try
                {
                    titleKey.CopyTo(normalized, 0x180);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(titleKey);
                }
                differences.Add($"Personalized ticket: {ticketName}");
            }
            else if (!signedUpdate && !original.AsSpan().SequenceEqual(normalized))
            {
                differences.Add($"Ticket: {ticketName}");
            }

            files.TryGetValue(certName, out var cert);
            var certificate = cert == null ? null : ReadCommonCertificate(partition, cert);
            var needsSignedTicket = signedUpdate && original.AsSpan(4, 0x100).IndexOfAnyExcept((byte)0xff) < 0;
            if (needsSignedTicket) differences.Add($"Signed reference ticket needed: {ticketName}");
            string? reference = null;
            if (output != null && (certificate == null || needsSignedTicket))
            {
                reference = selectReference == null ? null : await selectReference(needsSignedTicket);
                token.ThrowIfCancellationRequested();
                if (reference == null)
                    throw new InvalidDataException(needsSignedTicket
                        ? "Select an NSP with the original signed ticket for this update."
                        : "Select a StandardNSP or .cert file containing the common certificate.");
            }

            byte[]? replacement = null;
            if (certificate == null)
            {
                differences.Add($"Common certificate needed: {certName}");
                if (reference != null) replacement = certificate = LoadCommonCertificate(reference);
            }

            if (signedUpdate)
            {
                // The reference exporter preserves the genuine signature of common update tickets.
                if (original.Length != TicketSize || !original.AsSpan(0x104).SequenceEqual(normalized.AsSpan(0x104)))
                    throw new InvalidDataException("The update ticket must have canonical common fields.");
                if (certificate == null)
                    throw new InvalidDataException("The common certificate is needed to verify the update ticket signature.");
                if (reference != null && needsSignedTicket)
                {
                    var signed = ReadSignedReferenceTicket(reference, ticketName, original, certificate);
                    entries.Add(new Entry(ticket, ticketName, signed));
                }
                else
                {
                    if (!needsSignedTicket && !VerifyUpdateTicket(original, certificate))
                        throw new InvalidDataException("The update ticket must have a valid common signature.");
                    entries.Add(new Entry(ticket, ticketName));
                }
            }
            else
            {
                entries.Add(new Entry(ticket, ticketName, normalized));
            }

            // In check mode only the canonical certificate length is needed to compare the PFS0 layout.
            entries.Add(new Entry(cert, certName, replacement ?? (certificate == null ? new byte[CommonCertificateSize] : null)));
        }

        var included = entries.Select(entry => entry.Source?.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var name in files.Keys.Where(name => !included.Contains(name)))
            differences.Add($"Extra entry: {name}");

        var header = BuildHeader(entries);
        using var inputStream = storage.AsStream();
        var originalHeader = new byte[header.Length];
        var sameHeader = await inputStream.ReadAtLeastAsync(originalHeader, header.Length, false, token) == header.Length
            && originalHeader.AsSpan().SequenceEqual(header);
        if (!sameHeader || header.Length + entries.Sum(entry => entry.Size) != inputStream.Length)
            differences.Add("PFS0 layout, entry order, or padding");

        var outputHash = output == null ? null : await WriteOutput(output, header, partition, entries, token, progress);
        return new Result(differences, outputHash);

        async Task CheckNca(DirectoryEntryEx entry, string expectedHash, bool prefix, NcaContentType expectedType,
            bool includeRights = true)
        {
            progress?.Report(entry.Name);
            using var file = partition.LoadFile(entry);
            using var stream = file.AsStream();
            using var ncaStorage = stream.AsStorage();
            var nca = new Nca(keys, ncaStorage);
            if (nca.VerifyHeaderSignature() != Validity.Valid || nca.Header.ContentType != expectedType)
                throw new InvalidDataException($"Invalid NCA header signature or unexpected content type: {entry.Name}");
            var rightsId = Convert.ToHexStringLower(nca.Header.RightsId);
            if (includeRights && rightsId.Any(ch => ch != '0'))
            {
                if (rightsIds.TryGetValue(rightsId, out var generation) && generation != nca.Header.KeyGeneration)
                    throw new InvalidDataException($"Inconsistent key generations for NCA rights ID: {entry.Name}");
                rightsIds[rightsId] = nca.Header.KeyGeneration;
            }
            stream.Position = 0;
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
            if (prefix ? !hash.StartsWith(expectedHash, StringComparison.OrdinalIgnoreCase) :
                !hash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"NCA SHA-256 mismatch: {entry.Name}");
            if (!prefix && !hash.StartsWith(entry.Name[..32], StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"NCA ID does not match CNMT SHA-256: {entry.Name}");
        }

    }

    private static byte[] ReadTicket(IFileSystem partition, DirectoryEntryEx entry)
    {
        if (entry.Size < TicketSize || entry.Size > 64 * 1024) throw new InvalidDataException($"Unexpected size: {entry.Name}");
        using var file = partition.LoadFile(entry);
        using var stream = file.AsStream();
        var value = new byte[checked((int)entry.Size)];
        stream.ReadExactly(value);
        return value;
    }

    private static byte[] ReadSignedReferenceTicket(string reference, string ticketName, byte[] original, byte[] certificate)
    {
        using var storage = MtpDirectSource.OpenStorage(reference);
        using var partition = storage.LoadPartition();
        var entry = partition.EnumerateEntries()
            .Where(entry => entry.Name.Equals(ticketName, StringComparison.OrdinalIgnoreCase))
            .RequireSingle("The reference NSP must contain exactly one matching update ticket.");
        var signed = ReadTicket(partition, entry);
        if (!signed.AsSpan(0, 4).SequenceEqual(original.AsSpan(0, 4)) ||
            !CryptographicOperations.FixedTimeEquals(signed.AsSpan(0x104), original.AsSpan(0x104)) ||
            !VerifyUpdateTicket(signed, certificate))
            throw new InvalidDataException("The reference ticket does not match the update or its signature is invalid.");
        return signed;
    }


    private static T RequireSingle<T>(this IEnumerable<T> items, string error)
    {
        using var enumerator = items.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidDataException(error);
        var item = enumerator.Current;
        if (enumerator.MoveNext()) throw new InvalidDataException(error);
        return item;
    }

    private static byte[] LoadCommonCertificate(string reference)
    {
        if (System.IO.Path.GetExtension(reference).Equals(".cert", StringComparison.OrdinalIgnoreCase))
        {
            using var stream = File.OpenRead(reference);
            if (stream.Length == CommonCertificateSize)
            {
                var data = new byte[CommonCertificateSize];
                stream.ReadExactly(data);
                if (IsCommonCertificate(data)) return data;
            }
        }
        else
        {
            using var storage = MtpDirectSource.OpenStorage(reference);
            using var partition = storage.LoadPartition();
            foreach (var entry in partition.EnumerateEntries())
            {
                if (!entry.Name.EndsWith(".cert", StringComparison.OrdinalIgnoreCase)) continue;
                if (ReadCommonCertificate(partition, entry) is { } certificate) return certificate;
            }
        }

        throw new InvalidDataException("The selected reference does not contain the required common certificate.");
    }

    private static byte[]? ReadCommonCertificate(IFileSystem partition, DirectoryEntryEx entry)
    {
        if (entry.Size != CommonCertificateSize) return null;
        using var file = partition.LoadFile(entry);
        using var stream = file.AsStream();
        var data = new byte[CommonCertificateSize];
        stream.ReadExactly(data);
        return IsCommonCertificate(data) ? data : null;
    }

    private static bool IsCommonCertificate(byte[] certificate) =>
        Convert.ToHexString(SHA256.HashData(certificate)).Equals(CommonCertificateHash, StringComparison.Ordinal);

    private static bool VerifyUpdateTicket(byte[] ticket, byte[] certificate)
    {
        // RSA-2048 public key from the XS certificate in the validated common chain.
        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = certificate.AsSpan(1480, 256).ToArray(),
            Exponent = certificate.AsSpan(1736, 4).TrimStart((byte)0).ToArray()
        });
        return rsa.VerifyData(ticket.AsSpan(0x140), ticket.AsSpan(4, 0x100),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    private static byte[] NormalizeTicket(byte[] original, byte cryptoType)
    {
        // The encrypted titlekey occupies the first 16 bytes of the key block.
        var ticket = original[..TicketSize];
        ticket.AsSpan(4, 0x100).Fill(0xff);
        ticket.AsSpan(0x104, 0x3c).Clear();
        ticket.AsSpan(0x140, 0x40).Clear();
        "Root-CA00000003-XS00000020"u8.CopyTo(ticket.AsSpan(0x140));
        ticket.AsSpan(0x190, 0xf0).Clear();
        ticket[0x281] = 0;
        ticket[0x284] = 0;
        ticket[0x285] = cryptoType;
        ticket.AsSpan(0x286, 10).Clear();
        ticket.AsSpan(0x290, 16).Clear();
        ticket.AsSpan(0x2b0, 16).Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(ticket.AsSpan(0x2b8), TicketSize);
        return ticket;
    }

    private static byte[] BuildHeader(List<Entry> entries)
    {
        var nameTableOffset = checked(16 + entries.Count * 24);
        var end = checked(nameTableOffset + entries.Sum(entry => Encoding.UTF8.GetByteCount(entry.Name) + 1));
        // The reference writer adds a full padding block when the unpadded size is already aligned.
        var header = new byte[checked((end / 32 + 1) * 32)];
        using var writer = new BinaryWriter(new MemoryStream(header));
        writer.Write("PFS0"u8);
        writer.Write(entries.Count);
        writer.Write(header.Length - nameTableOffset);
        writer.Write(0);
        long fileOffset = 0;
        var nameOffset = 0;
        foreach (var entry in entries)
        {
            writer.Write(fileOffset);
            writer.Write(entry.Size);
            writer.Write(nameOffset);
            writer.Write(0);
            fileOffset = checked(fileOffset + entry.Size);
            nameOffset += Encoding.UTF8.GetBytes(entry.Name, header.AsSpan(nameTableOffset + nameOffset)) + 1;
        }
        return header;
    }

    private static async Task<string> WriteOutput(string output, byte[] header, IFileSystem partition,
        List<Entry> entries, CancellationToken token, IProgress<string>? progress)
    {
        var temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var created = false;
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var destination = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                created = true;
                await destination.WriteAsync(header, token);
                hash.AppendData(header);
                var buffer = new byte[1024 * 1024];
                foreach (var entry in entries)
                {
                    progress?.Report(entry.Name);
                    if (entry.Replacement is { } replacement)
                    {
                        await destination.WriteAsync(replacement, token);
                        hash.AppendData(replacement);
                        continue;
                    }
                    using var file = partition.LoadFile(entry.Source!);
                    using var stream = file.AsStream();
                    int count;
                    while ((count = await stream.ReadAsync(buffer.AsMemory(), token)) != 0)
                    {
                        await destination.WriteAsync(buffer.AsMemory(0, count), token);
                        hash.AppendData(buffer.AsSpan(0, count));
                    }
                }
            }
            token.ThrowIfCancellationRequested();
            File.Move(temporary, output);
            created = false;
            return Convert.ToHexStringLower(hash.GetHashAndReset());
        }
        finally
        {
            if (created) File.Delete(temporary);
        }
    }
}

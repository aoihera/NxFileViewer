# StandardNSP verification and rebuilding

NxFileViewer Fork 4.2.1-beta1 adds **StandardNSP** to the file toolbar for uncompressed NSPs. Use it to check a dump for preservation, rebuild a compatible dump into a reproducible layout, or compare a rebuilt package with a known reference. The feature implements the workflows discussed in [Issue #55](https://github.com/sandmaennchen5/fork_NxFileViewer/issues/55).

## What StandardNSP standardizes

An NSP is a PFS0 container. Its NCAs hold title contents, and the CNMT inside the metadata NCA lists expected content IDs, types, sizes and hashes. A rights-protected title also uses a ticket and a certificate chain. Even with identical NCAs, changing the entry order or header padding changes the SHA-256 of the entire NSP.

The rebuild writes the retained content NCAs in CNMT order, followed by the metadata NCA and, when required, the ticket and Common certificate chain. It uses the expected 32-byte PFS0 header alignment, with an additional block when the unpadded header is already aligned. Delta fragments and loose files such as export-generated XML or images are omitted from the rebuilt container. The retained NCAs are copied byte for byte. Keep the original file if you want to preserve entries outside the StandardNSP layout.

## Requirements

- Open an uncompressed NSP containing one CNMT NCA with one CNMT record. For NSZ, first decompress it to NSP.
- Configure local prod.keys with the keys required to read the package. A personalized ticket additionally needs the eTicket RSA keypair from the source console.
- For rebuilding, choose a new filename and allow enough free space for a separate copy of the package.
- Have a Common certificate or a suitable reference NSP available if the source has a different certificate chain. For an update whose original ticket signature was blanked, use a reference NSP for the same update containing the matching signed ticket.

See [key setup and discovery](User-guide.md#keys-and-title-sources) and [compression and decompression](NSZ-plugin.md).

## Check an NSP

1. Open the NSP in **File check**.
2. Select **StandardNSP → Check StandardNSP**.
3. Review the result in the status bar and the individual findings in **Log**.

The check verifies NCA header signatures, content types and sizes, the full CNMT SHA-256 values for referenced NCAs, and the metadata NCA hash prefix against its filename. It checks the ticket and certificate required by the NCAs and compares the PFS0 header, entry order and padding with the layout the rebuild would produce. A missing delta fragment is allowed. An included delta fragment is validated before it is omitted from the output.

| Result | Meaning |
| --- | --- |
| StandardNSP compliant | The inspected contents and container match the supported profile. |
| Differences can be normalized | The log lists differences such as entry order, padding, extra entries, a personalized ticket or a reference file required for rebuilding. |
| Check incomplete | Required keys are missing. Check your configured key files and retry. |
| Check failed | The log identifies the blocking condition, such as a missing NCA, a hash or signature mismatch, an unsupported format, or a certificate needed to verify an update ticket. |

The check action creates no output and opens no reference picker.

## Rebuild and compare

1. Select **StandardNSP → Rebuild as StandardNSP**.
2. Choose an unused output filename. NxFileViewer also allows rebuilding an NSP that already passes the check.
3. If prompted, select the requested certificate or reference NSP. The required reference depends on the ticket and certificate found in the source.
4. Compare the reported SHA-256 with the SHA-256 of the reference NSP for the same title and version. Matching values establish byte identity for that pair of files.

On Windows, PowerShell can calculate the reference value.

```powershell
Get-FileHash -LiteralPath '.\reference.nsp' -Algorithm SHA256
```

NxFileViewer writes to a temporary file before placing the finished NSP at the selected destination. The source file is kept, and an existing destination is protected from overwriting.

### Personalized tickets and Common certificates

For supported base and DLC dumps, NxFileViewer uses the local eTicket RSA keypair to recover the encrypted title key from the personalized ticket. It writes the Common Ticket layout and clears console-specific ticket fields. If the required Common certificate chain is absent or differs, select a known StandardNSP or a Common .cert file. NxFileViewer checks the certificate chain against the expected SHA-256 before using it.

### DBI updates with a blanked ticket signature

Some DBI dumps put the ticket and certificate first and use a shorter PFS0 header. The tested DBI update also contained an all-FF signature field. Select the original signed update NSP when the rebuild asks for a reference. NxFileViewer verifies that the reference ticket has the same signature type and ticket body and that its original signature is valid against the Common certificate. An already valid signed update ticket is copied as-is.

A personalized update ticket or an invalid signature other than the supported blanked-signature case stops the rebuild. A matching signed reference is required for restoring a blanked signature.

## Reference comparisons

The following comparisons were made with base, update and DLC dumps of Dragon Ball: Sparking! Zero. The nxdumptool reference used nxdt_rw_poc v2.0.0, build rewrite-5ca8cd5-dirty, with console-specific ticket data removed, title-key encryption retained, and NACP patches and authoring data disabled.

| Source | Verified result |
| --- | --- |
| nxdumptool | The Common-Ticket reference set rebuilt to identical SHA-256 values. The personalized base and DLC rebuilt to the corresponding Common-Ticket references. |
| Sphaira | Base, update and DLC passed StandardNSP verification and rebuilt to the nxdumptool hashes. |
| DBI | Base and DLC reached the nxdumptool hashes after layout normalization. The update matched after supplying the signed nxdumptool reference. |

## Scope and troubleshooting

- **Missing or damaged NCA.** A rebuild needs intact content. Use a fresh dump or another intact source when a required NCA is missing or a hash or header signature fails.
- **Reference rejected.** For a certificate prompt, use a file containing the expected Common certificate. For an update-ticket prompt, use the signed NSP for the same update. A certificate file alone cannot supply a ticket signature.
- **Different SHA-256 after rebuilding.** Confirm that both packages represent the same title, version and content variant. Check the dump options and see whether the reference itself passes the StandardNSP check.
- **Other formats and variants.** XCI gamecard images and compressed NSZ inputs are outside this NSP rebuild workflow. The current implementation expects at most one NCA Rights ID. Newer NCA/BKTR and CNMT variants have yet to be individually verified against dedicated reference dumps. Support for console-side volatile ticket handling and interpretation of ZBIC-compressed NSO segments is outside the tested NSP workflow.

# Development and publishing

[Documentation index](README.md) · [Project overview](../README.md)

## Build

Use Windows and the .NET 10 SDK; Visual Studio 2026 or later is optional.
Run SDK commands from `src` so `src/global.json` selects the SDK.
`src/Directory.Build.props` supplies shared build settings.

From the repository root:

```powershell
cd src
dotnet restore NxFileViewer.sln
dotnet build NxFileViewer.sln -c Release --no-restore
```

## Add an application language

Copy an existing `LocalizationKeys_XX.cs` file in
`src/NxFileViewer/Shared/Localization/Keys`. Give the new public class a unique
`LocalizationKeys_XX` name and set `CultureName` to its culture code, such as
`it-IT`. Set `DisplayName` to the native language name and translate the
`ILocalizationKeys` properties. Use `IsFallback = true` for the default
translation for that language when the system uses another regional variant.
After rebuilding, the language appears automatically in the Viewer settings.

## Tests

The test projects provide xUnit executable runners. From `src`, build to a shared
output directory and then run both executables:

```powershell
$testOutput = [IO.Path]::GetFullPath((Join-Path $PWD '../work/tests/'))
dotnet build NxFileViewer.sln -c Release "-p:OutDir=$testOutput"
& (Join-Path $testOutput 'NxFileViewer.Test.exe') -noLogo -noColor
& (Join-Path $testOutput 'LibHac.NSZ.Test.exe') -noLogo -noColor
```

Automated tests live under `src/*.Test`. The ignored `/test/` directory contains
personal test data.

Download-badge tests run without network access from the repository root:

```powershell
python -B -m unittest discover -s .github/scripts -p test_update_download_badge.py
```

## Full release packages

Use the explicit release mode from the **repository root**:

```powershell
.\Publish.ps1 -ReleasePackages
```

It builds Viewer and LogViewer ZIPs for Windows, Linux and macOS, in standard and self-contained variants. It also produces firmware references, the update descriptor and optional Explorer packages. Use -LogViewerOnly to select the LogViewer or -SkipLogViewer to omit it. See [Explorer integration](Explorer-integration.md#publishing) for signing options.

Windows Viewer ZIPs include NxFileViewerFork.exe, nxfileviewer-viewer.json, nxfileviewer-package.json and LICENSE.txt.

The Build workflow provides separate artifacts retained for seven days. Release
ZIPs belong in GitHub Releases for permanent downloads and application updates.
See [update packages and release automation](Application-updates.md).

In the Windows Publish GUI, open **GitHub workflows** to configure the
packaging runner for each platform and for Build, Release and Prerelease
independently. Enter a GitHub-hosted runner label such as `macos-latest`, or
comma-separated self-hosted labels such as `self-hosted, macOS, X64, self-macos`.
GitHub queues the job until a runner matching all of its labels is available.
Self-hosted macOS runners need PowerShell 7 (`pwsh`) on the runner service's
PATH. The editor saves runner selections to the local workflow YAML files.

## Individual executables

Select any of these switches to build only the requested EXEs:

| Program | x64 | x86 | ARM64 |
| --- | --- | --- | --- |
| Viewer | `-ViewerX64` | `-ViewerX86` | `-ViewerArm64` |
| LogViewer | `-LogViewerX64` | `-LogViewerX86` | `-LogViewerArm64` |
| Legacy transition updater | `-TransitionX64` | `-TransitionX86` | Not built |

Append `WithRuntime` to any selector for a self-contained variant. Selectors can
be combined:

```powershell
.\Publish.ps1 -ViewerX64
.\Publish.ps1 -ViewerX64 -LogViewerX86WithRuntime
.\Publish.ps1 -TransitionX64WithRuntime -OutputDirectory Publish-Test
```

These modes write EXEs into versioned output subfolders. They create no ZIPs,
release descriptors, firmware archives or Explorer packages. Without `WithRuntime`,
the target machine needs .NET 10 Desktop Runtime for the selected architecture.

## Development versions and local test copies

The Viewer project defines the visible name and storage names in
`ViewerDisplayName`, `ViewerDataFolderName`, `ViewerMacDataFolderName` and
`ViewerLogPrefix`. For a future NXForge release, set those to `NXForge`,
`NXForge-Data`, `NXForge-Data` and `NXForge` respectively. Existing data
folders remain discoverable on all three platforms. Users can move them with
the data-folder settings. If both names exist, startup offers a choice. The
LogViewer reads the product name from new and old session headers.

To restart numbering at 1.0.0, set the Viewer project `Version` to `1.0.0`
and `ViewerReleaseSeries` to `nxforge`, then tag the release `nxforge-v1.0.0`.
The tag distinguishes the two release series in the same GitHub repository,
while the app and packages use version 1.0.0. Ship an NxFileViewer Fork release
with the updated updater before publishing the first NXForge release. That
updater can offer the transition from a higher legacy version. Installations
with an earlier updater need the intermediate release or a manual install.

The executable name, update manifests and application ID, macOS bundle ID,
Windows registration IDs and Docker volume path are compatibility identifiers
separate from these properties. Keep those stable for a display-name release.

Publish commands read the version from the Viewer project or an explicit -Version. The Explorer extension has an independent version. Configure a local executable-copy target in the publish profile for testing.

## Publish menu, saved configuration and CI

`./Publish.ps1` is the common entry point. On first run without
`publish.ps1.conf`, it builds into `Publish` using the **Default** profile and
the terminal. Default selects the Viewer, ZIP for both .NET variants in every
target row, the Explorer ZIP and the firmware-hash ZIP. Native targets that
cannot run on this host are skipped with a warning. Use `--gui` on Windows to
open the menu on first run. Subsequent runs with a saved configuration open the
menu automatically on Windows. The language selector at the lower right switches
between English (default) and German and saves the choice in `publish.ps1.conf`.
The settings file is JSON and is ignored by Git.

```powershell
./Publish.ps1                       # Terminal on first run; GUI on Windows with a saved configuration
./Publish.ps1 --gui                 # Open GUI explicitly, even without a configuration
./Publish.ps1 -NoGui                # Run saved/default settings immediately, without GUI
./Publish.ps1 -Avalonia             # Both Avalonia applications, configured variants
./Publish.ps1 -All                  # Reset this run to the default complete application set
./Publish.ps1 -ConfigFile my.conf    # Alternative JSON configuration
./Publish.ps1 -GitHub               # Full unattended CI artifact build; ignore .conf
./Publish.ps1 -ViewerX64            # Viewer x64 EXE-only selector
./Publish.ps1 --ViewerX64           # Same selector, double-dash spelling
./Publish.ps1 -AvaloniaViewer -AvaloniaRuntimeIdentifiers linux-x64 -WithDotNet
```

The menu configures applications, OS/architectures, with/without .NET, ZIP or
executable-only output, firmware references and a specific executable-copy variant.
Select optional Explorer, transition and update-descriptor packages in the Extras section.
**Profil speichern** saves the current named profile without building; **Bauen** builds the current selection;
**Abbrechen** closes without saving or building. After the window appears, a visible
10-second countdown automatically starts a build with the loaded configuration or
defaults if there is no input. A keyboard action, click, wheel action or change to an
input stops the autostart for that window; use **Bauen** to start manually afterward.
Closing the window cancels the timer. The GUI requires Windows; use `-NoGui` for
headless configured builds. Explicit application selectors and `-GitHub` do not open
the menu. Command
line options override saved configuration for that run; individual legacy selectors
and release/CI modes retain their own selection rules.

GitHub Build runs Publish.ps1 -GitHub and publishes Avalonia Viewer and LogViewer artifacts, firmware hashes, update metadata and legacy transition packages. The separate Release workflow builds Avalonia packages for tags and can generate migration aliases for existing WPF installations.

## Publish locally on Linux and macOS

Install PowerShell 7 (`pwsh`) and the .NET 10 SDK. Open a terminal in the
repository root, enter `pwsh`, then run the commands for your platform below.
These commands use the headless publisher and write to `Publish/` by default.
Use `-OutputDirectory <path>` to change the output directory.

### Linux

```powershell
# ZIP with the Linux executable
./Publish.ps1 -NoGui -AvaloniaViewer -AvaloniaRuntimeIdentifiers linux-x64 -WithDotNet

# AppImage and its ZIP, built on Linux with appimagetool on PATH
./Publish.ps1 -NoGui -AvaloniaViewer -AvaloniaRuntimeIdentifiers linux-x64 -WithDotNet -AppImage
```

Use `linux-arm64` for ARM64. AppImage packaging requires `appimagetool` on the
Linux build host. The repository's CI installs it with
[`Install-AppImageTool.sh`](../.github/scripts/Install-AppImageTool.sh).

### Build AppImage and DMG from Windows over SSH

In `.Publish.ps1 -Gui`, enter an SSH alias or `user@hostname` under **Linux per
SSH (AppImage)** or **macOS per SSH (.app / DMG)**. Select the corresponding AppImage, .app or
DMG row and its output mode. **Bauen** uploads a snapshot of the local checkout,
including local source edits, and copies the resulting artifacts into the
configured Windows output folder. Windows targets build locally.

For SSH key or agent authentication, leave the password fields empty. Verify and
accept the host key with OpenSSH before the first build. Configure custom ports
and identity files in `%USERPROFILE%\.ssh\config`.

For password authentication, install PuTTY with `plink` and `pscp` on PATH.
Use a hostname or saved PuTTY session and verify and accept the host key in
PuTTY first. Enter the password in the masked field. **Profil speichern** stores
it encrypted in `publish.ps1.conf`, bound to the Windows account. Clear the
field and save to remove the password. During the SSH build, PuTTY reads the
password from a temporary file restricted to the current account. The file is
removed when the build ends.

Enable **Fehlende SSH-Build-Tools installieren** to provision PowerShell 7,
the SDK from `src/global.json`, and `appimagetool` for Linux AppImage builds.
The worker downloads the tools into the SSH user's home directory without
administrator rights. The worker needs internet access and basic tools
such as curl, tar and bash. OS libraries required by PowerShell or .NET
must be available on the worker.

For a local build, enable **Fehlende lokale Build-Tools installieren** in the
Windows menu or add `-InstallMissingTools` to the publish command. In CLI
profile mode the switch also enables setup for selected SSH workers. A local
Windows build installs a missing compatible .NET SDK for the current user.
On Linux or macOS you can bootstrap even when PowerShell is absent:

```sh
sh tools/Install-PublishWorkerTools.sh --local
# On Linux, also install appimagetool for AppImage builds.
sh tools/Install-PublishWorkerTools.sh --local --appimage
export PATH="$HOME/.local/bin:$HOME/.dotnet:$PATH"
```

For a manually configured worker, install PowerShell 7, the repository's
.NET SDK, and `appimagetool` on Linux. Set an optional SSH work folder for each
worker, using an absolute path or a path such as `~/publish-builds`. The default
is `/tmp`. Each build creates and removes its own subdirectory. Use hosts you
trust with your source code.

Under **Testkopien**, enable Windows, Linux or macOS individually and enter an
optional test folder, such as `~/nxfileviewer-test`. A saved path alone does
not enable copying. The menu shows when the chosen variant is missing from
the build matrix. Choose a test architecture or leave it on **Automatisch** to use the worker architecture. The worker checks the selected architecture during the build
and skips the test copy if no matching package is available. The
Linux worker can copy a **BIN** or **AppImage**. For macOS, choose **BIN**,
**.app**, or **DMG**. For a packaged test copy, also select that format in the
build matrix. Choose **Mit .NET**, **Ohne .NET**, or **Automatisch** for each
worker's test copy. Automatic mode prefers the self-contained variant when
both variants were selected. In an interactive terminal, a locked test copy can be retried after closing the application or skipped. The regular package
artifacts are still downloaded to Windows.

### Docker test image over SSH

In the expandable **Docker** section, enable **Docker-Testimage**, choose Ubuntu or Alpine and
set a tag such as `local`. Publish sends the current checkout to the Docker
host and builds `nxfileviewer-test:local` there. This can run without any
desktop build target. Docker must be installed and accessible to the SSH user.

Leave the Docker host empty to reuse the Linux worker address. **Automatisch**
uses its SSH settings for that host, or OpenSSH for a separate host. You can
also select **Schluessel / Agent** or **Passwort** explicitly. Password mode
uses PuTTY and saves its password encrypted for the Windows account.
Enter a verified `SHA256:` fingerprint to pin the host in either mode.
Without a fingerprint, the SSH client requires a previously trusted host key.
For an OpenSSH proxy or jump host, use its regular `known_hosts` instead.
The image stays on the Docker host and is visible in Dockhand when it manages
that Docker environment. A test stack can reference `nxfileviewer-test:local`;
the remote build updates this test image tag. Enable **Add GHCR :local tag on
the Docker host only** to show the same image as
`ghcr.io/sandmaennchen5/fork_nxfileviewer:local` on that host. This adds a
local tag, with no registry login or upload.

### macOS

```powershell
# DMG containing the app bundle, built on macOS
./Publish.ps1 -NoGui -AvaloniaViewer -AvaloniaRuntimeIdentifiers osx-arm64 -WithDotNet -Dmg

# ZIP containing the app bundle, built on macOS
./tools/Publish-Applications.ps1 -Framework Avalonia -Applications Viewer -RuntimeIdentifiers osx-arm64 -RuntimeVariants $true -NativePackage App -ExecutableOnly -SkipFirmwareHashes -NoCopy
```

Use `osx-x64` for Intel Macs. The native packager uses macOS tools including
`hdiutil` for the DMG, `ditto` for the app ZIP and `iconutil` for the app icon.
The `-Dmg` command creates a direct DMG alongside the regular executable ZIP
and the legacy DMG ZIP. Distribute the direct `.dmg` for installing the app bundle.

Use `-WithoutDotNet` with `Publish.ps1` to build a package that uses the
installed runtime. Use `-AvaloniaLogViewer` for the LogViewer or
`-Applications LogViewer` with the app ZIP command. For installing the resulting
packages, see the [installation guide](Installation.md).

## Named selection profiles

`publish.ps1.conf` can contain multiple named profiles. The GUI profile selector
immediately loads an existing profile when switched, including keyboard selection.
Enter a new name and choose **Profil speichern** to save the current selection
separately. The independent **Startprofil (ohne -Profile)** selector saves which
profile to use on future runs without `-Profile`. Saving or loading another profile
does not change that start profile. An explicit `-Profile` takes precedence for
that run. Changing either selector counts as input and stops the ten-second autostart.

A new configuration starts with **Default** as its only built-in profile. Existing profiles with WPF selections are converted to their Avalonia counterparts when loaded. A flat schema-1 configuration loads as **Standard** and is saved in the schema-2 profile format when edited.

## Executable-only output, test copies and size reports

Configure these profile fields through the GUI or JSON:

- `CreateZipArchives`: `false` writes only the executable in each variant folder.
- `CopyExecutables` / `CopyDirectory`: enable optional copies to the test folder.
- `CopyRuntimeIdentifier` / `CopyWithDotNet`: choose one built variant to copy.
- `Applications`, `RuntimeIdentifiers`, `WithDotNet` and `WithoutDotNet`: select builds.

Close running test applications before replacing their executables. Executable-only
mode omits firmware ZIPs and outputs program executables without installer or
package metadata. Unix builds use extensionless program files.

Every successful run writes `publish-sizes-v<Version>.txt` to the output folder. The report lists each
variant's executable, unpacked output and ZIP sizes in MB, with two decimal places
(1 MB = 1,000,000 bytes). Tabs and padding align the longest filename/value.
`-` marks ZIPs not created. Firmware ZIPs are included when enabled.

## Local publishing from network drives

The unified publisher supports Windows PowerShell 5.1 and PowerShell 7 on Windows.
Windows packaging uses `Compress-Archive`; Linux/macOS Avalonia packaging uses
native `zip` to retain executable permissions.

Local Release builds skip the SDK's optional Git-metadata queries because reading
Git refs on SMB shares or mapped drives can fail with an invalid-parameter error.
This does not modify the repository. CI retains source-control metadata, and an
explicit `-p:EnableSourceControlManagerQueries=true` overrides the local default.

## Editable defaults and native components

- [Application and naming defaults](../src/config/README.md): embedded at build time; saved user settings take precedence.
- [External sources](../src/config/Update-sources.md): service addresses and package update configuration.
- [Explorer integration](Explorer-integration.md): native x64/x86/ARM64 extension and package build.
- [Download badge](../.github/Download-badge.md): viewer-only release counters and scheduled updates.
- [LogViewer](LogViewer.md) and [logging](Logging.md): diagnostics and saved logs.

Release diagnostics map source paths to `/_/NxFileViewer/`, with debug symbols
embedded in the executable. Runtime file paths remain visible.

## Contributing and attribution

Contributions and translations are welcome. See [credits and dependency versions](../CREDITS.txt),
the [project license](../LICENSE), [third-party notices](THIRD-PARTY-NOTICES.txt)
and [icon provenance](Icon-provenance.md). License notices are embedded in the application and available offline on the Info page.

Based on [Myster-Tee/NxFileViewer](https://github.com/Myster-Tee/NxFileViewer) and
[LibHac](https://github.com/Thealexbarney/LibHac). Thanks also to
[eliboa](https://github.com/eliboa), [THZoria](https://github.com/THZoria),
[nicoboss](https://github.com/nicoboss) and the Nintendo Switch community.

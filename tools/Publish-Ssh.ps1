# Sends only a source snapshot and the selected build options to a trusted SSH host.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$RepositoryRoot,
    [Parameter(Mandatory=$true)][ValidatePattern('^(?:[A-Za-z0-9_][A-Za-z0-9_.-]*@)?[A-Za-z0-9][A-Za-z0-9_.-]*$')][string]$Destination,
    [Parameter(Mandatory=$true)][ValidateSet('Linux','Darwin')][string]$Platform,
    [Parameter(Mandatory=$true)]$BuildConfig,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$Version,
    [string]$ProtectedPassword,
    [string]$WorkDirectory,
    [switch]$InstallMissingTools,
    [switch]$WaitForTestCopy,
    [ValidateSet('Auto','WithDotNet','WithoutDotNet')][string]$TestDotNet='Auto',
    [ValidateSet('Auto','x64','arm64','arm')][string]$TestArchitecture='Auto',
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$DockerTag,
    [switch]$DockerLocalGhcrTag,
    [ValidateSet('Ubuntu','Alpine')][string]$DockerVariant='Ubuntu',
    [ValidatePattern('^SHA256:[A-Za-z0-9+/]{43}$|^$')][string]$HostKey
)

$ErrorActionPreference = 'Stop'
$sshCommand = if ($ProtectedPassword) { 'plink' } else { 'ssh' }
$scpCommand = if ($ProtectedPassword) { 'pscp' } else { 'scp' }
. (Join-Path $PSScriptRoot 'Publish-BuildIdentity.ps1')
$git = Get-PublishGitExecutable
if (!$git) { throw 'Git was not found. Install Git for Windows or add the directory containing git.exe to PATH, then reopen PowerShell.' }
$requiredLocalTools = @('tar',$sshCommand)
if (!$DockerTag) { $requiredLocalTools += $scpCommand }
foreach ($name in $requiredLocalTools) {
    if (!(Get-Command $name -CommandType Application -ErrorAction SilentlyContinue)) { throw "SSH publishing requires $name in PATH." }
}
$jobName = 'nxfv-publish-' + [guid]::NewGuid().ToString('N')
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
$local = Join-Path $tempRoot $jobName
if (!$WorkDirectory) { $WorkDirectory = '/tmp' }
if ($WorkDirectory -notmatch '^(?:/|~/)' -or $WorkDirectory.Length -gt 2048 -or $WorkDirectory -match '[\x00-\x1f]') {
    throw 'Enter an absolute SSH work folder or a path beginning with ~/.'
}
function Quote-RemotePath([string]$Path) {
    $escapedQuote = "'" + '"' + "'" + '"' + "'"
    return "'" + $Path.Replace("'", $escapedQuote) + "'"
}
function Send-SshArchive([string]$Executable, [string[]]$Arguments, [string]$ArchivePath) {
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = $Executable
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    if ($start.PSObject.Properties['ArgumentList']) {
        foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    } else {
        # Windows PowerShell 5.1 exposes a command line rather than an argument list.
        $start.Arguments = @(foreach ($argument in $Arguments) {
            '"' + ($argument -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
        }) -join ' '
    }
    $archive = [IO.File]::OpenRead($ArchivePath)
    try {
        $process = [Diagnostics.Process]::Start($start)
        try {
            $transferError = $null
            $stdin = $process.StandardInput.BaseStream
            try { $archive.CopyTo($stdin) }
            catch [IO.IOException] { $transferError = $_.Exception }
            finally { $stdin.Dispose() }
            $process.WaitForExit()
            if ($process.ExitCode -ne 0) { throw "SSH file transfer failed ($($process.ExitCode))." }
            if ($transferError) { throw $transferError }
        } finally { $process.Dispose() }
    } finally { $archive.Dispose() }
}

$remoteBase = if ($WorkDirectory.StartsWith('~/')) {
    '"$HOME"/' + (Quote-RemotePath $WorkDirectory.Substring(2))
} else { Quote-RemotePath $WorkDirectory }
$connectionOptions = @('-o','BatchMode=yes','-o','ConnectTimeout=15','-o','StrictHostKeyChecking=yes')
function Write-PinnedKnownHost([string]$Path) {
    $settings = @{}
    $lines = & ssh -G $Destination
    if ($LASTEXITCODE -ne 0) { throw "Could not resolve OpenSSH configuration for $Destination." }
    foreach ($line in $lines) {
        $parts = $line -split ' ',2
        if ($parts.Count -eq 2 -and $parts[0] -in @('hostname','port','hostkeyalias','proxyjump','proxycommand')) {
            $settings[$parts[0]] = $parts[1]
        }
    }
    if (($settings.proxyjump -and $settings.proxyjump -ne 'none') -or ($settings.proxycommand -and $settings.proxycommand -ne 'none')) {
        throw 'For an SSH proxy or jump host, verify the host key in OpenSSH known_hosts and leave the fingerprint field empty.'
    }
    if ($settings.hostname -notmatch '^[A-Za-z0-9_:][A-Za-z0-9_.:%-]*$' -or $settings.port -notmatch '^[0-9]{1,5}$') {
        throw 'Could not resolve the host and port for the SSH fingerprint check.'
    }
    if (!(Get-Command ssh-keyscan -CommandType Application -ErrorAction SilentlyContinue)) {
        throw 'An explicit OpenSSH fingerprint requires ssh-keyscan in PATH.'
    }
    $name = if ($settings.hostkeyalias -and $settings.hostkeyalias -ne 'none') { $settings.hostkeyalias } elseif ($settings.port -eq '22') {
        $settings.hostname
    } else { "[$($settings.hostname)]:$($settings.port)" }
    if ($name -match '[\s,*!?]') { throw 'Unsupported OpenSSH host key alias for fingerprint checking.' }

    $keys = & ssh-keyscan -T 8 -p $settings.port $settings.hostname
    if ($LASTEXITCODE -ne 0) { throw "Could not read the public host key from $Destination." }
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        foreach ($line in $keys) {
            if ($line -notmatch '^\S+ +(?<type>\S+) +(?<key>[A-Za-z0-9+/]+={0,2})$') { continue }
            $type = $Matches.type
            $key = $Matches.key
            try { $bytes = [Convert]::FromBase64String($key) }
            catch [FormatException] { continue }
            $digest = 'SHA256:' + [Convert]::ToBase64String($sha.ComputeHash($bytes)).TrimEnd('=')
            if ($digest -ceq $HostKey) {
                [IO.File]::WriteAllText($Path, "$name $type $key`n", [Text.UTF8Encoding]::new($false))
                return
            }
        }
    } finally { $sha.Dispose() }
    throw "The SSH host key from $Destination does not match the saved fingerprint."
}
$createdRemote = $false
$workerPath = 'export PATH="$HOME/.local/bin:$HOME/.dotnet:$HOME/.dotnet/tools:/opt/homebrew/bin:/usr/local/bin:/snap/bin:$PATH"'
$requiredTools = if ($DockerTag) { @('docker','tar','cat') } else { @('pwsh','dotnet','tar') }
if (!$DockerTag -and $Platform -eq 'Linux' -and @($BuildConfig.RuntimeIdentifiers | Where-Object { $_ -like '*-appimage' }).Count) {
    $requiredTools += 'appimagetool'
}
$passwordPath = Join-Path $local 'ssh-password'
$utf8 = [Text.UTF8Encoding]::new($false)
New-Item -ItemType Directory -Path $local | Out-Null
Push-Location -LiteralPath $local
try {
    $previousEncoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = $utf8
        $gitOptions = Get-PublishGitOptions $RepositoryRoot
        $listing = & $git @gitOptions -C $RepositoryRoot ls-files --cached --others --exclude-standard -z
        if ($LASTEXITCODE -ne 0) { throw 'Could not list source files for SSH publishing.' }
        $sourceId = $env:NXFV_SOURCE_ID
        if ($sourceId -match '^[0-9a-f]{64}$') {
            $sourceCommit = if ($env:NXFV_SOURCE_COMMIT -match '^(?:[0-9a-f]{40}|[0-9a-f]{64})$') { $env:NXFV_SOURCE_COMMIT } else { '' }
            $sourceState = if ($env:NXFV_SOURCE_STATE -in @('clean','dirty')) { $env:NXFV_SOURCE_STATE } else { 'unknown' }
        } else {
            $sourceId = ''
            $identity = Get-PublishGitIdentity $git $gitOptions $RepositoryRoot
            $sourceCommit = $identity.Commit
            $sourceState = $identity.State
        }
    } finally { [Console]::OutputEncoding = $previousEncoding }
    $sources = @(($listing -join "`n") -split "`0" | Select-Object -Unique | Where-Object {
        $_ -and $_ -notmatch '(^|/)(?:\.git|\.env(?:\.[^/]+)?|[^/]+\.(?:keys|pem|pfx|p12))($|/)' -and
            $_ -ne 'publish.ps1.conf' -and (Test-Path -LiteralPath (Join-Path $RepositoryRoot $_) -PathType Leaf)
    })
    if ('Publish.ps1' -notin $sources) { throw 'The source snapshot is missing Publish.ps1.' }
    [IO.File]::WriteAllText((Join-Path $local 'sources.txt'), ($sources -join "`0") + "`0", $utf8)
    & tar -czf source.tar.gz -C $RepositoryRoot --no-recursion --null -T (Join-Path $local 'sources.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Could not archive source files for SSH publishing.' }

    $store = [ordered]@{ SchemaVersion=2; ActiveProfile='SSH build'; Profiles=[ordered]@{'SSH build'=$BuildConfig} }
    [IO.File]::WriteAllText((Join-Path $local 'build.json'), ($store | ConvertTo-Json -Depth 10), $utf8)

    $entryPoint = @'
param([string]$Version,[ValidateSet('Auto','WithDotNet','WithoutDotNet')][string]$TestDotNet='Auto',
    [ValidateSet('Auto','x64','arm64','arm')][string]$TestArchitecture='Auto')
$ErrorActionPreference = 'Stop'
$configPath = Join-Path $PSScriptRoot 'build.json'
$store = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
$config = $store.Profiles.'SSH build'
if ($config.CopyExecutables) {
    $platform = if ($IsLinux) { 'linux' } else { 'osx' }
    $architecture = if ($TestArchitecture -eq 'Auto') {
        [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    } else { $TestArchitecture }
    $rid = "$platform-$architecture"
    $outputs = @($config.TargetOutputs.PSObject.Properties | Where-Object {
        if ($config.CopyNativeFormat) { $_.Name -eq "$rid-$($config.CopyNativeFormat)" }
        else { ($_.Name -replace '-(appimage|dmg|app)$') -eq $rid }
    })
    $variant = $TestDotNet
    if ($variant -eq 'Auto') {
        $variant = if (@($outputs | Where-Object { $_.Value.WithDotNet -ne 'Off' }).Count) { 'WithDotNet' } else { 'WithoutDotNet' }
    }
    if (!@($outputs | Where-Object { $_.Value.$variant -ne 'Off' }).Count) {
        $testTarget = if ($config.CopyNativeFormat) { "$rid-$($config.CopyNativeFormat.ToLowerInvariant())" } else { $rid }
        $variantName = if ($variant -eq 'WithDotNet') { 'with .NET' } else { 'without .NET' }
        Write-Warning "Skipping the test copy: select a $testTarget build $variantName for this worker."
        $config.CopyExecutables = $false
    } else {
        $config.CopyRuntimeIdentifier = $rid
        $config.CopyWithDotNet = $variant -eq 'WithDotNet'
        if ($config.CopyDirectory.StartsWith('~/')) { $config.CopyDirectory = Join-Path $HOME $config.CopyDirectory.Substring(2) }
    }
    [IO.File]::WriteAllText($configPath, ($store | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
}
$parameters = @{ NoGui=$true; ConfigFile=$configPath }
if ($Version) { $parameters.Version = $Version }
& (Join-Path $PSScriptRoot 'source/Publish.ps1') @parameters
'@
    [IO.File]::WriteAllText((Join-Path $local 'build.ps1'), $entryPoint, $utf8)
    $launcher = @'
#!/bin/sh
set -eu
umask 077
cd "$(dirname "$0")"
test "$(uname -s)" = "@@PLATFORM@@" || { echo "Incorrect build host OS (expected @@PLATFORM@@)." >&2; exit 1; }
@@WORKER_PATH@@
mkdir source
tar -xzf source.tar.gz -C source
pwsh -NoLogo -NoProfile -File ./build.ps1 "$@"
tar -czf artifacts.tar.gz -C source/out .
'@
    [IO.File]::WriteAllText((Join-Path $local 'build.sh'), $launcher.Replace('@@PLATFORM@@',$Platform).Replace('@@WORKER_PATH@@',$workerPath).Replace("`r`n","`n") + "`n", $utf8)

    if ($ProtectedPassword) {
        if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'Saved SSH passwords require Windows.' }
        try { $secret = ConvertTo-SecureString -String $ProtectedPassword -ErrorAction Stop }
        catch { throw 'The saved SSH password cannot be decrypted by this Windows account. Enter it again in the Publish menu.' }
        try {
            [IO.File]::WriteAllBytes($passwordPath, [byte[]]@())
            $acl = Get-Acl -LiteralPath $passwordPath
            $acl.SetAccessRuleProtection($true, $false)
            foreach ($rule in @($acl.Access)) { $acl.RemoveAccessRuleSpecific($rule) }
            $owner = [Security.Principal.WindowsIdentity]::GetCurrent().User
            $acl.SetAccessRule([Security.AccessControl.FileSystemAccessRule]::new($owner, 'FullControl', 'Allow'))
            Set-Acl -LiteralPath $passwordPath -AclObject $acl
            $applied = Get-Acl -LiteralPath $passwordPath
            $rules = @($applied.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier]))
            if (!$applied.AreAccessRulesProtected -or $rules.Count -ne 1 -or $rules[0].IdentityReference -ne $owner) {
                throw 'Could not restrict the SSH password file to the current Windows account.'
            }
            $credential = [pscredential]::new('ssh', $secret)
            [IO.File]::WriteAllText($passwordPath, $credential.GetNetworkCredential().Password + "`n", $utf8)
        } finally { $secret.Dispose() }
        $connectionOptions = @('-batch','-pwfile',$passwordPath)
        if ($HostKey) { $connectionOptions += @('-hostkey',$HostKey) }
    } elseif ($HostKey) {
        $knownHosts = Join-Path $local 'known_hosts'
        Write-PinnedKnownHost $knownHosts
        $knownHosts = $knownHosts.Replace('\','/')
        $connectionOptions += @('-o',('UserKnownHostsFile="{0}"' -f $knownHosts),'-o','GlobalKnownHostsFile=none','-o','UpdateHostKeys=no')
    }
    Write-Host "Checking SSH build host $Destination ($Platform)"
    $checkTools = 'for tool in {0}; do command -v "$tool" >/dev/null 2>&1 || {{ printf "Build worker is missing %s in PATH\n" "$tool" >&2; exit 127; }}; done' -f ($requiredTools -join ' ')
    $allocate = 'umask 077; base={0}; mkdir -p "$base" && cd "$base" && mkdir ''{1}'' && printf ''NXFV_WORKDIR=%s/%s\n'' "$(pwd -P)" ''{1}''' -f $remoteBase,$jobName
    $prepare = if ($InstallMissingTools) { "$workerPath; $allocate" } else { "$workerPath; $checkTools; $allocate" }
    $response = & $sshCommand @connectionOptions $Destination $prepare
    if ($LASTEXITCODE -eq 127) { throw "Required tools are missing on the SSH build host $Destination. See the worker output above." }
    if ($LASTEXITCODE -ne 0) {
        $hint = if ($ProtectedPassword) { " Set the verified SHA256 fingerprint in the Publish profile or connect once with plink $Destination." } else { '' }
        throw "Could not create the SSH build directory on $Destination.$hint"
    }
    $remotePaths = @($response | Where-Object { $_ -match '^NXFV_WORKDIR=/[^\x00-\x1f]*$' } |
        ForEach-Object { $_.Substring('NXFV_WORKDIR='.Length) } |
        Where-Object { $_.EndsWith("/$jobName", [StringComparison]::Ordinal) })
    if ($remotePaths.Count -ne 1) { throw "Could not determine the SSH build directory on $Destination." }
    $remote = $remotePaths[0]
    $createdRemote = $true
    Write-Host "SSH build directory: $remote"
    $transferOptions = if ($ProtectedPassword) { $connectionOptions + '-sftp' } else { $connectionOptions }
    if ($DockerTag) {
        $dockerfile = if ($DockerVariant -eq 'Alpine') { 'docker/Dockerfile.alpine' } else { 'docker/Dockerfile' }
        $image = "nxfileviewer-test:$DockerTag"
        $imageTags = '--tag ' + (Quote-RemotePath $image)
        if ($DockerLocalGhcrTag) {
            $localGhcrImage = 'ghcr.io/sandmaennchen5/fork_nxfileviewer:local'
            $imageTags += ' --tag ' + (Quote-RemotePath $localGhcrImage)
        }
        Write-Host "Sending Docker build context to $Destination"
        $sshExecutable = (Get-Command $sshCommand -CommandType Application | Select-Object -First 1).Source
        $uploadCommand = "umask 077; cat > $(Quote-RemotePath "$remote/source.tar.gz")"
        try {
            Send-SshArchive $sshExecutable ($connectionOptions + @('-T',$Destination,$uploadCommand)) (Join-Path $local 'source.tar.gz')
        } catch {
            throw "Could not send the Docker build context to ${Destination}:$remote/source.tar.gz. $($_.Exception.Message)"
        }

        $dockerBuild = 'cd {0} && mkdir source && tar -xzf source.tar.gz -C source && cd source && docker build --file {1} {2} --build-arg NXFV_SOURCE_COMMIT={3} --build-arg NXFV_SOURCE_STATE={4} --build-arg NXFV_SOURCE_ID={5} .' -f
            (Quote-RemotePath $remote),$dockerfile,$imageTags,$sourceCommit,$sourceState,$sourceId
        & $sshCommand @connectionOptions $Destination "$workerPath; $dockerBuild"
        if ($LASTEXITCODE -ne 0) { throw "Docker test image failed on $Destination ($LASTEXITCODE)." }
        Write-Host "Docker test image on ${Destination}: $image"
        if ($DockerLocalGhcrTag) { Write-Host "Additional local Docker tag on ${Destination}: $localGhcrImage" }
        return
    }
    if ($InstallMissingTools) {
        $globalJson = Join-Path $RepositoryRoot 'src/global.json'
        $sdkVersion = (Get-Content -LiteralPath $globalJson -Raw | ConvertFrom-Json).sdk.version
        if ($sdkVersion -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Worker setup requires a stable SDK version in src/global.json.' }
        $installer = Join-Path $RepositoryRoot 'tools/Install-PublishWorkerTools.sh'
        $script = [IO.File]::ReadAllText($installer).Replace("`r`n","`n")
        [IO.File]::WriteAllText((Join-Path $local 'install-tools.sh'), $script, $utf8)
        Copy-Item -LiteralPath $globalJson -Destination 'global.json'
        & $scpCommand @transferOptions install-tools.sh global.json "${Destination}:$remote/"
        if ($LASTEXITCODE -ne 0) { throw "Could not upload the worker setup to $Destination." }

        $appImage = if ('appimagetool' -in $requiredTools) { 1 } else { 0 }
        Write-Host "Checking and installing missing worker tools on $Destination"
        & $sshCommand @connectionOptions $Destination "$workerPath; /bin/sh $(Quote-RemotePath "$remote/install-tools.sh") $Platform $sdkVersion $appImage"
        if ($LASTEXITCODE -ne 0) { throw "Worker setup failed on $Destination ($LASTEXITCODE)." }
    }
    Write-Host "Sending source snapshot to $Destination"
    & $scpCommand @transferOptions source.tar.gz build.json build.sh build.ps1 "${Destination}:$remote/"
    if ($LASTEXITCODE -ne 0) { throw "Could not upload the build inputs to $Destination." }

    $command = "NXFV_SOURCE_ID='$sourceId' NXFV_SOURCE_COMMIT='$sourceCommit' NXFV_SOURCE_STATE='$sourceState' /bin/sh $(Quote-RemotePath "$remote/build.sh") -TestDotNet $TestDotNet -TestArchitecture $TestArchitecture"
    if ($Version) {
        if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$') { throw 'Invalid SSH build version.' }
        $command += " -Version '$Version'"
    }
    $buildOptions = $connectionOptions
    if ($WaitForTestCopy) {
        $buildOptions += if ($ProtectedPassword) { '-t' } else { '-tt' }
    }
    & $sshCommand @buildOptions $Destination $command
    if ($LASTEXITCODE -ne 0) { throw "Publish failed on $Destination ($LASTEXITCODE)." }

    $download = (New-Item -ItemType Directory -Path 'download').FullName
    & $scpCommand @transferOptions "${Destination}:$remote/artifacts.tar.gz" artifacts.tar.gz
    if ($LASTEXITCODE -ne 0) { throw "Could not download the build outputs from $Destination." }
    & tar -xzf artifacts.tar.gz -C $download
    if ($LASTEXITCODE -ne 0) { throw "Could not extract the build outputs from $Destination." }
    if (!(Get-ChildItem -LiteralPath $download -Recurse -File | Where-Object Name -notlike 'publish-sizes-*.txt' | Select-Object -First 1)) {
        throw "No application artifacts were received from $Destination."
    }
    foreach ($report in Get-ChildItem -LiteralPath $download -File -Filter 'publish-sizes-*.txt') {
        $system = if ($Platform -eq 'Darwin') { 'macos' } else { 'linux' }
        Rename-Item -LiteralPath $report.FullName -NewName "$($report.BaseName)-$system.txt"
    }
    New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
    Get-ChildItem -LiteralPath $download -Force | Copy-Item -Destination $OutputDirectory -Recurse -Force
    Write-Host "Downloaded $Platform packages to $OutputDirectory"
} finally {
    try {
        if ($createdRemote) {
            & $sshCommand @connectionOptions $Destination "rm -rf -- $(Quote-RemotePath $remote)"
            if ($LASTEXITCODE -ne 0) { Write-Warning "Could not clear SSH build directory $remote on $Destination." }
        }
    } finally {
        if (Test-Path -LiteralPath $passwordPath) { Remove-Item -LiteralPath $passwordPath -Force }
        Pop-Location
        $resolved = (Resolve-Path -LiteralPath $local).ProviderPath
        if ([IO.Path]::GetDirectoryName($resolved) -eq $tempRoot -and [IO.Path]::GetFileName($resolved) -eq $jobName) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

# Installs missing build tools for a local publish when explicitly requested.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$RepositoryRoot,
    [switch]$AppImage
)

$ErrorActionPreference = 'Stop'
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    $installer = Join-Path $PSScriptRoot 'Install-PublishWorkerTools.sh'
    $arguments = @('--local')
    if ($AppImage) { $arguments += '--appimage' }
    & /bin/sh $installer @arguments
    if ($LASTEXITCODE -ne 0) { throw "Local build-tool setup failed ($LASTEXITCODE)." }
    $paths = @((Join-Path $HOME '.local/bin'), (Join-Path $HOME '.dotnet'), (Join-Path $HOME '.dotnet/tools'), '/opt/homebrew/bin', '/usr/local/bin', '/snap/bin')
    $env:PATH = ($paths + $env:PATH) -join [IO.Path]::PathSeparator
    return
}

function Test-PublishDotNetSdk([string]$Executable) {
    if (!$Executable) { return $false }
    try {
        Push-Location -LiteralPath (Join-Path $RepositoryRoot 'src')
        & $Executable --version 2>$null | Out-Null
        return $LASTEXITCODE -eq 0
    } catch { return $false }
    finally { Pop-Location }
}

$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (Test-PublishDotNetSdk $dotnet) { return }
$directory = Join-Path $env:LOCALAPPDATA 'Microsoft/dotnet'
$localDotnet = Join-Path $directory 'dotnet.exe'
if (!(Test-Path -LiteralPath $localDotnet -PathType Leaf) -or !(Test-PublishDotNetSdk $localDotnet)) {
    $sdk = (Get-Content -LiteralPath (Join-Path $RepositoryRoot 'src/global.json') -Raw | ConvertFrom-Json).sdk.version
    if ($sdk -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Local tool setup requires a stable SDK version in src/global.json.' }
    $installer = Join-Path ([IO.Path]::GetTempPath()) ("nxfv-dotnet-install-" + [guid]::NewGuid().ToString('N') + '.ps1')
    try {
        Write-Host "Installing .NET SDK $sdk in $directory"
        Invoke-WebRequest -UseBasicParsing -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer
        & $installer -Version $sdk -InstallDir $directory -NoPath -SkipNonVersionedFiles
        if (!(Test-Path -LiteralPath $localDotnet -PathType Leaf) -or !(Test-PublishDotNetSdk $localDotnet)) {
            throw "Could not install a compatible .NET SDK in $directory."
        }
    } finally {
        if (Test-Path -LiteralPath $installer) { Remove-Item -LiteralPath $installer -Force }
    }
}
$env:PATH = $directory + [IO.Path]::PathSeparator + $env:PATH

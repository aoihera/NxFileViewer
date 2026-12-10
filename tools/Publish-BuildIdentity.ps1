function Get-PublishGitExecutable {
    $git = (Get-Command git -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    if (!$git -and [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT) {
        $installations = @(
            foreach ($key in @('HKCU:\Software\GitForWindows','HKLM:\Software\GitForWindows','HKLM:\Software\WOW6432Node\GitForWindows')) {
                (Get-ItemProperty -LiteralPath $key -Name InstallPath -ErrorAction SilentlyContinue).InstallPath
            }
            foreach ($base in @($env:ProgramW6432,$env:ProgramFiles,${env:ProgramFiles(x86)})) {
                if ($base) { Join-Path $base 'Git' }
            }
            if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Programs/Git' }
        )
        $git = @(foreach ($installation in $installations) {
            if (!$installation) { continue }
            $candidate = Join-Path $installation 'cmd/git.exe'
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { $candidate }
        }) | Select-Object -First 1
        if (!$git -and $env:LOCALAPPDATA) {
            $desktop = Join-Path $env:LOCALAPPDATA 'GitHubDesktop'
            $git = @(foreach ($app in Get-ChildItem -LiteralPath $desktop -Directory -Filter 'app-*' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending) {
                $candidate = Join-Path $app.FullName 'resources/app/git/cmd/git.exe'
                if (Test-Path -LiteralPath $candidate -PathType Leaf) { $candidate }
            }) | Select-Object -First 1
        }
    }
    return $git
}

function Get-PublishGitOptions([string]$RepositoryRoot) {
    $gitPath = $RepositoryRoot.Replace('\','/')
    $trustedGitPath = if ($gitPath.StartsWith('//')) { '%(prefix)/' + $gitPath } else { $gitPath }
    $gitOptions = @('-c',"safe.directory=$trustedGitPath")
    if ($RepositoryRoot -match '^[A-Za-z]:[\\/]') {
        $drive = Get-PSDrive -Name $RepositoryRoot.Substring(0,1) -ErrorAction SilentlyContinue
        if ($drive.DisplayRoot -like '\\*') {
            $networkPath = (Join-Path $drive.DisplayRoot $RepositoryRoot.Substring(3)).Replace('\','/')
            $gitOptions += @('-c',('safe.directory=%(prefix)/' + $networkPath))
        }
    }
    return $gitOptions
}

function Get-PublishGitIdentity([string]$Git, [string[]]$GitOptions, [string]$RepositoryRoot) {
    $revision = ''
    $state = 'unknown'
    if ($Git) {
        # Git uses a nonzero exit code for an unborn HEAD.
        $PSNativeCommandUseErrorActionPreference = $false
        $ErrorActionPreference = 'Continue'
        $revision = & $Git @GitOptions -C $RepositoryRoot rev-parse --verify HEAD 2>$null | Select-Object -First 1
        $changes = @(& $Git --no-optional-locks @GitOptions -C $RepositoryRoot status --porcelain --untracked-files=normal 2>$null)
        if ($LASTEXITCODE -eq 0) { $state = if ($changes.Count) { 'dirty' } else { 'clean' } }
    }
    if ($revision -notmatch '^(?:[0-9a-f]{40}|[0-9a-f]{64})$') { $revision = '' }
    return @{ Commit = [string]$revision; State = $state }
}

function Initialize-PublishSourceIdentity([string]$RepositoryRoot) {
    if ($env:NXFV_SOURCE_ID -match '^[0-9a-f]{64}$') { return }
    $project = Join-Path $RepositoryRoot 'src/NxFileViewer/NxFileViewer.csproj'
    if (!(Test-Path -LiteralPath $project -PathType Leaf)) { return }
    $git = Get-PublishGitExecutable
    if ($git) {
        $identity = Get-PublishGitIdentity $git (Get-PublishGitOptions $RepositoryRoot) $RepositoryRoot
        $env:NXFV_SOURCE_COMMIT = $identity.Commit
        $env:NXFV_SOURCE_STATE = $identity.State
    }
    if (!(Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue)) {
        Write-Warning 'The local .NET SDK is unavailable. Each build host will calculate its own source ID.'
        return
    }
    $PSNativeCommandUseErrorActionPreference = $false
    Push-Location -LiteralPath (Join-Path $RepositoryRoot 'src')
    try {
        $sourceId = @(dotnet msbuild $project -nologo -t:AddViewerBuildIdentity -p:ViewerSourceIdentityOnly=true -getProperty:_ViewerSourceId)
    } finally { Pop-Location }
    if ($LASTEXITCODE -eq 0 -and $sourceId[-1] -match '^[0-9a-f]{64}$') {
        $env:NXFV_SOURCE_ID = $sourceId[-1]
    } else {
        Write-Warning 'Could not calculate a shared source ID. Each build host will calculate its own.'
    }
}

# JSON-only local publishing preferences. No configuration content is executed.
function New-PublishConfiguration {
    [pscustomobject][ordered]@{
        SchemaVersion=1
        Applications=@('AvaloniaViewer','AvaloniaLogViewer')
        RuntimeIdentifiers=@('win-x64','win-x86','win-arm64','linux-x64','linux-arm64','osx-x64','osx-arm64')
        WithDotNet=$true; WithoutDotNet=$true; CreateZipArchives=$true
        TargetOutputs=$null
        InstallSshTools=$false; InstallLocalTools=$false
        DockerTest=[pscustomobject]@{ Enabled=$false; Host=''; Tag='local'; Variant='Ubuntu'; Authentication='Auto'; Password=''; HostKey=''; LocalGhcrTag=$false }
        SshBuilders=[pscustomobject]@{ Linux=''; MacOS=''; LinuxTestDirectory=''; MacOSTestDirectory=''; LinuxTestEnabled=$false; MacOSTestEnabled=$false; LinuxWorkDirectory=''; MacOSWorkDirectory=''; LinuxTestFormat='Bin'; MacOSTestFormat='Dmg'; LinuxTestDotNet='Auto'; MacOSTestDotNet='Auto'; LinuxTestArchitecture='Auto'; MacOSTestArchitecture='Auto'; LinuxPassword=''; MacOSPassword=''; LinuxHostKey=''; MacOSHostKey='' }
        ExplorerOutputFormat='Zip'
        OutputDirectory='Publish'; FirmwareHashes=$true; IncludeReleaseExtras=$false; Extras=@(); Versions=[pscustomobject]@{}
        CopyExecutables=$false; CopyDirectory=''
        CopyRuntimeIdentifier='win-x64'; CopyWithDotNet=$false; CopyNativeFormat=''
    }
}
function New-DefaultPublishProfile {
    $profile = New-PublishConfiguration
    $targets = $profile.RuntimeIdentifiers + @('linux-arm') + @(Get-PublishFormatTargets | Where-Object { $_ -notlike '*-exe' })
    $matrix = [ordered]@{}
    foreach ($target in $targets) { $matrix[$target] = [pscustomobject]@{ WithDotNet='Zip'; WithoutDotNet='Zip' } }
    $profile.Applications = @('AvaloniaViewer')
    $profile.RuntimeIdentifiers = $targets
    $profile.TargetOutputs = [pscustomobject]$matrix
    $profile.Extras = @('Explorer')
    return $profile
}
function Add-DefaultPublishProfile($Store) {
    if (!$Store.Profiles.PSObject.Properties['Default'] -and @($Store.Profiles.PSObject.Properties).Count -lt 32) {
        $Store.Profiles | Add-Member -NotePropertyName Default -NotePropertyValue (New-DefaultPublishProfile)
    }
    return $Store
}
function Get-ViewerProjectPath([string]$Project) {
    switch ($Project) {
        'NxFileViewer.Avalonia' { 'src/NxFileViewer/NxFileViewer.csproj' }
        'NxFileViewer.LogViewer.Avalonia' { 'src/NxFileViewer.LogViewer/NxFileViewer.LogViewer.csproj' }
        default { "src/$Project/$Project.csproj" }
    }
}
function Get-PublishVersionProjects {
    [ordered]@{
        AvaloniaViewer='NxFileViewer.Avalonia'
        AvaloniaLogViewer='NxFileViewer.LogViewer.Avalonia'
        Explorer='NxFileViewer.Avalonia'
    }
}
function Get-PublishProjectVersions([string]$RepositoryRoot) {
    $versions = @{}
    foreach ($entry in (Get-PublishVersionProjects).GetEnumerator()) {
        $project = Join-Path $RepositoryRoot (Get-ViewerProjectPath $entry.Value)
        $property = if ($entry.Key -eq 'Explorer') { 'ExplorerPackageVersion' } else { 'Version' }
        $versions[$entry.Key] = (Select-Xml -LiteralPath $project -XPath "/Project/PropertyGroup/$property").Node.InnerText
    }
    return $versions
}
function Set-PublishProjectVersions([string]$RepositoryRoot, $Versions) {
    $projects = Get-PublishVersionProjects
    $updates = @{}
    foreach ($entry in $Versions.PSObject.Properties) {
        $project = $projects[$entry.Name]
        $path = Join-Path $RepositoryRoot (Get-ViewerProjectPath $project)
        if (!$updates.ContainsKey($path)) {
            $reader = [IO.StreamReader]::new($path, [Text.UTF8Encoding]::new($false), $true)
            try {
                $updates[$path] = @{ Text=$reader.ReadToEnd(); Encoding=$reader.CurrentEncoding }
            } finally { $reader.Dispose() }
        }
        $file = $updates[$path]
        $property = if ($entry.Name -eq 'Explorer') { 'ExplorerPackageVersion' } else { 'Version' }
        $pattern = "(<${property}>\s*)[^<]*?(\s*</${property}>)"
        if ([regex]::Matches($file.Text, $pattern).Count -ne 1) { throw "Expected exactly one $property in $path." }
        $file.Text = [regex]::Replace($file.Text, $pattern, ('${1}' + $entry.Value + '${2}'))
    }
    foreach ($path in $updates.Keys) {
        $file = $updates[$path]
        $temporary = "$path.$([guid]::NewGuid().ToString('N')).tmp"
        try {
            [IO.File]::WriteAllText($temporary, $file.Text, $file.Encoding)
            Move-Item -LiteralPath $temporary -Destination $path -Force
            Write-Host "Versions updated: $path"
        } finally {
            if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
        }
    }
}
function Protect-PublishSshPassword([string]$Password) {
    if (!$Password) { return '' }
    if ($Password.Length -gt 1024 -or $Password -match '[\x00\r\n]') { throw 'Invalid SSH password.' }
    if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'Saved SSH passwords require Windows.' }
    $secret = ConvertTo-SecureString -String $Password -AsPlainText -Force
    try { ConvertFrom-SecureString -SecureString $secret }
    finally { $secret.Dispose() }
}
function Read-PublishSshPassword([string]$ProtectedPassword) {
    if (!$ProtectedPassword) { return '' }
    try {
        $secret = ConvertTo-SecureString -String $ProtectedPassword -ErrorAction Stop
        try { ([pscredential]::new('ssh', $secret)).GetNetworkCredential().Password }
        finally { $secret.Dispose() }
    } catch {
        Write-Warning 'The saved SSH password cannot be decrypted by this Windows account. Enter it again in the Publish menu.'
        return ''
    }
}
function Get-PublishFormatTargets {
    'win-x64-exe','win-x86-exe','win-arm64-exe'
    'linux-x64-appimage','linux-arm64-appimage'
    'osx-x64-app','osx-arm64-app','osx-x64-dmg','osx-arm64-dmg'
}

function Get-PublishApplicationNames {
    [ordered]@{
        AvaloniaViewer='NxFileViewerFork'
        AvaloniaLogViewer='NxFileViewerFork.LogViewer'
    }
}
function Get-PublishOutputMatrix($Config) {
    if ($null -ne $Config.TargetOutputs) { return $Config.TargetOutputs }
    $matrix = [pscustomobject]@{}
    foreach ($target in $Config.RuntimeIdentifiers) {
        $key = $target -replace '-exe$'
        if ($target -like '*-exe') {
            $mode = if ($Config.CreateZipArchives -and $key -in $Config.RuntimeIdentifiers) { 'Both' } else { 'Folder' }
        } elseif ($target -match '-(appimage|dmg|app)$') {
            $mode = if ($Config.CreateZipArchives) { 'Both' } else { 'Folder' }
        } elseif ($Config.CreateZipArchives) {
            $mode = if ("$target-exe" -in $Config.RuntimeIdentifiers) { 'Both' } else { 'Zip' }
        } else {
            $mode = 'Folder'
        }
        $matrix | Add-Member -NotePropertyName $key -NotePropertyValue ([pscustomobject]@{
            WithDotNet = if ($Config.WithDotNet) { $mode } else { 'Off' }
            WithoutDotNet = if ($Config.WithoutDotNet) { $mode } else { 'Off' }
        }) -Force
    }
    return $matrix
}
function Assert-PublishConfiguration($Config) {
    $defaults=New-PublishConfiguration
    if ($null -eq $Config -or $Config.SchemaVersion -ne 1) { throw 'Unsupported publish configuration schema.' }
    foreach ($property in $Config.PSObject.Properties) {
        if ($property.Name -notin $defaults.PSObject.Properties.Name) { throw "Unknown publish setting: $($property.Name)" }
    }
    foreach ($name in $defaults.PSObject.Properties.Name) {
        if ($name -notin @('Extras','Versions','TargetOutputs','ExplorerOutputFormat','SshBuilders','CopyNativeFormat','InstallSshTools','InstallLocalTools','DockerTest') -and $name -notin $Config.PSObject.Properties.Name) { throw "Missing publish setting: $name" }
    }
    foreach ($name in @('WithDotNet','WithoutDotNet','CreateZipArchives','FirmwareHashes','CopyExecutables','CopyWithDotNet','IncludeReleaseExtras')) {
        if ($Config.$name -isnot [bool]) { throw "$name must be true or false." }
    }
    foreach ($name in @('ExplorerOutputFormat')) {
        if ($Config.PSObject.Properties[$name] -and ($Config.$name -isnot [string] -or $Config.$name -notin @('Zip','Folder','Both'))) {
            throw "Invalid $name."
        }
    }
    if ($Config.PSObject.Properties['CopyNativeFormat'] -and
        ($Config.CopyNativeFormat -isnot [string] -or $Config.CopyNativeFormat -notin @('','AppImage','App','Dmg'))) {
        throw 'Invalid native test copy format.'
    }
    foreach ($name in @('InstallSshTools','InstallLocalTools')) {
        if ($Config.PSObject.Properties[$name] -and $Config.$name -isnot [bool]) { throw "$name must be true or false." }
    }
    if ($Config.PSObject.Properties['SshBuilders']) {
        if ($Config.SshBuilders -isnot [pscustomobject]) { throw 'Invalid SSH builder settings.' }
        foreach ($entry in $Config.SshBuilders.PSObject.Properties) {
            if ($entry.Name -in @('LinuxHostKey','MacOSHostKey')) {
                if ($entry.Value -isnot [string] -or ($entry.Value -and $entry.Value -cnotmatch '^SHA256:[A-Za-z0-9+/]{43}$')) {
                    throw 'Enter the verified SSH host key as SHA256:<fingerprint>.'
                }
                $builder = $entry.Name -replace 'HostKey$'
                if ($entry.Value -and (!$Config.SshBuilders.$builder -or !$Config.SshBuilders."${builder}Password")) {
                    throw "A PuTTY fingerprint for $builder requires an SSH host and password."
                }
                continue
            }
            if ($entry.Name -in @('LinuxPassword','MacOSPassword')) {
                if ($entry.Value -isnot [string] -or $entry.Value.Length -gt 10000 -or
                    ($entry.Value -and $entry.Value -notmatch '^01000000d08c9ddf0115d1118c7a00c04fc297eb[0-9a-f]+$')) {
                    throw 'Invalid encrypted SSH password. Enter it in the Publish menu.'
                }
                $builder = $entry.Name -replace 'Password$'
                if ($entry.Value -and !$Config.SshBuilders.$builder) { throw "Configure an SSH host for $builder before saving its password." }
                continue
            }
            if ($entry.Name -in @('LinuxTestEnabled','MacOSTestEnabled')) {
                if ($entry.Value -isnot [bool]) { throw "$($entry.Name) must be true or false." }
                continue
            }
            if ($entry.Name -in @('LinuxTestArchitecture','MacOSTestArchitecture')) {
                $architectures = if ($entry.Name -eq 'LinuxTestArchitecture') { @('Auto','x64','arm64','arm') } else { @('Auto','x64','arm64') }
                if ($entry.Value -isnot [string] -or $entry.Value -notin $architectures) { throw "Invalid $($entry.Name)." }
                continue
            }
            if ($entry.Name -in @('LinuxTestDotNet','MacOSTestDotNet')) {
                if ($entry.Value -isnot [string] -or $entry.Value -notin @('Auto','WithDotNet','WithoutDotNet')) {
                    throw "Invalid $($entry.Name)."
                }
                continue
            }
            if ($entry.Name -in @('LinuxTestFormat','MacOSTestFormat')) {
                $formats = if ($entry.Name -eq 'LinuxTestFormat') { @('Bin','AppImage') } else { @('Bin','App','Dmg') }
                if ($entry.Value -isnot [string] -or $entry.Value -notin $formats) { throw "Invalid $($entry.Name)." }
                continue
            }
            if ($entry.Name -in @('LinuxTestDirectory','MacOSTestDirectory','LinuxWorkDirectory','MacOSWorkDirectory')) {
                if ($entry.Value -isnot [string] -or $entry.Value.Length -gt 2048 -or
                    ($entry.Value -and ($entry.Value -notmatch '^(?:/|~/)' -or $entry.Value -match '[\x00-\x1f]'))) {
                    throw 'Enter an absolute SSH folder or a path beginning with ~/.'
                }
                $builder = $entry.Name -replace '(?:Test|Work)Directory$'
                if ($entry.Name -like '*WorkDirectory' -and $entry.Value -and !$Config.SshBuilders.$builder) {
                    throw "Configure an SSH host for $builder before setting its remote work folder."
                }
                continue
            }
            if ($entry.Name -notin @('Linux','MacOS') -or $entry.Value -isnot [string] -or
                $entry.Value.Length -gt 255 -or ($entry.Value -and $entry.Value -notmatch '^(?:[A-Za-z0-9_][A-Za-z0-9_.-]*@)?[A-Za-z0-9][A-Za-z0-9_.-]*$')) {
                throw 'Enter an SSH host alias or user@hostname for Linux or macOS.'
            }
        }
    }
    if ($Config.PSObject.Properties['Extras']) {
        if ($Config.Extras -isnot [array] -or $Config.Extras.Count -gt 8) { throw 'Invalid release extras selection.' }
        foreach ($extra in $Config.Extras) {
            if ($extra -notin @('Explorer','Updater','UpdateManifest','AvaloniaZipMetadata','UpdateCompatibility','CompatibilityWin40','CompatibilityWpf41','CompatibilityAvaloniaBeta1')) { throw "Unknown release extra: $extra" }
        }
    }
    if ($Config.PSObject.Properties['Versions']) {
        if ($Config.Versions -isnot [pscustomobject]) { throw 'Invalid program version settings.' }
        foreach ($entry in $Config.Versions.PSObject.Properties) {
            if ($entry.Name -notin (Get-PublishVersionProjects).Keys) { throw "Unknown program version: $($entry.Name)" }
            $pattern = if ($entry.Name -eq 'Explorer') { '^[0-9]+(?:\.[0-9]+){3}$' } else { '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$' }
            if ($entry.Value -isnot [string] -or $entry.Value.Length -gt 100 -or $entry.Value -notmatch $pattern) { throw "Invalid version for $($entry.Name): $($entry.Value)" }
        }
    }
    if ($Config.PSObject.Properties['DockerTest']) {
        $docker = $Config.DockerTest
        if ($docker -isnot [pscustomobject] -or @($docker.PSObject.Properties | Where-Object Name -notin @('Enabled','Host','Tag','Variant','Authentication','Password','HostKey','LocalGhcrTag')).Count -or
            ($docker.PSObject.Properties['LocalGhcrTag'] -and $docker.LocalGhcrTag -isnot [bool]) -or
            $docker.Enabled -isnot [bool] -or $docker.Host -isnot [string] -or $docker.Host.Length -gt 255 -or
            ($docker.Host -and $docker.Host -notmatch '^(?:[A-Za-z0-9_][A-Za-z0-9_.-]*@)?[A-Za-z0-9][A-Za-z0-9_.-]*$') -or
            $docker.Tag -isnot [string] -or $docker.Tag -cnotmatch '^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$' -or
            $docker.Variant -isnot [string] -or $docker.Variant -notin @('Ubuntu','Alpine')) {
            throw 'Invalid Docker test image settings.'
        }
        if (($docker.PSObject.Properties['Authentication'] -and $docker.Authentication -notin @('Auto','Key','Password')) -or
            ($docker.PSObject.Properties['Password'] -and ($docker.Password -isnot [string] -or $docker.Password.Length -gt 10000 -or
             ($docker.Password -and $docker.Password -notmatch '^01000000d08c9ddf0115d1118c7a00c04fc297eb[0-9a-f]+$'))) -or
            ($docker.PSObject.Properties['HostKey'] -and ($docker.HostKey -isnot [string] -or
             ($docker.HostKey -and $docker.HostKey -cnotmatch '^SHA256:[A-Za-z0-9+/]{43}$')))) {
            throw 'Invalid Docker SSH authentication settings.'
        }
        if ($docker.Enabled -and $docker.Authentication -eq 'Password' -and !$docker.Password) {
            throw 'Enter the Docker SSH password.'
        }
        if ($docker.Enabled -and !$docker.Host -and !$Config.SshBuilders.Linux) {
            throw 'Enter a Docker SSH host or configure the Linux SSH worker.'
        }
    }
    if ($Config.Applications -isnot [array] -or (!$Config.Applications.Count -and !$Config.Extras.Count -and !$Config.DockerTest.Enabled) -or $Config.Applications.Count -gt 4) { throw 'Select at least one application.' }
    foreach ($app in $Config.Applications) { if ($app -notin $defaults.Applications) { throw "Unknown application: $app" } }
    $allowedTargets = $defaults.RuntimeIdentifiers + @('linux-arm') + @(Get-PublishFormatTargets)
    if ($Config.RuntimeIdentifiers -isnot [array] -or $Config.RuntimeIdentifiers.Count -gt $allowedTargets.Count) { throw 'Select at least one publish target.' }
    foreach ($target in $Config.RuntimeIdentifiers) { if ($target -notin $allowedTargets) { throw "Unknown publish target: $target" } }

    $matrix = $Config.TargetOutputs
    $selectedTargets = $Config.RuntimeIdentifiers
    if ($null -ne $matrix) {
        if ($matrix -isnot [pscustomobject]) { throw 'Invalid publish output matrix.' }
        $matrixTargets = $allowedTargets | Where-Object { $_ -notlike '*-exe' }
        $selectedTargets = @(foreach ($entry in $matrix.PSObject.Properties) {
            $row = $entry.Value
            if ($entry.Name -notin $matrixTargets -or $row -isnot [pscustomobject] -or
                @($row.PSObject.Properties).Count -ne 2 -or
                $row.WithDotNet -isnot [string] -or $row.WithoutDotNet -isnot [string] -or
                $row.WithDotNet -notin @('Off','Zip','Folder','Both') -or $row.WithoutDotNet -notin @('Off','Zip','Folder','Both')) {
                throw "Invalid output settings for $($entry.Name)."
            }
            if ($row.WithDotNet -ne 'Off' -or $row.WithoutDotNet -ne 'Off') { $entry.Name }
        })
    } elseif ($Config.Applications.Count -and !$Config.WithDotNet -and !$Config.WithoutDotNet) {
        throw 'Select at least one .NET variant.'
    }
    if ($Config.Applications.Count -and !$selectedTargets.Count -and !$Config.DockerTest.Enabled) { throw 'Select at least one publish target.' }
    if ($Config.Applications.Count -and @($selectedTargets | Where-Object { $_ -match '-(appimage|dmg|app)$' }).Count -and
        !@($Config.Applications | Where-Object { $_ -like 'Avalonia*' }).Count) { throw 'AppImage and DMG targets require an Avalonia application.' }
    foreach ($name in @('OutputDirectory','CopyDirectory','CopyRuntimeIdentifier')) {
        if ($Config.$name -isnot [string] -or ($name -ne 'CopyDirectory' -and [string]::IsNullOrWhiteSpace($Config.$name)) -or $Config.$name.Length -gt 2048 -or $Config.$name -match '[\x00-\x1f]') { throw "Invalid $name." }
    }
    if ($Config.CopyRuntimeIdentifier -notin ($defaults.RuntimeIdentifiers + 'linux-arm')) { throw 'Invalid copy runtime.' }

}
function Assert-PublishProfileName([string]$Name) {
    if ([string]::IsNullOrWhiteSpace($Name) -or $Name.Length -gt 60 -or $Name -cnotmatch '^[\p{L}\p{N}][\p{L}\p{N} ._-]*$' -or $Name -ne $Name.Trim()) { throw 'Use a profile name of 1-60 letters, numbers, spaces, dots, underscores or hyphens.' }
}
function Read-PublishProfileStore([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) {
        return [pscustomobject]@{ SchemaVersion=2; ActiveProfile='Default'; UiLanguage='en'; Profiles=[pscustomobject]@{ Default=(New-DefaultPublishProfile) } }
    }
    if ((Get-Item -LiteralPath $Path).Length -gt 65536) { throw 'Publish configuration exceeds 64 KiB.' }
    $store=Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($store.SchemaVersion -eq 1) {
        Update-RetiredPublishProfile $store
        Assert-PublishConfiguration $store
        return Add-DefaultPublishProfile ([pscustomobject]@{SchemaVersion=2;ActiveProfile='Standard';UiLanguage='en';Profiles=[pscustomobject]@{Standard=$store}})
    }
    if ($store.SchemaVersion -ne 2 -or $store.Profiles -isnot [pscustomobject] -or
        @($store.Profiles.PSObject.Properties).Count -lt 1 -or @($store.Profiles.PSObject.Properties).Count -gt 32) { throw 'Invalid publish profile configuration.' }
    foreach ($property in $store.PSObject.Properties) { if ($property.Name -notin @('SchemaVersion','ActiveProfile','Profiles','UiLanguage')) { throw "Unknown profile-store setting: $($property.Name)" } }
    if (!$store.PSObject.Properties['UiLanguage']) { $store | Add-Member -NotePropertyName UiLanguage -NotePropertyValue 'en' }
    if ($store.UiLanguage -isnot [string] -or $store.UiLanguage -cnotin @('en','de')) { throw 'Invalid publish UI language.' }
    Assert-PublishProfileName $store.ActiveProfile
    foreach ($property in $store.Profiles.PSObject.Properties) {
        Assert-PublishProfileName $property.Name
        Update-RetiredPublishProfile $property.Value
        Assert-PublishConfiguration $property.Value
    }
    if ($null -eq $store.Profiles.PSObject.Properties[$store.ActiveProfile]) { throw "Active publish profile not found: $($store.ActiveProfile)" }
    return Add-DefaultPublishProfile $store
}
function Update-RetiredPublishProfile($Config) {
    if ($Config.Applications -is [array]) {
        $Config.Applications = @($Config.Applications | ForEach-Object {
            switch ($_) { 'WpfViewer' { 'AvaloniaViewer' } 'WpfLogViewer' { 'AvaloniaLogViewer' } default { $_ } }
        } | Select-Object -Unique)
    }
    if ($Config.Versions -is [pscustomobject]) {
        $Config.Versions.PSObject.Properties.Remove('WpfViewer')
        $Config.Versions.PSObject.Properties.Remove('WpfLogViewer')
        $Config.Versions.PSObject.Properties.Remove('Transition')
    }
    $Config.PSObject.Properties.Remove('TransitionOutputFormat')
    if ($Config.Extras -is [array] -and 'Transition' -in $Config.Extras) {
        $Config.Extras = @($Config.Extras | Where-Object { $_ -ne 'Transition' })
        if (!$Config.Extras.Count -and !$Config.Applications.Count) { $Config.Extras = @('UpdateManifest') }
    }
    if ($Config.Extras -is [array] -and 'WpfMigration' -in $Config.Extras) {
        $Config.Extras = @($Config.Extras | ForEach-Object { if ($_ -eq 'WpfMigration') { 'UpdateManifest' } else { $_ } } | Select-Object -Unique)
    }
    if ($Config.IncludeReleaseExtras -is [bool] -and $Config.IncludeReleaseExtras) {
        $Config.IncludeReleaseExtras = $false
        $Config.Extras = @((@($Config.Extras) + @('Explorer','UpdateManifest')) | Select-Object -Unique)
    }
}
function Read-PublishConfiguration([string]$Path, [string]$Profile) {
    $store=Read-PublishProfileStore $Path
    if (!$Profile) { $Profile=$store.ActiveProfile }
    Assert-PublishProfileName $Profile
    $entry=$store.Profiles.PSObject.Properties[$Profile]
    if ($null -eq $entry) { throw "Publish profile not found: $Profile" }
    Write-Host "Publish profile: $Profile ($Path)"
    return ($entry.Value | ConvertTo-Json -Depth 6 | ConvertFrom-Json)
}
function Save-PublishConfiguration($Config,[string]$Path,[string]$Profile,[bool]$MakeActive=$true) {
    Assert-PublishConfiguration $Config
    $store=Read-PublishProfileStore $Path
    if (!$Profile) { $Profile=$store.ActiveProfile }
    Assert-PublishProfileName $Profile
    $store.Profiles | Add-Member -NotePropertyName $Profile -NotePropertyValue $Config -Force
    if($MakeActive){$store.ActiveProfile=$Profile}
    if (@($store.Profiles.PSObject.Properties).Count -gt 32) { throw 'At most 32 publish profiles are supported.' }
    Write-PublishProfileStore $store $Path
}
function Set-PublishUiLanguage([string]$Path,[ValidateSet('en','de')][string]$Language) {
    $store = Read-PublishProfileStore $Path
    $store.UiLanguage = $Language.ToLowerInvariant()
    Write-PublishProfileStore $store $Path
}
function Write-PublishProfileStore($store,[string]$Path) {
    $json=$store | ConvertTo-Json -Depth 8
    if ([Text.Encoding]::UTF8.GetByteCount($json) -gt 65536) { throw 'Publish configuration exceeds 64 KiB.' }
    $full=[IO.Path]::GetFullPath($Path)
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($full)) | Out-Null
    $temporary=$full+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
    try {
        [IO.File]::WriteAllText($temporary,$json,[Text.UTF8Encoding]::new($false))
        Move-Item -LiteralPath $temporary -Destination $full -Force
    } finally { if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary -Force} }
}
function Set-PublishStartProfile([string]$Path,[string]$Profile) {
    Assert-PublishProfileName $Profile
    $store=Read-PublishProfileStore $Path
    $entry=$store.Profiles.PSObject.Properties[$Profile]
    if($null -eq $entry){throw "Publish profile not found: $Profile"}
    Save-PublishConfiguration $entry.Value $Path $Profile $true
}
function Invoke-PublishConfiguration($Config,[string]$RepositoryRoot,[string]$Version,[switch]$BestEffort) {
    Assert-PublishConfiguration $Config
    $runtimeVariants=@($(if($Config.WithoutDotNet){$false});$(if($Config.WithDotNet){$true}))
    $canPromptForTestCopy = !$env:CI -and [Environment]::UserInteractive -and
        $Host.Name -eq 'ConsoleHost' -and ![Console]::IsInputRedirected
    $matrix = $Config.TargetOutputs
    $selectedTargets = if ($null -eq $matrix) { $Config.RuntimeIdentifiers } else {
        foreach ($entry in $matrix.PSObject.Properties) {
            if ($entry.Value.WithDotNet -ne 'Off' -or $entry.Value.WithoutDotNet -ne 'Off') { $entry.Name }
        }
    }
    $remoteTargets = @{ Linux=@(); MacOS=@() }
    $runnableTargets = @(foreach ($target in $selectedTargets) {
        if ($BestEffort -and $IsLinux -and $target -like '*-appimage' -and !$Config.InstallLocalTools -and
            !(Get-Command appimagetool -CommandType Application -ErrorAction SilentlyContinue)) {
            Write-Warning "Skipping $target because appimagetool is unavailable."
            continue
        }
        $builder = if ($target -like 'linux-*' -and !$IsLinux) { 'Linux' } elseif ($target -like 'osx-*' -and !$IsMacOS) { 'MacOS' }
        if ($builder -and $Config.SshBuilders.$builder -and $Config.SshBuilders."${builder}TestEnabled" -and $Config.SshBuilders."${builder}TestDirectory") {
            $remoteTargets[$builder] += $target
            continue
        }
        if (($target -like '*-appimage' -and !$IsLinux) -or ($target -match '-(dmg|app)$' -and !$IsMacOS)) {

            if ($Config.SshBuilders.$builder) {
                $remoteTargets[$builder] += $target
            } else {
                Write-Warning "Skipping $target. Configure an SSH build host for $builder or run the profile there."
            }
            continue
        }
        $target
    })
    if (!$runnableTargets.Count -and !$remoteTargets.Linux.Count -and !$remoteTargets.MacOS.Count -and !$Config.Extras.Count -and !$Config.DockerTest.Enabled) { throw 'The selected profile has no build targets for this host.' }
    $projects = Get-PublishVersionProjects
    $versions = @{}
    if (Test-Path -LiteralPath (Join-Path $RepositoryRoot 'src/NxFileViewer/NxFileViewer.csproj')) {
        $versions = Get-PublishProjectVersions $RepositoryRoot
        foreach ($key in $projects.Keys) {
            $override = if ($null -ne $Config.Versions) { $Config.Versions.PSObject.Properties[$key] }
            if ($Version -and $key -ne 'Explorer') { $versions[$key] = $Version }
            elseif ($override) { $versions[$key] = $override.Value }
        }
    }
    $firmwareBuilt=$false
    foreach($framework in @('Avalonia')) {
        $apps=@()
        if(($framework+'Viewer') -in $Config.Applications){$apps+='Viewer'}
        if(($framework+'LogViewer') -in $Config.Applications){$apps+='LogViewer'}
        if(!$apps.Count){continue}
        $targets = $runnableTargets
        if (!$targets.Count) { continue }
        $rids = @($targets -replace '-(exe|appimage|dmg|app)$' | Select-Object -Unique)
        $options=@{OutputDirectory=$Config.OutputDirectory;Applications=$apps;RuntimeIdentifiers=$rids;RuntimeVariants=$runtimeVariants;AllTargets=$true;NoCopy=$true;SkipFirmwareHashes=(!$Config.FirmwareHashes -or $firmwareBuilt)}
        if ($versions.Count) {
            $options.Version = $versions[$framework+'Viewer']
            $options.ApplicationVersions = @{}
            foreach ($app in $apps) { $options.ApplicationVersions[$projects[$framework+$app]] = $versions[$framework+$app] }
        } elseif ($Version) { $options.Version=$Version }
        if ($null -ne $matrix) {
            $options.RuntimeVariants = @($false,$true)
            $options.TargetOutputs = $matrix
        } elseif (!$Config.CreateZipArchives) { $options.ExecutableOnly=$true }
        $options.FormatTargets = $targets
        if ($framework -eq 'Avalonia') { $options.SkipAvaloniaZipMetadata = $true }
        if ($Config.CopyExecutables -and ![string]::IsNullOrWhiteSpace($Config.CopyDirectory)) {
            $copyVariant = if ($Config.CopyWithDotNet) { 'WithDotNet' } else { 'WithoutDotNet' }
            $copyTargets = @($targets | Where-Object { $null -eq $matrix -or $matrix.$_.$copyVariant -ne 'Off' })
            $variantSelected = $null -ne $matrix -or $Config.$copyVariant
            if ($variantSelected -and $Config.CopyRuntimeIdentifier -in ($copyTargets -replace '-(exe|appimage|dmg|app)$')) {
                $options.NoCopy=$false
                $options.CopyTo=$Config.CopyDirectory
                $options.CopyRuntime=$Config.CopyRuntimeIdentifier
                $options.CopyRuntimeIncludesDotNet=$Config.CopyWithDotNet
                if ($canPromptForTestCopy) { $options.WaitForTestCopy = $true }
                if ($Config.CopyNativeFormat) { $options.CopyNativeFormat = $Config.CopyNativeFormat }
            } else {
                Write-Warning "Skipping the local test copy: select $($Config.CopyRuntimeIdentifier) ($copyVariant) in the build matrix."
            }
        }
        if ($Config.InstallLocalTools) {
            & (Join-Path $RepositoryRoot 'tools/Install-PublishLocalTools.ps1') -RepositoryRoot $RepositoryRoot -AppImage:([bool]($targets -like '*-appimage'))
        }
        & (Join-Path $RepositoryRoot 'tools/Publish-Applications.ps1') -Framework $framework @options
        if(($null -ne $matrix -or $Config.CreateZipArchives) -and $Config.FirmwareHashes){$firmwareBuilt=$true}
    }
    foreach ($builder in @('Linux','MacOS')) {
        if (!$remoteTargets[$builder].Count -or !$Config.Applications.Count) { continue }
        $remoteMatrix = [ordered]@{}
        $sourceMatrix = Get-PublishOutputMatrix $Config
        foreach ($target in $remoteTargets[$builder]) { $remoteMatrix[$target] = $sourceMatrix.$target }
        $remoteConfig = New-PublishConfiguration
        $remoteConfig.Applications = $Config.Applications
        $remoteConfig.RuntimeIdentifiers = @($remoteMatrix.Keys)
        $remoteConfig.TargetOutputs = [pscustomobject]$remoteMatrix
        $remoteConfig.OutputDirectory = 'out'
        $remoteConfig.FirmwareHashes = $Config.FirmwareHashes -and !$firmwareBuilt
        if ($Config.Versions) { $remoteConfig.Versions = $Config.Versions }
        $testDirectory = $Config.SshBuilders."${builder}TestDirectory"
        if ($Config.SshBuilders."${builder}TestEnabled" -and ![string]::IsNullOrWhiteSpace($testDirectory)) {
            $remoteConfig.CopyExecutables = $true
            $remoteConfig.CopyDirectory = $testDirectory
            $testFormat = $Config.SshBuilders."${builder}TestFormat"
            if (!$testFormat -and $builder -eq 'MacOS') { $testFormat = 'Dmg' }
            if ($testFormat -in @('AppImage','App','Dmg')) { $remoteConfig.CopyNativeFormat = $testFormat }
        }
        $platform = if ($builder -eq 'MacOS') { 'Darwin' } else { 'Linux' }
        $localOutput = if ([IO.Path]::IsPathRooted($Config.OutputDirectory)) { $Config.OutputDirectory } else {
            Join-Path $RepositoryRoot $Config.OutputDirectory
        }
        $protectedPassword = $Config.SshBuilders."${builder}Password"
        $workDirectory = $Config.SshBuilders."${builder}WorkDirectory"
        $hostKey = $Config.SshBuilders."${builder}HostKey"
        $testDotNet = $Config.SshBuilders."${builder}TestDotNet"
        if (!$testDotNet) { $testDotNet = 'Auto' }
        $testArchitecture = $Config.SshBuilders."${builder}TestArchitecture"
        if (!$testArchitecture) { $testArchitecture = 'Auto' }
        & (Join-Path $RepositoryRoot 'tools/Publish-Ssh.ps1') -InstallMissingTools:([bool]$Config.InstallSshTools) -ProtectedPassword $protectedPassword -HostKey $hostKey -TestDotNet $testDotNet -TestArchitecture $testArchitecture -WaitForTestCopy:($canPromptForTestCopy -and $remoteConfig.CopyExecutables) -WorkDirectory $workDirectory -RepositoryRoot $RepositoryRoot -Destination $Config.SshBuilders.$builder -Platform $platform -BuildConfig $remoteConfig -OutputDirectory $localOutput -Version $Version
        if ($remoteConfig.FirmwareHashes) { $firmwareBuilt = $true }
    }
    if ($Config.DockerTest.Enabled) {
        $dockerHost = if ($Config.DockerTest.Host) { $Config.DockerTest.Host } else { $Config.SshBuilders.Linux }
        $dockerOptions = @{
            RepositoryRoot=$RepositoryRoot; Destination=$dockerHost; Platform='Linux'; BuildConfig=(New-PublishConfiguration)
            OutputDirectory=$Config.OutputDirectory; DockerTag=$Config.DockerTest.Tag; DockerVariant=$Config.DockerTest.Variant
        }
        if ($dockerHost -ceq $Config.SshBuilders.Linux) {
            $dockerOptions.WorkDirectory = $Config.SshBuilders.LinuxWorkDirectory
            if (!$Config.DockerTest.Authentication -or $Config.DockerTest.Authentication -eq 'Auto') {
                $dockerOptions.ProtectedPassword = $Config.SshBuilders.LinuxPassword
                $dockerOptions.HostKey = $Config.SshBuilders.LinuxHostKey
            }
        }
        if ($Config.DockerTest.Authentication -eq 'Password') { $dockerOptions.ProtectedPassword = $Config.DockerTest.Password }
        if ($Config.DockerTest.HostKey) { $dockerOptions.HostKey = $Config.DockerTest.HostKey }
        if ($Config.DockerTest.LocalGhcrTag) { $dockerOptions.DockerLocalGhcrTag = $true }
        & (Join-Path $RepositoryRoot 'tools/Publish-Ssh.ps1') @dockerOptions
    }
    if ($Config.Extras.Count) {
        $extraOptions = @{ OutputDirectory=$Config.OutputDirectory }
        if (@($selectedTargets).Count) {
            $extraOptions.ExtraWindowsArchitectures = @($selectedTargets |
                Where-Object { $_ -like 'win-*' } | ForEach-Object { ($_ -split '-')[1] } | Select-Object -Unique)
        }
        if ($versions.Explorer) { $extraOptions.ExplorerPackageVersion = $versions.Explorer }
        $metadataExtras = @(foreach ($extra in @('UpdateManifest','AvaloniaZipMetadata','UpdateCompatibility','CompatibilityWin40','CompatibilityWpf41','CompatibilityAvaloniaBeta1')) {
            if ($extra -in $Config.Extras -or ($extra -eq 'UpdateManifest' -and 'Updater' -in $Config.Extras)) { $extra }
        })
        foreach ($extra in @('Explorer','Metadata')) {
            $selectedExtras = if ($extra -eq 'Metadata') { $metadataExtras } elseif ($extra -in $Config.Extras) { @($extra) }
            if (!$selectedExtras) { continue }
            if ($BestEffort -and $extra -eq 'Explorer' -and [Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
                Write-Warning 'Skipping the Explorer package because it requires Windows.'
                continue
            }
            $extraOptions.Extras = @($selectedExtras)
            $outputFormat = "${extra}OutputFormat"
            if ($extra -ne 'Metadata' -and $Config.$outputFormat) { $extraOptions[$outputFormat] = $Config.$outputFormat }
            $extraOptions.Version = $versions.AvaloniaViewer
            if ($extra -eq 'Metadata') {
                $extraOptions.AvaloniaUpdateVersions = @{
                    'NxFileViewerFork'=$versions.AvaloniaViewer
                    'NxFileViewerFork.LogViewer'=$versions.AvaloniaLogViewer
                }
                if ($Config.Applications.Count) {
                    $extraOptions.UpdateFrameworks = @(foreach ($framework in @('Avalonia')) {
                        if ($Config.Applications -like "$framework*") { $framework }
                    })
                }
            }
            try {
                & (Join-Path $RepositoryRoot 'Publish.ps1') @extraOptions
            } catch {
                if (!$BestEffort -or $extra -ne 'Explorer') { throw }
                Write-Warning "Could not build the Explorer ZIP: $($_.Exception.Message)"
            }
            $extraOptions.Remove($outputFormat)
        }
    }
}

function Get-PublishAutoStartRemaining([double]$ElapsedSeconds, [bool]$HasInput) {
    if ($HasInput) { return -1 }
    return [int][Math]::Max(0, [Math]::Ceiling(10 - $ElapsedSeconds))
}
# GetNewClosure runs event handlers in a dynamic module. Expose the helper graph
# through module-bound methods so callbacks never depend on the caller's scope.
function New-PublishGuiApi {
    $definitions=@{}
    foreach($name in @('New-PublishConfiguration','Get-ViewerProjectPath','Get-PublishVersionProjects','Set-PublishProjectVersions','Protect-PublishSshPassword','Read-PublishSshPassword','Get-PublishFormatTargets','Get-PublishOutputMatrix','New-DefaultPublishProfile','Add-DefaultPublishProfile','Assert-PublishConfiguration','Assert-PublishProfileName','Read-PublishProfileStore','Update-RetiredPublishProfile','Read-PublishConfiguration','Save-PublishConfiguration','Write-PublishProfileStore','Set-PublishUiLanguage','Set-PublishStartProfile')) {
        $definitions[$name]=(Get-Command $name -CommandType Function -ErrorAction Stop).Definition
    }
    New-Module -AsCustomObject -ArgumentList $definitions -ScriptBlock {
        param($Definitions)
        foreach($name in $Definitions.Keys) { Set-Item -Path ("Function:"+$name) -Value ([scriptblock]::Create($Definitions[$name])) }
        function GetOutputMatrix($Config) { Get-PublishOutputMatrix $Config }
        function ProtectSshPassword([string]$Password) { Protect-PublishSshPassword $Password }
        function ReadSshPassword([string]$ProtectedPassword) { Read-PublishSshPassword $ProtectedPassword }
        function NewConfiguration { New-PublishConfiguration }
        function ValidateConfiguration($Config) { Assert-PublishConfiguration $Config }
        function WriteProjectVersions([string]$RepositoryRoot,$Versions) { Set-PublishProjectVersions $RepositoryRoot $Versions }
        function ReadConfiguration([string]$Path,[string]$Profile) { Read-PublishConfiguration $Path $Profile }
        function SaveConfiguration($Config,[string]$Path,[string]$Profile) { Save-PublishConfiguration $Config $Path $Profile $false }
        function SetStartProfile([string]$Path,[string]$Profile) { Set-PublishStartProfile $Path $Profile }
        function SetUiLanguage([string]$Path,[string]$Language) { Set-PublishUiLanguage $Path $Language }
        Export-ModuleMember -Function ProtectSshPassword,ReadSshPassword,GetOutputMatrix,NewConfiguration,ValidateConfiguration,WriteProjectVersions,ReadConfiguration,SaveConfiguration,SetStartProfile,SetUiLanguage
    }
}

function Show-PublishVersionDialog($Owner, $GuiApi, $ProjectVersions, $ProfileVersions, $BuildVersions, $VersionLabels, [string]$RepositoryRoot, $Translate={ param($Text) $Text }) {
    $dialog = New-Object System.Windows.Forms.Form
    $dialog.Text = & $Translate 'Programmversionen bearbeiten'
    $dialog.StartPosition = 'CenterParent'
    $dialog.ClientSize = New-Object System.Drawing.Size(755, 342)
    $dialog.FormBorderStyle = 'FixedDialog'
    $dialog.MaximizeBox = $false
    $dialog.MinimizeBox = $false

    $columns = @(
        @{ Title='Projektdateien'; IsProject=$true; Values=$ProjectVersions; Fields=@{}; X=177 }
        @{ Title='Nur dieses Profil'; Values=$ProfileVersions; Fields=@{}; X=365 }
        @{ Title='Nur dieser Build'; Values=$BuildVersions; Fields=@{}; X=553 }
    )
    foreach ($column in $columns) {
        $header = New-Object System.Windows.Forms.Label
        $header.Text = & $Translate $column.Title
        $header.SetBounds($column.X, 14, 178, 24)
        $dialog.Controls.Add($header)
    }
    $y = 40
    foreach ($key in $VersionLabels.Keys) {
        $label = New-Object System.Windows.Forms.Label
        $label.Text = $VersionLabels[$key]
        $label.SetBounds(16, $y+3, 155, 24)
        $dialog.Controls.Add($label)
        foreach ($column in $columns) {
            $field = New-Object System.Windows.Forms.TextBox
            $field.Text = $column.Values[$key]
            $field.SetBounds($column.X, $y, 178, 26)
            $dialog.Controls.Add($field)
            $column.Fields[$key] = $field
        }
        $y += 31
    }

    $hint = New-Object System.Windows.Forms.Label
    $hint.Text = (& $Translate 'Leere Profil- und Build-Felder erben die Version. Build hat Vorrang vor Profil und Projekt.') + "`r`n" +
        (& $Translate "Projektdateien werden beim Uebernehmen geschrieben. Profilwerte mit 'Profil speichern' sichern.")
    $hint.SetBounds(16, 231, 715, 42)
    $dialog.Controls.Add($hint)
    $status = New-Object System.Windows.Forms.Label
    $status.SetBounds(16, 276, 715, 24)
    $dialog.Controls.Add($status)
    $apply = New-Object System.Windows.Forms.Button
    $apply.Text = & $Translate 'Uebernehmen'
    $apply.SetBounds(491, 302, 110, 30)
    $dialog.Controls.Add($apply)
    $dialog.AcceptButton = $apply
    $cancel = New-Object System.Windows.Forms.Button
    $cancel.Text = & $Translate 'Abbrechen'
    $cancel.SetBounds(621, 302, 110, 30)
    $cancel.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
    $dialog.Controls.Add($cancel)
    $dialog.CancelButton = $cancel

    $apply.Add_Click({
        try {
            $results = foreach ($column in $columns) {
                $config = $GuiApi.NewConfiguration()
                foreach ($key in $VersionLabels.Keys) {
                    $value = $column.Fields[$key].Text.Trim()
                    $include = if ($column.IsProject) { $value -cne [string]$ProjectVersions[$key] } else { $value -ne '' }
                    if ($include) {
                        $config.Versions | Add-Member -NotePropertyName $key -NotePropertyValue $value
                    }
                }
                $GuiApi.ValidateConfiguration($config)
                $config.Versions
            }
            if (@($results[0].PSObject.Properties).Count) {
                $GuiApi.WriteProjectVersions($RepositoryRoot, $results[0])
                foreach ($property in $results[0].PSObject.Properties) {
                    $ProjectVersions[$property.Name] = $property.Value
                }
            }
            $dialog.Tag = @{ Profile=$results[1]; Build=$results[2] }
            $dialog.DialogResult = [System.Windows.Forms.DialogResult]::OK
        } catch {
            $status.Text = $_.Exception.GetBaseException().Message
        }
    }.GetNewClosure())
    try {
        if ($dialog.ShowDialog($Owner) -eq [System.Windows.Forms.DialogResult]::OK) { return $dialog.Tag }
    } finally {
        $dialog.Dispose()
    }
}

function Show-PublishWorkflowDialog($Owner, [string]$RepositoryRoot, $Translate={ param($Text) $Text }) {
    . (Join-Path $RepositoryRoot 'tools/Publish-WorkflowTargets.ps1')
    $paths = @{
        BUILD_TARGETS = Join-Path $RepositoryRoot '.github/workflows/build.yml'
        RELEASE_TARGETS = Join-Path $RepositoryRoot '.github/workflows/release.yml'
        PRERELEASE_TARGETS = Join-Path $RepositoryRoot '.github/workflows/release.yml'
    }
    $sources = @{}
    foreach ($path in ($paths.Values | Select-Object -Unique)) { $sources[$path] = [IO.File]::ReadAllText($path) }
    $targets = @(Get-WorkflowPublishTargets)
    $columns = [ordered]@{ BUILD_TARGETS='Build'; RELEASE_TARGETS='Release'; PRERELEASE_TARGETS='Prerelease' }
    $dialog = New-Object System.Windows.Forms.Form
    $dialog.Text = & $Translate 'GitHub-Workflows bearbeiten'
    $dialog.StartPosition = 'CenterParent'
    $dialog.ClientSize = New-Object System.Drawing.Size(955, 605)
    $dialog.FormBorderStyle = 'FixedDialog'
    $dialog.MaximizeBox = $false
    $dialog.MinimizeBox = $false
    $table = New-Object System.Windows.Forms.Panel
    $table.SetBounds(0,0,950,552)
    $table.AutoScroll = $true
    $dialog.Controls.Add($table)
    $fields = @{}
    $initial = @{}
    $initialRunners = @{}
    $runnerFields = @{}
    $platforms = @(Get-WorkflowPublishPlatforms)
    $hint = New-Object System.Windows.Forms.Label
    $hint.Text = & $Translate 'Runner-Labels mit Komma trennen. Beispiel: self-hosted, macOS, X64, self-macos'
    $hint.SetBounds(15, 42, 180, 80)
    $table.Controls.Add($hint)
    $x = 300
    try {
        foreach ($key in $columns.Keys) {
            $path = $paths[$key]
            $selection = (Get-WorkflowTargetBlock $sources[$path] $key).Value
            $runnerKey = $key -replace '_TARGETS$', '_RUNNERS'
            $runnerSelection = (Get-WorkflowTargetBlock $sources[$path] $runnerKey).Value
            $null = Get-WorkflowPublishMatrix $selection $runnerSelection
            $configuredRunners = Get-WorkflowRunnerLabels $runnerSelection
            $enabled = @(Get-WorkflowPublishSelection $selection)
            $initial[$key] = @($targets | Where-Object { $_ -in $enabled })
            $header = New-Object System.Windows.Forms.Label
            $header.Text = $columns[$key]
            $header.TextAlign = 'MiddleCenter'
            $header.SetBounds($x, 12, 200, 24)
            $table.Controls.Add($header)
            $runnerFields[$key] = @{}
            $initialRunners[$key] = @(for ($i=0; $i -lt $platforms.Count; $i++) {
                $platform = $platforms[$i]
                $field = New-Object System.Windows.Forms.TextBox
                $field.SetBounds($x, (40+27*$i), 198, 24)
                $field.AccessibleName = "$($columns[$key]): $($platform.platform) Runner"
                $field.Text = if ($configuredRunners[$platform.platform]) { $configuredRunners[$platform.platform] -join ', ' } else { $platform.os }
                $runnerFields[$key][$platform.platform] = $field
                $table.Controls.Add($field)
                "$($platform.platform) $($field.Text)"
            })
            $fields[$key] = @{}
            for ($i=0; $i -lt $targets.Count; $i++) {
                $target = $targets[$i]
                $check = New-Object System.Windows.Forms.CheckBox
                $check.SetBounds(($x+88), (130+26*$i), 23, 24)
                $check.AccessibleName = "$($columns[$key]): $target"
                $check.Checked = $target -in $enabled
                $table.Controls.Add($check)
                $fields[$key][$target] = $check
            }
            $x += 207
        }
        for ($i=0; $i -lt $platforms.Count; $i++) {
            $label = New-Object System.Windows.Forms.Label
            $label.Text = "$($platforms[$i].platform) Runner"
            $label.SetBounds(202, (43+27*$i), 95, 24)
            $table.Controls.Add($label)
        }
        for ($i=0; $i -lt $targets.Count; $i++) {
            $target = $targets[$i] -creplace ' without-net$', (' / ' + (& $Translate 'ohne .NET')) -creplace ' with-net$', (' / ' + (& $Translate 'mit .NET'))
            $target = $target -creplace ' arch ', (' / ' + (& $Translate 'Architektur') + ': ') -creplace ' app /', ' / App (ZIP) /' -creplace ' dmg /', ' / DMG /' -creplace ' appimage /', ' / AppImage /' -creplace ' zip /', (' / ' + (& $Translate 'Programm-ZIP') + ' /')
            $target = switch ($target) {
                'compatibility win40' { '4.0.0-beta.1 bis 4.0.x / Windows-Hilfsupdater' }
                'compatibility wpf41' { '4.1.0-beta1 bis 4.1.2-beta1 / WPF-ZIPs' }
                'compatibility avalonia-beta1' { '4.1.2-beta1 / Avalonia-ZIPs' }
                default { $target }
            }
            $label = New-Object System.Windows.Forms.Label
            $label.Text = & $Translate $target
            $label.SetBounds(15, (133+26*$i), 275, 24)
            $table.Controls.Add($label)
        }
        $save = New-Object System.Windows.Forms.Button
        $save.Text = & $Translate 'YAML speichern'
        $save.DialogResult = 'OK'
        $save.SetBounds(665, 559, 130, 32)
        $dialog.Controls.Add($save)
        $dialog.AcceptButton = $save
        $cancel = New-Object System.Windows.Forms.Button
        $cancel.Text = & $Translate 'Abbrechen'
        $cancel.DialogResult = 'Cancel'
        $cancel.SetBounds(805, 559, 130, 32)
        $dialog.Controls.Add($cancel)
        $dialog.CancelButton = $cancel
        while ($dialog.ShowDialog($Owner) -eq 'OK') {
            try {
                $selected = @{}
                foreach ($key in $columns.Keys) {
                    $selected[$key] = @($targets | Where-Object { $fields[$key][$_].Checked })
                    if (!$selected[$key].Count) { throw ((& $Translate '{0}: mindestens ein Ziel auswaehlen.') -f $columns[$key]) }
                }
                $updates = @{}
                foreach ($key in $columns.Keys) {
                    $runnerEntries = @(foreach ($platform in $platforms) {
                        $labels = $runnerFields[$key][$platform.platform].Text.Trim()
                        if (!$labels) { $labels = $platform.os }
                        "$($platform.platform) $labels"
                    })
                    $targetsChanged = ($selected[$key] -join '|') -cne ($initial[$key] -join '|')
                    $runnersChanged = ($runnerEntries -join '|') -cne ($initialRunners[$key] -join '|')
                    if (!$targetsChanged -and !$runnersChanged) { continue }
                    $path = $paths[$key]
                    $runnerKey = $key -replace '_TARGETS$', '_RUNNERS'
                    if (!$updates.ContainsKey($path)) { $updates[$path] = [IO.File]::ReadAllText($path) }
                    if ($targetsChanged) { $updates[$path] = Set-WorkflowTargetBlock $updates[$path] $key $selected[$key] }
                    $null = Get-WorkflowPublishMatrix (Get-WorkflowTargetBlock $updates[$path] $key).Value ($runnerEntries -join "`n")
                    if ($runnersChanged) { $updates[$path] = Set-WorkflowListBlock $updates[$path] $runnerKey $runnerEntries }
                }
                foreach ($path in $updates.Keys) { [IO.File]::WriteAllText($path, $updates[$path]) }
                return $true
            } catch {
                [void][System.Windows.Forms.MessageBox]::Show($dialog, $_.Exception.GetBaseException().Message, $dialog.Text)
            }
        }
        return $false
    } finally {
        $dialog.Dispose()
    }
}
function Show-PublishConfigurationMenu($Config,[string]$ConfigPath,[string]$Profile,[string]$RepositoryRoot,[string]$Version) {
    if([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT){throw '-Gui requires Windows. Edit publish.ps1.conf or use command-line selectors on other platforms.'}
    $guiApi=New-PublishGuiApi
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    $form=New-Object System.Windows.Forms.Form
    $profileStore = Read-PublishProfileStore $ConfigPath
    $locale = @{ Language=$profileStore.UiLanguage }
    $english = Import-PowerShellDataFile -LiteralPath (Join-Path $RepositoryRoot 'tools/Publish-UiText.psd1')
    $translate = {
        param([string]$Text)
        if ($locale.Language -eq 'en' -and $english.ContainsKey($Text)) { return $english[$Text] }
        return $Text
    }.GetNewClosure()
    $form.Text='NxFileViewer - Publish'
    $form.StartPosition='CenterScreen';$form.AutoScroll=$true
    function Add-Label($Text,$X,$Y,$Width=310) {
        $control=New-Object System.Windows.Forms.Label
        $control.Text=$Text;$control.Tag=$Text;$control.SetBounds($X,$Y,$Width,24);$form.Controls.Add($control)
    }
    function Add-Check($Text,$X,$Y,$Checked) {
        $control=New-Object System.Windows.Forms.CheckBox
        $control.Text=$Text;$control.Tag=$Text;$control.SetBounds($X,$Y,268,26);$control.Checked=$Checked;$form.Controls.Add($control);return $control
    }
    function Add-Text($Text,$X,$Y,$Width=490) {
        $control=New-Object System.Windows.Forms.TextBox
        $control.Text=$Text;$control.SetBounds($X,$Y,$Width,26);$form.Controls.Add($control);return $control
    }

    Add-Label 'Anwendungen' 16 70 278
    Add-Label 'Ziel / Dateiformat' 304 70 120
    Add-Label 'Mit .NET' 424 70 102
    Add-Label 'Ohne .NET' 534 70 102
    Add-Label 'Release-Zusaetze' 656 70 332
    $applicationNames = Get-PublishApplicationNames
    $applications=New-Object System.Windows.Forms.CheckedListBox
    $applications.SetBounds(16,94,268,80);$applications.CheckOnClick=$true
    foreach($item in $applicationNames.Keys){[void]$applications.Items.Add($applicationNames[$item],($item -in $Config.Applications))}
    $form.Controls.Add($applications)
    $matrixRows = [ordered]@{}
    $outputModes = [ordered]@{ Off='Aus'; Zip='ZIP'; Folder='Ordner'; Both='ZIP + Ordner' }
    $outputModeIndexes = @{ Off=0; Zip=1; Folder=2; Both=3 }
    $rowTop = 94
    $matrixTargets = @((New-PublishConfiguration).RuntimeIdentifiers) + @('linux-arm') + @(Get-PublishFormatTargets | Where-Object { $_ -notlike '*-exe' })
    foreach ($target in $matrixTargets) {
        $label = switch -Wildcard ($target) {
            'win-*' { "$target-exe" }
            '*-appimage' { $target }
            '*-dmg' { $target }
            '*-app' { $target }
            'linux-arm' { 'linux-arm-bin (ARM32)' }
            default { "$target-bin" }
        }
        Add-Label $label 304 ($rowTop+2) 120
        $row = @{}
        $x = 424
        foreach ($variant in @('WithDotNet','WithoutDotNet')) {
            $field = New-Object System.Windows.Forms.ComboBox
            $field.SetBounds($x,$rowTop,102,24)
            $field.DropDownStyle = 'DropDownList'
            foreach ($mode in $outputModes.Values) { [void]$field.Items.Add($mode) }
            $field.AccessibleName = "$label $(if ($variant -eq 'WithDotNet') { 'mit .NET' } else { 'ohne .NET' })"
            $form.Controls.Add($field)
            $row[$variant] = $field
            $x += 110
        }
        $matrixRows[$target] = $row
        $rowTop += 23
    }
    $loadMatrix = {
        param($Value)
        $matrix = $guiApi.GetOutputMatrix($Value)
        foreach ($target in $matrixRows.Keys) {
            foreach ($variant in @('WithDotNet','WithoutDotNet')) {
                $mode = $matrix.$target.$variant
                $matrixRows[$target][$variant].SelectedIndex = $(if ($mode) { $outputModeIndexes[$mode] } else { 0 })
            }
        }
    }.GetNewClosure()
    & $loadMatrix $Config
    $extras=New-Object System.Windows.Forms.CheckedListBox
    $extras.CheckOnClick=$true
    $extras.IntegralHeight=$false
    $extraPackageFields = [ordered]@{}
    $extraPackageTop = 94
    foreach ($extra in @('Explorer')) {
        Add-Label $extra 656 ($extraPackageTop+2) 155
        $field = New-Object System.Windows.Forms.ComboBox
        $field.SetBounds(812,$extraPackageTop,176,24)
        $field.DropDownStyle = 'DropDownList'
        $field.AccessibleName = "$extra Ausgabe"
        foreach ($mode in $outputModes.Values) { [void]$field.Items.Add($mode) }
        $form.Controls.Add($field)
        $extraPackageFields[$extra] = $field
        $extraPackageTop += 26
    }
    $loadExtraPackageFormats = {
        param($Value)
        foreach ($extra in $extraPackageFields.Keys) {
            $mode = 'Off'
            if ($Value.IncludeReleaseExtras -or $extra -in $Value.Extras) {
                $format = $Value."${extra}OutputFormat"
                $mode = if ($format) { $format } else { 'Zip' }
            }
            $extraPackageFields[$extra].SelectedIndex = $outputModeIndexes[$mode]
        }
    }.GetNewClosure()
    & $loadExtraPackageFormats $Config
    $extraItems = [ordered]@{
        'Updatemanifest' = 'Updatemanifest'
        '4.0.0-beta.1 bis 4.0.x: Windows-Hilfsupdater' = 'CompatibilityWin40'
        '4.1.0-beta1 bis 4.1.2-beta1: WPF-ZIPs' = 'CompatibilityWpf41'
        '4.1.2-beta1: Avalonia-ZIPs' = 'CompatibilityAvaloniaBeta1'
        'Avalonia-JSON je ZIP' = 'AvaloniaZipMetadata'
        'Firmware-Hash-ZIP' = $null
    }
    $extraChecks = {
        param($Value)
        foreach ($item in $extraItems.Keys) {
            if ($null -eq $extraItems[$item]) { [bool]$Value.FirmwareHashes }
            elseif ($extraItems[$item] -like 'Compatibility*') { $extraItems[$item] -in $Value.Extras -or 'UpdateCompatibility' -in $Value.Extras }
            elseif ($extraItems[$item] -eq 'AvaloniaZipMetadata') { 'AvaloniaZipMetadata' -in $Value.Extras }
            else { $Value.IncludeReleaseExtras -or $extraItems[$item] -in $Value.Extras -or ($item -eq 'Updatemanifest' -and 'Updater' -in $Value.Extras) }
        }
    }.GetNewClosure()
    $checkedExtras = @(& $extraChecks $Config)
    $index = 0
    foreach ($item in $extraItems.Keys) {
        [void]$extras.Items.Add($item, $checkedExtras[$index])
        $index++
    }
    $extras.SetBounds(656,($extraPackageTop+4),332,($extras.Items.Count * $extras.ItemHeight + 6))
    $form.Controls.Add($extras)
    $extraNotesTop = $extras.Bottom + 5
    Add-Label 'Explorer: Windows x64/ARM64' 656 $extraNotesTop 332
    Add-Label 'Update-Dateien verwenden vorhandene ZIPs.' 656 ($extraNotesTop+20) 332
    Add-Label 'AppImage auf Linux, DMG auf macOS bauen' 304 ($rowTop+4) 332

    $foldersTop = [Math]::Max($rowTop+32, $extraNotesTop+68)
    Add-Label 'Ausgabeordner' 16 $foldersTop 460
    $output=Add-Text $Config.OutputDirectory 16 ($foldersTop+22) 460
    $versionsTop = $foldersTop + 58
    Add-Label 'Versionsuebersicht' 16 $versionsTop 200
    $editVersions = New-Object System.Windows.Forms.Button
    $editVersions.Text = 'Versionen bearbeiten...'
    $editVersions.SetBounds(788, ($versionsTop-4), 200, 26)
    $form.Controls.Add($editVersions)
    $projectVersions = Get-PublishProjectVersions $RepositoryRoot
    $versionLabels = [ordered]@{
        AvaloniaViewer=$applicationNames.AvaloniaViewer
        AvaloniaLogViewer=$applicationNames.AvaloniaLogViewer
        Explorer='Explorer'
    }
    $versionColumns = [ordered]@{ Projekt=192; Profil=460; Build=728 }
    $commandLineVersions = [ordered]@{}
    $versionFields = @{}
    foreach ($column in $versionColumns.Keys) {
        Add-Label $column $versionColumns[$column] ($versionsTop+24) 260
        $versionFields[$column] = @{}
    }
    $y = $versionsTop + 46
    foreach ($key in $versionLabels.Keys) {
        Add-Label $versionLabels[$key] 16 ($y+2) 170
        foreach ($column in $versionColumns.Keys) {
            $field = Add-Text '' $versionColumns[$column] $y 260
            $field.ReadOnly = $true
            $field.TabStop = $false
            $versionFields[$column][$key] = $field
        }
        if ($Version -and $key -ne 'Explorer') { $commandLineVersions[$key] = $Version }
        $y += 24
    }
    $versionState = @{ Profile=$Config.Versions; Build=[pscustomobject]$commandLineVersions }
    $refreshVersions = {
        foreach ($key in $versionLabels.Keys) {
            $versionFields.Projekt[$key].Text = $projectVersions[$key]
            $versionFields.Profil[$key].Text = if ($versionState.Profile.$key) { $versionState.Profile.$key } else { '-' }
            $versionFields.Build[$key].Text = if ($versionState.Build.$key) { $versionState.Build.$key } else { '-' }
        }
    }.GetNewClosure()
    & $refreshVersions
    $versionDialog = ${function:Show-PublishVersionDialog}
    $sshStart = $form.Controls.Count
    Add-Label 'Linux per SSH (AppImage)' 16 ($y+5) 470
    Add-Label 'macOS per SSH (.app / DMG)' 510 ($y+5) 478
    $linuxSsh = Add-Text $Config.SshBuilders.Linux 16 ($y+28) 470
    $macSsh = Add-Text $Config.SshBuilders.MacOS 510 ($y+28) 478
    Add-Label 'Linux-SSH-Passwort (optional)' 16 ($y+109) 470
    Add-Label 'macOS-SSH-Passwort (optional)' 510 ($y+109) 478
    $linuxPassword = Add-Text ($guiApi.ReadSshPassword($Config.SshBuilders.LinuxPassword)) 16 ($y+132) 470
    $macPassword = Add-Text ($guiApi.ReadSshPassword($Config.SshBuilders.MacOSPassword)) 510 ($y+132) 478
    $linuxPassword.UseSystemPasswordChar = $true
    $macPassword.UseSystemPasswordChar = $true


    Add-Label 'SSH-Arbeitsordner auf Linux (optional)' 16 ($y+161) 470
    Add-Label 'SSH-Arbeitsordner auf macOS (optional)' 510 ($y+161) 478
    $linuxWorkDir = Add-Text $Config.SshBuilders.LinuxWorkDirectory 16 ($y+184) 470
    $macWorkDir = Add-Text $Config.SshBuilders.MacOSWorkDirectory 510 ($y+184) 478
    Add-Label 'Gepruefter SSH-Fingerabdruck Linux (PuTTY)' 16 ($y+213) 470
    Add-Label 'Gepruefter SSH-Fingerabdruck macOS (PuTTY)' 510 ($y+213) 478
    $linuxHostKey = Add-Text $Config.SshBuilders.LinuxHostKey 16 ($y+236) 470
    $macHostKey = Add-Text $Config.SshBuilders.MacOSHostKey 510 ($y+236) 478
    $linuxSsh.Add_TextChanged({ $linuxPassword.Clear(); $linuxHostKey.Clear() }.GetNewClosure())
    $macSsh.Add_TextChanged({ $macPassword.Clear(); $macHostKey.Clear() }.GetNewClosure())
    $installSshTools = Add-Check 'Fehlende SSH-Build-Tools installieren' 16 ($y+262) ([bool]$Config.InstallSshTools)
    $installSshTools.Width = 470
    $installLocalTools = Add-Check 'Fehlende lokale Build-Tools installieren' 510 ($y+262) ([bool]$Config.InstallLocalTools)
    $installLocalTools.Width = 478
    $sshControls = @($form.Controls | Select-Object -Skip $sshStart | Where-Object { $_ -ne $installLocalTools })
    $sectionTop = $y + 6
    $sshPanel = New-Object System.Windows.Forms.Panel
    $sshPanel.SetBounds(0,0,1004,242)
    foreach ($control in $sshControls) {
        $control.Top -= $y + $(if ($control.Top -ge $y+109) { 52 } else { 0 })
        $sshPanel.Controls.Add($control)
    }
    $form.Controls.Add($sshPanel)

    $testPanel = New-Object System.Windows.Forms.Panel
    $testPanel.SetBounds(0,0,1004,183)
    $testStart = $form.Controls.Count
    Add-Label 'System' 16 2 120
    Add-Label 'Testordner (optional)' 146 2 410
    Add-Label 'Architektur' 566 2 118
    Add-Label 'Format' 694 2 122
    Add-Label '.NET-Variante' 826 2 160
    $testDotNetOptions = @('Auto','WithDotNet','WithoutDotNet')
    function Add-TestCopyRow($Name,$Y,$Enabled,$Path,$Architectures,$Formats,$DotNetLabels) {
        $check = Add-Check $Name 16 $Y $Enabled
        $check.Width = 125
        $folder = Add-Text $Path 146 $Y 410
        $folder.AccessibleName = "$Name-Testordner"
        $architecture = New-Object System.Windows.Forms.ComboBox
        $architecture.DropDownStyle = 'DropDownList'
        $architecture.AccessibleName = "$Name-Testarchitektur"
        $architecture.SetBounds(566,$Y,118,26)
        $architecture.Items.AddRange($Architectures)
        $architecture.SelectedIndex = 0
        $form.Controls.Add($architecture)
        $format = New-Object System.Windows.Forms.ComboBox
        $format.DropDownStyle = 'DropDownList'
        $format.AccessibleName = "$Name-Testformat"
        $format.SetBounds(694,$Y,122,26)
        $format.Items.AddRange($Formats)
        $format.SelectedIndex = 0
        $form.Controls.Add($format)
        $dotNet = New-Object System.Windows.Forms.ComboBox
        $dotNet.DropDownStyle = 'DropDownList'
        $dotNet.AccessibleName = "$Name-Testkopie .NET"
        $dotNet.SetBounds(826,$Y,162,26)
        $dotNet.Items.AddRange($DotNetLabels)
        $dotNet.SelectedIndex = 0
        $form.Controls.Add($dotNet)
        Add-Label '' 146 ($Y+27) 842
        $hint = $form.Controls[$form.Controls.Count-1]
        return @{ Check=$check; Folder=$folder; Architecture=$architecture; Format=$format; DotNet=$dotNet; Hint=$hint }
    }
    $windowsTest = Add-TestCopyRow 'Windows' 26 $Config.CopyExecutables $Config.CopyDirectory @('win-x64','win-x86','win-arm64') @('EXE') @('Mit .NET','Ohne .NET')
    $linuxTest = Add-TestCopyRow 'Linux' 78 ([bool]$Config.SshBuilders.LinuxTestEnabled) $Config.SshBuilders.LinuxTestDirectory @('Automatisch','x64','arm64','arm') @('BIN','AppImage') @('Automatisch','Mit .NET','Ohne .NET')
    $macTest = Add-TestCopyRow 'macOS' 130 ([bool]$Config.SshBuilders.MacOSTestEnabled) $Config.SshBuilders.MacOSTestDirectory @('Automatisch','x64','arm64') @('BIN','.app','DMG') @('Automatisch','Mit .NET','Ohne .NET')
    $testControls = @($form.Controls | Select-Object -Skip $testStart)
    foreach ($control in $testControls) { $testPanel.Controls.Add($control) }
    $form.Controls.Add($testPanel)

    $dockerPanel = New-Object System.Windows.Forms.Panel
    $dockerPanel.SetBounds(0,0,1004,163)
    $dockerStart = $form.Controls.Count
    Add-Label 'Docker-Host (optional, sonst Linux-Worker)' 146 2 375
    Add-Label 'Tag fuer nxfileviewer-test' 532 2 280
    Add-Label 'Basisimage' 826 2 162
    $dockerEnabled = Add-Check 'Docker-Testimage' 16 24 ([bool]$Config.DockerTest.Enabled)
    $dockerEnabled.Width = 125
    $dockerHost = Add-Text $Config.DockerTest.Host 146 24 374
    $dockerTag = Add-Text 'local' 532 24 284
    if ($Config.DockerTest.Tag) { $dockerTag.Text = $Config.DockerTest.Tag }
    $dockerVariant = New-Object System.Windows.Forms.ComboBox
    $dockerVariant.DropDownStyle = 'DropDownList'
    $dockerVariant.AccessibleName = 'Docker-Basisimage'
    $dockerVariant.SetBounds(826,24,162,26)
    $dockerVariant.Items.AddRange(@('Ubuntu','Alpine'))
    $dockerVariant.SelectedItem = if ($Config.DockerTest.Variant) { $Config.DockerTest.Variant } else { 'Ubuntu' }
    $form.Controls.Add($dockerVariant)
    Add-Label 'SSH-Anmeldung' 16 53 224
    $dockerAuth = New-Object System.Windows.Forms.ComboBox
    $dockerAuth.DropDownStyle = 'DropDownList'
    $dockerAuth.SetBounds(16,75,224,26)
    $dockerAuth.Items.AddRange(@('Automatisch','Schluessel / Agent','Passwort'))
    $dockerAuthModes = @('Auto','Key','Password')
    $form.Controls.Add($dockerAuth)
    Add-Label 'SSH-Passwort' 250 53 308
    $dockerPassword = Add-Text '' 250 75 308
    $dockerPassword.UseSystemPasswordChar = $true
    Add-Label 'Gepruefter SSH-Fingerabdruck (SHA256)' 568 53 420
    $dockerHostKey = Add-Text '' 568 75 420
    $dockerLocalGhcrTag = Add-Check 'GHCR-Tag :local nur im Docker-Host setzen' 16 104 ([bool]$Config.DockerTest.LocalGhcrTag)
    $dockerLocalGhcrTag.Width = 680
    Add-Label '' 16 132 972
    $dockerHint = $form.Controls[$form.Controls.Count-1]
    $dockerControls = @($form.Controls | Select-Object -Skip $dockerStart)
    foreach ($control in $dockerControls) { $dockerPanel.Controls.Add($control) }
    $form.Controls.Add($dockerPanel)

    $loadTestCopies = {
        param($value)
        $windowsTest.Check.Checked = $value.CopyExecutables
        $windowsTest.Folder.Text = $value.CopyDirectory
        if ($value.CopyRuntimeIdentifier -notin $windowsTest.Architecture.Items) {
            [void]$windowsTest.Architecture.Items.Add($value.CopyRuntimeIdentifier)
        }
        $windowsTest.Architecture.SelectedItem = $value.CopyRuntimeIdentifier
        $windowsTest.DotNet.SelectedIndex = if ($value.CopyWithDotNet) { 0 } else { 1 }
        $linuxTest.Architecture.SelectedItem = if ($value.SshBuilders.LinuxTestArchitecture -in @('x64','arm64','arm')) { $value.SshBuilders.LinuxTestArchitecture } else { 'Automatisch' }
        $linuxTest.Check.Checked = [bool]$value.SshBuilders.LinuxTestEnabled
        $linuxTest.Folder.Text = $value.SshBuilders.LinuxTestDirectory
        $linuxTest.Format.SelectedIndex = if ($value.SshBuilders.LinuxTestFormat -eq 'AppImage') { 1 } else { 0 }
        $linuxTest.DotNet.SelectedIndex = [Math]::Max(0,[Array]::IndexOf($testDotNetOptions,$value.SshBuilders.LinuxTestDotNet))
        $macTest.Architecture.SelectedItem = if ($value.SshBuilders.MacOSTestArchitecture -in @('x64','arm64')) { $value.SshBuilders.MacOSTestArchitecture } else { 'Automatisch' }
        $macTest.Check.Checked = [bool]$value.SshBuilders.MacOSTestEnabled
        $macTest.Folder.Text = $value.SshBuilders.MacOSTestDirectory
        $macTest.Format.SelectedIndex = switch ($value.SshBuilders.MacOSTestFormat) { Bin { 0 } App { 1 } default { 2 } }
        $macTest.DotNet.SelectedIndex = [Math]::Max(0,[Array]::IndexOf($testDotNetOptions,$value.SshBuilders.MacOSTestDotNet))
        $dockerEnabled.Checked = [bool]$value.DockerTest.Enabled
        $dockerLocalGhcrTag.Checked = [bool]$value.DockerTest.LocalGhcrTag
        $dockerHost.Text = $value.DockerTest.Host
        $dockerTag.Text = if ($value.DockerTest.Tag) { $value.DockerTest.Tag } else { 'local' }
        $dockerVariant.SelectedItem = if ($value.DockerTest.Variant) { $value.DockerTest.Variant } else { 'Ubuntu' }
        $dockerAuth.SelectedIndex = [Math]::Max(0,[Array]::IndexOf($dockerAuthModes,$value.DockerTest.Authentication))
        $dockerPassword.Text = $guiApi.ReadSshPassword($value.DockerTest.Password)
        $dockerHostKey.Text = $value.DockerTest.HostKey
    }.GetNewClosure()
    & $loadTestCopies $Config
    $testRows = @(
        @{ Row=$windowsTest; HostField=$null; Prefix='' },
        @{ Row=$linuxTest; HostField=$linuxSsh; Prefix='linux-' },
        @{ Row=$macTest; HostField=$macSsh; Prefix='osx-' }
    )
    $refreshTestHints = {
        foreach ($entry in $testRows) {
            $row = $entry.Row
            $row.Hint.Text = ''
            $row.Folder.Enabled = $row.Architecture.Enabled = $row.Format.Enabled = $row.DotNet.Enabled = $row.Check.Checked
            if (!$row.Check.Checked) { continue }

            $variant = $row.DotNet.SelectedItem
            $variantIndex = $row.DotNet.SelectedIndex + $(if (!$entry.HostField) { 1 } else { 0 })
            $variants = switch ($variantIndex) {
                1 { 'WithDotNet' }
                2 { 'WithoutDotNet' }
                default { 'WithDotNet'; 'WithoutDotNet' }
            }
            $format = [string]$row.Format.SelectedItem
            $architecture = [string]$row.Architecture.SelectedItem
            $targets = if (!$entry.HostField) {
                @($matrixRows.Keys | Where-Object { ($_ -replace '-(appimage|app|dmg)$') -eq $architecture })
            } else {
                $suffix = switch ($format) { 'AppImage' { '-appimage' }; '.app' { '-app' }; 'DMG' { '-dmg' }; default { '' } }
                @($matrixRows.Keys | Where-Object {
                    $_ -like "$($entry.Prefix)*$suffix" -and
                    ($row.Architecture.SelectedIndex -eq 0 -or ($_ -replace '-(appimage|app|dmg)$') -eq "$($entry.Prefix)$architecture")
                })
            }
            $hasTarget = $false
            foreach ($target in $targets) {
                foreach ($key in $variants) {
                    if ($matrixRows[$target].$key.SelectedIndex -gt 0) { $hasTarget = $true }
                }
            }
            $notes = @(
                if ([string]::IsNullOrWhiteSpace($row.Folder.Text)) { & $translate 'Testordner fehlt.' }
                if ($entry.HostField -and [string]::IsNullOrWhiteSpace($entry.HostField.Text)) { & $translate 'SSH-Host fehlt.' }
                if (!$hasTarget) { (& $translate 'Build-Matrix: {0} / {1} ({2}) aktivieren.') -f $architecture,$format,$variant }
            )
            $row.Hint.Text = $notes -join ' '
        }
        $dockerHost.Enabled = $dockerTag.Enabled = $dockerVariant.Enabled = $dockerAuth.Enabled = $dockerHostKey.Enabled = $dockerEnabled.Checked
        $dockerPassword.Enabled = $dockerEnabled.Checked -and $dockerAuth.SelectedIndex -eq 2
        $dockerHint.Text = if ($dockerEnabled.Checked) {
            if (!$dockerHost.Text.Trim() -and !$linuxSsh.Text.Trim()) { & $translate 'Docker-Host oder Linux-SSH-Worker fehlt.' }
            elseif ($dockerTag.Text.Trim() -cnotmatch '^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$') { & $translate 'Ungueltiger Docker-Test-Tag.' }
            elseif ($dockerAuth.SelectedIndex -eq 2 -and !$dockerPassword.Text) { & $translate 'SSH-Passwort fehlt.' }
            elseif ($dockerHostKey.Text.Trim() -and $dockerHostKey.Text.Trim() -cnotmatch '^SHA256:[A-Za-z0-9+/]{43}$') { & $translate 'SSH-Fingerabdruck muss mit SHA256: beginnen und vollstaendig sein.' }
            else { '' }
        }
    }.GetNewClosure()
    & $refreshTestHints
    $sshPanel.Visible = $false
    $testPanel.Visible = $false
    $dockerPanel.Visible = $false

    $installLocalTools.Left = 510
    $installLocalTools.Top = $foldersTop+18
    $sshToggle = New-Object System.Windows.Forms.Button
    $sshToggle.SetBounds(16,$sectionTop,972,30)
    $form.Controls.Add($sshToggle)
    $testToggle = New-Object System.Windows.Forms.Button
    $testToggle.SetBounds(16,($sectionTop+34),972,30)
    $form.Controls.Add($testToggle)

    $dockerToggle = New-Object System.Windows.Forms.Button
    $dockerToggle.SetBounds(16,($sectionTop+68),972,30)
    $form.Controls.Add($dockerToggle)

    $y = $sectionTop + 102
    Add-Label 'Konfiguration:' 16 ($y+8) 972
    $configLabel = $form.Controls[$form.Controls.Count-1]
    $status=New-Object System.Windows.Forms.Label
    $status.SetBounds(16,($y+30),972,30);$form.Controls.Add($status)
    $buttonsTop = $status.Bottom
    $editWorkflows = New-Object System.Windows.Forms.Button
    $editWorkflows.Text = 'GitHub-Workflows...'
    $editWorkflows.SetBounds(496,$buttonsTop,175,36)
    $form.Controls.Add($editWorkflows)

    Add-Label 'Auswahlprofil / neuer Profilname' 16 6 620

    if(!$Profile){$Profile=$profileStore.ActiveProfile}
    $profileBox=New-Object System.Windows.Forms.ComboBox
    $profileBox.SetBounds(16,30,620,26);$profileBox.DropDownStyle='DropDown'
    foreach($name in $profileStore.Profiles.PSObject.Properties.Name){[void]$profileBox.Items.Add($name)}
    $profileBox.Text=$Profile;$form.Controls.Add($profileBox);$form.Text="NxFileViewer - Publish - $Profile"
    $loadProfile={
        try{
            $value=$guiApi.ReadConfiguration($ConfigPath,$profileBox.Text)
            $applicationKeys = @($applicationNames.Keys)
            for ($i=0; $i -lt $applications.Items.Count; $i++) {
                $applications.SetItemChecked($i, ($applicationKeys[$i] -in $value.Applications))
            }
            & $loadMatrix $value
            & $loadExtraPackageFormats $value
            $checkedExtras = @(& $extraChecks $value)
            for ($i=0; $i -lt $extras.Items.Count; $i++) {
                $extras.SetItemChecked($i, $checkedExtras[$i])
            }
            $versionState.Profile = $value.Versions
            $versionState.Build = [pscustomobject]$commandLineVersions
            & $refreshVersions
            $linuxSsh.Text = $value.SshBuilders.Linux
            $macSsh.Text = $value.SshBuilders.MacOS
            $linuxPassword.Text = $guiApi.ReadSshPassword($value.SshBuilders.LinuxPassword)
            $macPassword.Text = $guiApi.ReadSshPassword($value.SshBuilders.MacOSPassword)
            $linuxHostKey.Text = $value.SshBuilders.LinuxHostKey
            $macHostKey.Text = $value.SshBuilders.MacOSHostKey
            $installSshTools.Checked = [bool]$value.InstallSshTools
            $installLocalTools.Checked = [bool]$value.InstallLocalTools
            $linuxWorkDir.Text = $value.SshBuilders.LinuxWorkDirectory
            $macWorkDir.Text = $value.SshBuilders.MacOSWorkDirectory
            $output.Text = $value.OutputDirectory
            & $loadTestCopies $value
            & $refreshTestHints
            $form.Text="NxFileViewer - Publish - $($profileBox.Text)"
            $status.Text = (& $translate "Profil '{0}' geladen. Bauen startet die Auswahl.") -f $profileBox.Text
        }catch{$status.Text=$_.Exception.GetBaseException().Message}
    }.GetNewClosure()
    $profileBox.Add_SelectedIndexChanged({if($profileBox.SelectedIndex -ge 0){& $loadProfile}}.GetNewClosure())
    Add-Label 'Startprofil (ohne -Profile)' 656 6 332
    $startProfileBox=New-Object System.Windows.Forms.ComboBox
    $startProfileBox.SetBounds(656,30,332,26);$startProfileBox.DropDownStyle='DropDownList'
    foreach($name in $profileStore.Profiles.PSObject.Properties.Name){[void]$startProfileBox.Items.Add($name)}
    $startProfileBox.SelectedItem=$profileStore.Profiles.PSObject.Properties[$profileStore.ActiveProfile].Name;$form.Controls.Add($startProfileBox)
    $startProfileBox.Add_SelectedIndexChanged({
        try{
            $guiApi.SetStartProfile($ConfigPath,[string]$startProfileBox.SelectedItem)
            $status.Text = (& $translate "Startprofil '{0}' gespeichert. Gilt fuer Aufrufe ohne -Profile.") -f $startProfileBox.SelectedItem
        }catch{$status.Text=$_.Exception.GetBaseException().Message}
    }.GetNewClosure())
    $readControls={
        param([bool]$ForBuild=$true)
        $result=$guiApi.NewConfiguration()

        $result.Applications = @(foreach ($key in $applicationNames.Keys) {
            if ($applications.CheckedItems.Contains($applicationNames[$key])) { $key }
        })
        $selected = [ordered]@{}
        $modeKeys = @($outputModes.Keys)
        foreach ($target in $matrixRows.Keys) {
            $row = $matrixRows[$target]
            $with = $modeKeys[$row.WithDotNet.SelectedIndex]
            $without = $modeKeys[$row.WithoutDotNet.SelectedIndex]
            if ($with -ne 'Off' -or $without -ne 'Off') {
                $selected[$target] = [pscustomobject]@{ WithDotNet=$with; WithoutDotNet=$without }
            }
        }
        $result.TargetOutputs = [pscustomobject]$selected
        $result.RuntimeIdentifiers = @($selected.Keys)
        $result.WithDotNet = @($selected.Values | Where-Object { $_.WithDotNet -ne 'Off' }).Count -gt 0
        $result.WithoutDotNet = @($selected.Values | Where-Object { $_.WithoutDotNet -ne 'Off' }).Count -gt 0
        $result.CreateZipArchives = @($selected.Values | Where-Object { $_.WithDotNet -in @('Zip','Both') -or $_.WithoutDotNet -in @('Zip','Both') }).Count -gt 0
        $extraKeys = @($extraItems.Keys)
        $result.FirmwareHashes = $extras.GetItemChecked([Array]::IndexOf($extraKeys,'Firmware-Hash-ZIP'))
        $result.Extras = @(
            foreach ($extra in $extraPackageFields.Keys) {
                $mode = $modeKeys[$extraPackageFields[$extra].SelectedIndex]
                if ($mode -ne 'Off') {
                    $result."${extra}OutputFormat" = $mode
                    $extra
                }
            }
            for ($i=0; $i -lt $extraKeys.Count; $i++) {
                if ($extras.GetItemChecked($i) -and $extraItems[$extraKeys[$i]]) { $extraItems[$extraKeys[$i]] }
            }
        )
        foreach ($entry in $versionState.Profile.PSObject.Properties) {
            $result.Versions | Add-Member -NotePropertyName $entry.Name -NotePropertyValue $entry.Value
        }
        if ($ForBuild) {
            foreach ($entry in $versionState.Build.PSObject.Properties) {
                $result.Versions | Add-Member -NotePropertyName $entry.Name -NotePropertyValue $entry.Value -Force
            }
        }
        $result.SshBuilders.Linux = $linuxSsh.Text.Trim()
        $result.SshBuilders.MacOS = $macSsh.Text.Trim()
        $result.SshBuilders.LinuxPassword = $guiApi.ProtectSshPassword($linuxPassword.Text)
        $result.SshBuilders.MacOSPassword = $guiApi.ProtectSshPassword($macPassword.Text)
        $result.InstallSshTools = $installSshTools.Checked
        $result.InstallLocalTools = $installLocalTools.Checked
        $result.SshBuilders.LinuxHostKey = $linuxHostKey.Text.Trim()
        $result.SshBuilders.MacOSHostKey = $macHostKey.Text.Trim()
        $result.SshBuilders.LinuxTestEnabled = $linuxTest.Check.Checked
        $result.SshBuilders.MacOSTestEnabled = $macTest.Check.Checked
        $result.SshBuilders.LinuxTestDirectory = $linuxTest.Folder.Text.Trim()
        $result.SshBuilders.MacOSTestDirectory = $macTest.Folder.Text.Trim()
        $result.SshBuilders.LinuxWorkDirectory = $linuxWorkDir.Text.Trim()
        $result.SshBuilders.MacOSWorkDirectory = $macWorkDir.Text.Trim()
        $result.SshBuilders.LinuxTestFormat = @('Bin','AppImage')[$linuxTest.Format.SelectedIndex]
        $result.SshBuilders.LinuxTestArchitecture = @('Auto','x64','arm64','arm')[$linuxTest.Architecture.SelectedIndex]
        $result.SshBuilders.MacOSTestArchitecture = @('Auto','x64','arm64')[$macTest.Architecture.SelectedIndex]
        $result.SshBuilders.LinuxTestDotNet = $testDotNetOptions[$linuxTest.DotNet.SelectedIndex]
        $result.SshBuilders.MacOSTestDotNet = $testDotNetOptions[$macTest.DotNet.SelectedIndex]
        $result.SshBuilders.MacOSTestFormat = @('Bin','App','Dmg')[$macTest.Format.SelectedIndex]
        $result.OutputDirectory=$output.Text;$result.CopyExecutables=$windowsTest.Check.Checked
        $result.CopyDirectory = $windowsTest.Folder.Text.Trim()
        $result.CopyRuntimeIdentifier = [string]$windowsTest.Architecture.SelectedItem
        $result.CopyWithDotNet = $windowsTest.DotNet.SelectedIndex -eq 0
        $result.DockerTest.Enabled = $dockerEnabled.Checked
        $result.DockerTest.LocalGhcrTag = $dockerLocalGhcrTag.Checked
        $result.DockerTest.Host = $dockerHost.Text.Trim()
        $result.DockerTest.Tag = $dockerTag.Text.Trim()
        $result.DockerTest.Variant = [string]$dockerVariant.SelectedItem
        $result.DockerTest.Authentication = $dockerAuthModes[$dockerAuth.SelectedIndex]
        if ($result.DockerTest.Authentication -eq 'Password') {
            $result.DockerTest.Password = $guiApi.ProtectSshPassword($dockerPassword.Text)
        }
        $result.DockerTest.HostKey = $dockerHostKey.Text.Trim()
        $guiApi.ValidateConfiguration($result)
        return $result
    }.GetNewClosure()
    $save=New-Object System.Windows.Forms.Button;$save.Text='Profil speichern';$save.SetBounds(16,$buttonsTop,140,36)
    $save.Add_Click({try{$value=& $readControls $false;$guiApi.SaveConfiguration($value,$ConfigPath,$profileBox.Text);if($profileBox.Text -notin $profileBox.Items){[void]$profileBox.Items.Add($profileBox.Text)};if($profileBox.Text -notin $startProfileBox.Items){[void]$startProfileBox.Items.Add($profileBox.Text)};$status.Text=(& $translate "Profil '{0}' gespeichert. Startprofil bleibt '{1}'.") -f $profileBox.Text,$startProfileBox.SelectedItem}catch{$status.Text=$_.Exception.GetBaseException().Message}}.GetNewClosure())
    $form.Controls.Add($save)
    $run=New-Object System.Windows.Forms.Button;$run.Text='Bauen';$run.SetBounds(176,$buttonsTop,140,36)
    $run.Add_Click({try{$value=& $readControls;$form.Tag=$value;$form.DialogResult=[System.Windows.Forms.DialogResult]::OK;$form.Close()}catch{$status.Text=$_.Exception.GetBaseException().Message}}.GetNewClosure())
    $form.Controls.Add($run)
    $cancel=New-Object System.Windows.Forms.Button;$cancel.Text='Abbrechen';$cancel.SetBounds(336,$buttonsTop,140,36)
    $cancel.DialogResult=[System.Windows.Forms.DialogResult]::Cancel;$form.CancelButton=$cancel;$form.Controls.Add($cancel)
    Add-Label 'Sprache' 784 ($buttonsTop+8) 64
    $languageLabel = $form.Controls[$form.Controls.Count-1]
    $languageBox = New-Object System.Windows.Forms.ComboBox
    $languageBox.DropDownStyle = 'DropDownList'
    $languageBox.SetBounds(850,($buttonsTop+5),138,26)
    $languageBox.Items.AddRange(@('English','Deutsch'))
    $languageBox.SelectedIndex = if ($locale.Language -eq 'de') { 1 } else { 0 }
    $form.Controls.Add($languageBox)
    $workingArea = [System.Windows.Forms.Screen]::FromPoint([System.Windows.Forms.Cursor]::Position).WorkingArea
    $clientSize = New-Object System.Drawing.Size(1004, ($cancel.Bottom + 12))
    $form.ClientSize = $clientSize
    $windowSize = $form.Size
    $form.Size = New-Object System.Drawing.Size(
        [Math]::Min($windowSize.Width, $workingArea.Width),
        [Math]::Min($windowSize.Height, $workingArea.Height)
    )
    $sections = @{ Ssh=$false; Test=$false; Docker=$false }
    $footer = @(foreach ($control in @($configLabel,$status,$editWorkflows,$save,$run,$cancel,$languageLabel,$languageBox)) {
        [pscustomobject]@{ Control=$control; Top=$control.Top }
    })
    $layoutSections = {
        $scroll = $form.AutoScrollPosition
        $form.AutoScrollPosition = New-Object System.Drawing.Point(0,0)
        $sshToggle.Text = if ($sections.Ssh) { '- SSH-Worker' } else { '+ SSH-Worker' }
        $testToggle.Text = $(if ($sections.Test) { '- ' } else { '+ ' }) + (& $translate 'Testkopien')
        $sshPanel.Top = $sectionTop + 34
        $sshPanel.Visible = $sections.Ssh
        $testToggle.Top = $sectionTop + 34 + $(if ($sections.Ssh) { $sshPanel.Height } else { 0 })
        $testPanel.Top = $testToggle.Top + 34
        $testPanel.Visible = $sections.Test
        $dockerToggle.Text = if ($sections.Docker) { '- Docker' } else { '+ Docker' }
        $dockerToggle.Top = $testToggle.Top + 34 + $(if ($sections.Test) { $testPanel.Height } else { 0 })
        $dockerPanel.Top = $dockerToggle.Top + 34
        $dockerPanel.Visible = $sections.Docker
        $offset = $dockerToggle.Top - ($sectionTop + 68) + $(if ($sections.Docker) { $dockerPanel.Height } else { 0 })
        foreach ($item in $footer) { $item.Control.Top = $item.Top + $offset }
        $form.AutoScrollMinSize = New-Object System.Drawing.Size($clientSize.Width, ($clientSize.Height + $offset))
        $form.AutoScrollPosition = New-Object System.Drawing.Point((-$scroll.X),(-$scroll.Y))
    }.GetNewClosure()
    & $layoutSections

    foreach ($button in @($editVersions,$editWorkflows,$save,$run,$cancel)) { $button.Tag = $button.Text }
    $staticTextControls = @($form.Controls) + $sshControls + $testControls + $dockerControls
    $localizedChoices = @($extraPackageFields.Values)
    foreach ($row in $matrixRows.Values) { $localizedChoices += @($row.WithDotNet,$row.WithoutDotNet) }
    $localizedChoices += @($windowsTest.DotNet,$linuxTest.Architecture,$macTest.Architecture,$linuxTest.DotNet,$macTest.DotNet,$dockerAuth)
    $choiceText = @(foreach ($field in $localizedChoices) { @{ Field=$field; Items=@($field.Items) } })
    $extraText = @($extraItems.Keys)
    $applyLanguage = {
        foreach ($control in $staticTextControls) {
            if ($control.Tag -is [string] -and $control.Tag) { $control.Text = & $translate $control.Tag }
        }
        foreach ($choice in $choiceText) {
            $selectedIndex = $choice.Field.SelectedIndex
            for ($i=0; $i -lt $choice.Items.Count; $i++) { $choice.Field.Items[$i] = & $translate $choice.Items[$i] }
            $choice.Field.SelectedIndex = $selectedIndex
        }
        for ($i=0; $i -lt $extraText.Count; $i++) {
            $checked = $extras.GetItemChecked($i)
            $extras.Items[$i] = & $translate $extraText[$i]
            $extras.SetItemChecked($i,$checked)
        }
        $configLabel.Text = (& $translate 'Konfiguration:') + " $ConfigPath"
        & $layoutSections
        & $refreshTestHints
    }.GetNewClosure()
    & $applyLanguage
    $autoState=[pscustomobject]@{HasInput=$false}
    $clock=[Diagnostics.Stopwatch]::new()
    $timer=New-Object System.Windows.Forms.Timer
    $timer.Interval=200
    $form.KeyPreview=$true
    $status.Text = & $translate 'Automatischer Build in 10 Sekunden. Tastatur, Klick oder Aenderung beendet den Autostart.'
    $stopAuto={
        if(!$autoState.HasInput){
            $autoState.HasInput=$true;$timer.Stop()
            $status.Text = & $translate 'Autostart beendet. Einstellungen bearbeiten oder Bauen waehlen.'
        }
    }.GetNewClosure()
    $languageBox.Add_SelectionChangeCommitted({
        & $stopAuto
        try {
            $selectedLanguage = @('en','de')[$languageBox.SelectedIndex]
            $guiApi.SetUiLanguage($ConfigPath,$selectedLanguage)
            $locale.Language = $selectedLanguage
            & $applyLanguage
            $status.Text = & $translate 'GUI-Sprache gespeichert.'
        } catch { $status.Text = $_.Exception.GetBaseException().Message }
    }.GetNewClosure())
    $workflowDialog = ${function:Show-PublishWorkflowDialog}
    $editWorkflows.Add_Click($stopAuto)
    $editWorkflows.Add_Click({
        try {
            if (& $workflowDialog $form $RepositoryRoot $translate) {
                $status.Text = & $translate 'build.yml und release.yml lokal gespeichert.'
            }
        } catch { $status.Text = $_.Exception.GetBaseException().Message }
    }.GetNewClosure())
    $editVersions.Add_Click($stopAuto)
    $editVersions.Add_Click({
        $profileValues = @{}
        $buildValues = @{}
        foreach ($entry in $versionState.Profile.PSObject.Properties) { $profileValues[$entry.Name] = $entry.Value }
        foreach ($entry in $versionState.Build.PSObject.Properties) { $buildValues[$entry.Name] = $entry.Value }
        $changes = & $versionDialog $form $guiApi $projectVersions $profileValues $buildValues $versionLabels $RepositoryRoot $translate
        if ($changes) {
            $versionState.Profile = $changes.Profile
            $versionState.Build = $changes.Build
            & $refreshVersions
        }
    }.GetNewClosure())
    $sshToggle.Add_Click({ & $stopAuto; $sections.Ssh = !$sections.Ssh; & $layoutSections }.GetNewClosure())
    $testToggle.Add_Click({ & $stopAuto; & $refreshTestHints; $sections.Test = !$sections.Test; & $layoutSections }.GetNewClosure())
    foreach ($entry in $testRows) {
        $entry.Row.Check.Add_CheckedChanged($refreshTestHints)
        $entry.Row.Folder.Add_TextChanged($refreshTestHints)
        $entry.Row.Architecture.Add_SelectedIndexChanged($refreshTestHints)
        $entry.Row.Format.Add_SelectedIndexChanged($refreshTestHints)
        $entry.Row.DotNet.Add_SelectedIndexChanged($refreshTestHints)
    }
    $dockerToggle.Add_Click({ & $stopAuto; & $refreshTestHints; $sections.Docker = !$sections.Docker; & $layoutSections }.GetNewClosure())
    $dockerEnabled.Add_CheckedChanged($refreshTestHints)
    $dockerAuth.Add_SelectedIndexChanged($refreshTestHints)
    $dockerPassword.Add_TextChanged($refreshTestHints)
    $dockerHostKey.Add_TextChanged($refreshTestHints)
    $dockerHost.Add_TextChanged({ $dockerPassword.Clear(); $dockerHostKey.Clear() }.GetNewClosure())
    $linuxSsh.Add_TextChanged({
        if (!$dockerHost.Text.Trim()) { $dockerPassword.Clear(); $dockerHostKey.Clear() }
    }.GetNewClosure())
    $dockerHost.Add_TextChanged($refreshTestHints)
    $dockerTag.Add_TextChanged($refreshTestHints)
    $linuxSsh.Add_TextChanged($refreshTestHints)
    $macSsh.Add_TextChanged($refreshTestHints)
    foreach ($target in $matrixRows.Values) {
        $target.WithDotNet.Add_SelectedIndexChanged($refreshTestHints)
        $target.WithoutDotNet.Add_SelectedIndexChanged($refreshTestHints)
    }
    $form.Add_KeyDown($stopAuto)
    $form.Add_MouseDown($stopAuto)
    $form.Add_MouseWheel($stopAuto)
    foreach ($control in (@($form.Controls) + $sshControls + $testControls + $dockerControls)) {
        $control.Add_PreviewKeyDown($stopAuto)
        $control.Add_MouseDown($stopAuto)
        $control.Add_MouseWheel($stopAuto)
        if($control -is [System.Windows.Forms.TextBox]){$control.Add_TextChanged($stopAuto)}
        elseif($control -is [System.Windows.Forms.CheckBox]){$control.Add_CheckedChanged($stopAuto)}
        elseif($control -is [System.Windows.Forms.CheckedListBox]){$control.Add_ItemCheck($stopAuto)}
        elseif($control -is [System.Windows.Forms.ComboBox]){$control.Add_SelectionChangeCommitted($stopAuto);$control.Add_TextChanged($stopAuto)}
    }
    $countdownFunction=${function:Get-PublishAutoStartRemaining}
    $timer.Add_Tick({
        $remaining=& $countdownFunction $clock.Elapsed.TotalSeconds $autoState.HasInput
        if($remaining -lt 0){$timer.Stop();return}
        $status.Text = (& $translate 'Automatischer Build in {0} Sekunden. Eingabe beendet den Autostart.') -f $remaining
        if($remaining -eq 0){
            $timer.Stop()
            try{
                $value=& $readControls
                $form.Tag=$value;$form.DialogResult=[System.Windows.Forms.DialogResult]::OK;$form.Close()
            }catch{$autoState.HasInput=$true;$status.Text=$_.Exception.GetBaseException().Message}
        }
    }.GetNewClosure())
    $form.Add_Shown({$clock.Start();$timer.Start()}.GetNewClosure())
    $form.Add_FormClosing({$timer.Stop()}.GetNewClosure())
    try{if($form.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK){return $form.Tag};return $null}
    finally{$timer.Stop();$timer.Dispose();$clock.Stop();$form.Dispose()}
}

# Shared output helpers for the configurable publishers (PowerShell 5.1+).
function Get-AvaloniaUpdateChecksum([string]$Zip) {
    [ordered]@{
        Framework='Avalonia'
        AssetName=[IO.Path]::GetFileName($Zip)
        Sha256=(Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash
    }
}
function Write-AvaloniaUpdateChecksum([string]$Zip, [switch]$PassThru) {
    $marker = Get-AvaloniaUpdateChecksum $Zip
    [IO.File]::WriteAllText(($Zip + '.viewer.json'),($marker | ConvertTo-Json),[Text.UTF8Encoding]::new($false))
    if ($PassThru) { $marker }
}
function New-PublishFirmwareHashesZip([string]$RepositoryRoot, [string]$StagingRoot, [string]$Zip) {
    $hashRoot = (New-Item -ItemType Directory -Path (Join-Path $StagingRoot ('firmware-hashes-' + [guid]::NewGuid().ToString('N')))).FullName
    $hashDirectory = (New-Item -ItemType Directory -Path (Join-Path $hashRoot 'Plugins/fwhashes') -Force).FullName
    $hashFiles = @(Get-ChildItem -LiteralPath (Join-Path $RepositoryRoot 'fw/hashes') -Filter '*.json' -File)
    if ($hashFiles.Count -eq 0) { throw 'No firmware hash references found.' }
    Copy-Item -LiteralPath @($hashFiles.FullName) -Destination $hashDirectory
    Compress-Archive -LiteralPath (Join-Path $hashRoot 'Plugins') -DestinationPath $Zip -Force
    return $hashRoot
}
function Add-PublishSizeRow($Rows, [string]$Name, [string]$Directory, [string]$Executable, [string]$Zip) {
    $files = @(Get-ChildItem -LiteralPath $Directory -File -Recurse)
    $total = ($files | Measure-Object -Property Length -Sum).Sum
    $exeBytes = if ($Executable) { (Get-Item -LiteralPath $Executable).Length } else { $null }
    $zipBytes = if ($Zip) { (Get-Item -LiteralPath $Zip).Length } else { $null }
    $Rows.Add([pscustomobject]@{Name=$Name;ExecutableBytes=$exeBytes;UnpackedBytes=[long]$total;ZipBytes=$zipBytes})
}
function Format-PublishMegabytes($Bytes) {
    if ($null -eq $Bytes) { return '-' }
    return ([decimal]$Bytes / 1000000).ToString('0.00', [Globalization.CultureInfo]::GetCultureInfo('de-DE'))
}
function Save-PublishSizeReport($Rows, [string]$Path) {
    $table = @(,@('Datei / Paket','Programmdatei (MB)','Ungepacktes Paket (MB)','ZIP (MB)'))
    foreach ($row in $Rows) {
        $table += ,@([string]$row.Name, (Format-PublishMegabytes $row.ExecutableBytes), (Format-PublishMegabytes $row.UnpackedBytes), (Format-PublishMegabytes $row.ZipBytes))
    }
    $widths = @(0,0,0,0)
    foreach ($entry in $table) {
        for ($column=0; $column -lt 4; $column++) { $widths[$column] = [Math]::Max($widths[$column], $entry[$column].Length) }
    }
    $lines = [Collections.Generic.List[string]]::new()
    $lines.Add('Groessen in MB (1 MB = 1.000.000 Bytes), 2 Nachkommastellen. - = nicht erstellt / nicht anwendbar.')
    foreach ($entry in $table) {
        # Equal field widths keep tab stops aligned, including after the longest filename.
        $fields = for ($column=0; $column -lt 4; $column++) {
            if ($column -lt 3) { $entry[$column].PadRight($widths[$column]) } else { $entry[$column] }
        }
        $lines.Add(($fields -join "`t"))
    }
    [IO.File]::WriteAllLines($Path, $lines, [Text.UTF8Encoding]::new($true))
    Write-Host "Size report: $Path"
}
function Copy-PublishExecutables($Copies, [string]$Directory, [switch]$WaitIfBusy) {
    New-Item -ItemType Directory -Path $Directory -Force | Out-Null
    foreach ($copy in $Copies) {
        if ([IO.Path]::GetFileName($copy.Name) -cne $copy.Name -or $copy.Name.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) { throw 'Supply a plain destination executable filename.' }
        $target = Join-Path $Directory $copy.Name
        while ($true) {
            try {
                if (Test-Path -LiteralPath $copy.Source -PathType Container) {
                    & /usr/bin/ditto $copy.Source $target
                    if ($LASTEXITCODE -ne 0) { throw 'Copying the app bundle failed.' }
                } else {
                    Copy-Item -LiteralPath $copy.Source -Destination $target -Force -ErrorAction Stop
                    if (($IsLinux -or $IsMacOS) -and $copy.Name -notmatch '\.(?:dmg|exe)$') {
                        & chmod +x (Get-Item -LiteralPath $target).FullName
                        if ($LASTEXITCODE -ne 0) { throw 'Could not make the test copy executable.' }
                    }
                }
                Write-Host "Test executable: $target"
                break
            } catch {
                $errorDetails = $_.Exception.GetBaseException()
                $errorCode = $errorDetails.HResult -band 0xffff
                $busy = $errorDetails -is [IO.IOException] -and (
                    $errorDetails.Message -match 'text file busy|resource busy|used by another process' -or
                    (($IsLinux -or $IsMacOS) -and $errorCode -in @(16,26)) -or
                    ([Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT -and $errorCode -in @(32,33)))
                if (!$busy -or !$WaitIfBusy) {
                    throw "Cannot copy executable to '$target'. Close the running application. $($errorDetails.Message)"
                }
                $answer = Read-Host "Close the running application using '$target'. Press Enter to retry or S to skip this test copy"
                if ($answer -eq 's') {
                    Write-Warning "Skipped test copy: $target"
                    break
                }
            }
        }
    }
}

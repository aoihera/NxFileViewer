param([string]$Path = (Join-Path $PSScriptRoot 'external-sources.json'))
$ErrorActionPreference = 'Stop'
if ((Get-Item -LiteralPath $Path).Length -gt 65536) { throw 'External sources file exceeds 64 KiB.' }
$config = [IO.File]::ReadAllText($Path) | ConvertFrom-Json
if ($config.SchemaVersion -ne 1) { throw 'Expected external source schema 1.' }
function Assert-Repository([object]$value) {
 if ($value -isnot [string] -or $value.Length -gt 201 -or $value -notmatch '^[A-Za-z0-9_-][A-Za-z0-9_.-]*/[A-Za-z0-9_.-]+$' -or @($value.Split('/') | Where-Object { $_ -in @('.','..') -or $_.EndsWith('.') }).Count) { throw 'Expected a GitHub owner/repository.' }
}
$titleSources = @($config.TitleDb)
if ($config.PSObject.Properties.Name -contains 'TitleDbAlternatives') {
 if ($config.TitleDbAlternatives -isnot [array] -or $config.TitleDbAlternatives.Count -gt 7) { throw 'Expected at most seven TitleDB alternatives.' }
 $titleSources += $config.TitleDbAlternatives
}
foreach ($location in (@($config.FirmwareHashes) + $titleSources)) {
 if ($null -eq $location -or $location.Ref -isnot [string] -or [string]::IsNullOrWhiteSpace($location.Ref) -or $location.Ref.Length -gt 256 -or $location.Ref -match '[\x00-\x1f\\]' -or $location.Path -isnot [string] -or $location.Path.Length -gt 1024) { throw 'Invalid content location.' }
 Assert-Repository $location.Repository
 if ($location.Path.Length -gt 0) {
  foreach ($part in $location.Path.Split('/')) { if ([string]::IsNullOrWhiteSpace($part) -or $part -in @('.','..') -or $part -match '[\x00-\x1f\\?#]') { throw 'Invalid content path.' } }
 }
}
foreach ($repository in @($config.NszRepository,$config.NandRepository,$config.ExplorerRepository,$config.RustPackageRepository,$config.KronosPackageRepository,$config.RustDesktopRepository)) { Assert-Repository $repository }
if ($config.PSObject.Properties.Name -contains 'NxPressRepository') { Assert-Repository $config.NxPressRepository }
if ($null -ne $config.ProjectRepository) { Assert-Repository $config.ProjectRepository }
function Assert-PluginAsset([object]$asset, [string]$placeholder = '') {
 if ($asset -isnot [string] -or $asset.Length -gt 200) { throw 'Expected a plugin asset filename.' }
 if ($placeholder) { $asset = $asset.Replace($placeholder, '1') }
 if ($asset -cnotmatch '\A[A-Za-z0-9][A-Za-z0-9._-]*\z') { throw 'Invalid plugin asset filename.' }
}
if ($config.PSObject.Properties.Name -contains 'PluginPlatforms') {
 if ($config.PluginPlatforms -isnot [pscustomobject]) { throw 'Expected plugin platform mappings.' }
 foreach ($plugin in $config.PluginPlatforms.PSObject.Properties) {
  if ($plugin.Name -cnotin @('Nsz','Nand','Rust','Desktop','Kronos','NxPress') -or $plugin.Value -isnot [pscustomobject]) { throw 'Invalid plugin platform mapping.' }
  $placeholder = switch -CaseSensitive ($plugin.Name) { 'Nand' {'{tag}'} 'NxPress' {'{tag}'} 'Kronos' {'{version}'} default {''} }
  foreach ($runtime in $plugin.Value.PSObject.Properties) {
   if ($runtime.Name -cnotmatch '\A(?:win|linux|osx)-(?:x86|x64|arm|arm64)\z' -or $runtime.Value -isnot [pscustomobject] -or
       ($plugin.Name -in @('Nand','Kronos') -and $runtime.Name -cnotlike 'win-*')) { throw 'Invalid runtime for plugin.' }
   Assert-PluginAsset $runtime.Value.Asset $placeholder
   if ($null -ne $runtime.Value.FallbackAsset) {
    if ($plugin.Name -ne 'Nsz' -or $runtime.Name -cnotlike 'win-*') { throw 'Unexpected plugin fallback asset.' }
    Assert-PluginAsset $runtime.Value.FallbackAsset
   }
  }
 }
}
foreach ($link in @($config.DiscordUrl,$config.BuyMeACoffeeUrl,$config.PayPalUrl)) {
 if ($null -eq $link) { continue }
 $uri = $null
 if ($link -isnot [string] -or $link.Length -gt 4096 -or $link -match '[\x00-\x1f\x7f-\x9f]' -or ![Uri]::TryCreate($link,[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.Fragment) { throw 'Expected a public HTTPS project link without credentials or fragments.' }
}
foreach ($template in @($config.TitlePageUrl,$config.TitleInfoApiUrl,$config.NLibApiUrl,$config.NxContentPageUrl)) {
 if ($template -isnot [string] -or !$template.Contains('{TitleId}') -or $template.Length -gt 4096 -or $template -match '[\x00-\x1f]') { throw 'Expected URL template with {TitleId}.' }
 $url = $template.Replace('{TitleId}','0100000000000000').Replace('{Language}','en')
 $uri = $null
 if ($url -match '[{}]' -or ![Uri]::TryCreate($url,[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.Fragment) { throw 'Expected public HTTPS URL template without credentials or fragments.' }
}


function Assert-SourceList([object]$values) {
 if ($null -eq $values -or $values -is [string] -or $values -isnot [array] -or $values.Count -gt 8) { throw 'Expected repository source array with at most 8 entries.' }
 foreach ($source in $values) {
  if ($source -isnot [string] -or $source.Length -gt 2048 -or $source -match '\s') { throw 'Invalid repository source.' }
  if ($source -match '^github:(.+)$') { Assert-Repository $Matches[1]; continue }
  if ($source -notmatch '^(gitlab|forgejo):(https://.+)$') { throw 'Expected github:, gitlab: or forgejo: source.' }
  $uri=$null
  if (![Uri]::TryCreate($Matches[2],[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.Fragment -or $uri.Query -or $uri.AbsolutePath.Trim('/').Split('/').Count -lt 2) { throw 'Expected public HTTPS repository URL.' }
 }
}
if ($config.PSObject.Properties.Name -contains 'ExplorerSources') { Assert-SourceList $config.ExplorerSources }
foreach ($location in @($config.FirmwareHashes,$config.TitleDb)) {
 if ($location.PSObject.Properties.Name -contains 'Sources') { Assert-SourceList $location.Sources }
}

$seenTitleRepositories = @{}
foreach ($source in $titleSources) {
 if ($seenTitleRepositories.ContainsKey($source.Repository) -or ($null -ne $source.Sources -and @($source.Sources).Count -gt 0)) {
  throw 'Expected unique TitleDB GitHub repositories.'
 }
 $seenTitleRepositories[$source.Repository] = $true
}
Write-Host 'External service sources validated.'

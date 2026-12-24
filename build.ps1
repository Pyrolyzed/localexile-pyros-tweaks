<#
.SYNOPSIS
  Builds both variants for Waypoint: out\pyrostweaks\ (no core patches) and out\pyrostweaks-core-patch\ (install one with
  "Install from folder"), and their out\<id>-<version>.zip.

.DESCRIPTION
  The Core Patch variant is mods\pyrostweaks with the extra features, settings and id of mods\pyrostweaks-core-patch.
  A folder holds what goes into Mods\Binaries\<id>\: mod.json, settings.json (and one per language), the shared and server scripts and
  <id>.Client.dll; no game data (the client half builds its tables from the player's own client). The zip, with
  its .sha256, is the GitHub release asset Waypoint's repository install takes (tag <id>-v<version>).
  mods\pyrostweaks itself can't be installed as it is: Waypoint takes its Client\ folder (the client half's source) for
  client files. Needs the .NET 10 SDK; the client project finds
  LocalExile.Client.Sdk in the LocalExile-ClientExtender checkout or the LocalExile-Dev folder beside "My Mods", or
  pass -LocalExile.

.EXAMPLE
  .\build.ps1
.EXAMPLE
  .\build.ps1 -LocalExile D:\Games\LocalExile\LocalExile-Dev
#>
param([string]$LocalExile)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$base = Join-Path $PSScriptRoot 'mods\pyrostweaks'
$out = Join-Path $PSScriptRoot 'out'
# "Enabled" and "Turns {0} on or off." in Simplified Chinese, as codes: this file has no byte order mark for Windows PowerShell.
$words = @("$([char]0x542F)$([char]0x7528)", "$([char]0x5F00)$([char]0x542F)$([char]0x6216)$([char]0x5173)$([char]0x95ED)$([char]0x300C){0}$([char]0x300D)$([char]0x3002)")

# settings.json: the settings outside the groups, then the base's groups and the variant's own in the order of their
# labels, in English and, with the texts of each settings.zh-Hans.json, in Simplified Chinese. The mod puts the one its
# language setting asks for in settings.json's place, so the two differ in nothing but their texts.
function Write-Settings([string[]]$folders, [string]$stage) {
    $all = Get-Content -Raw -Encoding utf8 (Join-Path $base 'settings.json') | ConvertFrom-Json
    $texts = @{}
    $entries = foreach ($folder in $folders) {
        (Get-Content -Raw -Encoding utf8 (Join-Path $folder 'settings.json') | ConvertFrom-Json).settings.PSObject.Properties
        (Get-Content -Raw -Encoding utf8 (Join-Path $folder 'settings.zh-Hans.json') | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $texts[$_.Name] = $_.Value }
    }
    $sorted = [ordered]@{}
    $entries | Sort-Object { $_.Value.type -eq 'group' }, { $_.Value.label } | ForEach-Object { $sorted[$_.Name] = $_.Value }
    $all.settings = [pscustomobject]$sorted
    foreach ($to in 'settings.json', 'settings.en.json') { [System.IO.File]::WriteAllText((Join-Path $stage $to), ($all | ConvertTo-Json -Depth 20 -Compress)) }

    $used = @{}
    $translate = {
        param($what, [string]$key)
        $text = @($texts[$key])
        if ($text.Count -ne 2 -or -not $text[0] -or -not $text[1]) { throw "settings.zh-Hans.json has no label and description for $key." }
        $used[$key] = $true
        $what.label = $text[0]; $what.description = $text[1]
    }
    foreach ($group in $all.settings.PSObject.Properties | Where-Object { $_.Value.type -eq 'group' }) {
        & $translate $group.Value $group.Name
        foreach ($setting in $group.Value.settings.PSObject.Properties) {
            if ($setting.Name -eq 'enabled') { $setting.Value.label = $words[0]; $setting.Value.description = $words[1] -f $group.Value.label }
            else { & $translate $setting.Value "$($group.Name).$($setting.Name)" }
        }
    }
    $unused = @($texts.Keys | Where-Object { -not $used[$_] })
    if ($unused.Count) { throw "settings.zh-Hans.json has texts for settings that do not exist: $($unused -join ', ')." }
    [System.IO.File]::WriteAllText((Join-Path $stage 'settings.zh-Hans.json'), ($all | ConvertTo-Json -Depth 20 -Compress))
    # Waypoint reads no larger ones.
    Get-Item (Join-Path $stage 'settings*.json') | Where-Object Length -gt 250KB | ForEach-Object { throw "$($_.Name) is $($_.Length) bytes, too much for Waypoint." }
}

function Build-Variant([string]$id) {
    $m = Join-Path $PSScriptRoot "mods\$id"
    $stage = Join-Path $out $id
    $version = (Get-Content -Raw (Join-Path $m 'mod.json') | ConvertFrom-Json).version

    if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item (Join-Path $base '*.cs'), (Join-Path $base 'Server\*.cs') $stage
    if ($m -ne $base) {
        Copy-Item (Join-Path $m '*.cs'), (Join-Path $m 'Server\*.cs') $stage -Force
    }
    Write-Settings @(@($base, $m) | Select-Object -Unique) $stage
    Copy-Item (Join-Path $m 'mod.json') $stage

    $build = (Join-Path $out "build\$id.Client").Replace('\', '/') + '/'   # a \ before the closing quote would escape it
    $props = @("-p:ModClientOutput=$build", "-p:ModVariant=$id")
    if ($LocalExile) { $props += "-p:LocalExileRoot=$((Resolve-Path -LiteralPath $LocalExile).Path)" }
    dotnet build (Join-Path $base 'Client\PyrosTweaks.Client.csproj') -c Release -v q -nologo @props
    if ($LASTEXITCODE -ne 0) { throw "Building the client half of $id failed (exit $LASTEXITCODE)." }
    $dll = Join-Path $build "$id.Client.dll"
    if (-not (Test-Path $dll)) { throw "No ${dll}: the client project found no LocalExile.Client.Sdk (pass -LocalExile)." }
    Copy-Item $dll $stage

    $zip = Join-Path $out "$id-$version.zip"
    if (Test-Path $zip) { Remove-Item $zip }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        Get-ChildItem $stage -Recurse -File | ForEach-Object {
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName,
                $_.FullName.Substring($stage.Length + 1).Replace('\', '/'))
        }
    } finally { $archive.Dispose() }
    $hash = (Get-FileHash -Algorithm SHA256 $zip).Hash.ToLowerInvariant()
    [System.IO.File]::WriteAllText("$zip.sha256", "$hash  $(Split-Path -Leaf $zip)`n")
    Write-Host "Install $stage with Waypoint's 'Install from folder' (or $zip)."
}

'pyrostweaks', 'pyrostweaks-core-patch' | ForEach-Object { Build-Variant $_ }

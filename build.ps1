<#
.SYNOPSIS
  Builds both variants for Waypoint: out\pyrostweaks\ (no core patches) and out\pyrostweaks-core-patch\ (install one with
  "Install from folder"), and their out\<id>-<version>.zip.

.DESCRIPTION
  The Core Patch variant is mods\pyrostweaks with the extra features, settings and id of mods\pyrostweaks-core-patch.
  A folder holds what goes into Mods\Binaries\<id>\: mod.json, settings.json, the shared and server scripts and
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

# The base's settings groups and the variant's own, in the order of their labels.
function Join-Settings([string]$first, [string]$second, [string]$to) {
    $all = Get-Content -Raw -Encoding utf8 $first | ConvertFrom-Json
    $more = Get-Content -Raw -Encoding utf8 $second | ConvertFrom-Json
    $groups = [ordered]@{}
    @($all.settings.PSObject.Properties) + @($more.settings.PSObject.Properties) | Sort-Object { $_.Value.label } |
        ForEach-Object { $groups[$_.Name] = $_.Value }
    $all.settings = [pscustomobject]$groups
    [System.IO.File]::WriteAllText($to, ($all | ConvertTo-Json -Depth 20))
}

function Build-Variant([string]$id) {
    $m = Join-Path $PSScriptRoot "mods\$id"
    $stage = Join-Path $out $id
    $version = (Get-Content -Raw (Join-Path $m 'mod.json') | ConvertFrom-Json).version

    if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item (Join-Path $base 'settings.json'), (Join-Path $base '*.cs'), (Join-Path $base 'Server\*.cs') $stage
    if ($m -ne $base) {
        Copy-Item (Join-Path $m '*.cs'), (Join-Path $m 'Server\*.cs') $stage -Force
        Join-Settings (Join-Path $base 'settings.json') (Join-Path $m 'settings.json') (Join-Path $stage 'settings.json')
    }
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

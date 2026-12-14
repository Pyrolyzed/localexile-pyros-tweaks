<#
.SYNOPSIS
  Builds Pyro's Tweaks for Waypoint: out\pyrostweaks\ (install it with "Install from folder") and
  out\pyrostweaks-<version>.zip.

.DESCRIPTION
  The folder holds what goes into Mods\Binaries\pyrostweaks\: mod.json, settings.json, the shared and server scripts,
  pyrostweaks.Client.dll and the client tables (client-tables\, built by tools\build-client-tables.ps1; the server half
  serves those of the features that are on to the client). mods\pyrostweaks itself can't be installed as it is: Waypoint
  takes its Client\ folder (the client half's source) for client files. Needs the .NET 10 SDK; the client project finds
  LocalExile.Client.Sdk in the LocalExile-ClientExtender checkout or the LocalExile-Dev folder beside "My Mods", or
  pass -LocalExile.

.EXAMPLE
  .\build.ps1
.EXAMPLE
  .\build.ps1 -LocalExile D:\Games\LocalExile\LocalExile-Dev
#>
param([string]$LocalExile)
$ErrorActionPreference = 'Stop'
$m = Join-Path $PSScriptRoot 'mods\pyrostweaks'
$out = Join-Path $PSScriptRoot 'out'
$stage = Join-Path $out 'pyrostweaks'
$version = (Get-Content -Raw (Join-Path $m 'mod.json') | ConvertFrom-Json).version

if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item (Join-Path $m 'mod.json'), (Join-Path $m 'settings.json'), (Join-Path $m '*.cs'), (Join-Path $m 'Server\*.cs') $stage

$tables = Join-Path $m 'client-tables'
if (Get-ChildItem $tables -Recurse -File -Filter *.datc64 -ErrorAction SilentlyContinue) {
    Copy-Item -Recurse $tables $stage
} else {
    Write-Warning "No client tables in ${tables}: run tools\build-client-tables.ps1 first, or Cosmetic Tiers, Foulborn Affinity and Genesis Tree show nothing in the client."
}

$build = Join-Path $out 'build\pyrostweaks.Client\'
$props = @("-p:ModClientOutput=$build")
if ($LocalExile) { $props += "-p:LocalExileRoot=$((Resolve-Path -LiteralPath $LocalExile).Path)" }
dotnet build (Join-Path $m 'Client\PyrosTweaks.Client.csproj') -c Release -v q -nologo @props
if ($LASTEXITCODE -ne 0) { throw "Building the client half failed (exit $LASTEXITCODE)." }
$dll = Join-Path $build 'pyrostweaks.Client.dll'
if (-not (Test-Path $dll)) { throw "No ${dll}: the client project found no LocalExile.Client.Sdk (pass -LocalExile)." }
Copy-Item $dll $stage

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = Join-Path $out "pyrostweaks-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }
$archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    Get-ChildItem $stage -Recurse -File | ForEach-Object {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName,
            $_.FullName.Substring($stage.Length + 1).Replace('\', '/'))
    }
} finally { $archive.Dispose() }

Write-Host "Install $stage with Waypoint's 'Install from folder' (or $zip)."

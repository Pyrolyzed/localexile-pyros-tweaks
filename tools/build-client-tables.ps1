<#
.SYNOPSIS
  Builds the client tables Pyro's Tweaks replaces, from your own client, into mods\pyrostweaks\client-tables\Data\.

.DESCRIPTION
  - TieredMicrotransactions.datc64 (Cosmetic Tiers): every tier threshold 0.
  - StashTabAffinities.datc64 (Foulborn Affinity): a Foulborn row on affinity 2.
  - PassiveSkills.datc64 (Genesis Tree 3.27): the 52 Genesis Tree nodes at their 3.27 stats (data\genesis-3.27-client.json).
  The tables are read from a LocalExile *release* install's Client\ with its app\ libraries and bundled Node
  (LocalExile-Main by default; a source install such as LocalExile-Dev has neither). The client files are the same 3.29
  build in every install. The output is game data: it is gitignored and never committed. Run it again after a client
  update, then build.ps1 and reinstall. Needs the .NET 10 SDK.

.EXAMPLE
  .\tools\build-client-tables.ps1
.EXAMPLE
  .\tools\build-client-tables.ps1 -LocalExile D:\Games\LocalExile\LocalExile-Main
#>
param([string]$LocalExile = (Join-Path $PSScriptRoot '..\..\..\LocalExile-Main'))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $LocalExile).Path
if (-not (Test-Path (Join-Path $root 'app\GamePack.dll'))) { throw "$root is not a LocalExile release install (no app\GamePack.dll): pass -LocalExile." }
$repo = Split-Path -Parent $PSScriptRoot
$data = Join-Path $repo 'mods\pyrostweaks\client-tables\Data'
New-Item -ItemType Directory -Force $data | Out-Null

function Invoke-Tool([string]$project, [string[]]$arguments) {
    dotnet run --project (Join-Path $PSScriptRoot $project) -c Release -v q "-p:LocalExile=$root" -- @arguments
    if ($LASTEXITCODE -ne 0) { throw "$project failed (exit $LASTEXITCODE)." }
}

Invoke-Tool 'CosmeticTiersTable' @($root, (Join-Path $data 'TieredMicrotransactions.datc64'))
Invoke-Tool 'FoulbornAffinityTable' @($root, (Join-Path $data 'StashTabAffinities.datc64'))
Invoke-Tool 'GenesisClientTable' @($root, (Join-Path $repo 'data\genesis-3.27-client.json'), (Join-Path $data 'PassiveSkills.datc64'))
Write-Host "Built $data. Now run build.ps1 and install out\pyrostweaks with Waypoint's 'Install from folder'."

# Mirrors a mod package into <game>\mods\<mod>. Only that one folder is touched.

param(
    [string]$Mod = "qol_megamod",
    [string]$Game = ""
)
$ErrorActionPreference = "Stop"
. "$PSScriptRoot\common.ps1"
if (-not $Game) { $Game = $DefaultGame }

$source = Join-Path $RepoRoot "mods\$Mod"
$target = Join-Path $Game "mods\$Mod"
if (-not (Test-Path (Join-Path $source "engine\$Mod.dll"))) { throw "No built dll in $source\engine. Run tools/build.ps1 first." }

robocopy $source $target /MIR /NJH /NJS /NP /NDL | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy failed (exit $LASTEXITCODE)" }
"DEPLOY_OK $target"

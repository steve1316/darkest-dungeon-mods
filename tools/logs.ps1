# Prints the end of ddx.log and the mod's own log from the game folder.

param(
    [string]$Mod = "qol_megamod",
    [string]$Game = "",
    [int]$Lines = 40,
    [string]$Pattern = ""
)
. "$PSScriptRoot\common.ps1"
if (-not $Game) { $Game = $DefaultGame }

foreach ($name in @("ddx.log", "$Mod.log")) {
    $path = Join-Path $Game $name
    "===== $name"
    if (-not (Test-Path $path)) { "(missing)"; continue }
    if ($Pattern) { Select-String -Path $path -Pattern $Pattern | Select-Object -Last $Lines | ForEach-Object { $_.Line } }
    else { Get-Content $path -Tail $Lines }
}

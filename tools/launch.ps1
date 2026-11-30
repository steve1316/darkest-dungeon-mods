# Starts the game through DDX's launcher. Steam must be running.

param([string]$Game = "")
$ErrorActionPreference = "Stop"
. "$PSScriptRoot\common.ps1"
if (-not $Game) { $Game = $DefaultGame }

if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { throw "Steam is not running. Start it first." }
if (Get-Process Darkest -ErrorAction SilentlyContinue) { throw "Darkest.exe is already running. Close it first." }

$launcher = Join-Path $DdxWorkshop "bin\ddxlaunch.exe"
Start-Process -FilePath $launcher -ArgumentList @("--game", "`"$Game`"") -WorkingDirectory $Game
"LAUNCH_OK $launcher"

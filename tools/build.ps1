# Builds a mod's C# client with NativeAOT, copies the dll into the mod package, and compiles its strings.
# Output goes to build.log at the repo root. Only the tail is printed on failure.

param(
    [string]$Mod = "qol_megamod",
    [string]$Project = "QolMegamod",
    [string]$Configuration = "Release"
)
$ErrorActionPreference = "Stop"
. "$PSScriptRoot\common.ps1"

$log = Join-Path $RepoRoot "build.log"
$csproj = Join-Path $RepoRoot "src\$Project\$Project.csproj"
$package = Join-Path $RepoRoot "mods\$Mod"

# VS 2022's vcvarsall.bat calls vswhere.exe by bare name. If that fails, NativeAOT glues the error text onto the linker path.
$installer = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer"
if ($env:PATH -notlike "*$installer*") { $env:PATH = "$installer;$env:PATH" }

# The csproj sets the runtime (win-x64). An explicit PublishDir keeps the TFM and RID out of this script.
$publish = Join-Path $RepoRoot "publish\$Project"
dotnet publish $csproj -c $Configuration "-p:PublishDir=$publish\" *> $log
if ($LASTEXITCODE -ne 0) {
    Get-Content $log -Tail 30
    throw "dotnet publish failed (exit $LASTEXITCODE). Full output: $log"
}
$warnings = (Select-String -Path $log -Pattern "warning " -SimpleMatch | Measure-Object).Count

$engine = Join-Path $package "engine"
New-Item -ItemType Directory -Force $engine | Out-Null
$dll = Copy-Item (Join-Path $publish "$Mod.dll") $engine -Force -PassThru

# DDX's compiler writes <mod>_english.loc2 and the <mod>_modfiles.txt manifest.
$table = Join-Path $package "localization\$Mod.string_table.xml"
python (Join-Path $RepoRoot "vendor\ddx\tools\localization.py") $table --mod-name $Mod *>> $log
if ($LASTEXITCODE -ne 0) {
    Get-Content $log -Tail 10
    throw "localization.py failed (exit $LASTEXITCODE). Full output: $log"
}

$size = [math]::Round($dll.Length / 1KB)
"BUILD_OK $Mod.dll ${size} KB, $warnings warning lines. Log: $log"

# setup-bepinex.ps1 - Install the vendored BepInEx (third_party/bepinex) into the
# Tangledeep folder. Idempotent: safe to re-run (e.g. after a game update wipes it).
# Unity 2020.3 Mono needs no entrypoint tweak, so the upstream default config is used
# as-is. After this, run build.ps1 to deploy the mod.
# Refuses (exit 1) when BepInEx 6 or another plugin is already installed; -Force overrides.

param([switch]$Force)

$ErrorActionPreference = "Stop"

. "$PSScriptRoot\scripts\TangledeepGameLocator.ps1"

# --- Locate the game install ---
# TANGLEDEEP_GAME env var wins; otherwise auto-detect Steam and GOG installs.
$Game = Resolve-TangledeepGame
if (-not (Test-TangledeepGameDir $Game)) {
    Write-Host "ERROR: Tangledeep not found at: $Game" -ForegroundColor Red
    Write-Host "Set the TANGLEDEEP_GAME environment variable to the game folder." -ForegroundColor Red
    exit 1
}

# --- Refuse to mix loaders / accessibility mods unless told to ---
# A BepInEx 6 install (e.g. from another Tangledeep accessibility mod's release zip) has a
# different core and doorstop target; copying BepInEx 5 over it leaves a broken mixed loader.
# Another screen-reader plugin would fight Tangledeeper for speech and keys. Both are silent
# failures for a blind player, so stop and say exactly what to do.
$CoreDir = "$Game\BepInEx\core"
$problems = @()
if ((Test-Path "$CoreDir\BepInEx.Unity.dll") -or (Test-Path "$CoreDir\BepInEx.Core.dll")) {
    $problems += "BepInEx 6 is installed in $Game\BepInEx (Tangledeeper needs BepInEx 5)."
}
$OtherPlugins = @()
if (Test-Path "$Game\BepInEx\plugins") {
    $OtherPlugins = Get-ChildItem "$Game\BepInEx\plugins" -Recurse -Filter *.dll -File |
        Where-Object { $_.DirectoryName -notlike "*\plugins\Tangledeeper*" }
}
foreach ($p in $OtherPlugins) {
    $problems += "Another plugin is installed: $($p.FullName)"
}
if ($problems.Count -gt 0 -and -not $Force) {
    Write-Host "Not installing yet:" -ForegroundColor Red
    $problems | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    Write-Host ""
    Write-Host "Another accessibility mod (such as TangledeepAccess) would fight Tangledeeper for speech" -ForegroundColor Yellow
    Write-Host "and keys. Move its files out of the game folder first: the BepInEx folder, winhttp.dll," -ForegroundColor Yellow
    Write-Host "doorstop_config.ini, and any Tolk/nvdaControllerClient DLLs it added. Then run this again." -ForegroundColor Yellow
    Write-Host "To install anyway, run: .\setup-bepinex.ps1 -Force" -ForegroundColor Yellow
    exit 1
}

$Vendor = "$PSScriptRoot\third_party\bepinex"
if (-not (Test-Path "$Vendor\winhttp.dll")) {
    Write-Host "ERROR: vendored BepInEx not found at $Vendor" -ForegroundColor Red
    exit 1
}

Write-Host "Installing BepInEx into $Game ..." -ForegroundColor Cyan

# --- Copy the loader proxy + doorstop config + core ---
foreach ($f in @("winhttp.dll", "doorstop_config.ini", "changelog.txt", ".doorstop_version")) {
    if (Test-Path "$Vendor\$f") { Copy-Item "$Vendor\$f" "$Game\$f" -Force }
}
$CoreDest = "$Game\BepInEx\core"
New-Item -ItemType Directory -Path $CoreDest -Force | Out-Null
Copy-Item "$Vendor\BepInEx\core\*" $CoreDest -Force
New-Item -ItemType Directory -Path "$Game\BepInEx\plugins" -Force | Out-Null

Write-Host ""
Write-Host "BepInEx installed. Now run build.ps1 to deploy the mod." -ForegroundColor Cyan
Write-Host "(First game launch after install generates BepInEx\config\BepInEx.cfg and LogOutput.log.)" -ForegroundColor DarkGray

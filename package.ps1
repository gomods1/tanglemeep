# package.ps1 - Build a release zip of Tangledeeper (BepInEx 5 + the mod, laid out like the
# game folder) and the offline installer that carries it, for sending the mod to someone who
# has no build tools. The installer finds Tangledeep through Steam (Browse fallback) and
# installs, updates or uninstalls; it never goes online. The packaged DLL is a shipping build:
# its dev server stays off unless TANGLEDEEPER_DEV=1.
#
#   .\package.ps1 [-Tag v0.1.0] [-NoBuild] [-NoInstaller]
#
# Zip:       artifacts\package\Tangledeeper-<tag>.zip
#   winhttp.dll, doorstop_config.ini, .doorstop_version   (BepInEx loader, game root)
#   BepInEx\core\...                                       (BepInEx 5.4.23.5 x64)
#   BepInEx\plugins\Tangledeeper\Tangledeeper.dll, prism.dll, Mono.CSharp.dll, README.md
#   BepInEx\plugins\Tangledeeper\licenses\Prism\...
# Payload:   release\payload\ (the same files, committed). CI cannot build the plugin, because it
#   compiles against the game's own DLLs, so .github/workflows/release.yml zips this folder
#   when a v* tag is pushed. Commit it with the version bump.
# Installer: ..\installer\TangledeepAccessibilityInstaller-<tag>-offline.exe
#   (built by ..\installer\build_offline_tangledeep.bat; needs Rust, CMake and Ninja)

param(
    [string]$Tag,
    [switch]$NoBuild,
    [switch]$NoInstaller,
    [string]$InstallerDir = "$PSScriptRoot\..\installer"
)

$ErrorActionPreference = "Stop"

# The tag defaults to <Version> in Directory.Build.props, the mod's single version source.
if (-not $Tag) {
    $Tag = "v" + ([xml](Get-Content "$PSScriptRoot\Directory.Build.props")).Project.PropertyGroup.Version
}
if ($Tag -notmatch '^v\d+\.\d+\.\d+$') {
    Write-Host "ERROR: tag must look like v1.2.3 (got '$Tag')" -ForegroundColor Red
    exit 1
}

. "$PSScriptRoot\scripts\TangledeepGameLocator.ps1"

# The shipping build (dev server off unless TANGLEDEEPER_DEV=1) gets its own artifacts tree, so
# build.ps1 and run-game.ps1 -NoBuild never deploy it, and this never packages a dev build.
$ShipArtifacts = "$PSScriptRoot\artifacts\shipping"
$BuildDir = "$ShipArtifacts\bin\Tangledeeper\release"
if (-not $NoBuild) {
    # The build compiles against this machine's game install (same resolution as build.ps1).
    $Game = Resolve-TangledeepGame
    if (-not (Test-TangledeepGameDir $Game)) {
        Write-Host "ERROR: Tangledeep not found at: $Game" -ForegroundColor Red
        Write-Host "Set the TANGLEDEEP_GAME environment variable to the game folder." -ForegroundColor Red
        exit 1
    }
    $env:TANGLEDEEP_GAME = $Game
    Write-Host "Building Tangledeeper (Release, shipping)..." -ForegroundColor Cyan
    dotnet build "$PSScriptRoot\Tangledeeper\Tangledeeper.csproj" -c Release -p:Shipping=true "-p:ArtifactsPath=$ShipArtifacts"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Build FAILED." -ForegroundColor Red
        exit 1
    }
}

# (source, path in the zip). Every source must exist: a missing file would ship a mod that
# cannot load, and the player would only hear silence.
$BepInEx = "$PSScriptRoot\third_party\bepinex"
$Prism = "$PSScriptRoot\third_party\prism"
$Plugin = "BepInEx/plugins/Tangledeeper"
$Files = @(
    @("$BepInEx\winhttp.dll", "winhttp.dll"),
    @("$BepInEx\doorstop_config.ini", "doorstop_config.ini"),
    @("$BepInEx\.doorstop_version", ".doorstop_version"),
    @("$BuildDir\Tangledeeper.dll", "$Plugin/Tangledeeper.dll"),
    @("$BuildDir\Mono.CSharp.dll", "$Plugin/Mono.CSharp.dll"),
    @("$Prism\prism.dll", "$Plugin/prism.dll"),
    @("$PSScriptRoot\README.md", "$Plugin/README.md"),
    @("$Prism\NOTICE", "$Plugin/licenses/Prism/NOTICE"),
    @("$Prism\LICENSE-MPL-2.0.txt", "$Plugin/licenses/Prism/LICENSE-MPL-2.0.txt")
)
foreach ($f in Get-ChildItem "$BepInEx\BepInEx\core" -File) {
    $Files += , @($f.FullName, "BepInEx/core/$($f.Name)")
}
$missing = $Files | Where-Object { -not (Test-Path -LiteralPath $_[0] -PathType Leaf) } | ForEach-Object { $_[0] }
if ($missing) {
    Write-Host "ERROR: missing files:" -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}

# ZipArchive directly, so entry names are exactly the forward-slash paths above.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$OutDir = "$PSScriptRoot\artifacts\package"
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
$Zip = "$OutDir\Tangledeeper-$Tag.zip"
if (Test-Path $Zip) { Remove-Item $Zip -Force }
$archive = [System.IO.Compression.ZipFile]::Open($Zip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($f in $Files) {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $f[0], $f[1], [System.IO.Compression.CompressionLevel]::Optimal)
    }
} finally {
    $archive.Dispose()
}
Write-Host ("{0} ({1:N0} bytes, {2} files)" -f $Zip, (Get-Item $Zip).Length, $Files.Count) -ForegroundColor Green

# Restage release\payload from scratch, so a file dropped from $Files leaves it too.
$Payload = "$PSScriptRoot\release\payload"
if (Test-Path $Payload) { Remove-Item $Payload -Recurse -Force }
foreach ($f in $Files) {
    $dest = Join-Path $Payload $f[1]
    New-Item -ItemType Directory -Path (Split-Path $dest) -Force | Out-Null
    Copy-Item -LiteralPath $f[0] -Destination $dest
}
Write-Host "Staged $Payload (commit it with the release)" -ForegroundColor Green

if ($NoInstaller) { exit 0 }

$Bat = Join-Path $InstallerDir "build_offline_tangledeep.bat"
if (-not (Test-Path $Bat)) {
    Write-Host "ERROR: installer build script not found at $Bat (pass -InstallerDir)" -ForegroundColor Red
    exit 1
}
& cmd /c "`"$Bat`" `"$Zip`" $Tag"
if ($LASTEXITCODE -ne 0) {
    Write-Host "Installer build FAILED." -ForegroundColor Red
    exit 1
}

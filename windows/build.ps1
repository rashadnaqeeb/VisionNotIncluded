# build.ps1 - Compile OniAccess and stage the result. It never copies into the
# game and never reloads it: windows\deploy.ps1 does that. Windows counterpart
# of build.sh, run from the repo root:
#   powershell -ExecutionPolicy Bypass -File windows\build.ps1 [-Release]
#
# Builds the host (OniAccess.dll, loaded and locked by the game) and the module
# (Module\OniAccess.Module.dll, byte-loaded by the host and hot-reloadable)
# against the game assemblies windows\oni-env.ps1 finds, then lays out
# build\<Configuration>\ exactly as the mod folder and release.zip are laid out.
# Debug is the default; -Release is the shipping build without the dev server.

param(
    [switch]$Release,
    [switch]$Help
)

if ($Help) {
    Write-Host "Usage: .\windows\build.ps1 [-Release] [-Help]"
    Write-Host "  Compiles the host and the module and stages them in build\<Configuration>\."
    Write-Host "  -Release  Release configuration (no dev server); the shipping build"
    Write-Host "  Deploying into the game is windows\deploy.ps1."
    exit 0
}

$ErrorActionPreference = "Stop"
$Repo = Split-Path -Parent $PSScriptRoot
$Config = if ($Release) { "Release" } else { "Debug" }
. "$PSScriptRoot\oni-env.ps1"

$HostProject   = "$Repo\OniAccess"
$ModuleProject = "$Repo\OniAccess.Module"
$Stage         = "$Repo\build\$Config"

# The module project references the host, so one build makes both.
Write-Host "Building OniAccess ($Config) against $($env:ONI_MANAGED)..." -ForegroundColor Cyan
dotnet build "$ModuleProject\OniAccess.Module.csproj" -c $Config -v quiet -nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build FAILED." -ForegroundColor Red
    exit 1
}

$HostDll = "$HostProject\bin\$Config\net48\OniAccess.dll"
if (-not (Test-Path $HostDll)) {
    Write-Host "ERROR: host DLL not found at $HostDll" -ForegroundColor Red
    exit 1
}
# The module's assembly name is timestamped per build; the project prunes older
# outputs, so the newest file is the one just built.
$ModuleDll = Get-ChildItem "$ModuleProject\bin\$Config\net48\OniAccess.Module_*.dll" -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime | Select-Object -Last 1
if (-not $ModuleDll) {
    Write-Host "ERROR: module DLL not found under $ModuleProject\bin\$Config\net48" -ForegroundColor Red
    exit 1
}

# --- Stage ---
[xml]$csproj = Get-Content "$HostProject\OniAccess.csproj"
$Version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (Test-Path $Stage) { Remove-Item $Stage -Recurse -Force }
New-Item -ItemType Directory -Path "$Stage\Module" -Force | Out-Null
Copy-Item $HostDll "$Stage\OniAccess.dll"
Copy-Item "$HostProject\mod.yaml" "$Stage\mod.yaml"
$modInfo = (Get-Content "$HostProject\mod_info.yaml" -Raw) -replace 'version: ".*"', "version: `"$Version`""
[System.IO.File]::WriteAllText("$Stage\mod_info.yaml", $modInfo)
Copy-Item $ModuleDll.FullName "$Stage\Module\OniAccess.Module.dll"
if ($Config -eq "Debug") {
    # Symbols, so a stack trace in the log carries line numbers.
    Copy-Item ($ModuleDll.FullName -replace '\.dll$', '.pdb') "$Stage\Module\OniAccess.Module.pdb"
    # The dev server's REPL compiler must sit at the mod root: the game's
    # loader resolves the host's dependencies from there.
    Copy-Item "$Repo\vendor\Mono.CSharp.dll" "$Stage\Mono.CSharp.dll"
}

foreach ($entry in @("osx\libprism.dylib", "win-x64\prism.dll", "linux-x64\libprism.so")) {
    $dest = "$Stage\native\$entry"
    New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
    Copy-Item "$Repo\prism\native\$entry" $dest
}
foreach ($entry in @("osx\libloadstar.dylib", "win-x64\loadstar.dll")) {
    Copy-Item "$Repo\loadstar\native\$entry" "$Stage\native\$entry"
}

# The licences of the mod and of the native libraries it ships. Each NOTICE
# names its licence files by paths relative to itself, so the two folders keep
# their layout side by side.
New-Item -ItemType Directory -Path "$Stage\licenses" -Force | Out-Null
Copy-Item "$Repo\LICENSE" "$Stage\licenses\LICENSE-VisionNotIncluded.txt"
foreach ($lib in @("prism", "loadstar")) {
    New-Item -ItemType Directory -Path "$Stage\licenses\$lib" -Force | Out-Null
    Copy-Item "$Repo\$lib\NOTICE" "$Stage\licenses\$lib\NOTICE"
    Copy-Item "$Repo\$lib\LICENSES" "$Stage\licenses\$lib\LICENSES" -Recurse
}

$PoFiles = Get-ChildItem "$Repo\translations\*.po" -ErrorAction SilentlyContinue
if ($PoFiles) {
    New-Item -ItemType Directory -Path "$Stage\translations" -Force | Out-Null
    $PoFiles | ForEach-Object { Copy-Item $_.FullName "$Stage\translations\$($_.Name)" }
}
$OggFiles = Get-ChildItem "$Repo\audio\*.ogg" -ErrorAction SilentlyContinue
if ($OggFiles) {
    New-Item -ItemType Directory -Path "$Stage\audio" -Force | Out-Null
    $OggFiles | ForEach-Object { Copy-Item $_.FullName "$Stage\audio\$($_.Name)" }
}

Write-Host "Staged $($ModuleDll.Name) in $Stage" -ForegroundColor Green

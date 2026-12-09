# deploy.ps1 - Copy a staged build into the Windows game's mod folder, and
# reload the module in a running game. Windows counterpart of scripts/deploy.sh,
# run from the repo root:
#   powershell -ExecutionPolicy Bypass -File windows\deploy.ps1 [-Module] [-Release] [-NoBuild]
#   (no switch)  build (Debug), then copy everything; the host needs a game restart to change
#   -Module      build, copy only the module, POST /reload
#   -Release     use the Release configuration
#   -NoBuild     deploy build\<Configuration>\ as it is
# It also keeps the mod enabled in mods.json (the game disables it after a
# crash or a version change).

param(
    [switch]$Module,
    [switch]$Release,
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"
$Repo = Split-Path -Parent $PSScriptRoot
$Config = if ($Release) { "Release" } else { "Debug" }
. "$PSScriptRoot\oni-env.ps1"
$Stage = "$Repo\build\$Config"
$ModsJson = "$OniDataDir\mods\mods.json"

if (-not $NoBuild) {
    if ($Release) { & "$PSScriptRoot\build.ps1" -Release } else { & "$PSScriptRoot\build.ps1" }
    if ($LASTEXITCODE -ne 0) { exit 1 }
}
if (-not (Test-Path "$Stage\OniAccess.dll") -or -not (Test-Path "$Stage\Module\OniAccess.Module.dll")) {
    Write-Host "ERROR: nothing staged in $Stage; run windows\build.ps1 first." -ForegroundColor Red
    exit 1
}

# Copy then rename, so the host never byte-loads a half-written file.
function Deploy-Module {
    New-Item -ItemType Directory -Path "$OniModDir\Module" -Force | Out-Null
    if (Test-Path "$Stage\Module\OniAccess.Module.pdb") {
        Copy-Item "$Stage\Module\OniAccess.Module.pdb" "$OniModDir\Module\OniAccess.Module.pdb" -Force
    } else {
        Remove-Item "$OniModDir\Module\OniAccess.Module.pdb" -Force -ErrorAction SilentlyContinue
    }
    Copy-Item "$Stage\Module\OniAccess.Module.dll" "$OniModDir\Module\OniAccess.Module.dll.tmp" -Force
    Move-Item "$OniModDir\Module\OniAccess.Module.dll.tmp" "$OniModDir\Module\OniAccess.Module.dll" -Force
}

if ($Module) {
    if (-not (Test-Path "$OniModDir\OniAccess.dll")) {
        Write-Host "ERROR: no host deployed in $OniModDir; run windows\deploy.ps1 without -Module first." -ForegroundColor Red
        exit 1
    }
    if ((Get-FileHash "$Stage\OniAccess.dll").Hash -ne (Get-FileHash "$OniModDir\OniAccess.dll").Hash) {
        Write-Host "WARNING: the staged host differs from the deployed one. Host changes need a full windows\deploy.ps1 and a game restart." -ForegroundColor Yellow
    }
    Deploy-Module
    Write-Host "Deployed the module." -ForegroundColor Green
    $health = curl.exe -s --max-time 2 "http://127.0.0.1:$OniDevPort/health"
    if ($health -match "ok") {
        Write-Host "Reloading the module in the running game..." -ForegroundColor Cyan
        curl.exe -s --max-time 90 -X POST "http://127.0.0.1:$OniDevPort/reload"
    } else {
        Write-Host "Dev server not answering on port $OniDevPort; the new module loads on the next game launch."
    }
    exit 0
}

# The whole staged folder replaces the deployed mod. The game locks the host
# DLL and the native libraries while it runs, so close the game first.
if (Test-Path $OniModDir) { Remove-Item $OniModDir -Recurse -Force }
New-Item -ItemType Directory -Path $OniModDir -Force | Out-Null
Copy-Item "$Stage\*" $OniModDir -Recurse -Force
Write-Host "Deployed $Stage to $OniModDir" -ForegroundColor Green

# --- Patch mods.json ---
# Enabled for the base game ("") and Spaced Out ("EXPANSION1_ID"), crash count
# reset, status Installed. Must be written as UTF-8 without a BOM: a BOM makes
# the game discard all mod state and find every mod again as disabled.
if (Test-Path $ModsJson) {
    $json = Get-Content $ModsJson -Raw -Encoding UTF8 | ConvertFrom-Json
    $found = $false
    foreach ($mod in $json.mods) {
        if ($mod.label.id -eq "OniAccess") {
            $mod.enabled = $true
            $mod.enabledForDlc = @("", "EXPANSION1_ID")
            $mod.crash_count = 0
            $mod.status = 1  # Status.Installed
            $found = $true
            break
        }
    }
    if (-not $found) {
        Write-Host "Mod entry not found in mods.json - the game will discover it on the next launch." -ForegroundColor Yellow
        Write-Host "Enable it in the Mods screen; later deploys keep it enabled."
    } else {
        # A crash while mods were loading leaves this set, and the next boot then
        # enters mod safe mode and disables every mod again.
        $json.mod_load_in_progress = $false
        $jsonText = $json | ConvertTo-Json -Depth 4
        [System.IO.File]::WriteAllText($ModsJson, $jsonText, [System.Text.UTF8Encoding]::new($false))
        Write-Host "Patched mods.json - mod is enabled." -ForegroundColor Green
    }
} else {
    Write-Host "mods.json not found - the game will create it on first launch." -ForegroundColor Yellow
}

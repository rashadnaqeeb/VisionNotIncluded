# oni-env.ps1 - Set $env:ONI_MANAGED, the folder of game assemblies the build
# compiles against. Dot-sourced by build.ps1 and test.ps1. Windows counterpart
# of scripts/oni-env.sh.
#
# Order: an ONI_MANAGED already in the environment; then the pinned copy at
# %USERPROFILE%\oni-rig\Managed; then Steam's live folder, with a warning,
# because the module references the game publicized and a Steam update can
# then break the build.
if (-not $env:ONI_MANAGED) {
    $Pinned = Join-Path $env:USERPROFILE "oni-rig\Managed"
    if (Test-Path "$Pinned\Assembly-CSharp.dll") {
        $env:ONI_MANAGED = $Pinned
    }
}
if (-not $env:ONI_MANAGED) {
    $SteamPaths = @()
    $RegSteam = (Get-ItemProperty -Path "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam" -Name InstallPath -ErrorAction SilentlyContinue).InstallPath
    $DefaultSteam = if ($RegSteam) { $RegSteam } else { "C:\Program Files (x86)\Steam" }
    if (Test-Path "$DefaultSteam\steamapps") {
        $SteamPaths += $DefaultSteam
    }
    $LibFolders = "$DefaultSteam\steamapps\libraryfolders.vdf"
    if (Test-Path $LibFolders) {
        $content = Get-Content $LibFolders -Raw
        [regex]::Matches($content, '"path"\s+"([^"]+)"') | ForEach-Object {
            $p = $_.Groups[1].Value -replace '\\\\', '\'
            if ($p -ne $DefaultSteam -and (Test-Path "$p\steamapps")) {
                $SteamPaths += $p
            }
        }
    }
    foreach ($steam in $SteamPaths) {
        $candidate = "$steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed"
        if (Test-Path $candidate) {
            $env:ONI_MANAGED = $candidate
            Write-Host "WARNING: compiling against Steam's live game folder, not a pinned copy: $candidate" -ForegroundColor Yellow
            break
        }
    }
    if (-not $env:ONI_MANAGED) {
        Write-Host "ERROR: Could not find the game's assemblies. Set the ONI_MANAGED environment variable to" -ForegroundColor Red
        Write-Host "  <SteamLibrary>\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed" -ForegroundColor Red
        exit 1
    }
}

$DocsDir = [Environment]::GetFolderPath("MyDocuments")
$OniDataDir = "$DocsDir\Klei\OxygenNotIncluded"
$OniModDir = "$OniDataDir\mods\local\OniAccess"
$OniDevPort = if ($env:ONIACCESS_DEV_PORT) { $env:ONIACCESS_DEV_PORT } else { "8772" }

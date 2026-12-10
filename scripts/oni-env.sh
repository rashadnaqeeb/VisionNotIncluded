# oni-env.sh - Export ONI_MANAGED, the folder of game assemblies the build
# compiles against. Sourced by build.sh and test.sh.
#
# The default is the pinned copy at ~/oni-rig/Managed, never Steam's live
# folder: the module references Assembly-CSharp publicized, so a Steam update
# would otherwise break every worktree's build at once. An ONI_MANAGED already
# in the environment wins.
if [ -z "${ONI_MANAGED:-}" ]; then
	export ONI_MANAGED="$HOME/oni-rig/Managed"
fi
if [ ! -f "$ONI_MANAGED/Assembly-CSharp.dll" ]; then
	echo "ERROR: no game assemblies at $ONI_MANAGED." >&2
	echo "  Copy the game's Managed folder there (on the Mac:" >&2
	echo "  <SteamLibrary>/steamapps/common/OxygenNotIncluded/OxygenNotIncluded.app/Contents/Resources/Data/Managed)," >&2
	echo "  or set ONI_MANAGED to a folder that holds them." >&2
	exit 1
fi

# Where the game keeps its data on the Mac, and the mod's two folders in it:
# the deployed mod, and the mod's own data (settings, the dev server marker).
ONI_DATA_DIR="$HOME/Library/Application Support/unity.Klei.Oxygen Not Included"
ONI_MOD_DIR="$ONI_DATA_DIR/mods/local/OniAccess"
ONI_MOD_DATA_DIR="$ONI_DATA_DIR/mods/OniAccess"
ONI_DEV_PORT="${ONIACCESS_DEV_PORT:-8772}"
ONI_PROCESS_PATTERN="Contents/MacOS/Oxygen Not Included"
# The game's app, for launching it. An ONI_APP already in the environment wins
# (a Steam library on another disk).
ONI_APP="${ONI_APP:-$HOME/Library/Application Support/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded.app}"
ONI_STEAM_APPID=457140

# oni-env.sh - Locate the Mac game's Managed directory and export ONI_MANAGED.
# Sourced by build.sh and test.sh. An ONI_MANAGED already in the environment
# wins; otherwise every Steam library folder is checked.
if [ -z "${ONI_MANAGED:-}" ]; then
	STEAM="$HOME/Library/Application Support/Steam"
	LIBRARIES=("$STEAM")
	VDF="$STEAM/steamapps/libraryfolders.vdf"
	if [ -f "$VDF" ]; then
		while IFS= read -r path; do
			LIBRARIES+=("$path")
		done < <(sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)".*/\1/p' "$VDF")
	fi
	for lib in "${LIBRARIES[@]}"; do
		candidate="$lib/steamapps/common/OxygenNotIncluded/OxygenNotIncluded.app/Contents/Resources/Data/Managed"
		if [ -d "$candidate" ]; then
			export ONI_MANAGED="$candidate"
			break
		fi
	done
	if [ -z "${ONI_MANAGED:-}" ]; then
		echo "ERROR: Could not find ONI. Set ONI_MANAGED to" >&2
		echo "  <SteamLibrary>/steamapps/common/OxygenNotIncluded/OxygenNotIncluded.app/Contents/Resources/Data/Managed" >&2
		exit 1
	fi
fi

# Where the game keeps its data on the Mac, the mod's own data folder in it
# (settings, the dev server marker), and what scripts/run-game.sh needs to
# launch the game. An ONI_APP already in the environment wins.
ONI_DATA_DIR="$HOME/Library/Application Support/unity.Klei.Oxygen Not Included"
ONI_MOD_DATA_DIR="$ONI_DATA_DIR/mods/OniAccess"
ONI_DEV_PORT="${ONIACCESS_DEV_PORT:-8772}"
ONI_PROCESS_PATTERN="Contents/MacOS/Oxygen Not Included"
ONI_APP="${ONI_APP:-$HOME/Library/Application Support/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded.app}"
ONI_STEAM_APPID=457140

#!/bin/bash
# enable-mod.sh - Keep the mod enabled in the game's mods.json. The game
# disables it after a crash or a version change, and a crash while mods load
# leaves the game in mod safe mode. Same logic as the EnableMod applet:
# enabled for the base game and Spaced Out, crash count reset, safe mode flag
# cleared.
set -euo pipefail
REPO="$(cd "$(dirname "$0")/.." && pwd)"
case "$(osascript -l JavaScript "$REPO/EnableMod/mac/EnableMod.js" --quiet)" in
	OK) echo "Patched mods.json - mod is enabled." ;;
	NOT_FOUND)
		echo "Mod entry not found in mods.json - the game will discover it on the next launch."
		echo "Then run scripts/enable-mod.sh (or EnableMod.app) to enable it." ;;
	NO_FILE)
		echo "mods.json not found - the game will create it on first launch."
		echo "Then run scripts/enable-mod.sh (or EnableMod.app) to enable it." ;;
	*) echo "ERROR: unexpected result from EnableMod.js" >&2; exit 1 ;;
esac

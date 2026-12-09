#!/bin/bash
# deploy.sh - Copy a staged build into the game's mod folder, and reload the
# module in a running game. Only the tester thread and the owner run this: the
# game is shared, and a deploy lands in whatever is running.
#
#   scripts/deploy.sh             build (Debug), then copy everything; the host
#                                 needs a game restart to change
#   scripts/deploy.sh --module    build, copy only the module, POST /reload
#   scripts/deploy.sh --release   use the Release configuration
#   scripts/deploy.sh --no-build  deploy build/<Configuration>/ as it is
set -euo pipefail

CONFIG=Debug
MODULE_ONLY=0
NO_BUILD=0
for arg in "$@"; do
	case "$arg" in
		--module) MODULE_ONLY=1 ;;
		--release) CONFIG=Release ;;
		--no-build) NO_BUILD=1 ;;
		-h|--help) sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
		*) echo "Unknown option: $arg" >&2; exit 1 ;;
	esac
done

REPO="$(cd "$(dirname "$0")/.." && pwd)"
source "$REPO/scripts/oni-env.sh"
STAGE="$REPO/build/$CONFIG"

if [ "$NO_BUILD" -eq 0 ]; then
	if [ "$CONFIG" = "Release" ]; then "$REPO/build.sh" --release; else "$REPO/build.sh"; fi
fi
if [ ! -f "$STAGE/OniAccess.dll" ] || [ ! -f "$STAGE/Module/OniAccess.Module.dll" ]; then
	echo "ERROR: nothing staged in $STAGE; run ./build.sh first." >&2
	exit 1
fi

game_running() { pgrep -f "$ONI_PROCESS_PATTERN" >/dev/null; }

# Copy then rename, so the host never byte-loads a half-written file.
deploy_module() {
	mkdir -p "$ONI_MOD_DIR/Module"
	if [ -f "$STAGE/Module/OniAccess.Module.pdb" ]; then
		cp "$STAGE/Module/OniAccess.Module.pdb" "$ONI_MOD_DIR/Module/OniAccess.Module.pdb"
	else
		rm -f "$ONI_MOD_DIR/Module/OniAccess.Module.pdb"
	fi
	cp "$STAGE/Module/OniAccess.Module.dll" "$ONI_MOD_DIR/Module/OniAccess.Module.dll.tmp"
	mv -f "$ONI_MOD_DIR/Module/OniAccess.Module.dll.tmp" "$ONI_MOD_DIR/Module/OniAccess.Module.dll"
}

if [ "$MODULE_ONLY" -eq 1 ]; then
	if [ ! -f "$ONI_MOD_DIR/OniAccess.dll" ]; then
		echo "ERROR: no host deployed in $ONI_MOD_DIR; run scripts/deploy.sh without --module first." >&2
		exit 1
	fi
	if ! cmp -s "$STAGE/OniAccess.dll" "$ONI_MOD_DIR/OniAccess.dll"; then
		echo "WARNING: the staged host differs from the deployed one. Host changes need a full scripts/deploy.sh and a game restart." >&2
	fi
	deploy_module
	echo "Deployed the module."
	if curl -s --max-time 2 "http://127.0.0.1:$ONI_DEV_PORT/health" | grep -q ok; then
		echo "Reloading the module in the running game..."
		curl -s --max-time 90 -X POST "http://127.0.0.1:$ONI_DEV_PORT/reload"
	else
		echo "Dev server not answering on port $ONI_DEV_PORT; the new module loads on the next game launch."
	fi
	exit 0
fi

if game_running; then
	echo "NOTE: the game is running. The module can be reloaded (--module); the host and the native libraries change on the next launch." >&2
fi

# The whole staged folder replaces the deployed mod. The mod's data folder
# (settings, the dev server marker) is a different folder and is not touched.
mkdir -p "$ONI_MOD_DIR"
rsync -a --delete --exclude 'Module/OniAccess.Module.dll' --exclude 'Module/OniAccess.Module.pdb' "$STAGE/" "$ONI_MOD_DIR/"
deploy_module
echo "$CONFIG rewrite build from $REPO" > "$ONI_MOD_DIR/.deployed-build"
echo "Deployed $STAGE to $ONI_MOD_DIR"

"$REPO/scripts/enable-mod.sh"

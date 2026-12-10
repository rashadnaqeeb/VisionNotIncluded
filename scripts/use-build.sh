#!/bin/bash
# use-build.sh - Swap the mod deployed in the game between a published release
# and this checkout's build, so the owner can play the release between test
# sessions. The game must be closed: the host DLL is loaded for the life of
# the process.
#
#   scripts/use-build.sh released [version]   a published release (default: the latest)
#   scripts/use-build.sh local [--release]    this checkout's build (Debug by default)
#   scripts/use-build.sh status               which one is deployed now
#
# The released build is downloaded once from the GitHub release and kept in
# ~/oni-rig/builds. The two builds keep their settings in different files in
# the mod's data folder, so swapping never damages either.
set -euo pipefail

REPO="$(cd "$(dirname "$0")/.." && pwd)"
source "$REPO/scripts/oni-env.sh"
MARK="$ONI_MOD_DIR/.deployed-build"

WHICH="${1:-}"
case "$WHICH" in
	status)
		if [ -f "$MARK" ]; then cat "$MARK"; else echo "unknown (not deployed by these scripts)"; fi
		exit 0 ;;
	released|local) ;;
	*) sed -n '2,13p' "$0" | sed 's/^# \{0,1\}//'; exit 1 ;;
esac

if pgrep -f "$ONI_PROCESS_PATTERN" >/dev/null; then
	echo "ERROR: the game is running. Close it first." >&2
	exit 1
fi

if [ "$WHICH" = "local" ]; then
	if [ "${2:-}" = "--release" ]; then exec "$REPO/scripts/deploy.sh" --release; fi
	exec "$REPO/scripts/deploy.sh"
fi

VERSION="${2:-}"
if [ -z "$VERSION" ]; then
	VERSION="$(gh release view --repo rashadnaqeeb/VisionNotIncluded --json tagName --jq .tagName)"
	VERSION="${VERSION#v}"
fi
CACHE="$HOME/oni-rig/builds/released-$VERSION"
if [ ! -f "$CACHE/OniAccess.dll" ]; then
	echo "Downloading release $VERSION..."
	TMP="$(mktemp -d)"
	trap 'rm -rf "$TMP"' EXIT
	gh release download "v$VERSION" --repo rashadnaqeeb/VisionNotIncluded -p release.zip -D "$TMP"
	mkdir -p "$TMP/unpacked"
	unzip -q "$TMP/release.zip" -d "$TMP/unpacked"
	if [ ! -f "$TMP/unpacked/OniAccess.dll" ]; then
		echo "ERROR: release.zip of $VERSION has no OniAccess.dll at its top level." >&2
		exit 1
	fi
	mkdir -p "$(dirname "$CACHE")"
	rm -rf "$CACHE"
	mv "$TMP/unpacked" "$CACHE"
fi

mkdir -p "$ONI_MOD_DIR"
rsync -a --delete "$CACHE/" "$ONI_MOD_DIR/"
echo "released $VERSION" > "$MARK"
echo "Deployed release $VERSION to $ONI_MOD_DIR"
"$REPO/scripts/enable-mod.sh"

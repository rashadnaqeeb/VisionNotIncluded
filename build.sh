#!/bin/bash
# build.sh - Compile OniAccess and stage the result. It never copies into the
# game and never reloads it: scripts/deploy.sh does that, and only the tester
# and the owner run it.
#
# Builds the host (OniAccess.dll, loaded and locked by the game) and the module
# (Module/OniAccess.Module.dll, byte-loaded by the host and hot-reloadable)
# against the pinned game assemblies (scripts/oni-env.sh), then lays out
# build/<Configuration>/ exactly as the mod folder and release.zip are laid
# out: the host, mod.yaml and mod_info.yaml at the top, Module/, native/,
# licenses/, translations/ and audio/. windows/build.ps1 is the Windows counterpart.
#
# Debug is the default: the dev server is compiled in but stays inert without
# its marker file. Release builds carry none of it.
set -euo pipefail

CONFIG=Debug
for arg in "$@"; do
	case "$arg" in
		--release) CONFIG=Release ;;
		-h|--help)
			echo "Usage: ./build.sh [--release]"
			echo "  Compiles the host and the module and stages them in build/<Configuration>/."
			echo "  --release   Release configuration (no dev server); the shipping build"
			echo "  Deploying into the game is scripts/deploy.sh."
			exit 0 ;;
		*) echo "Unknown option: $arg" >&2; exit 1 ;;
	esac
done

REPO="$(cd "$(dirname "$0")" && pwd)"
source "$REPO/scripts/oni-env.sh"

HOST_PROJECT="$REPO/OniAccess"
MODULE_PROJECT="$REPO/OniAccess.Module"
STAGE="$REPO/build/$CONFIG"

# The module project references the host, so one build makes both.
echo "Building OniAccess ($CONFIG) against $ONI_MANAGED..."
dotnet build "$MODULE_PROJECT/OniAccess.Module.csproj" -c "$CONFIG" -v quiet -nologo

HOST_DLL="$HOST_PROJECT/bin/$CONFIG/net48/OniAccess.dll"
if [ ! -f "$HOST_DLL" ]; then
	echo "ERROR: host DLL not found at $HOST_DLL" >&2
	exit 1
fi
# The module's assembly name is timestamped per build (see its csproj); the
# project prunes older outputs, so the newest file is the one just built.
MODULE_DLL="$(ls -t "$MODULE_PROJECT/bin/$CONFIG/net48"/OniAccess.Module_*.dll 2>/dev/null | head -1 || true)"
if [ -z "$MODULE_DLL" ]; then
	echo "ERROR: module DLL not found under $MODULE_PROJECT/bin/$CONFIG/net48" >&2
	exit 1
fi

# --- Stage ---
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$HOST_PROJECT/OniAccess.csproj")"
rm -rf "$STAGE"
mkdir -p "$STAGE/Module"
cp "$HOST_DLL" "$STAGE/OniAccess.dll"
cp "$HOST_PROJECT/mod.yaml" "$STAGE/"
sed "s/^version: \".*\"/version: \"$VERSION\"/" "$HOST_PROJECT/mod_info.yaml" > "$STAGE/mod_info.yaml"
cp "$MODULE_DLL" "$STAGE/Module/OniAccess.Module.dll"
if [ "$CONFIG" = "Debug" ]; then
	# Symbols, so a stack trace in the log carries line numbers.
	cp "${MODULE_DLL%.dll}.pdb" "$STAGE/Module/OniAccess.Module.pdb"
	# The dev server's REPL compiler must sit at the mod root: the game's
	# loader resolves the host's dependencies from there.
	cp "$REPO/vendor/Mono.CSharp.dll" "$STAGE/Mono.CSharp.dll"
fi

for entry in osx/libprism.dylib win-x64/prism.dll linux-x64/libprism.so; do
	mkdir -p "$STAGE/native/$(dirname "$entry")"
	cp "$REPO/prism/native/$entry" "$STAGE/native/$entry"
done
for entry in osx/libloadstar.dylib win-x64/loadstar.dll; do
	cp "$REPO/loadstar/native/$entry" "$STAGE/native/$entry"
done

# The licences of the mod and of the native libraries it ships. Each NOTICE
# names its licence files by paths relative to itself, so the two folders keep
# their layout side by side.
mkdir -p "$STAGE/licenses"
cp "$REPO/LICENSE" "$STAGE/licenses/LICENSE-VisionNotIncluded.txt"
for lib in prism loadstar; do
	mkdir -p "$STAGE/licenses/$lib"
	cp "$REPO/$lib/NOTICE" "$STAGE/licenses/$lib/NOTICE"
	cp -R "$REPO/$lib/LICENSES" "$STAGE/licenses/$lib/LICENSES"
done

shopt -s nullglob
PO_FILES=("$REPO"/translations/*.po)
OGG_FILES=("$REPO"/audio/*.ogg)
shopt -u nullglob
if [ "${#PO_FILES[@]}" -gt 0 ]; then
	mkdir -p "$STAGE/translations"
	cp "${PO_FILES[@]}" "$STAGE/translations/"
fi
if [ "${#OGG_FILES[@]}" -gt 0 ]; then
	mkdir -p "$STAGE/audio"
	cp "${OGG_FILES[@]}" "$STAGE/audio/"
fi

echo "Staged $(basename "$MODULE_DLL") in $STAGE"

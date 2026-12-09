#!/bin/bash
# vendor-loadstar.sh - Copy the Loadstar libraries into loadstar/native/ and
# prepare the Mac one for this game.
#
#   scripts/vendor-loadstar.sh [folder]     default: ~/oni-rig/loadstar
# The folder holds macos/libloadstar.dylib (universal: the game runs natively
# on both Mac architectures) and windows/loadstar.dll (64-bit).
#
# The Mac library gets the bare install name "libloadstar.dylib": Mono asks
# dyld for DllImport("loadstar") by leaf name, and dyld answers a leaf name
# with an image already loaded under that install name, which is the copy the
# host preloads by full path (Mod.PreloadNativeSpeech). Changing the name
# breaks the signature, so the library is signed again ad hoc.
set -euo pipefail
REPO="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${1:-$HOME/oni-rig/loadstar}"
cp "$SRC/macos/libloadstar.dylib" "$REPO/loadstar/native/osx/libloadstar.dylib"
cp "$SRC/windows/loadstar.dll" "$REPO/loadstar/native/win-x64/loadstar.dll"
install_name_tool -id libloadstar.dylib "$REPO/loadstar/native/osx/libloadstar.dylib"
codesign --force --sign - "$REPO/loadstar/native/osx/libloadstar.dylib"
file "$REPO/loadstar/native/osx/libloadstar.dylib" "$REPO/loadstar/native/win-x64/loadstar.dll"

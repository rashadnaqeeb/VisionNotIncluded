#!/bin/bash
# scan-bench.sh - Build the tests and run the scanner's offline benchmark at
# full size (OniAccess.Tests/Map/Scanner/ScanBench.cs), printing its table.
set -euo pipefail
REPO="$(cd "$(dirname "$0")/.." && pwd)"
source "$REPO/scripts/oni-env.sh"
dotnet build "$REPO/OniAccess.Tests/OniAccess.Tests.csproj" -c Debug -v q --nologo | grep -E "error|Warn|Elapsed" || true
MONO_DIR="$REPO/OniAccess.Tests/bin/mono-path"
rm -rf "$MONO_DIR"
mkdir -p "$MONO_DIR"
for dll in "$ONI_MANAGED"/*.dll; do
	case "$(basename "$dll")" in
		mscorlib.dll|System.dll|System.*.dll|netstandard.dll|Mono.*.dll|Microsoft.*.dll) ;;
		*) ln -s "$dll" "$MONO_DIR/" ;;
	esac
done
SCAN_BENCH=1 MONO_PATH="$MONO_DIR" mono "$REPO/OniAccess.Tests/bin/Debug/net48/OniAccess.Tests.exe" ScanBench

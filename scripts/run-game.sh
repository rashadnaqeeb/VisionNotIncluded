#!/bin/bash
# run-game.sh - Build + deploy OniAccess (scripts/deploy.sh), launch the game
# with the dev server on, and BLOCK until it exits. Only the tester thread and
# the owner run this: there is one copy of the game. Run it as a background task: the blocking wait means
# the task completes the instant the game quits or crashes, and meanwhile the
# live game is driven over http://127.0.0.1:8772 from another shell (see the
# dev server section of CLAUDE.md).
#
# The dev server is DEBUG-only and gated on a marker file in the mod's data
# folder (dropped here, removed on exit) or ONIACCESS_DEV=1.
#
# The game starts in the background and must never take the keyboard: the
# owner works at this Mac with a screen reader while the tester launches the
# game. So the app is opened directly with `open -g` (do not bring to the
# front), not through Steam's launcher, which comes forward itself and starts
# the game in front. A direct launch needs Steam to take it for a game it
# started: without SteamAppId in its environment the game asks Steam to start
# it again and quits. Steam must be running. Under the launch runs
# tools/focusguard.py, which hands the keyboard back at once if the game or
# Steam takes it anyway, and says at the end whether that ever happened.
#
#   --no-build    launch the already-deployed build without rebuilding or deploying
#   --via-steam   ask Steam to launch the game (in the background, with the guard)
#   --front       launch in front through Steam's launcher, without the guard: for
#                 the owner at the keyboard. Steam's launcher pulls the cloud saves
#                 down first, which a direct launch does not reliably do.
set -euo pipefail

NO_BUILD=0
VIA_STEAM=0
FRONT=0
for arg in "$@"; do
	case "$arg" in
		--no-build) NO_BUILD=1 ;;
		--via-steam) VIA_STEAM=1 ;;
		--front) FRONT=1; VIA_STEAM=1 ;;
		-h|--help)
			echo "Usage: scripts/run-game.sh [--no-build] [--via-steam] [--front]"
			echo "  Builds + deploys (Debug), launches the game in the background with the dev server on,"
			echo "  blocks until exit. Drive it over http://127.0.0.1:8772 while it runs."
			echo "  --no-build skips the rebuild. --via-steam launches through Steam's launcher."
			echo "  --front launches through Steam in front, for playing it yourself: Steam pulls the"
			echo "  cloud saves down first."
			exit 0 ;;
		*) echo "Unknown option: $arg" >&2; exit 1 ;;
	esac
done

REPO="$(cd "$(dirname "$0")/.." && pwd)"
source "$REPO/scripts/oni-env.sh"

PORT="$ONI_DEV_PORT"
STEAM_URL="steam://rungameid/$ONI_STEAM_APPID"
# How long after the dev server answers the guard keeps watching: the main menu
# is up about 8 s after that.
SETTLE_SECONDS="${ONI_FOCUS_SETTLE_SECONDS:-15}"
PROCESS_PATTERN="$ONI_PROCESS_PATTERN"
MARKER="$ONI_MOD_DATA_DIR/devserver.enable"
if ! pgrep -x steam_osx >/dev/null; then
	echo "ERROR: Steam is not running; the game quits during boot without it." >&2
	exit 1
fi
if [ "$VIA_STEAM" -eq 0 ] && [ ! -d "$ONI_APP" ]; then
	echo "ERROR: the game's app is not at $ONI_APP. Set ONI_APP, or use --via-steam." >&2
	exit 1
fi

# --- Stop any running instance first, and wait for it and the port to go away ---
if pgrep -f "$PROCESS_PATTERN" >/dev/null; then
	echo "Stopping the running game..."
	pkill -f "$PROCESS_PATTERN" || true
fi
deadline=$((SECONDS + 15))
while pgrep -f "$PROCESS_PATTERN" >/dev/null || lsof -nP -iTCP:"$PORT" -sTCP:LISTEN >/dev/null 2>&1; do
	if [ "$SECONDS" -ge "$deadline" ]; then
		echo "WARNING: the old game or port $PORT did not free up in time; launching anyway." >&2
		break
	fi
	sleep 0.25
done

# --- Build + deploy before launching, so a restart never tests a stale DLL ---
if [ "$NO_BUILD" -eq 0 ]; then
	"$REPO/scripts/deploy.sh"
fi

# --- Enable the dev server for this launch ---
mkdir -p "$(dirname "$MARKER")"
echo 1 > "$MARKER"

TRACKED=""
GUARD=""
stop_guard() {
	if [ -n "$GUARD" ]; then
		kill "$GUARD" 2>/dev/null || true
		wait "$GUARD" 2>/dev/null || true
		GUARD=""
	fi
}
cleanup() {
	stop_guard
	rm -f "$MARKER"
	if [ -n "$TRACKED" ] && kill -0 "$TRACKED" 2>/dev/null; then
		echo "Launcher stopping; killing the game (PID $TRACKED)..."
		kill "$TRACKED" 2>/dev/null || true
	fi
}
trap cleanup EXIT

if [ "$FRONT" -eq 1 ]; then
	OPEN=(open)
else
	OPEN=(open -g)
	python3 "$REPO/tools/focusguard.py" &
	GUARD=$!
fi
if [ "$VIA_STEAM" -eq 1 ]; then
	"${OPEN[@]}" "$STEAM_URL"
	echo "Asked Steam to launch the game; waiting for the process..."
else
	"${OPEN[@]}" --env "SteamAppId=$ONI_STEAM_APPID" --env "SteamGameId=$ONI_STEAM_APPID" "$ONI_APP"
	echo "Opened the game's app; waiting for the process..."
fi
deadline=$((SECONDS + 60))
while ! pgrep -f "$PROCESS_PATTERN" >/dev/null; do
	if [ "$SECONDS" -ge "$deadline" ]; then
		echo "ERROR: the game process did not appear within 60s." >&2
		exit 1
	fi
	sleep 0.5
done
TRACKED="$(pgrep -f "$PROCESS_PATTERN" | head -1)"
echo "Game running (PID $TRACKED); dev server -> http://127.0.0.1:$PORT. Waiting for /health..."

# The game takes a while to boot to the mod's entry point.
if curl -s --retry 180 --retry-connrefused --retry-delay 1 --max-time 2 "http://127.0.0.1:$PORT/health" | grep -q ok; then
	echo "READY: dev server is up on port $PORT."
else
	echo "WARNING: the dev server never answered /health (Debug build deployed? marker read? mod enabled?)." >&2
fi

# The process that answered may not be the one first seen: a game that Steam
# did not take for its own quits and has Steam start it again, in front.
NOW="$(pgrep -f "$PROCESS_PATTERN" | head -1 || true)"
if [ -n "$NOW" ] && [ "$NOW" != "$TRACKED" ]; then
	echo "NOTE: the game restarted during boot (PID $TRACKED, now $NOW)."
	TRACKED="$NOW"
fi
if [ "$VIA_STEAM" -eq 0 ] && [ -n "$NOW" ] && [[ "$(ps eww -p "$NOW")" == *SteamClientLaunch=1* ]]; then
	echo "WARNING: the direct launch was refused: Steam started this game itself, through its launcher." >&2
fi

if [ -n "$GUARD" ]; then
	sleep "$SETTLE_SECONDS"
	stop_guard
fi

# Block for the game; cancelling this launcher kills it (cleanup above).
while kill -0 "$TRACKED" 2>/dev/null; do sleep 1; done
TRACKED=""
echo "The game exited."

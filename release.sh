#!/bin/bash
# release.sh - Cut a release from the Mac.
#
# Bumps the version in OniAccess.csproj and mod_info.yaml, turns the
# "Unreleased changes" section of changes.md into the new version's section,
# builds the Release configuration (build.sh, which only compiles and stages),
# commits "Release <version>",
# tags v<version>, pushes, publishes the GitHub release with the manual-install
# release.zip, the Loadstone mod manager's loadstone-release.json, and the
# changelog entries as notes, checks that both assets landed intact, and fills
# release/ with the same files for the Steam Workshop upload.
#
# loadstone-release.json is built with the Loadstone CLI from a Loadstone
# checkout beside this repo (../loadstone, from github.com/rashadnaqeeb/loadstone),
# or wherever LOADSTONE_DIR points.
#
# The Workshop upload itself is manual: in the Windows VM, point the Oxygen Not
# Included Mod Uploader at C:\Users\rashadnaqeeb\Documents\access-mods\VisionNotIncluded\release
# (the same folder, shared with the Mac).
set -euo pipefail

usage() {
	echo "Usage: ./release.sh <version> [--dry-run]"
	echo "  <version>   The new version, e.g. 1.7.3"
	echo "  --dry-run   Bump, build, package, and build and validate"
	echo "              loadstone-release.json, print the release notes, then undo the"
	echo "              file edits. Nothing is committed, pushed, or published, and"
	echo "              nothing is copied into the game."
	echo "Environment: LOADSTONE_DIR  the Loadstone checkout (default: ../loadstone)"
}

VERSION=""
DRY_RUN=0
for arg in "$@"; do
	case "$arg" in
		--dry-run) DRY_RUN=1 ;;
		-h|--help) usage; exit 0 ;;
		-*) echo "Unknown option: $arg" >&2; usage >&2; exit 1 ;;
		*)
			if [ -n "$VERSION" ]; then echo "Only one version may be given." >&2; exit 1; fi
			VERSION="$arg" ;;
	esac
done
if [ -z "$VERSION" ]; then usage >&2; exit 1; fi
if ! [[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
	echo "ERROR: version must look like 1.7.3, got '$VERSION'" >&2
	exit 1
fi

REPO="$(cd "$(dirname "$0")" && pwd)"
cd "$REPO"

CSPROJ="OniAccess/OniAccess.csproj"
MOD_INFO="OniAccess/mod_info.yaml"
CHANGELOG="changes.md"
VERSIONED_FILES=("$CSPROJ" "$MOD_INFO" "$CHANGELOG")
RELEASE_DIR="$REPO/release"
TAG="v$VERSION"
WORKSHOP_URL="https://steamcommunity.com/sharedfiles/filedetails/?id=3683507975"

# Until the release commit exists, any failure puts the edited files back so
# the script can simply be rerun after the fix. After it, the tag is pushed and
# cannot be rerun, so a failure keeps the built assets for a manual publish.
COMMITTED=0
TMP="$(mktemp -d)"
on_exit() {
	local status=$?
	if [ "$status" -ne 0 ] && [ "$COMMITTED" -eq 0 ]; then
		git checkout -q -- "${VERSIONED_FILES[@]}" 2>/dev/null || true
		echo "Failed. Version and changelog edits were reverted." >&2
	fi
	if [ "$status" -ne 0 ] && [ "$COMMITTED" -eq 1 ]; then
		echo "Failed after the release commit and tag $TAG were made. The release files were kept in $TMP:" >&2
		echo "  release.zip, loadstone-release.json, notes.md" >&2
		echo "Publish or repair the release from those files; do not rerun release.sh." >&2
		return
	fi
	rm -rf "$TMP"
}
trap on_exit EXIT

# --- Preflight ---
# A dry run may rehearse a release from any branch; a release is cut from
# main, in step with origin.
echo "Checking the repository..."
if [ -n "$(git status --porcelain)" ]; then
	echo "ERROR: the working tree is not clean. Commit or stash first:" >&2
	git status --short >&2
	exit 1
fi
BRANCH="$(git rev-parse --abbrev-ref HEAD)"
if [ "$DRY_RUN" -eq 0 ]; then
	if [ "$BRANCH" != "main" ]; then
		echo "ERROR: releases are cut from main." >&2
		exit 1
	fi
	git fetch -q origin main
	if [ "$(git rev-parse HEAD)" != "$(git rev-parse origin/main)" ]; then
		echo "ERROR: main and origin/main differ. Pull or push first." >&2
		exit 1
	fi
elif [ "$BRANCH" != "main" ]; then
	echo "Dry run on $BRANCH, not main."
fi
if git rev-parse -q --verify "refs/tags/$TAG" >/dev/null || [ -n "$(git ls-remote --tags origin "refs/tags/$TAG")" ]; then
	echo "ERROR: tag $TAG already exists." >&2
	exit 1
fi
if [ "$DRY_RUN" -eq 0 ]; then
	if ! gh auth status >/dev/null 2>&1; then
		echo "ERROR: gh is not logged in. Run: gh auth login" >&2
		exit 1
	fi
	if gh release view "$TAG" >/dev/null 2>&1; then
		echo "ERROR: GitHub release $TAG already exists." >&2
		exit 1
	fi
fi

# The Loadstone CLI, built now so a missing checkout or a broken build stops
# the release before anything is edited.
LOADSTONE="${LOADSTONE_DIR:-$(dirname "$REPO")/loadstone}"
if [ ! -f "$LOADSTONE/Cargo.toml" ]; then
	echo "ERROR: Loadstone checkout not found at $LOADSTONE (clone github.com/rashadnaqeeb/loadstone beside this repo or set LOADSTONE_DIR)." >&2
	exit 1
fi
LOADSTONE_REV="$(git -C "$LOADSTONE" log -1 --format='%D %h' 2>/dev/null || echo "not a git checkout")"
echo "Building the Loadstone CLI in $LOADSTONE ($LOADSTONE_REV)..."
(cd "$LOADSTONE" && cargo build -q --release -p loadstone-cli)
LOADSTONE_CLI="$LOADSTONE/target/release/loadstone"

CURRENT="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$CSPROJ")"
if [ -z "$CURRENT" ]; then
	echo "ERROR: no <Version> in $CSPROJ" >&2
	exit 1
fi
if [ "$CURRENT" = "$VERSION" ]; then
	echo "ERROR: $CSPROJ is already at $VERSION" >&2
	exit 1
fi
if [ "$(sed -n 3p "$CHANGELOG")" != "## Unreleased changes since $CURRENT" ]; then
	echo "ERROR: line 3 of $CHANGELOG must be '## Unreleased changes since $CURRENT', found:" >&2
	sed -n 3p "$CHANGELOG" >&2
	exit 1
fi

# The unreleased entries: non-blank lines between the heading on line 3 and
# the next "## " heading. They become the new section and the release notes.
NOTES="$(awk 'NR > 3 && /^## / { exit } NR > 3 && NF' "$CHANGELOG")"
if [ -z "$NOTES" ]; then
	echo "ERROR: $CHANGELOG has no unreleased entries; nothing to release." >&2
	exit 1
fi

echo "Checking translations..."
python3 sync-translations.py --check

# --- Bump the version and roll the changelog ---
echo "Bumping $CURRENT to $VERSION..."
sed -i '' "s|<Version>$CURRENT</Version>|<Version>$VERSION</Version>|" "$CSPROJ"
sed -i '' "s/^version: \".*\"/version: \"$VERSION\"/" "$MOD_INFO"
awk -v v="$VERSION" 'NR == 3 { print "## Unreleased changes since " v; print ""; print "## " v; next } { print }' \
	"$CHANGELOG" > "$TMP/changes.md"
cp "$TMP/changes.md" "$CHANGELOG"
if ! grep -q "<Version>$VERSION</Version>" "$CSPROJ" || ! grep -q "^version: \"$VERSION\"" "$MOD_INFO"; then
	echo "ERROR: version bump did not take." >&2
	exit 1
fi

# --- Build (Release: no dev server). build.sh only compiles and stages. ---
./build.sh --release

# --- Fill release/ for the Workshop uploader ---
# build/Release is laid out exactly as the mod folder: the host at the top,
# Module/, native/ (Prism and Loadstar), licenses/, translations/ and audio/.
echo "Packaging release/..."
STAGE="$REPO/build/Release"
for required in OniAccess.dll mod.yaml mod_info.yaml Module/OniAccess.Module.dll \
	native/win-x64/prism.dll native/linux-x64/libprism.so native/osx/libprism.dylib \
	native/win-x64/loadstar.dll native/osx/libloadstar.dylib \
	licenses/LICENSE-VisionNotIncluded.txt licenses/prism/NOTICE licenses/loadstar/NOTICE \
	licenses/prism/LICENSES/prism/mpl-2.0.txt licenses/loadstar/LICENSES/LICENSE-Loadstar.txt; do
	if [ ! -f "$STAGE/$required" ]; then
		echo "ERROR: the staged build has no $required" >&2
		exit 1
	fi
done
if [ -f "$STAGE/Mono.CSharp.dll" ]; then
	echo "ERROR: the staged build carries the dev server's compiler; it is not a Release build." >&2
	exit 1
fi
shopt -s nullglob
PO_FILES=("$STAGE"/translations/*.po)
OGG_FILES=("$STAGE"/audio/*.ogg)
shopt -u nullglob
if [ "${#PO_FILES[@]}" -eq 0 ] || [ "${#OGG_FILES[@]}" -eq 0 ]; then
	echo "ERROR: expected translations/*.po and audio/*.ogg in the staged build." >&2
	exit 1
fi
rm -rf "$RELEASE_DIR"
mkdir -p "$RELEASE_DIR"
cp -R "$STAGE/." "$RELEASE_DIR/"
find "$RELEASE_DIR" -name .DS_Store -delete

# The manual-install zip holds the same files at its top level, so extracting
# it straight into mods/local/OniAccess works.
ZIP="$TMP/release.zip"
(cd "$RELEASE_DIR" && zip -q -r -X "$ZIP" .)

# --- Release notes ---
{
	echo "Install via [Steam Workshop]($WORKSHOP_URL)."
	echo
	echo "New to OniAccess? See the [getting started guide]($WORKSHOP_URL#:~:text=Getting%20started)."
	echo
	echo "$NOTES"
	echo
	echo "Manual zip attached for regions where Steam Workshop is unavailable."
} > "$TMP/notes.md"

# --- Loadstone release manifest ---
# The Loadstone mod manager reads loadstone-release.json from each release: it
# freezes loadstone-packages/vision-not-included.json for this version and pins
# the zip's hash. Its release notes are the changelog entries alone, in English;
# validate warns that they are untranslated while the rest of the manifest is
# translated, which is expected.
echo "Building loadstone-release.json..."
echo "$NOTES" > "$TMP/loadstone-notes.md"
"$LOADSTONE_CLI" package --manifest loadstone-packages/vision-not-included.json \
	--scope loadstone-packages --version "$TAG" --artifact "$ZIP" \
	--notes-file "$TMP/loadstone-notes.md" --out "$TMP/loadstone-release.json" >/dev/null
"$LOADSTONE_CLI" validate --scope loadstone-packages "$TMP/loadstone-release.json" | sed "s|$TMP/||"

if [ "$DRY_RUN" -eq 1 ]; then
	echo
	echo "Dry run. Release notes for $TAG would be:"
	echo
	cat "$TMP/notes.md"
	echo
	echo "Zip contents:"
	unzip -Z1 "$ZIP" | grep -v '/$' | sed 's/^/  /'
	echo
	echo "loadstone-release.json: $(python3 -I -c 'import json, sys; m = json.load(open(sys.argv[1], encoding="utf-8")); print(m["id"], m["version"], ", ".join(a["file"] + " sha256 " + a["sha256"] for a in m["artifacts"]))' "$TMP/loadstone-release.json")"
	git checkout -q -- "${VERSIONED_FILES[@]}"
	echo
	echo "Reverted the version and changelog edits. release/ was left in place with the $VERSION build."
	exit 0
fi

# --- Commit, tag, push, publish ---
echo "Committing and tagging $TAG..."
git add "${VERSIONED_FILES[@]}"
git commit -q -m "Release $VERSION"
git tag "$TAG"
COMMITTED=1
git push -q origin main "$TAG"

echo "Publishing the GitHub release..."
gh release create "$TAG" "$ZIP" "$TMP/loadstone-release.json" --verify-tag --title "$VERSION" --notes-file "$TMP/notes.md"

# Download both assets back and compare them with what was built, so a missing
# or truncated upload is caught here rather than by a player's install.
echo "Checking the published assets..."
mkdir -p "$TMP/published"
gh release download "$TAG" -D "$TMP/published" -p release.zip -p loadstone-release.json
for asset in release.zip loadstone-release.json; do
	if ! cmp -s "$TMP/$asset" "$TMP/published/$asset"; then
		echo "ERROR: the published $asset differs from the one built." >&2
		exit 1
	fi
done
echo "Both assets are on the release and match the build."

echo
echo "Released $VERSION."
echo "Next: in the Windows VM, run the Oxygen Not Included Mod Uploader on"
echo "  C:\\Users\\rashadnaqeeb\\Documents\\access-mods\\VisionNotIncluded\\release"
echo "to replace the Workshop build. The local game was not touched;"
echo "scripts/use-build.sh puts a build into it."

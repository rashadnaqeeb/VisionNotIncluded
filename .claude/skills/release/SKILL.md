---
name: release
description: Cut and publish a Vision Not Included release end to end with release.sh - check the changelog, dry-run, then bump the version, build, commit, tag, push, and publish the GitHub release with release.zip and the Loadstone mod manager's loadstone-release.json, and verify both assets and a Loadstone install. Use when asked to release version X.Y.Z. The Steam Workshop upload stays manual on Windows.
argument-hint: <version>
---

`./release.sh` on the Mac does the release. This skill decides whether to run it, runs it, and checks what it published. Publish the version given as the argument: a bare three-part version like `1.8.1`; strip a leading `v` if one was typed. Work through the phases in order. Everything before Phase 3 leaves nothing public, so a failure there just stops.

What `release.sh <version>` does, in order: preflight checks; builds the Loadstone CLI; checks the translations (`sync-translations.py --check`); bumps `<Version>` in `OniAccess/OniAccess.csproj` and `version:` in `OniAccess/mod_info.yaml`; turns line 3 of `changes.md` (`## Unreleased changes since <old>`) into a fresh unreleased heading plus `## <version>`; runs `./build.sh --release`, which only compiles and stages in `build/Release/`; checks the staged files, copies them to `release/` for the Workshop uploader and zips them as `release.zip`; builds `loadstone-release.json` with `loadstone package` and checks it with `loadstone validate`; commits `Release <version>`, tags `v<version>`, pushes `main` and the tag; runs `gh release create` with both files attached and the changelog entries as notes; downloads both assets back and compares them byte for byte with what it built. It never copies anything into the game.

## Phase 0 - preconditions

- The version must match `\d+\.\d+\.\d+` and be strictly greater than the newest `v*` tag (`git tag --sort=-v:refname | head -1`). release.sh only refuses a tag that already exists; it does not check order. Loadstone and the release title both read this version.
- On `main`, working tree clean, `main` equal to `origin/main`, `gh auth status` succeeds. release.sh checks all of these and stops otherwise; do not stash or discard the user's changes to get past it.
- The Loadstone checkout is `../loadstone` beside this repo unless `LOADSTONE_DIR` points elsewhere. It should be on `master` and up to date (`git -C ../loadstone fetch` then `git -C ../loadstone status`). The CLI built from it writes the release manifest, so a feature branch could produce a manifest that released Loadstone clients refuse. If it is behind or on another branch, ask the user before pulling or switching it: it is their checkout.
- `./test.sh` should pass.
- `sync-translations.py --check`, which release.sh runs, compares the repo's template with the one the game generated on its last launch. If the game last ran another build (an older checkout, the published release), the check fails although the repo is in sync: launch the game once with this checkout's build (`scripts/run-game.sh`, then close it) before releasing.
- `minimumSupportedBuild` in `OniAccess/mod_info.yaml` should be the game build the release compiles against, the number in `~/oni-rig/GAME-BUILD.txt` (`U60-766861` is `766861`). If they differ, tell the user before releasing.

## Phase 1 - changelog

- The release notes are the non-blank lines under `## Unreleased changes since <current version>` on line 3 of `changes.md`, up to the next `## ` heading. They are published verbatim as the GitHub release notes and as Loadstone's release notes. release.sh refuses an empty section or a line 3 that does not name the current version.
- Compare the section with `git log v<previous>..HEAD` for player-facing changes it is missing. Never add, reword, or delete entries without showing the user the exact proposed text and getting their approval. An approved edit must be committed and pushed before release.sh will run, because it requires a clean tree in sync with origin.
- The changelog is English only. Loadstone's manifest translates its other text, so `loadstone validate` warns that `releaseNotes` is not translated. That one warning is expected. If translated notes are ever wanted, `loadstone package` takes `--notes-file LANG=file` per language (Loadstone SPEC.md section 18).

## Phase 2 - dry run

- `./release.sh <version> --dry-run`. It runs everything up to the commit, then reverts the version and changelog edits. It pushes and publishes nothing. Unlike the release, it runs from any branch.
- Read its output and check:
  - The release notes are the intended entries.
  - The zip lists `OniAccess.dll`, `mod.yaml` and `mod_info.yaml` at the top level, plus `Module/OniAccess.Module.dll`, the three `native/` Prism libraries and the two Loadstar libraries (`native/osx/libloadstar.dylib`, `native/win-x64/loadstar.dll`), `licenses/` (the mod's licence and Prism's and Loadstar's notices and licence files), `translations/*.po` and `audio/*.ogg`, and no `Mono.CSharp.dll` or `.pdb`. Loadstone's manifest extracts the whole zip into `mods/Local/OniAccess` and then checks for `OniAccess.dll`, so the top-level layout is load-bearing.
  - The validate lines say `OK` with 0 errors and only the `releaseNotes` warning. Any error, or any other warning, stops the release until it is fixed.
  - The `loadstone-release.json:` line names `vision-not-included`, the new version, and `release.zip` with a sha256.
- Afterwards `git status` must be clean again (`release/` and build outputs are gitignored).

## Phase 3 - release

- `./release.sh <version>`. From the push onwards this is public and cannot be undone by rerunning.
- If it fails before the commit, it reverts its edits; fix the cause and rerun.
- If it fails after the commit (the push, `gh release create`, or the asset check), it keeps `release.zip`, `loadstone-release.json` and `notes.md` in the temp folder it prints. Do not rerun release.sh: the tag exists, so it refuses. Finish by hand from those files: `git push origin main v<version>` if the push failed, then `gh release create v<version> <tmp>/release.zip <tmp>/loadstone-release.json --verify-tag --title <version> --notes-file <tmp>/notes.md`, or `gh release upload v<version> <file>` for a missing asset. Never rebuild the zip for an already published version: loadstone-release.json pins its hash, and Loadstone refuses a download that does not match.

## Phase 4 - verify

- `gh release view v<version> --json assets --jq '.assets[].name'` lists exactly `release.zip` and `loadstone-release.json`, and `gh release view --json tagName --jq .tagName` (no tag: the latest release) prints `v<version>`. Loadstone installs from the latest release.
- `curl -sL https://github.com/rashadnaqeeb/VisionNotIncluded/releases/latest/download/loadstone-release.json` shows `"version": "<version>"` and the `release.zip` hash.
- Run a real Loadstone install from GitHub into throwaway folders in the scratchpad, never the real game. Make a fake game folder containing an empty `OxygenNotIncluded.app` folder, which satisfies the game package's detection markers. Make a user-data folder whose `mods/mods.json` has an `OniAccess` entry with `label.distribution_platform` 0 (copy the shape of the real one in `~/Library/Application Support/unity.Klei.Oxygen Not Included/mods/mods.json`; read it, never write it). Then run `../loadstone/target/release/loadstone install vision-not-included --registry github:rashadnaqeeb/VisionNotIncluded --game-dir <fake game> --user-data <fake user data> --state-dir <fake state> --yes`. It should print the release notes, `Artifact hash verified.`, and `Vision Not Included <version> installed.`, leave `mods/Local/OniAccess/OniAccess.dll` in the fake user data, and set the entry's `enabled` to true.

## Phase 5 - finish

- Tell the user the Workshop upload is theirs to do: in the Windows VM, point the Oxygen Not Included Mod Uploader at `C:\Users\rashadnaqeeb\Documents\access-mods\VisionNotIncluded\release`. Do not drive the VM for this unless they ask.

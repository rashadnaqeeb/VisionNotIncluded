# OniAccess - Claude Code Instructions

OniAccess ("Vision Not Included") is an accessibility mod for Oxygen Not Included that makes the game playable for blind users. Speech is the sole interface; there is no visual fallback. If something fails silently or speaks stale data, the player has no way to know.

## The rules

- Press the game's controls. A screen sends the live control a real click, or sets the live toggle, slider, dropdown or text field, so the game's own listeners, sounds and refusals come along. It does not call the method the control would have called. The allowed exceptions are listed in `docs/decisions.md`; each names the game method it stands in for.
- Read live. Take state from the game's screen and its objects at the moment of speaking. Cache nothing the game can change. The only acceptable "cache" is a reference to a live component, read at speech time.
- Typed access. `Assembly-CSharp` is referenced publicized, so a private member is ordinary code and a rename is a build error. Reflection by name is a last resort, and each use carries a comment saying why.
- Focus follows the thing, not its position. Each control has an identity taken from the game object it stands for.
- One registration per key. It carries the binding, the help line and the handler. Never poll a key in a screen.
- One speech rule, in one place. Only speech that answers a key the player just pressed may interrupt. Everything the game starts queues. Callers say which kind of line it is, not how to speak it.
- A screen declares its contents fresh from the live game on every render.
- Game text is never changed, truncated or reworded. Mod text is a `LocString`.

### No silent failures

Every catch block logs through `Log.Warn` or `Log.Error`. Never write an empty catch, and never catch and return a default without logging.

`Log.Error` ends the session: it maps to `Debug.LogError`, which the game's crash reporter treats as a crash. That is deliberate. Anything that costs the player speech or a feature, or falls back to something worse, is an error, because otherwise nobody finds out. Use `Log.Warn` only for what does not touch play. Never downgrade an error to a warning to keep the game running.

### Strings and translations

Translations are matched to strings by key alone (`STRINGS.ONIACCESS.<...>`). A key that moves or is renamed loses its translation in all six languages without a trace. Changed English blanks the translation.

- Reuse the existing key for an existing string. Never rename a key or reword English without a stated reason.
- Text the owner wrote for players (`README.md`, `getting-started.md`, the existing strings) is never reworded for style.
- Prefer the game's own `STRINGS` over a new mod string. Search `~/oni-rig/game-source` first.
- New mod strings go in the area's strings file (`OniAccess/Strings/<Area>Strings.cs`), referenced as `LocString`s at the call site, never looked up by key at run time.

### Concise announcements

These apply to mod-authored text only. Users are experienced screen reader users. Strip fluff, never strip information.

- No positional counts ("3 of 10"), no navigation hints unless the controls are unusual, no redundant context ("You are now in..."), no type suffixes when obvious.
- Include every gameplay-relevant detail.
- Put the distinguishing word first: "anchored cursor" and "unanchored cursor", not "cursor anchored".
- No em dash. Screen readers say "dash".

### Nothing is withheld from speech

The owner's rule: deduping is almost always the wrong choice. Do not skip a line because it equals the last one, do not put a repeat window, cooldown or cap on what is spoken, and do not collapse several events into one. If a duplicant delivers five loads, the player hears five. A limit loses information, and it can leave a wrong picture: a status gained, ended and gained again inside a repeat window is heard as ended.

An exception needs a very good reason, such as a repeat that would itself mislead, stated in a comment at the place and recorded in `docs/decisions.md`. Merging identical lines that arrive together into one line with a count ("x5") is allowed: the player still hears how many.

### Hotkeys

The game's hotkeys can be rebound by the player; never name them as fixed letters. Every overwrite of a game hotkey is a deliberate decision, documented with what the original did. See `docs/hotkey-reference.md`.

## The game and its source

- The build compiles against a pinned copy of the game's assemblies, `~/oni-rig/Managed`, not Steam's live folder (`scripts/oni-env.sh`; an `ONI_MANAGED` in the environment wins). The module references the game publicized, so a Steam update would otherwise break the build under you. `~/oni-rig/GAME-BUILD.txt` names the pinned build.
- The decompiled game of the same build is at `~/oni-rig/game-source`. When a build fails on a game type or member, look it up there before guessing.
- To take a game update: copy the new `Managed` folder to `~/oni-rig/Managed`, decompile it to `~/oni-rig/game-source`, update `GAME-BUILD.txt`, and set `minimumSupportedBuild` in `OniAccess/mod_info.yaml` to the new build number.
- `~/oni-rig/rig-notes.md` holds the notes on driving the game through the dev server and on the test saves.

## Build

Development is Mac-first. Always use the scripts, never `dotnet build` directly. Mac prerequisites: the .NET SDK and Mono (`brew install mono`), which runs the tests.

- `./build.sh` (`--release` for the shipping build) only compiles, then stages the result in `build/<Configuration>/`, laid out exactly as the mod folder and `release.zip`: `OniAccess.dll`, `mod.yaml` and `mod_info.yaml` at the top, `Module/OniAccess.Module.dll`, `native/` (Prism for three platforms, Loadstar for the Mac and Windows), `licenses/`, `translations/` and `audio/`. It never copies into the game and never reloads it.
- Debug is the default and is the build the owner plays on this machine: the dev server is compiled in but stays inert without its marker file. Release leaves out every `#if DEBUG` file and the `Mono.CSharp` reference; `release.sh` uses it.
- Deploying and reloading are `scripts/deploy.sh` (`--module` copies only the module and reloads it in the running game; `--release` deploys the Release build; `--no-build` deploys what is staged). It also keeps the mod enabled in `mods.json` (`scripts/enable-mod.sh`, the same logic as `EnableMod.app`): the game disables it after a crash or a version change, and a crash while mods load leaves it in mod safe mode. `EnableMod/mac/package.sh` rebuilds `EnableMod.app.zip`; `EnableMod/` builds `EnableMod.exe` for Windows.
- `scripts/run-game.sh` deploys, launches the game with the dev server on and blocks until it exits; run it as a background task, and close the game as soon as testing is done. It opens the game in the background and never takes the keyboard (`tools/focusguard.py` hands it back if the game or Steam takes it anyway); `--front` launches it in front through Steam's launcher, which pulls the cloud saves first, for playing it yourself. `tools/gamewait.py health|menu|ingame|loadsave` waits for a state.
- `scripts/use-build.sh released [version]|local [--release]|status` swaps the deployed mod between a published release (the latest by default, downloaded once into `~/oni-rig/builds`) and this checkout's build.
- `scripts/vendor-loadstar.sh` copies new Loadstar libraries from `~/oni-rig/loadstar` into `loadstar/native/` and prepares the Mac one (install name, ad hoc signature). `loadstar/NOTICE` and `prism/NOTICE` say where each library came from; update them with the libraries.
- On Windows: `powershell -ExecutionPolicy Bypass -File windows\build.ps1` (`-Release`), `windows\test.ps1` and `windows\deploy.ps1` (`-Module`, `-Release`, `-NoBuild`) are the counterparts; `windows\oni-env.ps1` finds the assemblies (`%USERPROFILE%\oni-rig\Managed`, then Steam's folder with a warning). A checkout built on one OS needs its `obj/` directories deleted before building on the other.

### Two assemblies

- The host (`OniAccess/OniAccess.csproj`, `OniAccess.dll`) is loaded and locked by the game; changing it needs a game restart. It holds the entry point, the native speech preload (Prism and Loadstar), the per-frame tick, the module loader, logging, the dev server core, and the reader of the game's crash dialog (`OniAccess/CrashDialog/`), which uses nothing of the module so that it speaks when the module has failed. Its files are the ones listed in its project file. Its Debug dependency `Mono.CSharp.dll` (`vendor/`) must sit at the mod root.
- The module (`OniAccess.Module/`) compiles every other `.cs` file under `OniAccess/` into `Module/OniAccess.Module.dll`, which the host byte-loads and can hot-reload. The module's assembly name is timestamped per build, because Mono binds by simple name; do not "fix" this. The test project pins the name with `OniModuleName=OniAccess.Module`.
- The module references `Assembly-CSharp` and `Assembly-CSharp-firstpass` publicized, and is compiled with unsafe code allowed, which is what makes Mono skip the access checks at run time. Do not remove `AllowUnsafeBlocks`. The game has global types named `Action` and `DateTime`: write `System.Action` and `System.DateTime`.
- A reload checks the new build before it touches the running one (every type resolves, every method compiles against the running game), and rolls back to the old one if the new one throws while loading. Old generations leak (net48 has no collectible load contexts); players never reload.
- Anything that hooks into the game or the host must be undone when the module is disposed, or a reload doubles it. Each area's registration file holds its undo steps. Harmony patches declared with attributes are applied and removed by `ModuleMain`.

## Test

`./test.sh` builds and runs the offline tests under Mono. Tests never need the game; never add one that does. A test is any `[Fact]` or `[Theory]` method in a `.cs` file under `OniAccess.Tests/` (a small xUnit-compatible runner finds them; there is no list to add to).

- Do not test individual screens.
- Every test should have a plausible failure not covered by another test, and test real code paths, never a local helper that simulates production behaviour.
- `StringsKeyTests` compares every key and its English with `strings_template.pot` (see Translations).

## Dev server

A Debug build carries a loopback dev server (port 8772, `ONIACCESS_DEV_PORT` overrides), inert unless `devserver.enable` is in the mod's data folder (`mods/OniAccess/` in the game's data folder) or `ONIACCESS_DEV=1` is set. `scripts/run-game.sh` drops the marker and removes it on exit. It is how an agent drives the game: `/health`, `/eval`, `/wait`, `/speech`, `/log`, `/screenshot`, `/reload`, `/module`, `/mute`, `/quit` from the host, and `/input`, `/type`, `/state`, `/graph`, `/gui`, `/keys`, `/speechinfo`, `/prismprobe`, `/measure`, `/loadsave` from the module.

- While it is enabled and an agent has the game, the mod's speech and all of the game's audio are muted, until a physical key press or click. `/speech` logs what was sent to the speech engine either way.
- While it is enabled, an error does not end the session: the game's crash dialog is kept away and errors are read with `/log?level=error`.

## Release

Use the `release` skill (`.claude/skills/release/SKILL.md`) to cut a release; it drives `release.sh` and checks what it published. Release only on the owner's word.

On the Mac, `./release.sh <version>` checks the translations, bumps the version in `OniAccess/OniAccess.csproj` and `OniAccess/mod_info.yaml`, turns the unreleased section of `changes.md` into the new version's section, runs `./build.sh --release`, checks the staged files, fills `release/` with them and zips it as `release.zip`, builds and validates `loadstone-release.json`, commits `Release <version>`, tags `v<version>`, pushes, publishes the GitHub release with both files and the changelog entries as notes, and downloads both back to check them. It never touches the game. `--dry-run` does everything up to the commit, prints the notes and the zip's contents, and reverts its edits; it may run from any branch.

`loadstone-release.json` is what the Loadstone mod manager installs from: `loadstone package` freezes `loadstone-packages/vision-not-included.json` (the project manifest, `manifestVersion` 2 because its text is translated) for the version and pins `release.zip`'s hash, and `loadstone validate` checks it against `loadstone-packages/oxygen-not-included.json` (the game package). The CLI is built from the Loadstone checkout beside this repo (`../loadstone`), or wherever `LOADSTONE_DIR` points. The changelog is English only, so validate's one warning that `releaseNotes` is untranslated is expected. The manifest extracts the whole zip into `mods/Local/OniAccess`, so `release.zip` must keep `OniAccess.dll` at its top level.

The Steam Workshop upload is manual: on Windows, point the Oxygen Not Included Mod Uploader at the repo's `release/` folder.

## Translations

`strings_template.pot` and `translations/*.po` must always carry the same keys in the same order. After adding, removing, or rewording any `LocString`: build, launch the game once so it regenerates the template in the game's `mods/strings_templates/` folder, then run `python3 sync-translations.py` (Mac and Windows). It copies the template into the repo, rewrites every `.po` to match it, and lists the keys whose `msgstr` is empty; translate those, then rerun with `--check` to confirm nothing is left. Entries whose English changed are blanked (the game speaks a stale `msgstr` verbatim; an empty one falls back to English) and keep the old text as `#|` comment lines until retranslated.

`strings_template.pot` is the template the game last generated, the one every `.po` is synced to. `StringsKeyTests` fails when a key in it is gone from the code or its English changed, unless `OniAccess.Tests/strings-removed.txt` lists it with the reason: a key removed or reworded since the last sync goes there, so the loss of its translations is deliberate. Once `sync-translations.py` has synced a new template, the test reports the lines there that no longer apply; delete them.

## Changelog

When committing a new feature or bug fix, add an entry under the unreleased heading on line 3 of `changes.md`. One short line per change, written from the player's side: what changed for them, not how. Add an entry only when the mod does something different that the player needs to know about (a new or changed key, a mod-side behaviour change, a fix to the mod's own fault), not for support of something the game itself added.

## Where code goes

`docs/framework-guide.md` says how to write a screen, a details section, a map key, an event, a setting and a string. In short:

- Each area has a folder under `OniAccess/Screens` or `OniAccess/Map` (and `OniAccess/Events`, `OniAccess/Audio`), a registration file in it (`<Area>Registration.cs`: its keys, settings, events, screens, per-frame work and undo steps), and a strings file (`OniAccess/Strings/<Area>Strings.cs`). `OniAccess/Areas.cs` lists the areas; `ModuleMain.cs` holds nothing area-specific.
- Shared layers: `UI/Graph` (the navigation engine, base class library only), `UI` (the navigator, type-ahead, tables), `UI/Controls` (pressing and setting the game's controls), `Screens` (`Screen`, `GameScreen<T>`, `ScreenManager`), `Input`, `Speech`, `Events`, `Settings`, `Dev`.

## Code style

- Harmony patch classes: `GameType_MethodName_Patch`.
- All logging goes through `Log.Info/Debug/Warn/Error`, never `Debug.Log`.
- `UnityEngine.Input` must be fully qualified inside the `OniAccess.Input` namespace.
- Files are LF. Tabs for indentation, as in the existing code.
- Comments describe the current state, not the change history. Consider whether a comment is needed at all.
- No defensive null handling. Null-check only where null is a legitimate, expected state. Let code crash otherwise: a crash is visible, a swallowed null is not.
- No padding and no false balance in reports. If there are no problems, say so.

## Game log

`~/Library/Logs/Klei/Oxygen Not Included/Player.log` on the Mac (`%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log` on Windows). Lines prefixed `[OniAccess]` are the mod's.

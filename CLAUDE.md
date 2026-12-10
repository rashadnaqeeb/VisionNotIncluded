# OniAccess - Claude Code Instructions

OniAccess ("Vision Not Included") is an accessibility mod for Oxygen Not Included that makes the game playable for blind users. Speech is the sole interface; there is no visual fallback. If something fails silently or speaks stale data, the player has no way to know.

## This branch is a rewrite in progress

The mod is being rebuilt from scratch on the framework of the sibling mod WOTR. Read these before any work:

- `docs/rewrite-end-state.md`: what the finished mod looks like and the rules it follows. This is the specification.
- `docs/rewrite-must-not-lose.md`: game quirks the old code learned. Read your area's part before rebuilding it.
- `docs/rewrite-plan.md`: how the work is split between threads. For the orchestrator.
- `docs/rewrite-inventory/`: what the old mod did, area by area (`parity-<thread>.md`), who owns each old file (`legacy-owners.md`), every side screen class (`side-screens.md`), the old tests and strings by area, and questions only the live game can answer (`probes.md`).
- `docs/rewrite-inventory/rulings.md`: the orchestrator's decisions on ownership and on behaviour the end state did not settle. It wins over the plan's thread list and over `legacy-owners.md`.

The old source is in `legacy/`, outside the build, at the same relative paths it had before (`legacy/OniAccess/Handlers/...`). It is the reference for what the mod does today and for what it knows about the game. It is not a model for structure.

- To carry a file over, move it back with `git mv` and then change it. Never retype or copy it.
- Do not copy the old structure: no handler stack, no widget lists, no discovery step, no retry timers, no key polling in screens, no `Traverse` for a plain member read.
- What is left in `legacy/` at the end is checked file by file, then deleted.

Fixed paths outside the worktree (the same for every thread):

- The decompiled game: `~/oni-rig/game-source`
- The game's assemblies the build compiles against: `~/oni-rig/Managed`
- WOTR, the base of the framework: `/Users/rashadnaqeeb/Documents/access-mods/wotr-access`
- ATS, for the named pieces: `/Users/rashadnaqeeb/Documents/access-mods/ats-accessibility-mod`
- The framework guides: `/Users/rashadnaqeeb/Documents/access-mods/endless-space-2-access/docs/generic`
- Universal Loadstar libraries: `~/oni-rig/loadstar`
- The tester's notes on driving the game: `~/oni-rig/rig-notes.md`

## The rules

- Press the game's controls. A screen sends the live control a real click, or sets the live toggle, slider, dropdown or text field, so the game's own listeners, sounds and refusals come along. It does not call the method the control would have called. The allowed exceptions are listed in the end-state document; each names the game method it stands in for.
- Read live. Take state from the game's screen and its objects at the moment of speaking. Cache nothing the game can change. The only acceptable "cache" is a reference to a live component, read at speech time.
- Typed access. `Assembly-CSharp` is referenced publicized, so a private member is ordinary code and a rename is a build error. Reflection by name is a last resort, and each use carries a comment saying why.
- Focus follows the thing, not its position. Each control has an identity taken from the game object it stands for.
- One registration per key. It carries the binding, the help line and the handler. Never poll a key in a screen.
- One speech rule, in one place. Only speech that answers a key the player just pressed may interrupt. Everything the game starts queues. Callers say which kind of line it is, not how to speak it.
- A screen declares its contents fresh from the live game on every render.
- Game text is never changed, truncated or reworded. Mod text is a `LocString`.

### No silent failures

Every catch block logs through `Log.Warn` or `Log.Error`. Never write an empty catch, and never catch and return a default without logging.

`Log.Error` ends the session: it maps to `Debug.LogError`, which the game's crash reporter treats as a crash. That is deliberate. Anything that costs the player speech or a feature, or falls back to something worse, is an error, because otherwise nobody finds out. Use `Log.Warn` only for what does not touch play. Never downgrade an error to a warning to keep the game running. Code copied from WOTR and ATS often logs an error and carries on; decide each such place by this rule.

### Strings and translations

Translations are matched to strings by key alone (`STRINGS.ONIACCESS.<...>`). A key that moves or is renamed loses its translation in all six languages without a trace. Changed English blanks the translation.

- Reuse the existing key for an existing string. Never rename a key or reword English without a reason stated in your report.
- Text the owner wrote for players (`README.md`, `getting-started.md`, the existing strings) is never reworded for style.
- Prefer the game's own `STRINGS` over a new mod string. Search `~/oni-rig/game-source` first.
- New mod strings go in your area's strings file.
- Strings that arrive with WOTR's or ATS's code become `LocString` references at the call site, not key lookups at run time.

### Concise announcements

These apply to mod-authored text only. Users are experienced screen reader users. Strip fluff, never strip information.

- No positional counts ("3 of 10"), no navigation hints unless the controls are unusual, no redundant context ("You are now in..."), no type suffixes when obvious.
- Include every gameplay-relevant detail.
- Put the distinguishing word first: "anchored cursor" and "unanchored cursor", not "cursor anchored".
- No em dash. Screen readers say "dash".

### Nothing is withheld from speech

The owner's rule: deduping is almost always the wrong choice. Do not skip a line because it equals the last one, do not put a repeat window, cooldown or cap on what is spoken, and do not collapse several events into one. If a duplicant delivers five loads, the player hears five. A limit loses information, and it can leave a wrong picture: a status gained, ended and gained again inside a repeat window is heard as ended.

An exception needs a very good reason, such as a repeat that would itself mislead, stated in a comment at the place and recorded in `docs/rewrite-inventory/rulings.md`. Merging identical lines that arrive together into one line with a count ("x5") is allowed: the player still hears how many. What 1.8.2 already did stays until the owner says otherwise.

### Hotkeys

The game's hotkeys can be rebound by the player; never name them as fixed letters. Every overwrite of a game hotkey is a deliberate decision, documented with what the original did. See `docs/hotkey-reference.md`.

## Working in a rewrite thread

- Never deploy to, launch or drive the game. The tester thread does that; ask the orchestrator for a test or a probe.
- Until the foundation is merged, nobody but the foundation thread builds.
- Stay inside the files your brief gives you. Shared code (`UI`, `UI/Graph`, `UI/Controls`, `Input`, `Speech`, the details screen framework) changes only in its owner thread; ask the orchestrator, or add a helper in your own area.
- Only the orchestrator edits `CLAUDE.md`, `changes.md` and the three rewrite documents. (The foundation thread may edit the build, dev server and structure sections of this file for what it changes.)
- Commit on your own branch. Never push. Never start top-level threads.
- When a build fails on a game type or member, look it up in `~/oni-rig/game-source` before guessing.

## Build, test, dev server

- `./build.sh` (`--release` for the shipping build) only compiles, then stages the result in `build/<Configuration>/`, laid out exactly as the mod folder and `release.zip`. It never copies into the game and never reloads it. It compiles against the pinned assemblies at `~/oni-rig/Managed` (`scripts/oni-env.sh`), not Steam's live folder.
- Deploying and reloading are `scripts/deploy.sh` (`--module` copies only the module and reloads it in the running game). `scripts/run-game.sh` deploys, launches the game with the dev server on and blocks until it exits. It opens the game in the background and never takes the keyboard (`tools/focusguard.py` hands it back if the game or Steam takes it anyway); `--front` launches it in front through Steam's launcher, which pulls the cloud saves first, for playing it yourself. `scripts/use-build.sh released|rewrite|status` swaps the deployed mod between the published release and this checkout's build. Only the tester and the owner run these three.
- `./test.sh` builds and runs the offline tests under Mono. Tests never need the game. A test is any `[Fact]` or `[Theory]` method in a `.cs` file under `OniAccess.Tests/` (a small xUnit-compatible runner finds them; there is no list to add to). Do not test individual screens. Every test should have a plausible failure not covered by another test, and test real code paths. `StringsKeyTests` compares every key and its English with `strings_template.pot`, which stays as it is on `main`.
- The mod is two assemblies. The host (`OniAccess/OniAccess.csproj`, `OniAccess.dll`) is loaded and locked by the game and holds the entry point, the native speech preload (Prism and Loadstar), the per-frame tick, the module loader, logging, the dev server core, and the reader of the game's crash dialog (`OniAccess/CrashDialog/`), which uses nothing of the module so that it speaks when the module has failed. Its files are the ones listed in its project file. The module (`OniAccess.Module/`) compiles every other `.cs` file under `OniAccess/` and hot-reloads. The module's assembly name is timestamped per build, because Mono binds by simple name; do not "fix" this.
- The module references `Assembly-CSharp` and `Assembly-CSharp-firstpass` publicized, and is compiled with unsafe code allowed, which is what makes Mono skip the access checks at run time. Do not remove `AllowUnsafeBlocks`. The game has global types named `Action` and `DateTime`: write `System.Action` and `System.DateTime`.
- A reload checks the new build before it touches the running one (every type resolves, every method compiles against the running game), and rolls back to the old one if the new one throws while loading.
- Anything that hooks into the game or the host must be undone when the module is disposed, or a reload doubles it. Each area's registration file holds its undo steps. Harmony patches declared with attributes are applied and removed by `ModuleMain`.
- A Debug build carries a loopback dev server (port 8772), inert without its marker file. It is how the tester drives the game: `/health`, `/eval`, `/wait`, `/speech`, `/log`, `/screenshot`, `/reload`, `/module`, `/mute`, `/quit` from the host, and `/input`, `/type`, `/state`, `/graph`, `/gui`, `/keys`, `/speechinfo`, `/prismprobe`, `/measure`, `/loadsave` from the module. While it is enabled and the tester has the game, the mod's speech and all of the game's audio are muted, until a physical key press or click. While it is enabled, an error does not end the session: the game's crash dialog is kept away and errors are read with `/log?level=error`.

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

`~/Library/Logs/Klei/Oxygen Not Included/Player.log` on the Mac. Lines prefixed `[OniAccess]` are the mod's.

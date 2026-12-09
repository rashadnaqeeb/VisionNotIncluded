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

The foundation thread is changing these; this section describes the target and is corrected when the foundation merges.

- The build only compiles. It never copies into the game and never reloads it. It compiles against `~/oni-rig/Managed`.
- Deploying and reloading are a separate script that only the tester and the owner run.
- `./test.sh` builds and runs the offline tests under Mono. Tests never need the game. Do not test individual screens. Every test should have a plausible failure not covered by another test, and test real code paths.
- The mod is two assemblies. The host (`OniAccess/OniAccess.csproj`, `OniAccess.dll`) is loaded and locked by the game and holds the entry point, the native speech preload, the module loader, logging and the dev server core. The module (`OniAccess.Module/`) is everything else and hot-reloads. The module's assembly name is timestamped per build, because Mono binds by simple name; do not "fix" this.
- Anything that hooks into the game or the host must be undone when the module is disposed, or a reload doubles it. Each area's registration file holds its undo steps.
- A Debug build carries a loopback dev server (port 8772), inert without its marker file. It is how the tester drives the game.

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

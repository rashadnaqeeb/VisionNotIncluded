# Rewrite: orchestration plan

For the orchestrator thread. The target is `rewrite-end-state.md`. The game quirks to carry are in `rewrite-must-not-lose.md`. Status is at the end.

This follows the plan that rebuilt ATS on 2026-12-07 to 2026-12-09, with what that run taught. It was reviewed by a second reader on 2026-12-09; the changes from that review are marked "(review)".

## Facts

- Began 2026-12-09 on the owner's word. Orchestrator thread `7081c296-a711-43fc-a58f-cef126e6eff7`, Beluga project `70c6c240-6909-44a0-80f2-50a31cf4a1ee`. Watchdog `scheduled-task:b9280dcf-3267-4c43-8f9a-87a005fe0e68`, hourly.
- Thread titles start with "ONI rewrite".

- Models, the owner's rule: Fable 5.2 (`claude-fable-5-2`) for the orchestrator, F1, K1, K2 and K3. Opus 5.5 (`claude-opus-5-5`) for everything else: F2, the area threads, T1 and the review threads. Pin the model at launch.
- Repo: `/Users/rashadnaqeeb/Documents/access-mods/VisionNotIncluded`. It stays on `main` at 1.8.2 as the released mod.
- The orchestrator's worktree for `rewrite`: `/Users/rashadnaqeeb/Documents/access-mods/oni-rewrite`.
- Workers are top-level threads from `t3_thread_launch`, each in its own worktree: `workspaceStrategy` type `worktree`, `baseRef: rewrite`, `startFromOrigin: false`, `branch: rewrite-<id>`.
- Wake-up: every brief ends with "send your report to the orchestrator thread with `t3_thread_send`, mode auto". No polling.
- Settle a thread as soon as its work is merged and it has no open task.
- `ONI-Decompiled/` is gitignored, so no worktree has it. Everything a worker needs outside its worktree is at a fixed path, given in every brief:
  - the decompiled game: `~/oni-rig/game-source`
  - the game's assemblies to compile against: `~/oni-rig/Managed`
  - WOTR, the base: `/Users/rashadnaqeeb/Documents/access-mods/wotr-access`
  - ATS, for the named pieces: `/Users/rashadnaqeeb/Documents/access-mods/ats-accessibility-mod`
  - the framework guides: `/Users/rashadnaqeeb/Documents/access-mods/endless-space-2-access/docs/generic`
  - universal Loadstar libraries: `~/oni-rig/loadstar` (`macos/libloadstar.dylib` for both Mac architectures, built from Loadstar commit f8a3227; `windows/loadstar.dll`, 64-bit, WOTR's and ATS's copy)
  - the tester's notes: `~/oni-rig/rig-notes.md` (outside the repo, so every worktree sees one copy)
- The old source is in the worktree itself, under `legacy/` (see Carried code).
- The game: Steam app 457140, native on the Mac, a universal binary. Its data folder is `~/Library/Application Support/unity.Klei.Oxygen Not Included`. The mod deploys to `mods/local/OniAccess` there.
- Size: the old mod is about 72,000 lines, against about 43,000 lines of real features in the old ATS. Expect this to take longer than ATS's three days.

## What is different from ATS

- One copy of the game. ATS tested in a private copy. ONI has one install, one data folder, and Steam must launch it. The tester uses the owner's real game, so the owner cannot play while a test runs, and the rewrite build sits where the owner's own build was.
  - F1 writes `scripts/use-build.sh released|rewrite`, which swaps the deployed mod between the 1.8.2 release and the rewrite build.
  - The rewrite keeps its settings in a file with a new name and never writes `oni-access-config.yml`, so swapping builds cannot damage the 1.8.2 settings. (review)
  - The tester uses test saves of its own. The owner's saves need no backup (the owner's decision).
  - The game window comes to the front when it launches. Tell the owner before the first launch of a session, and keep sessions batched.
- Much of the code is carried, not rewritten: about 15,000 lines. ATS carried almost nothing.
- The strings stay in `LocString` and `.po`, and six translations of 1,442 strings ride on their keys.
- The spine is partly there. The host, loader and dev server exist. F1 changes them; it does not write them.
- Two game modes. Base game and Spaced Out cannot run at once, and switching restarts the game. Tests are batched by mode.
- A slow tester. ATS reloaded in 8 seconds and its tester still had seven or eight requests waiting throughout. ONI's save loads take far longer. Batch harder, and do not start area threads faster than T1 clears them.

## Builds never deploy (review)

Today `./build.sh` always copies into the game's mod folder, and `./build.sh --module` also tells the running game to reload. With a dozen worktrees, any worker's build would land in the tester's game in the middle of a test.

- F1 makes the build compile only, in every configuration. Deploying and reloading are a separate script, `scripts/deploy.sh`, that only T1 and the owner run.
- Until F1 is merged, nobody else builds.
- `scripts/oni-env.sh` takes `ONI_MANAGED` from the pinned copy at `~/oni-rig/Managed`, not from Steam's live folder. With a publicized reference, one Steam update would otherwise break every worktree's build at once.

## Strings and translations (review)

`sync-translations.py` matches a translation to a string by its key alone, such as `STRINGS.ONIACCESS.SEARCH.NO_MATCH`. A key that moves or is renamed loses its translation in all six languages without a trace. Changed English blanks the translation.

- F1 splits `OniAccessStrings.cs` mechanically into one file per area as `partial` classes. No key and no English text changes.
- A thread reuses the existing key for an existing string. It never renames a key or rewords English without a reason it states in its report.
- Text the owner wrote for players (`README.md`, `getting-started.md`, the existing strings) is never reworded for style.
- F1 adds an offline test that compares the module's keys and English with `strings_template.pot` from `main`. A key that disappears or changes must be on a list in the repo with its reason. The test runs at every merge.
- WOTR's and ATS's string calls are rewritten to `LocString` references at each call site, not looked up by key at run time, so a missing string still cannot compile. About 190 strings arrive with the copied layers; they reuse ONI's existing strings where the same text exists.

## Carried code (review)

The old source is not deleted on day one. Wave 0 moves it with `git mv` into `legacy/`, outside the build.

- A thread that carries a file moves it back with `git mv` and then changes it. History and blame survive, and nothing is retyped.
- F2 gives every file in `legacy/` an owner thread, or marks it "dropped" with the reason.
- What is still in `legacy/` at the end is the parity review's list. Every file there is either consciously dropped or a gap. Then the folder is deleted.
- Project names and paths stay: `OniAccess/OniAccess.csproj` for the host, `OniAccess.Module/` for the module, `OniAccess.Tests/`. The release script, the Loadstone manifest and the Windows scripts depend on them.

## Errors while testing (review)

`Log.Error` ends the session. That stays true for players. For the tester it would mean a restart and a save load for every worker bug.

- F1 gives the tester's game a way to survive a module error and report it through a `/log` route. The game has `ignorekcrashreporter.txt` for this. It applies only with the dev server's marker file present.
- Code copied from WOTR and ATS logs an error and carries on in about 58 places. F1 goes through each one and decides by ONI's rule: an error if the player loses speech or a feature, a warning if not.

## Watchdog

A worker that crashes, hits a usage limit or stops on a question never reports. At begin, create a `schedule_task` bound to the orchestrator thread, hourly: list the rewrite threads, check for failed, interrupted or long-idle ones and for pending questions, and act. Delete it when the rewrite ends or the owner pauses.

## Git

- Integration branch `rewrite`, local, from `main`, in its own worktree that only the orchestrator uses. Workers branch from it; the orchestrator merges back.
- Commits on these branches are part of the job. No push, no merge to `main`, no release without the owner.
- A hotfix to 1.8.2 goes on `main` as usual and does not touch `rewrite`.

## Game testing: one tester thread

Only the tester thread T1 touches a running game. The exception is F1, which has to prove the foundation; T1 stands down while it does.

- T1 starts before wave 0, on the 1.8.2 code, to make the fixture saves. It writes no mod code.
- Requests go to it with `t3_thread_send`, mode `queue`, so they run one at a time. A request gives the worktree path and commit, the game mode and save needed, the steps, and what should be heard. Batch several screens per request.
- Two kinds of request: a test of named things, or a probe (a question about the live game that the source cannot answer).
- It builds that commit, deploys and reloads it, drives the steps through the dev server, and replies with the exact lines spoken, pass or fail, the `/gui` dump on a failure, and any log errors. It reports failures and does not fix them.
- No agent play-throughs (the owner's rule from ATS). T1 checks named things only. The owner's own play decides what changes after that.
- The measure for anything an agent reports from driving the game: is it a fault for a practised screen reader user? Only wrong, missing or stale information, silence, misplaced focus and needless key presses count.
- Fixture saves, made by T1 from scratch, since the owner has no saves to start from: a fresh colony on cycle 1, a mid-game base with every utility type and automation, a late base with rockets, a Spaced Out colony with several asteroids, a sandbox save, and a base with each DLC's content the owner has. T1 builds them with sandbox tools, instant build and the game's debug commands, driven through eval.
- The scanner stress save, also made by T1: a full-size map with everything revealed, long pipe, wire and rail runs, a lot of debris, and many orders. T1 times the old scanner on it, per phase, records the numbers in Status, and later times M3's scanner against them.
- T1 keeps `docs/rig-notes.md`: how to launch, reach states and recover. That lets it restart with fresh context or be replaced.
- T1 notes the game's build number at the start of each session. If it has changed, it stops and tells the orchestrator.
- Speech is always muted while T1 drives. Nothing an agent does proves the physical keyboard or audible speech; those are the owner's checks.

## Avoiding merge conflicts

F1 sets these up:

- One folder per area under `Screens` and `Map`, each with its own registration file, created empty in advance. A registration file holds the area's screens, keys, events and the undo steps for a reload, so `ModuleMain.cs` is not a shared file.
- One strings file per area.
- Shared code (`UI`, `UI/Graph`, `UI/Controls`, `Input`, `Speech`, the details screen framework) changes only in its owner thread after wave 2. Others ask the orchestrator, or add a helper in their own area.
- Only the orchestrator edits `CLAUDE.md`, `changes.md` and the three rewrite documents.

## Waves

No fixed cap on workers. Wave 3 opens with two pilots; once they merge cleanly, start more as long as T1's queue stays short. Watch the owner's usage limits.

Threads do their own research, so a wave 3 thread may start during wave 2: it studies the game's screen classes and the old feature, and drafts. It writes code against the shared pieces only once those are merged.

### Before wave 0, on `main` (review)

Nothing here is rewrite code. All of it must be done before the branch exists.

- The game update. Steam has an update waiting for ONI (build 27104481 to 27244950), and the decompiled source in the repo is older than the game that runs (763796 against 764961). Let Steam apply the update, launch once, and check that 1.8.2 still works on it. If it does not, that is a hotfix on `main` first.
- The pinned game. Decompile the updated game to `~/oni-rig/game-source` and copy its `Managed` folder to `~/oni-rig/Managed`. Refresh `ONI-Decompiled/` in the main checkout from the same decompile.
- Loadstar for this game. The Mac library in WOTR's `vendor/macos` is built for Intel only, and ONI runs natively on Apple Silicon. Build `libloadstar.dylib` as a universal binary from `wotr-access/external/loadstar`, and check that the Windows `loadstar.dll` matches ONI's 64-bit Windows build.
- T1 starts, makes the fixture saves and the scanner stress save on the 1.8.2 Debug build, and records the old scanner's timing.

### Wave 0, orchestrator

- Register the project. Create `rewrite` and its worktree.
- Replace `CLAUDE.md` on the branch. The old one teaches the handler stack and `Traverse`, and every worker loads it.
- Move the old source into `legacy/` with `git mv`.

### Wave 1

- F1 Foundation. Nothing else that needs the module starts before it is merged. In this order, because each later step rests on the earlier ones:
  1. The module compiles against the publicized `Assembly-CSharp` from the pinned folder, and one private field read works in the running game on the Mac. If this fails, stop and tell the owner: the design rests on it.
  2. The build that only compiles, the deploy script, `use-build.sh`, the tester's error handling and the `/log` route.
  3. The loader that checks the new build first, and the other new dev routes.
  4. Loadstar loaded by the host next to Prism, WOTR's speech manager and `Tts` on it, the interrupt rule, one utterance per frame, and ONI's direct Prism backend as the fallback. `TextFilter` and line review above the engine. For each of ONI's own pieces (the gapless Mac voice, Macaw support, voice lookup by identifier, the Tolk override): does Loadstar already do this as well? Keep ONI's only where it does not, and report which.
  5. WOTR's input manager over Unity's old input, with `ModInputRouter` asking it which keys are live. Rebinding and the clash test.
  6. WOTR's settings layer in its own file, with the import of speech output, voice, rate and volume, and of custom scanner categories.
  7. The event dispatcher core.
  8. The graph from WOTR's copies, with the ATS pieces applied by hand (see below), the four step sizes, the `NavTree` search scopes, and their tests.
  9. The screen manager over the game's screen stack.
  10. The strings split and the key test.
  11. Three proofs on real screens: the main menu, the pause menu, and the details screen with a dialog open over it. The last one is the screen manager's real test.
  12. A measured rebuild of a long synthetic list built from live codex data, to show that describing a screen on every render is affordable.
  13. The `audit` skill.
- Applying ATS pieces by hand (the owner's decision: WOTR's copies are the base). For each shared file, F1 lists every ATS commit that touched it after ATS copied it from WOTR, and marks each one applied, not needed, or specific to ATS. The list goes in its report. ATS commit 4095258b, which removed 80 ms stutters caused by the screen poll and idle rebuilds, is one that must be on it.
- Tests. `./test.sh` runs under Mono, which allows the private access the publicized reference needs. `windows/test.ps1` runs on .NET 8, which may not. F1 keeps tests away from private game members, or changes the Windows test path, and says which.
- F2 Inventory, alongside F1. Files only, no game.
  - A parity checklist per area, from `README.md`, `docs/hotkey-reference.md`, `changes.md` and the old handlers: every feature, key, setting and earcon.
  - An owner thread, or "dropped" with a reason, for every file in `legacy/`.
  - `rewrite-must-not-lose.md` checked against the old code, corrected and extended.
  - The list of the game's 87 side screen classes, each with the old override or walker branch that read it, grouped into families for wave 3.
  - The old tests sorted: which move across unchanged, which are rewritten as specifications, which go.

### Wave 2, after F1

- The owner's check of F1, with real keys and the real screen reader.
- K1 Controls: press and set helpers and node factories for every control type, tooltips spoken with the item as today (no details key), text entry, the confirm and file-name dialogs, options, key bindings.
- K2 Details framework: the details screen, its tabs, the section registry and its registration test, the user menu, priority, the secondary screens' open and return.
- K3 Map core: tile cursor, map key registration, the "moved" event, the composer, sections and overlay profiles with declared visibility, the one utility-network table, coordinates, skips, mouse lock, camera sync, world switch.

The shared interfaces are frozen after this wave, but expect the first real screens to find gaps. So wave 3 opens with two pilots, taken to a T1 pass before the rest write code: one family of side screens (S1) and one management table (S5's priorities screen).

### Wave 3, after K1; details threads need K2, map threads need K3

Started in this order as slots free up:

- S1 Side screens one: the families built from plain sliders, checkboxes, thresholds and logic settings.
- S2 Side screens two: storage, filters, receptacles, recipes and the recipe queue, assignment, access control.
- S3 Side screens three: rockets, cluster and launch, telescopes, artifacts, the rest, and the generic reader for Workshop side screens.
- M1 Tools: one mode per game tool, rectangle selection, filters, the tool picker, counts, the armed-tool mode for copy settings, move-to and place, sandbox.
- M2 Building: the build menu from the plan screen, material and facade pickers, build info, placement that reports what the game did, utility routing, port layout, orientation.
- M3 Scanner: the pure core with stable keys, sources as a table, taxonomy as data, the catch-all group, custom categories, search, and the timing target from T1's stress save.
- M4 Map extras: duplicant and robot following as one class, bookmarks, ruler, area scan, fast travel, the big cursor, the entity picker, colony status readouts, sweeper activity, conduit flow.
- S4 Front end: main menu, colony setup as three screens, world generation, duplicant selection, the printing pod, save and load, mods, translations, videos, story, event and error messages.
- S5 Management: priorities, consumables, vitals, reports, colony summary, diagnostics, the resource browser, schedules.
- S6 Trees and knowledge: research and skills as tables by tier with links to prerequisites, and the codex.
- S7 Space and cosmetics: starmap, the cluster map with its hex cursor, scanner and pathfinder, outfits, the supply closet, item drops, the printerceptor.
- E1 Events: every announcement patch registered as an event with its setting, notifications (tracker, announcer, activation), history, the load gate in one place, the game-fix patches carried.
- A1 Audio: sonification and earcons on the "moved" event, their settings, the tone builder tidied.

### Wave 4

- X1 Mod menu: settings screens, key rebinding, generated help, the voice picker, the update check, the mod toggle.
- Any side screen family or screen that wave 3 split off.

### Wave 5, fresh threads that did not write the code

- R1 Parity: every line of F2's checklists and of `rewrite-must-not-lose.md`, and every file still in `legacy/`, checked in the code, with T1 confirming anything doubtful.
- R2 Rules: the `audit` skill across the codebase: controls bypassed, reflection by name, cached state, hardcoded English, silent catches, errors that should be warnings and the reverse, per-frame cost and garbage, reload leaks.
- Fix threads for what they find. Repeat until clean.

### Wave 6, after strings stop changing

- L1 Translations: build, launch once, run `sync-translations.py`, translate the empty entries in all six languages, run the check.
- D1 Documents and packaging: `README.md`, `getting-started.md`, `docs/hotkey-reference.md`, `changes.md`, `CLAUDE.md` in its final form, `release.sh`, the Loadstone manifest with the Loadstar libraries and their licences, the Windows build and test scripts, `minimumSupportedBuild`. The last commit removes the rewrite documents and `legacy/`.
- Then the owner plays it, with hot reload: their game holds the Debug build with the dev server on and unmuted, and a fix is swapped into the running game. While they play, agents only read `/speech` and `/log`; they never send keys or evals.
- After the owner has played: one pass on Windows in the VM, with NVDA. Ask first (the owner's decision: Windows is checked only at the end).
- Release only on the owner's word.

## Every brief contains

- The goal, the end-state sections to read, the files owned, the files not to touch.
- The matching part of `rewrite-must-not-lose.md` and of F2's parity checklist, and the `legacy/` files the thread owns.
- The fixed paths from Facts.
- Read the game's own screen class first. Press its controls. Read live.
- Do not copy the old structure: no handler stack, no widget lists, no discovery, no `Traverse` for a plain field read.
- The strings rule: reuse existing keys, never rename or reword without a stated reason.
- The error rule: `Log.Error` ends a player's session. Use it when the player loses speech or a feature, and `Log.Warn` otherwise.
- Done means: builds, unit tests pass, each screen passed by T1 with the spoken lines as evidence, strings in the area's file, committed on its branch.
- Report back in under 300 words: what works, what was not tested and why, shared-code requests, open questions. No diffs.
- The thread owns its area from research to tested code. The brief gives the goal and boundaries, not a recipe.
- It may spawn its own subagents. Say so in the brief, since workers otherwise assume they may not.
- Never deploy to, launch or drive the game. Ask T1.
- No new top-level threads. No pushing.

## Merging

For each report: read it, check the diff stays within the owned files, merge, build, run the tests (the strings key test among them), have T1 smoke test the merged build when shared code changed, settle the thread, update Status, start the next thread. Small fixes are made by the orchestrator; larger ones go back to the same worker.

## When to involve the owner

- Open questions go through the question tool, batched, never buried in a message. No summaries of reports or merges unless asked.
- Before wave 0: the game update, and any hotfix it forces.
- If F1's first step fails.
- Right after F1: a five-minute check by the owner with real keys and the real screen reader, on the main menu, the pause menu and the details screen. This is also the first time Loadstar speaks through the owner's own setup.
- After wave 2, and again after wave 3: say it can be tried, and how. Keep working meanwhile.
- Design questions the end state does not answer, and anything touching the VM, pushes or releases.
- Before each testing session that will bring the game window to the front.

## Status

- 2026-12-09: begun. Loadstar built universal for the Mac. T1 started on `main`: taking the game update, checking 1.8.2 on it, then fixtures and the scanner baseline.
- Game slot: F1 has priority on the game. The orchestrator tells T1 "stand down" and waits for "game free" before F1 launches, and tells T1 "resume" after.
- Game update taken: U60-764961 to U60-766861 (Steam build 27244950). 1.8.2 works on it: T1 passed every check, 435 tests pass, no log errors. No hotfix needed.
- Pinned at `~/oni-rig`: `Managed` and `game-source` from U60-766861. `GAME-BUILD.txt` there names the build.
- The owner has every DLC (Spaced Out, Frosty Planet, Bionic Booster, Prehistoric Planet, DLC5, two cosmetic packs). Falling Sand and three translation mods are installed but disabled.
- Known tool bug for F1: `tools/gamewait.py ingame` never succeeds, because `/eval` output starts with "=> ".
- Wave 0 done: branch `rewrite`, worktree, `CLAUDE.md` replaced, 386 files moved to `legacy/`. The host's files stayed in place.
- Wave 1 running: F1 and F2.
- F1 step 1 passed (2026-12-09): the module compiles against the publicized assemblies from the pinned folder, and private members read as ordinary code in the running game on the Mac. The design's gate is cleared.
- F2 merged (2026-12-10): `docs/rewrite-inventory/`. The orchestrator's answers to its questions are in `rulings.md` there, with a list of provisional decisions to confirm with the owner. F2's thread can be settled.
- Wave 2 order: K1 and K3 start when F1 merges. K2 starts with them on the parts that need no controls and rebases when K1 merges. S7 starts after M3.
- To tell the owner (2026-12-10):
  - T1's fixture building unlocked one Steam achievement on the owner's account, "Outdoor Renovations", before it set the game's debug-used flag. No more can unlock. Whether to clear it is the owner's choice.
  - Two game asserts during fixture building raised the crash dialog, which disabled OniAccess in `mods.json` (the dialog disables only mods in the stack trace). T1 re-enabled it. Falling Sand and the three translation mods were already off, the owner's own setting; T1's first report that they were enabled was wrong, and they were left off. The owner's baseline `mods.json` and `kplayerprefs.yaml` are in `~/oni-rig/owner-state/`, and `~/oni-rig/restore-owner.sh` restores them and redeploys 1.8.2.
  - T1 switches the game between Spaced Out and base game through `kplayerprefs.yaml` and sets it back to Spaced Out when done.
- First fixture done: `fixture-spacedout-dlc` (331 buildings, every utility, critter and plant, 10 duplicants, 3 rockets), copy in `~/oni-rig/saves`. Old scanner on it: refresh median 62 ms, forward pass 45 ms, 256,944 cells. The stress save is still to come.
- Fixtures done (2026-12-10), all copied to `~/oni-rig/saves`, described in `~/oni-rig/rig-notes.md`: `fixture-fresh`, `fixture-midgame` (299 buildings, every utility, 11 rooms, 10 duplicants, side-screen state), `fixture-late-rockets`, `fixture-sandbox`, `fixture-spacedout-dlc`, `fixture-scanner-stress`.
  - Not covered: Gravitas and story side screens (gene shuffler, lore, sealed doors, fossils), monument top and middle, oil well cap, temporal tear, the missile impactor event, fish ranching. Ask T1 for these when S1 to S3 need them.
- Old scanner baseline on `fixture-scanner-stress` (base game, 256x384, 98,304 cells, 16,700 buildings, 20,819 entries, 12,323 element clusters, 2,191 order clusters), median of 7: refresh 204.7 ms (worst 205.8). Forward pass 126.9, warning backend 20.7, validate entries 17.7, extract clusters 16.4, entity backend 12.0, taxonomy and sort 7.1, allocate 0.8. On `fixture-midgame` 43.9 ms; on the Spaced Out save 62 ms. This is M3's target to beat per key press.
  - For M3: `GridScanResult.Bridges` was 0 on every save although every bridge type is built. Check whether the old scanner lists bridges at all.
- T1 is idle. F1 has the game without asking until its final report, and runs `~/oni-rig/restore-owner.sh` when it closes its last session.
- F1 merged (2026-12-10, `rewrite` at f7abb12): builds without deploying, 481 tests pass, the three proof screens work in the game with a dialog stacked over the details screen, reload rolls back, Loadstar speaks through Macaw with the Prism fallback, 1,501 lines render in 2.1 ms. Its report is `docs/rewrite-f1-report.md`, the guide `docs/framework-guide.md`. F1's thread stays open as the owner of `Input`, `Speech`, `Settings`, `Events`, the `Screens` base classes, the host and `Dev`.
- The owner's check of F1 is waiting (the script is in F1's report, "What only the owner can check", and in the orchestrator's message). Wave 2 started without it.
- Wave 2 running: K1, K3 and K2 together. K1 and K3 each deliver a stage 1 (controls; `Game/`) for an early merge, and the orchestrator then tells K2 to merge `rewrite`.
- Testing: workers send requests straight to T1 (mode `queue`) and T1 replies to the worker. T1 tests in its own checkout `~/oni-rig/wt`. T1 writes to the orchestrator only for build number changes, owner-state incidents, forbidden requests, a build that does not compile, or a long queue.
- After K1 merges: K1's thread owns `UI/`. Provisional decisions it applies: no type-ahead timeout (as today), Escape inside a group closes the screen (as today), an empty group says "empty".
- K3 stage 1 merged: `OniAccess/Game/` (namespace `OniAccess.GameHelpers`).
- T1's smoke test of the merged foundation passed. Two faults went back to F1: the pause menu reopens with focus on its last item, and a screen that regains focus for a moment between two game screens says its name ("Main menu" between every new-game step).
- Probe answers for S4 and S7: `MinionSelectScreen` is not on the game's stack (its three `CharacterContainer`s are); `LoadScreen` is not on the stack until opened; `LockerMenuScreen` and `LockerNavigator` are on the stack from launch, inactive; `OutfitBrowserScreen` is not a `KScreen` and is shown by `SetActive` only; nothing is spoken during a colony load.
- To tell the owner: the game moved the base-game fixture saves into Steam Cloud (`cloud_save_files`), so `fixture-*` saves show in the owner's load list, and Steam Cloud restored two stray colony-creation saves T1 had moved out ("Brigade", "The Septic Dump"). They can be deleted when the rewrite is over.
- K1 stages 1 and 2 merged (controls, text entry, dialogs, options, key bindings, text filter fixes); its final report is pending a last T1 round. K1's thread owns `UI/` and `Screens/Common/`.
- F1 fixes merged since its report: closed screens start at their top; a three-frame gap before a screen that regains focus is named; `Screen.BlocksGlobalKeys`; the events core is ready before any area registers; key answers speak while the game settles after a load (`heldAtLoad` for events to hold); `/type` reaches game text fields.
- K3 merged (2026-12-10, `rewrite` 4f617b61, 755 tests): the map core. K3's thread owns `Map/Cursor/` and `Game/`.
  - Keys K3 left unregistered, for their owners: Enter, Tab, backtick, Q, Shift+Q, S, Ctrl+R, Shift+G, Shift+V, the bracket and backslash keys, the Ctrl+B keys, H, Alt+H, the digit bookmarks (M1, M2, M4); D, Shift+D, Shift+P, Shift+I (S5); Shift+N (E1); Ctrl+F, Home, End, the Page keys (M3).
  - Changed from 1.8.2 on purpose: an arrow at the world edge, Backspace with nowhere to go and the size keys at their limits now say so; the unarmed trap status shows in the Farming overlay too; the Pixel Pack's leftmost cell is read; the harvest and priority tool views no longer say "default view"; A reads the game's biome name. Six new strings.
  - Not tested: two duplicants in one cell, I in the same frame as an arrow, the flow readout setting (no settings menu yet), fog-edge neighbour reads.
  - For X1: the help must list `MapInput.GameKeys`.
  - Open: 1.8.2 may have cut a status name at a line break ("Growth Halted"), the rewrite speaks the rest; vacuum skips as the coldest temperature band, as 1.8.2's code does, though the parity file says otherwise; "Colony View" is said on each return to the map.
- K2 is built and through T1 once; final report pending retests. Its section files for S1 to S3 are `OniAccess/Screens/Details/SideScreens/SideScreensOne.cs`, `Two`, `Three`, `Space`; it wrote ProgressBar, SingleCheckbox and ButtonMenu as proofs.
- Wave 3 started (2026-12-10): M3, M1, M2, E1 and S5 (S5 pilots the priorities table first). Next as slots free: S1 pilot when K2 merges, then M4, A1, S2, S3, S4, S6; S7 after M3.
- K1 merged in full (2026-12-10, `rewrite` 238dcce0, 760 tests). Not tested in the game: its last two commits, `GraphSheet` sort headers and column search, the side-screen `DropDown`, text links (no host screen yet: S5, S1 to S3 and S6 are the first users), the game over and victory readers, the two-material panel. A label made under an inactive parent still reads blank.
  - For X1: recheck that the settings and help keys stay silent during a text edit. For D1: `HANDLERS.GRAPHICS_OPTIONS`, `DATA_OPTIONS`, `FEEDBACK` are unused.
  - Sent to K3: the map cursor must not re-take the mouse lock while `FocusPointer.Holding`.
- M2 defined the action menu's registration point (`ActionMenu.RegisterGroup`); M1 codes against it. E1 adds one read-only accessor to `EventHistory`.
- K2 merged (2026-12-10, `rewrite` a0e6c36e, 790 tests): the details framework. Wave 2 is complete. K2's thread owns `Screens/Details/` (the framework; S1 to S3 own their sections).
  - 80 side screen classes are pending in `SideScreensOne.cs`, `Two`, `Three`, `Space`. Interfaces: `PropertiesSections`, `DetailsReturn.Quietly()`, `AppearanceDescriptions`.
  - Not tested: secondary screens and the destination pick from the base map (no S2 or S3 screen yet).
  - Changed from 1.8.2 on purpose: condition lines read "text, met"; folded lines are joined with commas; reopening a thing starts on Status; "Shuffle name" shows only during a name edit, as in the game; five robots and the hive have no appearance description (none existed).
  - For D1: `sync-translations.py`'s unused-key check must know `DUPE_DESCRIPTIONS` and `CRITTER_DESCRIPTIONS` are read through aliases in `AppearanceDescriptions.cs`.
  - Sent to K1: three text filter faults (a bullet after a heading, a status name before a line break, a compound unit with a degree sign).
- Started: S1 (pilots thresholds and sliders first; S2 and S3 start from its pilot report) and M4.
- Still to start: A1, S2, S3, S4, S6, then S7 after M3, then X1.
- K1 and K3 follow-ups merged (`rewrite` 0dd955a8, 797 tests): compound units keep the degree letter; the cursor leaves the mouse lock to a focused menu control. K2's last check passed in full.
- Cleanup owed to the owner at the end, with the owner's word: T1's `fixture-*` and `wip-*` saves, their records under `RetiredColonies/` (they show in the owner's Colony Summary), and the cloud copies. T1 keeps the list in the rig notes.
- T1's queue is the bottleneck (15 requests waiting at 01:30 on 2026-12-10). T1 was told to keep the game running between requests and skip the restore until the orchestrator says the queue is empty; the orchestrator then tells it to close and restore. No new threads until the queue drains: A1, S2, S3, S4, S6 wait.
- To tell the owner: the main menu's Resume Game now points at a test save (`SaveFilenameKey` in `kplayerprefs.yaml`); the owner's own value was lost before the baseline copy was taken. At cleanup it is set to one of the owner's saves (The Lunar League or The Galactic Trainwreck), on the owner's word.
- S1's pilot passed (thresholds, sliders, smart ranges on nine buildings): the section registry works as designed. Its gaps went to K1 (the announcer's join after a colon, a `TextEdit` typing fault, three helpers into `UI/Controls`, one line for a slider and its number field) and K3 (slider units, merged). S2 and S3 started from its report.
- Merged since: F1's rule that a regained screen drops its name after a key answer, and settings order; K3's readout claims and slider units (`rewrite` 804 tests).
- S5's pilot passed (the priorities table on `GraphSheet`); its eight gaps went into `UI/` through K1 and are merged (`rewrite` 503658ee, 822 tests).
- S2 (16 sections) and S3 (34 sections, two secondary screens, the Workshop reader) are written, with no pending lines left, and wait on T1.
- For S7, from S3: Select Destination and the flight utility's Select Target call `ClusterMapScreen.ShowInSelectDestinationMode` (focus must return to the pressing line after the pick); the Command Capsule and Telescope starmap buttons toggle the base game starmap; the asteroid view button switches world and closes menus; Rover and Trailblazer Deploy start `PlaceTool` for the lander (M1 too).
- After S3 merges: K3 folds three Pixel Pack colours into `ColorNameUtil` and S3's `Sections/PixelPackColors.cs` goes.
- For S4, from E1's run: `MessageDialogFrame` opened from a notification has no reader, and the map keys stay live under it, so Escape opens the pause menu.
- M2 merged (2026-12-10, `rewrite` a1dd12dc, 835 tests): the action menu on Tab, the pickers, placement that reports what the game did, rectangles, utility lines, ports, the support range section. Not tested: copying a selected building (the game's copy key does nothing under the exclusive details screen; sent to K2), sandbox instant-build tile replacement.
  - After M1 merges: fold M2's `BuildRectangles` with M1's rectangle selection. For D1: now unused `MATERIAL_SLOT(_INSUFFICIENT)`, `FACADE_FMT`, `FACADE_DEFAULT`.
  - Sent on: type-ahead dropping hyphens (K1). The bridge middle cell's wording is 1.8.2's own; left.
- Merged since: K1's control identities; F1's `ScreenManager.PromiseAnswer` and K3's use of it on the world list.
- Started: S4 (front end) and A1 (audio). Still to start: S6, then S7 after M3, then X1.
- A1's wiring, to add when M3 and M4 are in `rewrite` (tell A1 at each merge): `TileScanner.Landed += ScannerDirectionEarcon.Play;` and `Sweepers.PickupCompleted += SweeperPickupEarcon.OnPickup;` in `AudioRegistration.Start`. The follow earcon needs no hook.
- Held: K1's 321104ba (digits and punctuation join a running type-ahead search) until F1 adds the rule that a live bare-key mod action wins and stays out of the search.
- Merged since M2: K2's copy-building key (Ctrl+B on the details screen), F1's rule that a bound bare key acts and stays out of type-ahead, K1's type-ahead taking digits and punctuation (`rewrite` bcb5cfec, 852 tests).
- S3's first T1 pass: most sections pass. Sent on: a press that changes the focused line's label speaks nothing (K1); the return after Build in the module picker, an extra "INFORMATION", Up wrapping inside an open category (K2).
- More for S7, from S3: Escape in the cluster map's destination mode also closed the details screen and said "Colony View" with the map still open; the base game starmap opened from Show Starmap and the telescope has no mod screen yet.
- S5 merged and settled (2026-12-10, `rewrite` f2a3f7e2, 857 tests): priorities, vitals, consumables, the daily report, the colony summary from both entries, the diagnostics and resource browsers with their map keys, schedules. Not tested: `AchievementsEarned.Announce(ids)` (E1 told to wire it), schedule Rename and Shift+Home, diagnostics criteria on a world with none, the colony summary's render cost on a long colony.
  - For D1: the hotkey reference should list Shift+Up and Down (timetable row), brushes 1 to 4, Tab as the world filter, Ctrl+R on priorities.
- Merged since: K1's press-answer fix, K2's secondary return, M2's quick cancel by footprint.
- Started: S6 (research, skills, codex). Still to start: S7 after M3, then X1.
- S2 merged and settled (2026-12-10, `rewrite` d1ca2519, 904 tests): 16 sections, the recipe queue and slot picker as secondary screens. Not tested: a locked amenity slot (no save has one). The recipe queue's "Change recipe" picker is gone; Tab cycles recipes.
  - Sent on: the queue's Escape returning to the first recipe's row and "Recipe Details" on every Tab (K2); type-ahead from a group header not searching inside it (K1).
  - For the owner or D1: "1 items" comes from the existing `RECEPTACLE.ITEM_COUNT` string; fixing the plural means rewording a translated string.
- S1 merged and settled (2026-12-10, `rewrite` a42703d1, 917 tests): 27 sections. Offline only: IntSlider, DualSlider, MultiSlider, NToggle, the Thermo Switch (nothing in the game shows them), and CheckboxListGroup (no fixture has a story trait checklist; ask T1 for one when S3 tests story buildings).
  - Sent on: "blank" when typing over a selection, no boundary sound at a slider's end, step sizes on large whole-number sliders (K1); timer durations on the I key (K3).
  - For the owner: a switch with a pending toggle says the state it will have once the request applies, which T1 found misleading; the Ice Maker and Water Cooler list one line per option, not 1.8.2's picker.
- K1's search fix merged: typing on an open group's header searches inside the group first. Up and Down walking across groups and opening the next one is 1.8.2's behaviour on the new engine.
- S3 merged (2026-12-10, `rewrite` 43fb2d9b): 34 sections, two secondary screens, the Workshop reader. Every side screen class of S1 to S3 is registered; one pending line is left, S7's Printerceptor. Offline only: the Geothermal Heat Pump, Teleporter Transmitter, Temporal Tear, an active Neural Vacillator, a Drillcone in flight, Artifact Analysis with analysed artifacts, the flight utility's duplicant dropdown, Select Target, launch with only warnings, the auto plumber, the Workshop reader.
- M4 merged (2026-12-10, `rewrite` 15d30f94, 954 tests): the entity picker, following, bookmarks, ruler, fast travel, colony status, game state events, area scans, sweeper activity, the disinfect panel. Not tested: ruler and bookmark sounds, Spaced Out alerts on a world switch, fast travel on a never-saved colony. Changed from 1.8.2: Ctrl+digit takes the game's chord once; a world switch no longer announces the other world's alert; follow status repeats at most every 10 seconds. For K2: Enter on the game's Follow Cam button says nothing. For D1: the hotkey reference's "Ctrl+0-9 both fire" is now wrong.
- The owner answered the provisional questions (2026-12-10); see `rulings.md`, "Decided by the owner". Changes sent: the crash dialog reader moves to the host (F1; S4 stops its own); Tab on a one-part screen and opening an empty group go silent (K1); a pending switch says its coming state plus "pending" (S1); "1 items" fixed (S2); boosters get row buttons, no Plus and Minus (S6).
- Wave 3 state: merged M2, M4, S1, S2, S3, S5. In testing M1, M3, E1, S4, A1, S6. Not started S7 (after M3), X1.
- Models (the owner, 2026-12-10): the complex shared work is done, so K1, K2 and K3 now run on Opus 5.5 for their remaining fixes. F1 stays on Fable 5.2 until the host's crash dialog reader is merged, then moves to Opus 5.5 too. The orchestrator stays on Fable 5.2. Everything launched from here on is Opus 5.5.
- M1 merged (2026-12-10, `rewrite` 49b63ee8, 977 tests): one mode per game tool, drag tools with rectangles and counts, readouts for all twelve tools, copy settings and move to, sandbox. Not tested: place, harvest's mode pick, the tool groups in the action menu (a follow-up is with M1). For D1: `TOOLS.PICKER_NAME` and `COPY_SETTINGS_UNAVAILABLE` are unused.
- F1's host crash dialog reader is built (commit 063aa817 on `rewrite-f1`), held until T1 has shown the real dialog. S4's `CrashDialogScreen.cs` and its two patches must not be merged.
- Wave 3 state: merged M1, M2, M4, S1, S2, S3, S5. In testing M3, E1, S4, A1, S6. Not started S7 (after M3), X1.
- M3 merged (2026-12-10, `rewrite` a98c77dc, 1034 tests): the scanner, always current, with no rescan key (End is unbound).
  - Timing per key press on `fixture-scanner-stress`, against the old refresh of 205 ms: Solids about 12 ms, Zones about 30, Warnings about 23, Networks about 6, the rest 0 to 5. Entering a search 84 ms, its steps about 13. A keyword custom category about 100 ms to enter, 18 per step. On `fixture-midgame` everything is under 7 ms. Garbage: a Solids step allocates about 4.7 MB, Zones about 1.1 MB (for R2 to look at).
  - New: transit tube runs and tube orders are listed (1.8.2 missed both); Spaced Out rocket modules route to Rocketry; unknown buildings go under Buildings, "Miscellaneous".
  - Changed from 1.8.2: Ctrl+PageUp and PageDown leave a search (End used to); only the four plain Page chords are bound.
  - Not tested: rocket interior ports, a Workshop building in the catch-all, the direction earcon's sound.
  - For D1: `SCANNER.REFRESHED`, `HELP.REFRESH`, `CATEGORIES.SEARCH` are unused; getting-started's End refresh and the hotkey reference's End row are wrong now.
- Started: S7 (space and cosmetics) and X1 (mod menu). Every build thread is now started.
- Wave 3 state: merged M1, M2, M3, M4, S1, S2, S3, S5. In progress E1, S4, A1, S6, S7, X1.
- E1 merged (2026-12-10, `rewrite` cff376d4, 1062 tests): notifications as events with 1.8.2's rule, the Shift+N menu read live from the game's panel, the event history on Shift+L (new key), and the events with no other home. Not tested: Demolior and the Minnow quest (no fixture). A follow-up is with E1: re-announce standing notifications when the mod is switched back on, world history lines landing where the W list lands, Right on a group line.
- Merged since: F1's dev audio mute (a host change; `/health` prints "audio muted"), K1's prompt and typing fixes confirmed by T1, K2's recipe queue fixes confirmed by T1.
- Wave 3 state: merged E1, M1, M2, M3, M4, S1, S2, S3, S5. In progress S4, A1, S6, S7, X1. Held: F1's host crash dialog reader, until T1 has shown the real dialog.
- A1 merged (2026-12-10, `rewrite` 61f24937, 1115 tests): all cursor sounds (earcons, footsteps, flow tone, shape, scanner direction, follow, sweeper pickup) through FMOD, hung off K3's moved event by a tested rule per cause. T1 confirmed every step.
  - Changed from 1.8.2: a move onto another world sounds once, when the camera settles; a follow's first step is silent; volumes are whole percents 0 to 200; a missing audio file is an error; joint plate shape connections sound only in Power; Vitals Enter plays the landing earcons.
  - For the owner's ears: tone spacing of shape and scanner sequences, clicks at flow tone start and stop and when a new cell cuts a sequence, footsteps at 150 percent, pipe shape tones, follow tones.
  - For X1: say volumes as percent; reuse audio's "misc" category key.
  - For K3: T1 saw the cursor land elsewhere after a hot reload.
- Background launch: F1's `rewrite-f1-launch` (800d518a launch, 50b1f0ff mute timing line) is held until T1 has run it (focus, Steam accepting the direct launch, cloud sync at start and exit, audio gap).
- Wave 3 state: merged A1, E1, M1, M2, M3, M4, S1, S2, S3, S5. In progress S4, S6, S7, X1. Held: F1's host crash dialog reader and background launch.
- K3 closed out (2026-12-10): "Colony View" after the scanner search does not reproduce on current `rewrite` (T1 ran every path; it is said only where nothing answered). The cursor moving after a hot reload is reload-only. For R1 to watch: once, Escape in the search prompt said nothing and the next Ctrl+F seemed not to open a prompt (`Screens/Common/TextPrompt`, `UI/Controls/TextEdit`); not reproduced.
- S4 merged (2026-12-10, `rewrite`, 1130 tests): main and pause menus, game mode, asteroid style and destination with its settings panel and tabs, world generation events, duplicant selection, welcome and message dialogs, printing pod, save, load and delete, mods and translations, the tutorial video with descriptions. All passed T1.
  - Not tested: intro video, story and event popups, the migration panel, printing an offer, overwriting a save.
  - New keys: `colony_setup.next_tab`, `colony_setup.prev_tab`, `EVENTS.GROUP_NEW_GAME`. For D1, unused now: `HANDLERS.VIDEO`, `HANDLERS.PRINTING_POD`, `HELP.SWITCH_DUPE_SLOT`, `HELP.SWITCH_OPTION`, `TOOLTIP.CONTINUING`, `TOOLTIP.CANNOT_CONTINUE`.
  - Sent to F1: the text filter drops key names ("[A]", "[SPACE]") from tutorial text; world generation's "complete" lands after the duplicant screen's name; the load gate may miss the one-frame `isLoading`.
  - Open for the owner: Escape inside a message's link list closes the whole dialog (the provisional ruling); the codex returns to its line instead.
- Wave 3 state: merged A1, E1, M1, M2, M3, M4, S1, S2, S3, S4, S5. In progress S6, S7, X1. Held: F1's host crash dialog reader and background launch.
- K2's `DetailsReturn.KeepPlace(Func<bool> whileTrue)` merged (e3e2923a) for S7's destination pick started from the colony; not yet run in the game.
- S6 merged (2026-12-10, `rewrite` e1762712, 1140 tests): research (Browse, Queue, Tree), skills (Duplicants, Dupe Info, Available, Locked, Mastered, Boosters, Tree), codex (categories, content, links, history, the database button). Every tab passed T1.
  - The trees are one Tab stop, built as `TierGrid` in S6's area: a tier is a row, columns are the game's categories or skill groups; Left and Right walk the tier, Up and Down stay in the category, Ctrl+Up and Down change tier, Shift+Up and Down jump to prerequisites and to what it leads to. For the owner to judge.
  - Not tested: stored duplicants, "installed first" on unassign, the booster column names fix.
  - With K1: `DropDown` without a `selectedLabel` throws; type-ahead cannot land on a group that has lines.
  - Exception accepted: codex buildings two levels deep have no button, so opening one calls `ChangeArticle`.
  - For D1, unused: `SKILLS.BOOSTER_HINT`, `BOOSTER_HELP`.
- F1's `rewrite-f1-s4items` (text filter key names, world generation's "complete" before the load, the dispatcher cleared on a scene load) is held until T1 confirms it.
- Wave 3 state: merged A1, E1, M1, M2, M3, M4, S1, S2, S3, S4, S5, S6. In progress S7, X1. Held: F1's crash dialog reader, background launch and S4 items. Follow-ups awaiting T1: M1, M3, M4, E1.
- Merged since (rewrite 9ac5677c, 1142 tests): K1's `DropDown` without a selected label, `GraphNodes.Group(label, foundByName: true)` and `Press.Enabled` counting a switched-off component as disabled (4d0c1f6f); E1's follow-up, passed by T1: the event history is the Shift+N menu's second part (Shift+L and its screen are gone, Shift+N opens with nothing standing), standing notifications are said again after the mod is switched on, a whole-world history line clicks the world selector's row, arrivals are counted from the game's panel (that last one awaits T1).
  - For R1: the world selector click lives in E1's file and in K3's W list; one `WorldList` method both call would be cleaner.
- F1's host crash dialog reader merged (8f3b914e, 1148 tests) after T1's re-test. Not tested, the owner's: Report Crash, a real keyboard, the keys with the module dead. When `rewrite-f1-s4items` is merged, the `ScreenManager.Suspended` line in `ModuleMain.cs` conflicts; the result is `ScreenManager.Suspended = () => !ModToggle.IsEnabled || Mod.CrashDialogUp;`.
- M3's scanner Home and End merged (8fe864f2, 1149 tests), passed by T1: Home jumps to the entry or says "here"; End says distance and name without moving; Shift+Home is unbound. For D1: README "Scanner" (Shift+Home), getting-started's End refresh, the hotkey reference's End and Shift+Home rows; `SCANNER.REFRESHED` and `HELP.REFRESH` unused.
- Models: F1 moved to Opus 5.5. The orchestrator stays on Fable 5.2.
- M4's world alert merged (1150 tests), passed by T1: arriving on a world under alert says "Red Alert" or "Yellow Alert" after the name and the cell; its own event `world_alert` in the game state group ("Alert on arriving at a world").
- F1's background launch merged (1150 tests): `scripts/run-game.sh` opens the game's app directly in the background with Steam's app id in its environment, guarded by `tools/focusguard.py`. T1: the keyboard never left the owner's app on two launches; Steam accepted the direct launch; ready in about 5 s. Steam syncs the cloud up at every exit; down at launch is not reliable with a direct launch, so `--front` (the owner's launch) is being moved to Steam's launcher. `--via-steam` keeps the old route in the background.
- X1 merged (2026-12-10, `rewrite` bea3b6dc, 1187 tests): settings on F12, the voice picker, rebinding, generated help, the update announcement. All passed T1. Not yet in the game: names for three new key categories (T1 check queued).
  - Shared code X1 changed: `IntSetting.Percent`; A1's volumes set it. With F1: a name on `InputCategory` to replace the table in `ModMenu/KeyCategories.cs` (until then every new category needs an entry there or a test fails).
  - Decisions: sections in registration order (Game events before Scanner Settings); Escape closes settings from any depth, unlike 1.8.2; `KeyClashes.GiveWay` runs at Start.
  - For the owner: M4's follow key shows as "Ctrl+\" on the Mac.
  - For D1: new `MOD_MENU.*` and `KEY_CATEGORIES.*`; unused `CONFIG.HELP_KEEP_VOICE`, `HELP.NAVIGATE`, `TOGGLE_OPTION`, `OPEN_GROUP`, `GO_BACK`.
- Wave 3 state: every build thread but S7 is merged. Held: F1's S4 items (f9e04cee) until T1 passes it. Follow-ups awaiting T1: M1's three fixes, S6's hat list and codex search, X1's key group names.
- Merged since (rewrite ece5ff1c, 1187 tests): F1's `InputCategory(id, name, inMenus)` (the table in `ModMenu/KeyCategories.cs` is gone); S6's follow-up passed by T1 (hat list through `b.DropDown`, codex groups found by name, booster names once, unassign empties the installed one first). S6 and X1 are closed.
- Wave 3 state: every build thread but S7 is merged. Held: F1's S4 items (f9e04cee) until T1 passes it. Awaiting T1: M1's three fixes.
- M1's follow-up merged (d1d71cc9, 1187 tests), passed by T1: Tools and Sandbox Tools groups in the action menu, singular confirm lines through new `_ONE` keys, the place tool says "placed", no "canceled" after the action menu, no extra "selected" after a filter pick. Place was tested by eval only. M1 is closed.
  - For wave 5: fold M2's `BuildRectangles` (about 60 lines) into M1's `RectangleSelection`; M2 keeps `SelectedCells` on its side. Needs one T1 check of rectangle building.
- Wave 3 state: every build thread but S7 is merged. Held: F1's S4 items (f9e04cee) until T1 passes it.
- F1's S4 items merged, passed by T1: key names in game text are spoken without brackets and a key hint ending a line or a tooltip sentence is dropped (`TextFilter.WithoutKeyHint`, `GraphAnnouncer.LineForm`); world generation's "complete" is said at `LoadGate.BeforeSceneLoad`, before the screen's name; the dispatcher's events, waiting lines and history are dropped on a scene swap; the dead `App.isLoading` reads are gone.
- Wave 3 state: every build thread but S7 is merged, and nothing is held. F1 has nothing open.
- S7 merged (2026-12-10, `rewrite` 9a1779d1, 1241 tests): the cluster map with its scanner and destination mode, the base game starmap, the printerceptor, the supply closet (inventory, wardrobe, designer, duplicants, the overjoyed response designer, claim read only). All passed T1.
  - Not tested: a successful launch, the barter dialog and its result, rename and delete of an outfit, claim with nothing to claim, the item reveal (barter and claims are never confirmed on the owner's account).
  - Changed on purpose: Space launches the game's selected rocket; destinations are picked by pressing the game's planet; the starmap's name is the game's "STARMAP"; single scanner entries say "1 of 1"; leaving the printerceptor or a colony-started destination pick selects the building again.
  - Follow-up sent: the cluster scanner's Home and End must match M3's layout; the `Key` helper hiding the base one.
  - For D1: new `CLUSTER_MAP.NO_WORLD`, `CLUSTER_MAP.DESTINATION_SET_ONE`, `STARMAP.TOO_FAR`; unused `SUPPLY_CLOSET.NO_ITEMS`, `INVENTORY.GALLERY_TAB`, `DETAIL_TAB`, `NOT_FOR_SALE`, `NOT_FOR_SALE_YET`, `TOO_EXPENSIVE`, `ALREADY_OWNED`, `BUY`, `SELL`, `SELL_NONE`, `FACADE_FOR`, `CONFIRM_BUY`, `CONFIRM_SELL`, `TRANSACTION_LOADING`, `WARDROBE.GALLERY_TAB`, `DETAIL_TAB`, `NO_OUTFITS`, `OUTFIT_DESIGNER.SELECTED`, `STARMAP.ANALYSIS_STARTED`, `ANALYSIS_SUSPENDED`.
- Waves 1 to 4 are complete: every build thread is merged. 167 files remain in `legacy/` for the final check.
- Wave 5 started (2026-12-10): R1a, R1b, R1c (parity, by area) and R2 (rules audit), fresh threads on Opus 5.5 that only read and report; findings go to `docs/rewrite-inventory/review-<id>.md` on their branches. Fix threads follow.
- S7's follow-up merged (d5ce2fdf, 1241 tests, no build warnings), passed by T1: the cluster map scanner's Home and End match the colony scanner. S7 is closed.
- Wave 5 threads: R1a `mcp:25c89186-30d9-463d-9cdd-2e1a160d9063` (F1, K1, K2, S1, S2, S3, X1, tests, strings), R1b `mcp:e4726648-41d2-42c6-b0ec-c5dadd142f2d` (K3, M1 to M4, A1, E1), R1c `mcp:aa343482-7079-40b0-9b7d-10ba9ce0b7a3` (S4 to S7, unclaimed game screens), R2 `mcp:746cc76b-9805-49ae-9d2a-6883170629c6` (the `audit` skill and the notes above). Branches `rewrite-r1a`, `rewrite-r1b`, `rewrite-r1c`, `rewrite-r2`, cut from 84714e50.
- Wave 5 reviews are in (2026-12-10), merged as documents: R1a 4 lost, 6 differs, 13 minor; R1b 6 lost, 6 differs, 18 minor; R1c 1 lost, 10 differs, 14 minor; R2 8 a player can notice, 12 rule breaks, 14 health. No screen 1.8.2 read is missing; the side screen registry covers all 88 classes; no released string key or English changed.
  - The worst: several answers to one key in one frame were cut to the last (the speech batch), and the dev server's `/speech` logged lines before the batch, so T1's transcripts showed more than was spoken. F1 fixes both first.
  - Who fixes what, and the rulings made for it: `docs/rewrite-inventory/wave5-fixes.md`. Every build thread is reopened for its list.
  - Waiting for the owner: management table sort on open (R1c 7); door, Space Scanner and notifier type choices as lines or one picker (R1a 6).
- Wave 5 progress (2026-12-10, rewrite 6b96abda and later, 1280 tests): fixes merged from F1 (speech batch and `/speech` tap, mod stands aside, composition, screen names answer a key, "Loading", the last-resort modal reader, key capture, key hints with `StandsFor`, Command combos), A1, K2, K3, M3, S1, S5, X1. Still out: K1, M1, M2, M4, E1, S4, S6, S7.
- R3 `mcp:45808144-1bfc-44ba-bdde-eaae982c0db9` (branch `rewrite-r3`): every place a spoken line is withheld, merged or limited, against 1.8.2, after the owner's rule that nothing is deduped or limited.
- Wave 5, later (rewrite 854f5971, 1291 tests): merged M2, M4, S4, S6, X1, K2 and K3's R3 fixes. R3 (`review-R3.md`): 58 places new in the rewrite that lose information, assigned in `wave5-fixes.md`. Still out: K1, M1, E1, S7, A1 (cell sounds on a key that does not move the cursor), K3 (tool views silent).
- The owner removed the event history (E1). For D1: the Shift+N section of the documents describes notifications only; the history's strings go.
- Cleanup owed at the end, by the owner's decision: T1 deletes its fixture saves and `RetiredColonies` records and says which cloud copies go.
- Owed, the owner's request (2026-12-10): one more thread on Fable 5.2 for the scanner alone (`Map/Scanner`, with the cluster map's use of its core), to make it as fast and as light on memory as it can be. Start it when wave 5's fixes are merged (A1 still edits scanner call sites) and before the confirming review, so the review covers it. Baseline on `fixture-scanner-stress` after M3's wave 5 work: Solids 11.5 ms and 2792 KB per key, Zones 37 ms and 736 KB, Warnings 26 ms, the rest under 9 ms. Behaviour must not change: every line spoken stays the same, checked by T1 against the current build.
- Wave 5's fix round is merged (2026-12-10, `rewrite` e54a78be, 1348 tests, no build warnings): every thread's list from R1a, R1b, R1c, R2 and R3, each passed by T1. Kept differences and the owner's answers are in `rulings.md` and `wave5-fixes.md`.
  - Not fixed, for the confirming review to weigh: `Orders` finds only the first build or deconstruct order on a cell and no demolish (R2 10, M1); the rectangle summary keeps its own walk; the sweeper's fetch-chore walk is still one per render (R2 24, M4); `GermTally` has no per-source count, so the germ area scan walks its sources itself.
  - For the owner's ears and keys only: Command+F reaching nothing but the scanner search; a real Enter in text fields; the crash dialog with the module dead; input method composition.
- Next: the scanner performance thread on Fable 5.2 (the owner's request) and the confirming review R4, then L1 and D1.
- Started (2026-12-10): P1 `mcp:c0a70bc3-4da2-4407-a7cf-b69f0dcfd847`, the scanner performance thread on Fable 5.2 (branch `rewrite-p1`); R4 `mcp:dff32bb2-aee7-477a-8ae3-81549867d034`, the confirming review on Opus 5.5 (branch `rewrite-r4`), which leaves the scanner's files to P1. Both cut from 0e02203c.
- P1, the owner's requirement: it also measures on an artificially packed save, `fixture-scanner-extreme` (T1 builds it: the whole map revealed, hundreds of thousands of scattered items, terrain mixed cell by cell to defeat clustering, every other category filled). One more fixture for the cleanup at the end.
- Wave 5 is closed (2026-12-10, `rewrite` 37cf9977, 1360 tests, no build warnings): R4's findings are fixed and merged, each passed by T1 where the game could show it. Not staged in the game: a press that blanks its own line (offline test only); Shuffle name (no button in this build).
- The owner's decisions of the day are in `rulings.md`: nothing withheld from speech (no repeat window exists any more), the event history removed, tool views transparent, cell sounds on a key that does not move, slider limits silent, type-ahead prefers the open group, punctuation keys keep the game's names.
- Wave 6 started: L1 (unused strings out, then translations) and D1 (documents and packaging; `legacy/` and the rewrite documents stay until the owner has played). P1 (scanner performance, Fable) is still running and changes no strings.
- Wave 6 threads (cut from ff3e3d1b, Opus 5.5): L1 `mcp:31a6727f-1c07-42a3-b312-ac74f001067e` (branch `rewrite-l1`), D1 `mcp:16308361-c0cb-490e-a983-05b1a37aadd6` (branch `rewrite-d1`). D1 writes the sentences it changed in the owner's documents to `docs/d1-changed-sentences.md` for the owner to read.
- L1 merged (2026-12-10, `rewrite` cdbb74d1, 1360 tests): 82 unused keys removed (all released in 1.8.2), the template regenerated by T1 (1,490 keys) and synced, 166 entries translated in each of es, fr, ko, pt, ru, zh; `sync-translations.py --check` is clean. `strings-removed.txt` was emptied: the test's baseline is now the synced template.
  - Least sure, for a native reader if one is ever available: the mod's names for keyboard keys, "quest", research "Tier", `COLORS.AQUA`, and zh "Planetoids" (the game's 小行星 against the 星体 already used).
  - Any string changed after this (fixes from the owner's play) needs the template regenerated and the sync and translation repeated for those entries.
- D1 merged (2026-12-10, `rewrite` f43c4957, 1360 tests): README (28 edits), getting-started, the hotkey reference, `changes.md` (41 lines), `CLAUDE.md` in its final form, the framework guide, new `docs/decisions.md` (the allowed direct calls and the owner's decisions, for after the rewrite documents go), `licenses/` shipped with the build and the release zip, `minimumSupportedBuild` 766861, `release.sh --dry-run` clean for 1.9.0 (Loadstone validate OK).
  - For the owner to read: `docs/d1-changed-sentences.md`, every changed sentence old and new. The hotkey reference is still in tables; the owner decides.
  - Not verified: a real Loadstone install, the Workshop upload, anything on Windows (`windows/build.ps1`'s licence copy has never run). A real release needs one launch of the release build first so the game writes the template the translation check compares with.
  - Left for the end, on the owner's word: `legacy/`, `docs/rewrite-*.md`, `docs/rewrite-inventory/`, `docs/f1-notes/` (a test comment cites `speech-research.md`), `docs/d1-changed-sentences.md`.
- Remaining: P1 (scanner performance); then the owner's play-through with hot reload; one Windows pass after asking; release on the owner's word; cleanup of T1's fixtures.
- P1 merged (2026-12-10, `rewrite` da91a69c, 1376 tests, Debug and Release build clean): the scanner reworked for speed and memory. Per key on `fixture-scanner-extreme` (198,714 loose items, 36,000 runs): Debris 479 to 129 ms and 52 MB to 0, Zones 231 to 54 ms, Solids 45 to 10.9 ms and 6.5 MB to 0, Liquids 9.7 to 2.1, Warnings 34 to 24, Networks 9.4 to 6.8. On `fixture-scanner-stress`: Solids 12.4 to 6.7, Zones 42.8 to 29.3, Warnings 30.4 to 22.8, Debris 4.8 to 2.5. T1: no spoken line differs on either save; twelve world changes between presses all show on the next key; another save loaded afterwards reads as a fresh process does. R5 (`review-R5.md`) found nothing false and no broken rule.
- All agent work is done. What remains is the owner's: the play-through with hot reload (the Debug build in the owner's game, agents only reading `/speech` and `/log`), reading `docs/d1-changed-sentences.md`, one Windows pass after asking, the release on the owner's word, then deleting `legacy/`, the rewrite documents and T1's fixtures.
- Thread ids:
  - T1 tester: `mcp:launch:54f7b97ad6c242c214688573b69a2c383e9c95d086963f60ef1b40a65b9b51ee` (root checkout, `main`)
  - F1 foundation: `mcp:launch:8a5921d7677b209f8e0d62e6a55cc00a9fb5f2eda5885eaeea049f054c28167f` (branch `rewrite-f1`)
  - F2 inventory: `mcp:launch:df602d2b8af80aae851349bd353dee3b7ab3c14152458ae8beeafd54110b920d` (merged, settled)
  - K1 controls: `mcp:launch:6063949222b5744645374365e1cc6148b6c089751362412935e8159a3f0be339` (branch `rewrite-k1`)
  - K2 details framework: `mcp:launch:9e57c30d4b65058f558c44cda9a17c8e54a5d1e23df23f2ee48d8745e79f08ea` (branch `rewrite-k2`)
  - K3 map core: `mcp:launch:96bb74b127b9eb9c5819c6e0542138797ed345b5bd55c9b997e5e1a27e9e654b` (branch `rewrite-k3`)
  - M3 scanner: `mcp:launch:1fa4aec39335ab2f5920db17e3af080ebadb6d0fbd9485f7b63c050f72a70cdb` (branch `rewrite-m3`)
  - M1 tools: `mcp:launch:253e62fa1e94a6e712e9209478b7278765012b4ba774461243686c6b3801502e` (branch `rewrite-m1`)
  - M2 building: `mcp:launch:82d0a77989bb063a9c409c1658b26366ac2c0ce1d5d008ecc2ac779f8a4e716f` (branch `rewrite-m2`)
  - E1 events: `mcp:launch:37977d989df2ec4596b36e8ea8bceda174d282f83e391fad4cd9f4fa699b42d9` (branch `rewrite-e1`)
  - S5 management: `mcp:launch:5f5a7a605180bab3f2090e3304df4d22067184ea5d630f4cd6f595c5e43a4e7b` (branch `rewrite-s5`)
  - S1 side screens one: `mcp:launch:be761e36e77d44c54666608fe042ff53514ab7153435b6d70b5793e8dd348ccd` (branch `rewrite-s1`)
  - M4 map extras: `mcp:launch:78ee06c6bfa96334d4a35aebd1d4a59ed8d79469c37cb6da842b3f4f474a9c2f` (branch `rewrite-m4`)
  - S2 side screens two: `mcp:launch:f772c1f35908113302b03853624eb479f63f6a9b536178453ec1909063846c71` (branch `rewrite-s2`)
  - S3 side screens three: `mcp:launch:4c13fcff01f37f5e9746ec0b182c177bf12cdb749a88c4436c0b0b358bbb8d8b` (branch `rewrite-s3`)
  - S4 front end: `mcp:launch:6c5d4636bd1303067d3d7d29f2e33175264a50e1d3944db97b52563d22162843` (branch `rewrite-s4`)
  - A1 audio: `mcp:launch:d09163d7ac1a7cdf2c8919a103c69e2a851ae038c3d5c6334684455eb3d55352` (branch `rewrite-a1`)
  - S6 research, skills, codex: `mcp:launch:7c654bf20e2b61fa25129842fba157e8defc8ed66549f2942e0168167f775c8b` (branch `rewrite-s6`)
  - S7 space and cosmetics: `mcp:launch:69f51fee3bfc8880d59f1040ec117c54dfc478f904cb6728f092a64f4a1035fe` (branch `rewrite-s7`)
  - X1 mod menu: `mcp:launch:1d7bda2fc4c3d134828f40ae98412c20a33980af1b13563a959074975b295894` (branch `rewrite-x1`)
- Game slot messages: F1 sends "F1 needs the game"; the orchestrator steers T1 "stand down", waits for "game free", sends F1 "game is yours"; F1 sends "F1 released the game"; the orchestrator sends T1 "resume".
- F1 may edit the build, dev server and structure sections of `CLAUDE.md`, and writes `docs/framework-guide.md` and `docs/rewrite-f1-report.md`. F2 may edit `rewrite-must-not-lose.md` and writes `docs/rewrite-inventory/`.

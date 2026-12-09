# Rewrite: the foundation's report

What F1 built, what was proven in the running game and what was not, and the longer lists: the ATS commit checklist per shared file, the speech pieces, the log sites reviewed, and the Windows test path. The per-layer notes in `docs/f1-notes/` are the layer guides the helpers wrote; their checklists are copied into the appendix here.

## What exists

- The build only compiles and stages (`./build.sh`, `build/<Configuration>/`). `scripts/deploy.sh`, `scripts/use-build.sh` and `scripts/run-game.sh` deploy and launch. `./test.sh` runs 481 offline tests, the strings key test among them.
- The host: the loader that checks a new build first and rolls back, the per-frame tick, Loadstar preloaded beside Prism, the dev server with `/wait`, `/log`, `/quit`, `/mute`, and the crash guard for the tester.
- The module's spine: the graph with submenus, LiveWatch, GraphErrors and four step sizes; the navigator with type-ahead and its scopes; the input manager with the router asking it which keys are live; the screen manager over the game's screen stack; the speech manager on Loadstar with the Prism fallback, the Mac stream and the VoiceOver route; the settings layer with the 1.8.2 import; the event dispatcher; the strings split in 14 area files.
- One folder and registration file per area, `OniAccess/Areas.cs`, the framework guide, the audit skill.
- Four screens on the spine: the main menu, the pause menu, the details screen, and the confirm dialog.

## Proven in the running game (Mac, U60-766861, speech muted)

Step 1:

- The module compiles against the publicized `Assembly-CSharp` and `Assembly-CSharp-firstpass` and reads private members at run time: `KMod.Manager.mod_load_in_progress=True current_version=1` at load, `KScreenManager.screenStack.Count=5` live.

The three proofs, with the lines from `/speech`:

- Main menu: "Vision Not Included version 1.8.2.0 loaded", "Main menu", "RESUME GAME, fixture-spacedout-dlc: Cycle 2". Down, Up, End, Home and a wrap: "NEW GAME", "LOAD GAME", "NEW GAME", "QUIT", "RESUME GAME, ...", "QUIT". Typing "op": "OPTIONS". Enter on Resume pressed the game's button and loaded the colony.
- Pause menu (the game's own Escape opened it): "PAUSED", "Resume", then "Save", "Save As", "Coordinates: V-SNDST-C-1308140842-0-V7-CKZRH4Y1", "Quit to Desktop", "Main Menu". Enter on Main Menu: "MESSAGE", "Should I quit to the main menu? All unsaved progress will be lost.", and its buttons "SAVE AND QUIT", "CANCEL", "QUIT WITHOUT SAVING". Enter on CANCEL pressed the game's button: "PAUSED", "Main Menu" (focus back on the line it left). Later the same path with QUIT WITHOUT SAVING returned to the main menu.
- Details screen with a dialog over it: selecting the Printing Pod: "Printing Pod", "Status, selected". Down, Down, Enter on Properties clicked the game's tab (the game's active panel became `AdditionalDetailsPanel`): "selected". Tab: "Close", Tab: "Properties, selected". Two confirm dialogs opened over it, the way the game opens them: "Probe first", "first", "Probe second", "second"; the mod's stack was second dialog, first dialog, details screen. Escape closed the second through the game's own cancel ("first" was read, without the dialog's name again); Enter on OK in the first ran the game's confirm; focus came back to "Properties, selected" without the screen's name. Selecting a duplicant restarted the screen in place: "Bubbles". Escape closed it through the game.

Input:

- On the map the game's hotkeys act (Space paused and unpaused; F1 switched the overlay). With the details screen up, F1 did nothing: the menu owns the keyboard. Escape is left to the game's screens and closes them.
- Ctrl+Shift+F12: "Vision Not Included off", every key then passes and no screen is read; again: "Vision Not Included on".
- Type-ahead: letters, "No match for zz", Escape "Search cleared", Backspace editing the search (after a fix: Backspace is now read from the key, since the typed text does not carry it under key injection and may not on every platform).
- Line review keys fire (Command+Down and Up on the Mac).

Reload:

- A module rebuilt and reloaded in the running game three times: generation, screens and speech carried on.
- A build that throws in `Load` (the `devserver.fail-load` marker): "[reload failed] the new module threw while loading ... Rolled back to OniAccess.Module_20261209223527", and the old generation went on navigating.
- A damaged module file: "[reload refused] the running module was left alone", `BadImageFormatException`.

Speech:

- Loadstar loads in the game on Apple Silicon and `DllImport("loadstar")` resolves after the install name fix: "speaking through: loadstar (Macaw)", Prism inside it v0.18.3, 48 to 51 ms to open.
- The second Prism context: with Loadstar's own context open, ONI's direct backend opened a second one, reported "VoiceOver (macOS) (screen reader)" and closed again; no crash, no hang, and Loadstar went on (`GET /prismprobe`). VoiceOver was not running, so no line went through it.
- The fallback: with the Loadstar library removed from the deployed mod, the first line is "Fallback speech: Prism", the log has the warning with the cause, and "speaking through: prism (Macaw)".
- The 1.8.2 import on the first run: "imported the speech settings and 0 custom scanner categories"; `settings.json` then held the voice as Loadstar's id with rate 90 and volume 60, and `oni-access-config.yml` was untouched.

The cost of declaring a screen on every render (`GET /measure`, 1,327 live codex entries):

- A flat list of 1,501 lines: 2.1 ms per render (median 2.0, worst 15 with a garbage collection inside), 2.3 MB allocated per render.
- The same entries as 56 closed groups by category: 0.2 ms and 96 KB per render, most of it the meter's own grouping.
- Every group open (1,383 lines): 2.0 ms, 2.3 MB.
- Composing one line's speech: 0.01 to 0.3 ms.
- Reading: the navigator renders on a key press and twice a second while idle, not every frame, so a 1,500-line flat list costs about 2 ms per key and about 4.6 MB of garbage a second while idle. That is affordable, and it is the reason long lists should be groups that are built only when open (`b.IsExpanded`). A screen that declared 1,500 lines every frame would not be affordable.

## Not tested, and why

- Audible speech and the physical keyboard: nothing an agent does proves them. Every session ran muted.
- VoiceOver speech: VoiceOver was not switched on (it would have spoken on the owner's Mac). Only the second context's opening was proven.
- The Mac system voice stream on the new manager: not opened in the session (the owner's setting is the screen reader, and Macaw was running).
- Windows: nothing. `windows/build.ps1`, `windows/deploy.ps1`, `windows/test.ps1`, `windows/oni-env.ps1` and `release.sh` were changed by reading only.
- The crash dialog probe (does the router still get keys while it is up): not run, because the dialog unchecks mods in the owner's `mods.json`. By the code, `KScreenManager.DisableInput` only stops that manager's own dispatch; the router sits above it in the input tree, and the mod's own keys are polled from Unity directly.
- `MinionSelectScreen`: not opened (it needs a world generation). By the code it is a scene object whose `OnSpawn` does not call the base, so it never activates and is not on the game's stack: its screen must be registered with `ScreenManager.Register` and answer `IsActive` itself.
- The load screen kept active behind the main menu: not reproduced. In this setup it is not on the stack at all until the player opens it, and it leaves the stack on Escape. The case needs saves that want migration. The front end thread must give its load screen a `Shown` that is false in that state; if it does not, the hidden modal would take the focus from the main menu.
- The supply closet: `LockerMenuScreen` is on the stack, active and modal when opened from the main menu. The outfit screens inside it were not opened.
- The long-frame key repeat fix and the Mac key names: not exercised.

## Decisions taken where the end state was silent

- Escape over a game screen is left to the game (`Screen.BackGoesToGame`): the game's screens close themselves, with their own side effects. The mod handles Escape only for its own menus, a live search and an open group.
- A modal game screen with no mod screen is not read, and the mod screens under it stand aside so the game keeps its keys there; a warning names the class once. A screen that stood aside keeps its focus.
- A game screen counts from its second active frame (the game is still filling a view in on the frame it opens).
- Input categories are objects, not an enum, so an area defines its own without touching a shared file. `LiveWith` declares which may not share keys.
- Labels kept for later are functions, because the game replaces the object in a `LocString` field when a translation loads. The settings classes take the `LocString` and resolve it by key.
- Events that answer a key the player pressed are raised with `EventDispatcher.RaiseAsAnswer` and interrupt; they skip the batch and keep their switch and their history line.
- The dev mute is "the dev server is enabled and the driver is quiet", so a Debug build without the dev server is never mute.
- In the tester's game the crash reporter's log handler is switched off by a Harmony prefix (`CrashGuard`), because `ignorekcrashreporter.txt` only stops the report being sent: the dialog still opens. Debug builds with the marker file only.
- The test suite is one program with a small xUnit-compatible runner that finds `[Fact]` methods, so WOTR's and ATS's tests carry over and no shared list of tests exists.
- Type-ahead keeps ONI's ranking and gains ATS's two-second timeout and unmatched-letter rule. The timeout is new for players.

## Open questions

- The type-ahead timeout (two seconds) is new for ONI players. Keep or drop?
- Escape inside an opened group leaves the group; today it closes the screen.
- An empty group says "empty"; today it is silent.
- The four step sizes share one help line per direction, so the four existing "Adjust value by ..." help strings have no user in the generated key list.
- A screen's name is always queued. A screen the player opened with a key could interrupt, but the navigator cannot tell which is which; the notes in `docs/f1-notes/navigator.md` ("Speech kinds") describe a way.
- The second Prism context for VoiceOver opens and closes cleanly, but only the owner can hear whether VoiceOver speech through it is right (list below).
- `AllocMeter`, ATS's per-stage allocation meter from commit 4095258b, is not ported. `/measure` covers the render cost; the meter is worth porting when a stutter needs finding.
- The Loadstone manifest and `minimumSupportedBuild` are untouched (the documents thread). `release.sh` now packages the staged build, Loadstar included, and was not run.
- `sync-translations.py`'s check for unused keys is not written (not in F1's steps).
- Legacy files F1 carried: `ModuleMain.cs`, `ModToggle.cs`, `Verbosity.cs`, `TranslationLoader.cs`, the strings, `Input/ModInputRouter.cs`, `Input/InputUtil.cs`, the four `Dev/` files, `Patches/LocalizationPatches.cs`, `Util/StringUtil.cs`, `Util/GameEventSubscription.cs`, `Util/LoadGate.cs`, the scanner's `CustomScannerCategory.cs`, `Handlers/TypeAheadSearch.cs`, and all of `Speech/`. Left in `legacy/` for their owners: `ConfigManager.cs`, `ModConfig.cs`, `Config/ConfigItem.cs`, `Updates/`, `Input/KeyPoller.cs` (dropped with the handler stack), `Input/TextEditHelper.cs`, `Input/MousePointerSync.cs`, and the `InputInit` half of `Patches/GameLifecyclePatches.cs`, which `OniAccess/Input/InputPatches.cs` replaces.

## What only the owner can check

- That anything is heard at all through Macaw with Loadstar, and that an arrow key held in a menu cuts each line with the next.
- The system voice through the stream with a frame's lines joined into one utterance, against 1.8.2.
- VoiceOver, with Macaw quit and VoiceOver on: the eight points in `docs/f1-notes/speech.md`, "For the owner, by ear". In short: VoiceOver's own voice, each item cutting the last, nothing said twice by two voices, and no freeze when VoiceOver is switched on or off.
- The physical keys: the arrows, Tab, Enter, Escape, letters, Ctrl+Shift+F12, and on the Mac Option with the arrows and Command with Up and Down.

## Which of ONI's own speech pieces Loadstar replaces

- The gapless Mac system voice: kept. Loadstar speaks each line as its own AVSpeech utterance, with the gap the stream was written to remove, and without the loudness step. It is a route inside the new manager for when the voice in use is a system voice.
- Macaw: Loadstar replaces it, and also finds a reader started after the game.
- VoiceOver: Loadstar leaves it out on purpose. Kept through ONI's direct Prism backend, opened as a second Prism context only while the player's choice is the screen reader, no reader shows in Loadstar and VoiceOver runs. `SpeechRouting.MacReadersThroughLoadstar` switches to the other arrangement in one place.
- Voice lookup by identifier: Loadstar replaces it. Its voice id is a hash of the same identifier; the import converts the saved one.
- The Tolk override: kept, as a forced backend on Windows.
- The unset rate: kept (`MacSpokenContent`), since Loadstar always sends a rate.
- The direct Prism backend: kept as the fallback, announced once by "Fallback speech: Prism".
- Dropped: `SpeechEngine`, `SpeechPipeline`, `SpeechTicker`, and the 0.05 second duplicate rule (one utterance per frame makes it unnecessary).

## The Windows test path

`windows/test.ps1` runs the tests on .NET 8 and the dev server's evaluator tests (classes marked `[EvaluatorTests]`) on .NET Framework, as before. Two things keep private access out of its way: the tests stay away from private game members (they test pure logic and the module's own types), and the publicizer adds `IgnoresAccessChecksTo` attributes to the module, which .NET 8 honours where Mono relies on the unsafe-code flag. Untested.

## Log sites reviewed

The rule: an error where the player loses speech or a feature or falls back to something worse; a warning where play is not touched. Each layer's list is in the appendix. F1's own files:

- `ModuleLoader`: the first load refused or failed is an error. A reload refused or rolled back is a warning (the old generation still runs; reloads are a tester's act). A rollback that also fails is an error. A throw in the module's frame is an error, logged once per distinct fault. A throw in `Dispose` is an error (a hook left behind doubles speech).
- `ModuleMain`: a throwing tick stage or dispose step is an error, once per distinct fault. Another game build than the one compiled against is a warning.
- `Mod.PreloadNativeSpeech`: Prism or Loadstar failing to preload is a warning there; the speech manager raises the error when no backend is left.
- `ScreenManager`: a throwing `IsActive`, `Layer`, screen factory or hook is an error, once per distinct fault; the other screens go on. An uncovered modal game screen is a warning, once per class.
- `InputManager`, `ModInputRouter`: no catches. A throwing key handler leaves the input stage and is the stage's error.
- `OsKeyboard`: the system's key repeat unavailable is a warning (the defaults stand).
- `TranslationLoader`: a translation that fails to load is a warning (English is spoken, every feature works).
- `DevServer`, `DevHttpServer`, `CSharpEvaluator`, `CrashGuard`: dev only; warnings, or text returned to the caller.
- `EventDispatcher`: an event that throws is an error; the others of the frame are still spoken.
- Settings: an unreadable settings file is a warning plus a spoken line, and the file is set aside. A saved value of the wrong type is an error.
- Speech: no backend at all, and a lost line (including one Loadstar's worker cancelled), are errors. The switch to the Prism fallback is a warning plus the spoken line.

## The ATS commit checklist: F1's own files

The owner's rule: WOTR's copy is the base, ATS's pieces and fixes are applied by hand. The helpers' final marks for the graph, type-ahead, events, settings, speech and the navigator group are in the appendix. For the files F1 ported itself:

Host, `Modularity/ModuleLoader.cs` and `IModModule.cs`:

- 16b3e461, the reload that checks the new build first, with rollback: applied.
- 9e2552aa, "stale" stays after a rollback: applied.
- 1dc0b694, `CompileAll` in Debug builds, the dead generation cleared after a failed rollback, the tick guard logging a fault once: applied. The error and warning levels are ONI's own (above).
- The refusal of an unchanged assembly name, and "Dispose must be safe after a Load that threw partway": applied.

Host, `Mod.cs`:

- c384df2e, the frame cap from a marker file: not needed; the tester did not ask for it.
- 1dc0b694, dev statics behind `#if DEBUG`: applied in ONI's form (the automatic driver mute).
- 4552015d, the master switch removed: specific to ATS; ONI has its mod toggle.
- WOTR's ticker order (-10000): kept.

Host, `Dev/DevServer.cs`, `DevHttpServer.cs`, `CSharpEvaluator.cs`, `LineRing.cs`:

- 16b3e461, the routes `wait`, `log`, `quit`, `mute`, `/speech?wait=`, `/eval?settle=`, `/health` off the main thread: applied. The log ring is fed by Unity's log callback, since ONI has no BepInEx listener.
- 1dc0b694, a timed-out job is abandoned and never runs late; the `Origin` refusal: applied. The `Host` header check: not needed (the legacy test sends a bare `Host`, and `Origin` is what browsers always send).
- 7224d746, the eval watchdog, the compiled-eval cache, the fixed ring: applied. Output capture through Mono.CSharp's own writer: applied, and `Console.Out` is still captured for the length of one eval, which is safe without BepInEx and keeps the tester's `Console.WriteLine` probes working.
- 1e8f908a, `/wait` through the lambda path: applied.
- New in ONI: `CrashGuard`, `/log?level=error`, the error count in `/health`.

Module dev routes:

- 80a154dc, `graph`, `state`, `type`: applied. `input` is ONI's physical injection (Harmony on Unity's key queries), not ATS's `Inject`, so the same path serves real keys and proves what reaches the game.
- ATS's `GuiInspector` (the live UI dump): applied, with the game's screen stack as its default view. `Probe`: applied as the step 1 proof, then removed. `AllocMeter` (4095258b): not ported, see open questions.
- New in ONI: `keys`, `speechinfo`, `prismprobe`, `measure`, `loadsave` carried from the old dev server.

`Screens/ScreenManager.cs` and `Screen.cs` (ONI's are new files shaped after these):

- 9e2552aa `Suspended`: applied. 1dc0b694 guards and the committed stack on a throwing hook: applied. 898ac59e `ReturningFromChild`, `OpenedFrom`, log once: applied. 4ab8ced7 `Regained`: applied. b8ae11e9 `Restart` for a view that turns to a new subject: applied, with `GameScreen<T>.Subject`. 20d9678c no closure per screen per frame: applied.
- db9b7e53 `Floor`: applied in ONI's form (an uncovered modal game screen). The two control ticks: left to the controls thread.
- b7229fac and a943f653, the held frame: not needed; ONI delays each game screen by one frame instead.
- d469dca1 window sounds, 7f4200a6 jump keys, 6c57c54b typed-text screens: specific to ATS.
- 922ea2ac Tab wraps everywhere: applied.
- 4095258b: applied. The poll keeps its lists, sorts by insertion, and uses index loops; `FocusedFirst` fills a list the caller keeps.

`Input/*`:

- WOTR's `InputManager`, `InputAction`, `InputBinding`, `KeyboardBinding`, `OsKeyboard` are the base, with WOTR's Mac support kept and its Mac rule replaced by ONI's.
- 8785db85 the long-frame repeat fix, 26010b06 `KeyOf`, the type-ahead rule of 1dc0b694 and 500e3eec, `IsLive` and `StandDownReason`: applied (by the navigator helper, in F1's files).
- 91446d35 `KeyClashes` and its tests: applied, with categories as objects, plus a test over the registered defaults.
- 4095258b in `RebuildLive`: applied.
- `Fixed` keys (ad7d5293): not taken; every mod key can be rebound. `CharBinding`, `KeyTaps`, `MapAnywhere`, jump keys, the Input System's key names: specific to ATS.
- New in ONI: the router's question (`InputManager.Claims`), `YieldsToGame`, categories as objects, `InputCategory.Always` for the mod toggle.

## Appendix: the helpers' checklists and log sites

Copied from `docs/f1-notes/`, where each layer's full notes are.

### Graph layer: ATS commits per file

Every ATS commit that touched the file after the copy (`git log --follow`), oldest first.

`ControlId.cs`
- 1dc0b694 (review findings: `WithOrdinal` and the ordinal key): applied.
- ce600e30 (rules audit: comments): applied.

`GraphAnnouncer.cs`
- 1dc0b694 (`PartText`, a throwing part or control type is contained): applied.
- 06cf8cc6 (`LeafText(node, withoutKind)`): applied.
- 20d9678c (ordinal `StartsWith`): applied.
- ce600e30 (comments, and the `SpeaksOwnPosition` check removed): comments applied. The removal is specific to ATS, where nothing set the flag. WOTR's flag is kept.
- f6596c33 (hint parts, spoken last on entering a level): applied.
- be5b5924 (a tooltip that repeats the line is dropped): applied.
- f8cb3120 (a hint the control has just said is not repeated): applied, and it now uses the same comparison as the tooltip rule.
- 1ec30d57 (compare as spoken, without markup): applied through the `SpokenForm` delegate. ATS called its own `TextUtil`, which this layer may not reference.
- bc63df50 (Tab onto a line in an open group reads the line alone): applied.
- 1033e7bb (submenu wording, `SubmenuText`): applied.
- 782f60b6 (a position part always sorts last): applied.
- 013368f7 (`GraphErrors.Report(what, exception)`): applied.

`GraphBuilder.cs`
- 80a154dc (a context's label and role are typed parts, so the role setting governs them): applied.
- 1dc0b694 (duplicate ids are numbered, a group expands by its numbered id, comments): applied.
- 20d9678c (an empty row declares nothing, `Salvage`): applied. The doc comment of `Build` had ended up on `Salvage` in ATS: put back.
- ce600e30 (comments, `AddLabel` removed): comments applied. The removal is specific to ATS. Kept.
- 0b5956c8 (a heading is the region of the nodes under it, for Ctrl+Up and Ctrl+Down): applied.
- ef82c259 (`ForSearch`): applied.
- 8c5a50b5 (`Open(id)`): applied.
- f6596c33 (`PushContext(hint:)`): applied.
- 1033e7bb (`OpenAll`): applied.
- e46e8493 (`UnnamedListRole`, an unnamed stop of several lines says "list"): applied.

`GraphTypes.cs`
- 80a154dc (`DefaultEnabled` added, `OnTooltip` renamed `OnDetails`, `OnDrag` and `OnDelete` removed, `OnAdjust` comment): `DefaultEnabled` not needed, since d19c8a4a removed it again. The rename is not applied: WOTR's name wins. The two removals are specific to ATS. The comment is superseded by 6ee499b2.
- 1dc0b694 (a comment): applied.
- 6ee499b2 (Left and Right adjust, with priority over navigation): applied, extended to four sizes.
- 635f1e45 (`SecondaryRepeats`): applied. It is data on the secondary slot, inert while no key is bound.
- d062d93b (`SecondaryText`): applied, same.
- 687fbb81 (`GraphState.LastStopKey`): applied.
- ce600e30 (comments, `LandHere`, `HoverSound` and `SpeaksOwnPosition` removed): comments applied. The removals are specific to ATS. Kept.
- d19c8a4a (removes `DefaultEnabled`): not needed, it was never added here.
- ef82c259 (`SearchInside`): applied.
- f6596c33 (the hint kind): applied.
- e64e1d69 (`Look`, for the F2 key): specific to ATS.
- 6dc11bec (`GraphState.Forget`): applied.
- d39da64c (a comment naming a key): not needed, no key is named here.
- 782f60b6 (`NodeVtable.Cell`, for GraphSheet): applied.

`KeyGraph.cs`
- 80a154dc (`Tooltip()` renamed `Details()`, `Delete()` and `Drag()` removed, `ArrowsAdjust` added): the rename is not applied, the removals are specific to ATS, and `ArrowsAdjust` is applied in its later form.
- 1dc0b694 (a comment): applied.
- 6ee499b2 (`ArrowsAdjust` is true wherever a node adjusts): applied.
- 3b9b7fe8 (nodes sharing one reference keep their own focus): applied.
- 635f1e45 (`ToggleExpanded`, Enter on a group): applied.
- 9e48228b (a group may open onto a labelled block): applied.
- 687fbb81 (a vanished line lands on the next line of its own stop): applied.
- 928bd3da (when a stop's last line goes, focus lands on what the stop shows instead): applied.
- 20d9678c (a first seat keeps what its stop remembers): applied.
- ce600e30 (comments, the `LandHere` branch removed): comments applied. The removal is specific to ATS. Kept, and its empty catch now reports.
- 1033e7bb (the class becomes partial): applied.
- e3948285 (`Wrap`, `MoveResult.Wrapped`, regions go round): applied. The old code here also goes round, with a click.
- fb2dc993 (`Wraps`, the player's setting): applied.

`KeyGraph.Submenus.cs` (ATS only)
- 1033e7bb, e3948285, fb2dc993: all applied. My changes: `Reveal` can record the groups it opens, and `LevelOf` is public.

`LiveWatch.cs` (ATS only)
- f992366f, d0a53ca8, a943f653: all applied. My change: the two empty catches read through `GraphAnnouncer.PartText`.

`GraphErrors.cs` (ATS only)
- 1dc0b694, 013368f7: applied, with the changes listed under "No silent failures".

Tests
- ATS's `GraphFailureTests` held one test of `TypeAheadSearch` (`NoMatchKeepsTheSearchUntilItIsCleared`). It belongs to the type-ahead's owner and is not in this folder.
- The test shim was enough. Where a test compares an array with a list, the call names the type: `Assert.Equal<IEnumerable<string>>(...)`.
- `test.sh` is not marked executable in git. I ran it as `bash ./test.sh`.

### Graph layer: log sites

The layer cannot log, so every contained fault goes through `GraphErrors` to the module's hook. All of them are errors by the rule in `CLAUDE.md`, and there is no warning site in this layer. The hook should be `Log.Error`.

- `GraphAnnouncer.PartText`: an announcement part's text closure throws. Error: the player loses part of what a control says. From ATS, which reported it and carried on.
- `GraphAnnouncer.EffectiveAnnouncements`: a control type's common parts throw. Error: every control of that type loses its role word. From ATS, same.
- `GraphBuilder.Unique`: two controls declared with one id. The second is numbered so the screen still reads. Error: focus falls back to declaration order for those two, so it can land on the wrong one when the list changes. From ATS, same. WOTR threw here.
- `KeyGraph.SelectedNodeInStop`, the `LandHere` hint throws. Error: Tab lands somewhere other than declared. WOTR had an empty catch here.
- `KeyGraph.SelectedNodeInStop`, a selected part throws. Error, through `PartText`. WOTR had an empty catch here.
- `LiveWatch.Poll` and `LiveWatch.Whole`, a live part throws. Error, through `PartText`: a change under the focus would go unspoken. ATS had two empty catches here.
- `GraphErrors.Report`, the hook itself throws. ATS swallowed it. There is no catch now: it propagates.
- `GraphErrors.Brief`, reading `Exception.TargetSite`. ATS swallowed a throw. There is no catch now.
- `GraphErrors`, more than 256 distinct faults. ATS dropped every further one. Now the memory of what was reported starts over, so nothing is dropped.
- `GraphErrors`, no hook installed. ATS dropped the report. Now it throws `InvalidOperationException`, with the original exception inside.

Both kinds of report are passed on once per distinct fault (the same message, or the same place with the same exception type, message and throwing method). A duplicate id is declared again on every render, so without this the hook would be called every frame.

`GraphBuilder.Salvage()` is ported and has no catch of its own. It finishes a build whose declaration threw partway. Whether a throwing `Screen.Build` is salvaged at all is the navigator's decision, and by the rule it is an error either way.

Not a failure but worth knowing: `GraphBuilder.Connect` drops an edge whose target was not declared, by design, so a screen can wire to a node it only sometimes declares.

### Type-ahead: ATS commits

- 931242e1 and 80a154dc: the copy from WOTR and its compile fixes. Not needed; this file starts from the ONI original.
- 1dc0b694, "Fix every review finding": a search that cannot match ends and keeps no state. Applied where it still holds after ce600e30: a search over no items, or for a text that is only spaces, clears itself and reports no match. The rest of this commit was replaced by ce600e30 in ATS itself.
- d627fe28, Backspace edits a live search: applied. `RemoveChar` is replaced by `Backspace()`, which forgets the results so the shorter text is searched afresh. The two-second staleness of that commit lived in ATS's navigator; here it is `SearchEditWindow`, `SearchKeyNow` and `SearchFresh` on the class.
- ce600e30, unmatched letters kept aside and dead code removed: applied. `_unmatched`, `Typed`, `HasUnmatched`, the changed `HasBuffer`, `IsSearchActive`, `AddChar` and `Backspace` are as in ATS. Of the lists that commit removed as dead, `_tierNames`, `_resultNames` and `_workNames` are removed here too. `_tierPositions` and `_tierSortLengths` stay, because the length sort that ATS does not have uses them.

### Type-ahead: WOTR commits

- e059bd1: the port from ONI with speech replaced by `OnNoMatch` and the announce callback, and `HandleKey`, `HandleChar` and `ISearchable` left out. Applied: this file has no speech call and no key handling.
- 3d5ab7a: the push-based navigator retired. Nothing in it for this file beyond comments.
- b0d3ceb, list order inside a tier in place of shortest name first: not taken. The brief keeps ONI's ranking.
- 79e2034, a repeated letter steps through every match: not taken. The brief keeps ONI's rule, that it steps through the names starting with the letter. One case of WOTR's rule is used, see the next section.

### Type-ahead: errors and warnings

The file has no catch block and logs nothing, and none of the code taken from WOTR or ATS logs. There was no site to decide.

One site belongs to the navigator: ATS wraps a node's search text function in a try and reports through `GraphErrors`. Whoever builds the candidates decides that one.

### Events: ATS commit checklist

`src/Events/Core/EventPipeline.cs`:

- ee8be40f, the pipeline: applied.
- d19742e6, the repeat rule is per place: applied.
- 0cdd1e01, `DropPending`: applied. Its caller, the hush, is `EventDispatcher.Hush`.
- c8b673fd, `Raise` answers whether the line was taken: specific to ATS. It serves the autopause notice that ATS wraps around a waiting line. Here `Raise` returns nothing.

`src/Events/Core/EventTypes.cs`:

- ee8be40f, the types: applied, with the changes listed above.
- c8b673fd, `EventLine.Text` can be set while the line waits: specific to ATS, same reason. Here `Text` is read-only.

`src/Events/EventHistory.cs` (before f64d46f9 it was `EventHistoryBuffer.cs`):

- ee8be40f, the history buffer: applied in its final form.
- d19742e6, the cursor after a buffer switch: not needed. There are no buffers to switch between any more.
- 1fafec95, the jump goes to the newest event with a place: applied (`JumpPlace`).
- f1e97901, the history starts at the newest line: applied.
- f64d46f9, the line stepped to is kept until a new event: applied. This is the form ported.

`src/Events/EventSettings.cs`:

- ee8be40f, the layout, the group order, an event refused twice: applied, as `EventRegistry.Register` over `IEventSettings`.
- 66b1ad46, `AddOption` for a further setting of an event: applied in part. `EventRegistry.Path(def)` gives the event's category path. `AddOption` itself takes a `Setting`, which this checkout does not have. See "What F1 must wire". The `Counted` helper of the same commit was removed again by f160c81d and is not needed.
- f160c81d, removes `Counted`: not needed.

`src/Events/GameEvents.cs` (ATS's dispatcher; the base here is WOTR's):

- ee8be40f: applied in part. Applied: the pipeline and the history made in `Start`, queued speech, the registration of an event adding its switch. Specific to ATS: sessions that follow the game's services object, `EventScope` with `On`, `Every` and `Defer`, the two seconds of silence after a visit starts. ONI's events come from Harmony patches, which the events thread registers and undoes.
- d19742e6, `Quiet` while the game builds a town under its loading screen: applied as the load gate. Logging one failure once (`Forget`): not needed, because an error here ends the session.
- 0cdd1e01, `Hush`: applied.
- c8b673fd, `Say` answers the waiting line: specific to ATS.
- a1cf05d2, `evenAtStart` removed: specific to ATS.
- 4552015d, the `Main.Enabled` check removed from `Raise`: applied, in that there is no such check. See "Undecided".
- 29164ba3, the count text is a plural entry: not needed. The text is the existing `STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT`, "{0} x{1}".
- 5c7a61c0, a reload of the mod does not say standing alerts again: specific to ATS's sessions. The concern is real for ONI and belongs to the events thread: after a module reload the notification event must not announce the notifications already standing.
- f64d46f9, the history's type: applied.

`src/Events/EventsRegistration.cs`:

- ee8be40f, the entry points: applied as the shape of the file, plus `RegisterScreens` from the brief.
- fb3435ec, 1fafec95, f1e97901, 23721819, b2bb302e, 47a904c1, ad7d5293, f64d46f9: all about the history's keys (step back and on, jump to the place). Not in the core. The events thread registers them on the input layer.
- a1cf05d2, `GameFeeds.Reset`: specific to ATS.

Tests, `tests/EventPipelineTests.cs` and `tests/EventHistoryTests.cs`: every test is carried except one. "A waiting line can still be reworded" is specific to ATS (c8b673fd). The three tests about the switch and empty lines moved to the dispatcher's tests, where that rule now lives. Of the four settings tests, the path, the order and the refusal are carried against a fake `IEventSettings`; the `AddOption` test goes with F1's glue.

### Events: log sites

One catch in the whole core.

- `EventDispatcher.Dispatch`: an event's `Visible`, `GetMessage`, `Detail` or `Place` throws, or the event was never registered. `Log.Error`. The player loses that announcement. WOTR logs an error here and carries on, which under this mod's rule is the same call. The other events of the frame are still taken up.

Not caught, on purpose:

- `EventDispatcher.Start` throws when `Speak`, `Now` or `Loading` is not set. A wiring mistake should stop the module's load.
- `EventDispatcher.Raise(null)` throws at the caller, so the stack names who raised it.
- `EventRegistry.Register` throws on an event registered twice (ATS does the same).
- `EventRegistry.Enabled` throws on an event that was never registered. ATS treats that as "on".
- A `Speak` or settings delegate that throws is not caught. It leaves `Tick`.

### Settings: ATS commits per file

The copy from WOTR is ATS 16b3e461 and 80a154dc. For each file, every later ATS commit that touched it (and what 80a154dc itself changed in it).

`ActionSetting.cs`
- 1dc0b694 (review findings): `IsDefault`. Applied.
- 8e88ef6d (mod menu): `Value`, the text a button says after its label. Applied.

`BoolSetting.cs`
- 1dc0b694: `IsDefault`. Applied.

`CategorySetting.cs`
- 1dc0b694: `IsDefault`, and the doc comment of `Remove` put on the right method. Applied.

`ChoiceSetting.cs`
- 80a154dc: a choice's label looked up in whichever string table holds its key. Specific to ATS (its string tables). Here the label is a `LocString`.
- 1dc0b694: `IsDefault`. Applied.

`IntSetting.cs`
- 1dc0b694: `IsDefault`. Applied.
- 8e88ef6d: its own `Clamp` in place of Unity's `Mathf`, so the file needs no Unity. Applied.

`INullableSetting.cs`
- No commit after the copy.

`ModSettings.cs`
- 80a154dc: `Reset()` for module unload. Applied. The comment about BepInEx's folder is specific to ATS.
- 1dc0b694: only values that differ from the default are saved, and an inheriting override saves as JSON null. Applied.
- 1dc0b694: a file that is not valid JSON is copied to `settings.bad.json`, `Load` says so, and `Initialize` does not overwrite it. Applied, with the outcome as an enum.
- 1dc0b694: `LoadOne`, so one value that throws does not cost the values after it. Applied.
- 1dc0b694: `SetAside` for both copies, with a failed copy logged. Applied, and a failed copy also stops saving for the session.
- 1dc0b694: `WriteAtomic`. Applied. The fallback to a plain overwrite now logs a warning; it was silent.
- 26010b06 (one speech configuration): `ReapplyUnknown` removed, because ATS no longer built any part of the tree after the load. Specific to ATS. WOTR's method is kept, with `LoadOne` in it.

`ModSettingsRegistry.cs`
- No commit after the copy.

`NullableBoolSetting.cs`
- 1dc0b694: `IsDefault` (equal to its own default, which may be explicit), and the comments. Applied.

`NullableChoiceSetting.cs`
- 1dc0b694: `IsDefault`, comments. Applied.
- 26010b06: the file deleted, because nothing in ATS used it any more. Specific to ATS. Kept, as the task asks for the nullable kinds.

`NullableIntSetting.cs`
- 1dc0b694: `IsDefault`. Applied.
- 8e88ef6d: `IntSetting.Clamp` in place of `Mathf`. Applied.
- 26010b06: the file deleted. Specific to ATS. Kept.

`Setting.cs`
- 80a154dc: labels looked up across ATS's string tables (`ResolveLabel`). Specific to ATS. `Setting.Resolve(LocString)` stands in its place.
- 1dc0b694: the abstract `IsDefault`. Applied.
- 8e88ef6d: `VisibleWhen` and `Visible`; `SortPriority` documented as "equal ones keep the order they were added in". Applied.
- d0da0d75: a label given without a localization key may itself be a string key. Not needed: a label is a `LocString`, there are no keys to mistake.
- 1033e7bb (submenus setting): `DescriptionKey`. Applied as `Description`, a `LocString`, with `DescriptionText`.

`StringSetting.cs`
- 1dc0b694: `IsDefault`, and WOTR's game examples dropped from the comment. Applied.

`BindingSetting.cs`
- Not ported here. Its ATS commits are 80a154dc, 1dc0b694, 8e88ef6d and 4552015d.

### Settings: log sites

Each place that catches or refuses something, and whether it is an error (the session ends) or a warning.

Copied from WOTR and ATS, where they log an error and carry on:

- `ModSettings.Initialize`, the folder cannot be created. Error. Nothing can be saved, so every change the player makes is lost.
- `ModSettings.Load`, the file cannot be read or is not valid JSON. Warning (ATS: error). The file is kept and copied to `settings.bad.json`, the session goes on with defaults, and the caller gets `LoadOutcome.Unreadable` so the player is told by speech. An error would end the session before that line could be spoken.
- `ModSettings.Load`, the file is of another schema version. Warning (ATS: a plain log line). Same reasoning: the copy is `settings.old.json` and the caller gets `LoadOutcome.OtherVersion`.
- `ModSettings.SetAside`, the copy cannot be made. Error. The player's file has no second copy, and saving is switched off for the session to keep it.
- `ModSettings.LoadOne`, a saved value throws in `LoadValue`. Error. The player's choice for that setting is gone and the default is used; the next save drops it from the file.
- `ModSettings.Save`, the file cannot be written. Error. The change is lost at the next start.

New here:

- Every `LoadValue`, a value of the wrong JSON type: throws, and `LoadOne` logs the error above. The mod never writes such a value, so the file was damaged or a setting changed its kind under a key that should have been renamed.
- `ChoiceSetting.LoadValue` and `NullableChoiceSetting.LoadValue`, a saved id that is not among the options now. Warning. An option going away is an expected state (a voice removed, a list from another build), and ending the session for it would punish the player for it at every launch.
- `ModSettings.WriteAtomic`, the file cannot be replaced in place. Warning. It is then overwritten directly and the save still happens.
- `LegacyImport.Read`, the old file cannot be read or parsed. Error. The player's speech output, voice and custom scanner categories do not come along. It happens once: `Initialize` still writes `settings.json`, so the next start does not try again. The file is read by the YAML library 1.8.2 read it with (the one inside the game), with the same rules for unknown keys, enum names and numbers, so a file 1.8.2 could use is read here.

Nothing in the layer catches without logging.

### Speech: ATS commits, as applied

`src/Speech/*.cs`:

- 6af5804d (speech layer with a plain-Prism fallback): the backend choice, the single chokepoint, `Describe`: applied. ATS's `PrismBackend.cs` and `PrismNative.cs`: not needed, ONI's own `PrismBackend` is the fallback. The environment variable and marker file that force a backend: not needed, the Tolk override is the only forced backend ONI has. Dropping the events queue and positional speech: applied.
- 1dc0b694 (review findings): the mute exists only in Debug builds, and the moment it goes on queued speech is cut (`MuteWatch`): applied.
- 8e88ef6d (mod menu, speech fallbacks): one shape for every backend that is not Loadstar: applied as `ISpeechBackend` (name, a reason on failure, a line's error returned). Voice settings shown only while they apply: applied. `LastRoute` for the dev tooling: not needed, `Describe()` computes the route live. The SAPI-over-COM and clipboard backends and `ComDispatch.cs`: specific to ATS. The settings rows and the voice list screen: for the settings thread.
- 606e2a2c (review fixes): a reset under a fallback chooses again from the top: not needed, there is no reset key and the route is chosen again at every utterance. The SAPI parts: specific to ATS.
- d0da0d75 (the reset restores the volume): not needed, no reset key.
- 4552015d (unused members removed): `ResetToAutomatic` rename: not needed. `Shutdown` clears `Default`: applied.
- 26010b06 (one speech configuration): applied.
- 7e87d0b0, 23b25630, a62da0a6, fba56bd9, 5d9d6cac (rewrites of ATS's spoken text): specific to ATS.
- 9d02ab1b (one frame is one utterance): applied (`SpeechBatch`, `Flush`, `Silence` clearing the frame, `Shutdown` flushing first).

`src/Tts.cs`:

- 6af5804d and ce600e30: already in F1's `Tts.cs`.

`src/Audio/Loadstar/*.cs`:

- 6af5804d (`Speech.cs` trimmed, `Status.cs`): applied, as the two files in `OniAccess/Speech/Loadstar/`.
- 241bcf00 (`Audio.cs`, `Geometry.cs`): specific to ATS.

WOTR pieces not taken: `SpeechConfigRegistry.cs`, `SpeechVoicePicker.cs`, the events queue, `SpeakEventAt`, the spoken "voice changed" line, the reset key.

### Speech: errors and warnings

By the rule in the brief: no way to speak, and a lost line, are errors; the switch to the Prism fallback is a warning.

Errors (`Log.Error`):

- `SpeechManager.Initialize`: nothing can speak.
- `SpeechManager.Send`: a line was lost. The backend refused it, threw, or no route was left. The text is in the message.
- `SpeechManager.LostToLoadstar`: Loadstar accepted a line and its worker cancelled it. Found by asking each handed-over line's state once per frame (one call per waiting line, no blocking). An interrupt or a silence forgets the lines first, so a line the mod cut itself is never reported.
- `SpeechManager.UpdatePrism`: the player's screen reader is running and cannot be reached through Prism; or, after start-up, the direct backend was wanted as the fallback and could not be opened.
- `SpeechManager.MacVoiceFailed`: the Mac stream cannot be set up or stopped rendering. The player loses the gapless voice. (1.8.2: error.)
- `SpeechManager.ApplyVoice` and `LoadstarSystemVoice`: the configured voice is not installed, the default stands in. (1.8.2: error.)
- `SpeechManager.StopRoute`: silencing threw. (ATS: error.)
- `PrismBackend.BuildRegistryWithPlugin`: Macaw's plugin is present and will not load, and the two registry failures beside it. Unchanged from 1.8.2.
- `MacSpeechStream`: unchanged from 1.8.2 (a stalled render, unusable rendered audio, no renderer).
- `MacSystemVoiceBackend.Stop`: stop threw. Unchanged.

Warnings (`Log.Warn`):

- `SpeechManager.SelectBackend`: Loadstar is not in use, with the reason; the direct Prism backend speaks, and says so once ("Fallback speech: Prism").
- `SpeechManager.SystemRate`: the Windows speech rate could not be read. The slider starts at 50; nothing is lost.
- `SpeechManager.Shutdown` and `CloseBackends`: a failure while closing.
- `PrismBackend`: a requested backend (SAPI) is unavailable and the best one stands in; a failed stop; failed voice list reads. Unchanged from 1.8.2.
- `TolkBackend`: a failed stop or unload. Unchanged.

Changed from the copied code:

- `PrismBackend.Say` and `TolkBackend.Say` no longer log a warning for a failed line. They return the reason and `SpeechManager.Send` logs the lost line as an error.
- `PrismBackend.Initialize`, `TolkBackend.Initialize`, `MacSystemVoiceBackend.Initialize` no longer log their own failure. They return the reason; the manager decides whether it is the fallback (a warning), a missing reader (an error) or nothing at all (an error).
- WOTR's `EnsureContext` logged an error and left the mod mute. Here that case is the warning plus the fallback, and an error only when the fallback fails too.
- ATS's "loadstar refused a line" and "(fallback) refused a line" were warnings; they are errors here.

### Navigator group: final marks and log sites

Added after the port (the second task). These replace the suggested marks above for the files listed here: the navigator group, `CoreInput`, `TypedText`, and the items applied to F1's `InputManager`, `InputAction`, `KeyboardBinding`, `Screen` and `ScreenManager`. The sections on `ModuleMain`, the host, the dev server, `FocusMode`, `Message`, `TextUtil` and `TextEntry` keep their suggested marks; those files are not in this port. `Message` and `TextUtil` are not ported at all (mod text is a `LocString` read at the call site, rich text is stripped by the speech layer), and `TextEntry` is the controls thread's.

Marks: applied, not needed (with the reason), ATS (specific to ATS). "Ruling" means the orchestrator's rulings and `docs/rewrite-inventory/parity-F1.md`: today's keys and today's behaviour.

#### UI/GraphNavigator.cs

- `1dc0b694`: applied. The error hook is set in `Navigation.Start`; a throwing build is contained in `BuildRender`; a throwing search text is contained; arrows are the search's only while it has results. The `#if DEBUG` injection branches are not needed: ONI's dev key injection is physical, so there is no injected path in the navigator.
- `f992366f` (LiveWatch): applied.
- `fb064e13`: applied.
- `6ee499b2`: applied in ONI's form. Left and Right adjust before any navigation, with one of four step sizes read off the binding that is down (`Navigation.StepOf`). There were never Plus and Minus actions here.
- `635f1e45`: Enter on a group with no press of its own goes in: applied. `SecondaryRepeats`: ATS.
- `d062d93b`: ATS (no secondary key).
- `ca4d4e4b`, `cb231342`: applied (`_renderDue`; `_lastIdleRender` is a time and starts at `float.MinValue`).
- `04f222a2`: applied.
- `a943f653`: applied (`Answered`).
- `6c57c54b`: ATS. `GraphNavigator.Searching` exists here for another reason: Space and Backspace are the search's while one is under way.
- `06cf8cc6`: applied.
- `20d9678c`: applied (a build that keeps throwing shows what it declared, and failing builds run at the idle pace). A throwing build is still an error.
- `d627fe28`: Backspace edits a search: applied, through the typed character. The two-second staleness: not needed. Ruling: today's search has no timeout. `TypeAheadSearch.SearchFresh` is there and unused.
- `ce600e30`: the unmatched-letters rule and the return hold: applied. `AnnounceCurrent`, `FocusedStopKey`, `OnInputHeld`, `OnInputReleased` and `regionEntry` are gone, as in ATS; nothing in ONI calls them. `PlayHover` became `PlayMove`, which plays the game's own two sounds.
- `d4469f2a`: applied.
- `6b86f360`: not needed (no staleness).
- `90a7fa46`: ATS.
- `b2bb302e`: ATS (KeyTaps).
- `922ea2ac`: applied. Ruling: Tab wraps on every screen.
- `f2227e88`, `1053fdef`: applied as sound only. `Navigation.MoveSound` plays `HUD_Mouseover` on a step and `HUD_Click` on a step that went round; a node's own `HoverSound` replaces the step sound. Highlighting the control and scrolling it into view are the controls thread's (`MousePointerSync`); `GraphNavigator.FocusedReference` gives it the object.
- `cc4681f2`: applied (`Screen.OnStopGone`).
- `ef82c259`: applied through the graph's `SearchCandidates` over the all-open render, which replaces ATS's `ForSearch` build and `OpenFor`.
- `d1821bce`, `89f17965`, `9975dc6e`: not needed. Decision: "Enter does a screen's only option" is not taken.
- `92f0062c`: applied (a hit inside a group is read without the group's name).
- `ca88ee23`: applied.
- `e64e1d69`, `6fa5c469`: ATS.
- `6dc11bec`: applied (the lists around the map are entered at their top).
- `d39da64c`: ATS.
- `bc63df50`: applied (`FocusedStop`).
- `1033e7bb`: applied. In ONI groups are always submenus; it is not a setting.
- `e3948285`: applied. `fb2dc993` (wrap as a setting): not needed. Ruling: menus wrap. `KeyGraph.Wraps` is left unset.
- `1d2c268f`: not needed here. It lives in ATS's control helpers; the controls thread decides whether a slider at its limit repeats its value.
- `a9dc0644`: applied (`FocusNode(id, quiet)`).
- `129e7294`, `d561f9d3`: applied, with one addition: after a press the screen is looked at again on the next frame and once more 0.15 seconds later (`Pressed`). With the idle rebuild at 0.5 seconds, ATS's 0.1 second wait had almost nothing left to wait for.
- `782f60b6`: applied (`GraphSheet.From`).
- `500e3eec`: not needed. Ruling: today a letter typed with Shift is a search letter like any other; only Ctrl, Alt and Command keep typed text out of the search.
- `013368f7`: applied through `GraphErrors.Report(what, exception)`.
- `e46e8493`: applied. "list" is a role word, so it is spoken only with the verbose interface on.
- `e59046f0`: ATS.
- `4095258b`: applied (the idle rebuild every 0.5 seconds of real time, the live watch every frame).
- From the copy commits: `PeekRender` and `CursorId` applied. `InjectedSearchKey` not needed: the search keys are handled where every press arrives, so a real and an injected press take one path.

#### UI/GraphNodes.cs, GraphSheet.cs, Navigation.cs, Navigator.cs, NavTypes.cs, ControlTypes.cs, ElementAction.cs

- `GraphNodes` `ce600e30` (no position parameter): applied. `ef82c259` (`searchInside`): applied. `6ee499b2`, `d19c8a4a`, `d39da64c`: ATS or comments. WOTR's view-model factories are left out. `Slider` takes the four step sizes.
- `GraphSheet` `1dc0b694` (rows keyed by the object): applied. `ce600e30`: not applied, on purpose: `RowAt` and `FollowRowRefs` are kept from WOTR. `bc63df50`, `782f60b6` (a cell's row and column, each only when the move changed it): applied with ONI's "row {0} of {1}" and "column {0} of {1}", as position parts, so only with the verbose interface on. `b57423b9` (a row of nodes): applied. `6ee499b2`, `560eb3a7`: comments, applied.
- `Navigation`, `Navigator` `ce600e30`: applied. `a9dc0644`: applied. `635f1e45`: ATS. `f2227e88`: sound only, see above.
- `NavTypes`: no ATS commit.
- `ControlTypes` `db9b7e53` (`TextField`): applied, with no role word, as today. `ce600e30` (`Item` removed): applied; `KeyBinding` and `Spell` are left out too, since nothing in ONI uses them. `d19c8a4a`: ATS. Role words come after the control's own text and before the tooltip, which is today's order.
- `ElementAction` `ce600e30`, `83705783`: applied. F1's `Screen` is written against this shape.

#### UI/Announcements

- Only `AnnouncementRegistry` is ported, and it is small: it holds the one rule (role words and positions are spoken only with the verbose interface on) and installs the announcer's words. `20d9678c` (the settings lookup kept per type and kind): not needed, there is no lookup. `ce600e30` (no reflection): applied, there is none. `fb1b409c`, `d19c8a4a`: ATS. `f6596c33` (`HintAnnouncement`): not needed; the hint kind is in the graph and has no setting.
- `Announcement.cs`, `CommonAnnouncements.cs`, `AnnouncementSettingsAttributes.cs` and WOTR's `AnnouncementOrderAttribute.cs` are not ported. They exist to generate a setting per kind and per control type. ONI has the one switch.

#### Input

- `InputManager` `8785db85` (a long frame fires no repeat): applied, with `InputAction.RepeatCountdown` and `RepeatArmed`. `26010b06` (`KeyOf`, `KeysOf`): applied. `8e88ef6d` (`IsLive(binding)`): applied. `1dc0b694` and `500e3eec` (the type-ahead rule): applied in ONI's form: while a menu's search takes typed text no action on a bare letter fires, and while a search is under way none on bare Space or Backspace. `6c57c54b`, `e2272db3` (`CharBinding`): not taken. `4552015d`, `90a7fa46`, `7f4200a6`, `b2bb302e`: ATS. `4095258b`: already in F1's file. `StandDownReason` added for the dev route.
- `InputAction` `ad7d5293`: `Fixed` not taken (decision); `HelpAs` not taken yet, nothing needs it. `635f1e45` (`RepeatingWhen`): not needed.
- `KeyboardBinding`: ATS's key naming is ATS's. The display name here uses the game's names, the Mac's Option and Command, and nine mod strings for keys the game has no name for.
- `CoreInput.cs`: the file's shape applied, the keys are ONI's.
- `TypedText.cs`: applied over `UnityEngine.Input.inputString`. `CharBinding`, `KeyTaps`: not taken.

#### Screens

- `Screen` `cc4681f2` (`OnStopGone`): applied. `922ea2ac`: F1's file has no `Wrap`. The Enter-does-the-only-option members, `JumpKeys`, `IsModWindow`, `TakesTypedText`, the look members: not taken.
- `ScreenManager`: checked against the checklist and against `4095258b`. Everything marked apply is there in ONI's form. One thing found: `Tick` handed `cur.OnUpdate` to `Safe`, which makes a delegate every frame; the guard is now written out.

#### Log sites in the ported code

- `Navigation.Start`: `GraphErrors.OnError` is `Log.Error`. Through it go: an announcement part that throws, a control type's common parts that throw, two controls with one id, a `LandHere` hint that throws (all four from the graph layer), a screen's build that throws, the salvage of such a build that throws, a node's search text that throws, a key whose handler throws (`Navigation.DispatchJustPressed`), and a throw in the per-frame focus update (`Navigation.EnsureFocus`). Error in every case: the player loses speech, a key or a stable focus. In ATS each of these was logged as an error and play went on.
- `Navigation.MoveSound`: `Log.Warn` when the game's menu sound cannot be played. The move is still spoken; only the sound is lost.
- `ScreenManager.Tick`, the `OnUpdate` guard: `Log.Error` once per fault, as F1 had it.
- WOTR sites that are gone: the empty catch around a live part in `WatchLive` (LiveWatch reports through `GraphErrors`), and the empty catch in `PlayHover` (a node's own sound that throws is now caught with its key and is an error, because the throw would also cost the spoken move).

### Commit 4095258b in detail

"Far less garbage: the mod's own frame work no longer drives the collector." 2026-12-09.

The finding: garbage collections were the mod's worst stutters, 80 ms frames, and most of the garbage came from the mod's own per-frame work. Measured with a debug-only meter (`Dev/AllocMeter.cs`) that reads the heap's used size before and after each stage of the module's tick. Two separate causes, two separate fixes.

#### Cause 1: per-frame allocations in the screen poll and the input layer

A settlement at rest went from 5.3 KB a frame to 0.2 KB.

`Screens/ScreenManager.cs`:

- `FocusedFirst()` was a C# iterator that also made a `new List<Screen>()` for every outer screen on the stack, every time it was walked. It was walked at least twice a frame (the input layer and `WindowSounds`). Added `FocusedFirst(List<Screen> into)`, which clears and fills a list the caller keeps, reversing each chain in place. The old `IEnumerable` form stays for callers off the hot path and now just fills a new list.
- `Resolve()` made a new `List<Screen>`, a new `Dictionary<Screen, int>` and then `active.OrderBy(...).ToList()` every frame. Now it fills two kept lists (`_desired`, `_layers`) and keeps them sorted by inserting each screen after every screen of the same or a lower layer, which is the same stable order `OrderBy` gave.
- `ApplyDiff(desired)` returns at once when the desired list is the same as the stack (`SameAsStack`, reference compare by index). Only when something changed does it copy the list (`new List<Screen>(desired)`), because `Resolve`'s list is reused next frame and the stack must not alias it.
- `WindowSounds()` used `Where`, `ToList`, `Except` and `Any` every frame. Now two kept lists are swapped (`_windows`, `_windowsSpare`) and compared with plain loops (`AnyNotIn`, `AnyClosedAlone`). This part is ATS only.
- `Reset()` clears the new kept lists.
- `using System.Linq` is gone from the file, which is a good guard: nobody adds LINQ to the poll by accident.

`Input/InputManager.cs`:

- `RebuildLive()` calls `ScreenManager.FocusedFirst(_focused)` with a kept list.
- `foreach (var c in screen.InputCategories)` became an index loop. `InputCategories` is an `IReadOnlyList<InputCategory>`; a `foreach` over an interface boxes an enumerator on every call, for every active screen, every frame.
- The same change in `AddJumpKeys` over `a.Bindings` (ATS only).

`Screens/PopupScreen.cs`:

- `Locate()` did `foreach (var popup in PopupScreens.Shown)`, which boxes an enumerator. There is one `PopupScreen<T>` instance per popup class and each is polled every frame: 65 boxed enumerators a frame. Now an index loop.

#### Cause 2: the idle rebuild

With focus in the settlement HUD, 2.3 MB a second went to 0.2 MB.

`UI/GraphNavigator.cs`:

- `EnsureFocus` rebuilds the focused screen's whole graph while idle, to catch content appearing, focus drifting and structure changing. WOTR and ATS did this every 6 frames (`IdleRenderEvery = 6`, about 0.1 seconds at 60 frames a second). On the settlement HUD one rebuild allocated 430 KB, so the HUD alone forced a collection every few seconds.
- The throttle is now in real time: `IdleRenderEvery = 0.5f` seconds against `Time.unscaledTime`, with `_lastIdleRender` a float starting at `float.MinValue`. Frame counts were the wrong unit anyway: at a low frame rate 6 frames is long, at a high one it is short and costs more.
- What does not slow down: on throttled frames `WatchLive(cached)` still runs every frame against the cached render, and its closures read the live game, so a value that changes under the focus is still spoken at once. Every key press rerenders before acting. `_renderDue`, a pending focus or stop, and an unfocused cursor all still force a render.
- What does slow down: a structure change the player did not cause (a row appearing or disappearing) is heard up to 0.5 seconds late.

`Screens/Settlement/BuildStop.cs` (ATS only, but the pattern is the point):

- The build menu declared every building of every category on each render, though closed categories show none. Now a closed group declares nothing inside it (`b.IsExpanded(id)`, then `break`). A search still builds everything, through the `ForSearch`/`RenderAll` render. This is what took one rebuild from 430 KB to almost nothing.

`ModuleMain.cs`: `Stage(what, run)` routes through `AllocMeter.Stage` when the meter is on (debug builds).

#### What this means for ONI

- All of cause 1 applies to WOTR's base as it stands: WOTR's `ScreenManager.Resolve` has the `OrderBy(...).ToList()`, `FocusedFirst` is the allocating iterator, and `InputManager.RebuildLive` has both `foreach` loops. ONI's poll is heavier than ATS's if it walks the game's screen stack and asks every registered screen, so the per-screen cost of `IsActive` matters most: no LINQ, no `foreach` over an interface, no closure, no `GetComponent` search in `IsActive`.
- Related earlier fix in the same spirit: `20d9678c` removed `SafeRead(() => s.Layer, ...)` from the poll because the lambda allocated a closure per active screen per frame. Any `Safe(() => ...)` wrapper on a per-frame path has the same cost; `ScreenManager.Tick` still has several (`Safe(() => cur.OnUpdate(), ...)`). They are small, but they are per frame.
- One per-frame allocation ATS did not remove, for the graph helper: `GraphAnnouncer.EffectiveAnnouncements` builds a new list and runs `result.RemoveAll(a => !PartFilter(type, a))`, a closure, on every call, and LiveWatch calls it every frame for the focused node. It is in both WOTR and ATS today.
- Cause 2 applies in full. ONI's screens are larger than ATS's (the codex, research, the build menu, a details screen with many sections). The end state lists "the cost of describing a screen on every render, measured on a long list built from live codex data" as something to prove; this commit is the measurement method and the two remedies: a slower idle rebuild in real time, and closed groups that declare no children.
- Take the meter too (`Dev/AllocMeter.cs`, 77 lines, debug only) or its idea. Without it these costs are invisible.
- A caution on the 0.5 seconds: ONI's rule is "if the game changes a list under the player, focus stays on the same item, or lands on its neighbour and says so". With a 0.5 second idle rebuild the "says so" can come half a second after the change. A key press always rebuilds first, so Enter never acts on a stale row; that is the property that matters.

### Commit 4095258b against F1's two files

- `ScreenManager`: the poll fills kept lists, keeps the order by insertion, and returns early when nothing changed; `FocusedFirst` fills the caller's list. All as the commit has it. One thing found and fixed: `Tick` called `Safe(cur.OnUpdate, cur, "OnUpdate")`. Handing an instance method to `Safe` makes a delegate object every frame. The try is now written in place. The other `Safe(...)` calls with lambdas are on the paths that run only when the stack or the focus changes.
- `InputManager`: `RebuildLive` walks `InputCategories` and the bindings by index and fills kept collections. Nothing to change. The three hooks it calls every frame (`TakesTypedText`, `Searching`, an action's `YieldsToGame`) are lambdas with nothing captured, so they allocate nothing.
- The navigator's part: the idle rebuild runs every 0.5 seconds of real time (`IdleRenderEvery`), the live watch every frame against the kept render. A test pins both.


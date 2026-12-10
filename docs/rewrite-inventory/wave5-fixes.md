# Wave 5: who fixes what

The four reviews are `review-R1a.md`, `review-R1b.md`, `review-R1c.md` and `review-R2.md` in this folder. Below, "R1a 3" means finding 3 of `review-R1a.md`. Each thread fixes the findings listed under its id, on its own branch, after merging `rewrite`.

## Rules for every fix thread

- Read each finding in full in its review file before touching code. The reviewer verified it in the code; if you find it is wrong, say so in your report with the line that shows it, and do not "fix" it.
- Where 1.8.2 did something and no ruling changed it, 1.8.2 is the answer. The rulings below are decisions; do not reopen them.
- Stay in your area. Where a finding names another area's file, the thread listed for it does it; where this file gives you another area's file, that is permission.
- A sentence glued from pieces becomes one `LocString` with `{0}`. A released key whose English changes, or that is no longer used, goes in `strings-removed.txt` with the reason. Never reword the owner's existing English beyond what the finding needs.
- Offline tests for every rule that can be tested without the game.
- One batched request to T1 at the end, for what only the game can show. Never launch the game yourself. T1 never confirms a barter, claims a drop or saves over a fixture.
- Report to the orchestrator in under 200 words: fixed, not fixed and why, the commit, and T1's result. Commit on your branch; never push.

## Rulings made for this wave

- Several answers to one key in one frame are all spoken, in order, as one utterance. An interrupting line clears only what was said before the key, never the same key's earlier answers. (R1b 1 and 2, R2 1.)
- The dev server's `/speech` must log what is sent to the speech engine, after the batch, so the tester hears what the player hears.
- A screen opened by the player's key interrupts with its name and first line: it is the answer to that key. A screen the game opens on its own queues. (R1a 7.)
- A modal game screen that no mod screen covers gets a last-resort reader (its texts in order, its buttons), as the Workshop side screen reader does for side screens, with one warning per screen type. `LoadingOverlay` and other modals with nothing to read are on a declared list and are not warned about. (R1c 9, 10 and 25, R2 15.)
- "Loading" is spoken when a load begins, as 1.8.2. (R1a 12.)
- With "Verbose interface" on, Tab between a screen's parts says the position, and the schedule says "grid", as 1.8.2. (R1a 4.)
- The schedule's Home and End are scoped to the grid; the duplicant list keeps the core keys. (R2 14.)
- Build categories with nothing researched are skipped, as 1.8.2. (R1b 17.)
- The germ area scan averages per source, as 1.8.2. (R1b 9.)
- W in Spaced Out opens the world list even with one world. (R1b 12.)
- The codex keeps 1.8.2's shaping of its content (merged sub-bullets, suppressed rows); that is not a finding to fix. The biome name on a step keeps what 1.8.2 said. Other game text is spoken whole. (R2 18.)
- Codex search ranks categories and articles together; accepted. (R1a 13.)
- Recorded as intended, a line for `changes.md` where a player can notice: R1b 20, 21, 23, 26, 27, 28; R1c 12.
- Decided by the owner, 2026-12-10:
  - A management table keeps the game's sort between openings, as the game does; nothing is cleared and nothing extra is said. (R1c 7: no change.)
  - The door, Space Scanner and notifier type choices stay one line per option. (R1a 6: no change.)
  - Escape inside a link list returns to the line it was opened from, in a message dialog as in the codex. (S4.)
  - A key hint the game puts at the end of a button's tooltip is spoken when the game's key still works under the mod. Where the mod has taken that key for something else, the mod's key for the same action is spoken if there is one, and otherwise the hint is left out. (F1; the owner's words: "speak the mod keys when differing".)

## By thread

### F1, foundation

- The speech batch and the `/speech` tap, per the rulings. Then look for every place that speaks two answers in one frame and check each reads well joined. Tell T1 when it is merged: every earlier transcript with two lines in a frame showed more than was spoken.
- R1a 1: with the mod switched off, or the crash dialog up, nothing of the mod may hold the mouse or tick the map. Fix it at the root (what `ModuleMain` ticks while off), and release the mouse lock on the switch off.
- R1a 2 and 11: input method composition forced on only where type-ahead is live; while a composition is under way no screen key acts.
- R1a 4 (the Tab position; the schedule's "grid" is S5's), R1a 7, R1a 12.
- The last-resort modal reader and the declared list, per the ruling.
- R2 13: `InputManager.CaptureNext(callback)` and X1's key capture screen moved onto it (you may edit `Screens/ModMenu/KeyBindingRows.cs`).
- R2 26, R2 34, and the dead members of `UI/Graph`, `Input` and `Speech` in R2 32.
- R2 30: a category-bound `Register` overload, if it removes the private helpers without churn; otherwise say why not.
- R1a 23: the log routing tests and the `onMac: false` binding test.

### K1, controls

- R1a 3 (with the null characters of R2 18 moved into `Spoken.Text`), R1a 5, R1a 14.
- R2 7, R2 19.
- `MaterialPanelNodes`: R1b 11 and R1b 16 (sufficient stock first, "insufficient", focus starting on the chosen material, the single-slot header naming its material).
- R2 31: a public `ControlNodes.NameOf(control, fallback)` or a `fallback` on `b.Button`; one shared `LiveLabel`; `OptionsControls` using `Set`'s step table.
- Not yours: `GraphSheet.EmitCell` (R1c 1) is being done by S5.

### K2, details framework

- R1a 8.
- R2 12 (`ActionsTab`), R2 15 (`ActionsTab.cs:276`, `PropertiesTab.cs:113`), R2 17 (`ActionsTab.cs:215`), R2 18 (`BlueprintTab`, `ErrandsTab`), R2 27.
- R2 31: `MaterialTab` on `b.MaterialSlot`; `DetailsReturn.ReselectWhen(stillOpen)` for the two "select the thing again" copies (tell S7 the call's name through the orchestrator).

### S1, all side screen sections (S2's and S3's too)

- R1a 15, 16, 17, 18, 19.
- R2 4.
- R2 17 (`AccessControlSection`, `HarvestModuleSection`, `CounterSection`), R2 18 (`ReceptacleLines`, `AccessControlSection`), R2 24 (`TreeFilterableSection`), R2 31 (`SuitLockerSection`, `RocketSections`, `CritterSensorSection` once K1's `NameOf` is merged).
- R1a 6 waits for the owner.

### K3, map core

- R1b 12, 24, 25 (the same as R1a 20).
- R2 17 (`DebrisSection`, `Game/BuildingSettings.cs:228`), R2 22, R2 29 (`WorldList.SwitchTo(worldId)`; E1 and the world list both call it).
- R2 31: `MapInput` sounds through `Press`, one vertical-rotation test, one offset order (`GridDistance`) for `PathCheck` and `Footprint` (you may edit those two call sites).

### M1, tools

- R1b 3, 10, 13, 14, 15.
- R2 8, R2 9 (the sandbox slider and the sample call), R2 10, R2 11, R2 15 (`ArmedToolMode.cs:199`, `ToolModes.cs:218`), R2 17 (`SandboxParameters.cs:104`), R2 24 (`ToolCounts`).
- R2 28: one rectangle selection in `Game/`, used by the drag tools, the sandbox and placement; `BuildRectangles` goes. You may edit `Map/Building/Placement.cs` and `PlacementScreen.cs` for this only; M2 is working in the same files on other lines, so keep the change narrow and do it as your last commit.
- R2 30: one digit-priority registrar for the map. R2 31: priority words through `Game/PriorityFormat`.
- R1a 22: `TOOLS.NO_FILTER` becomes the released `GLANCE.SETTING_FILTER_NONE`.

### M2, building

- R2 2: the info panel reads the game's `ProductInfoScreen`, not a copy.
- R1b 17, R1b 18.
- R2 15 (`BuildMenu.cs`), R2 24 (`SupportBuildingSection`), R2 31 (`SupportBuildingRangeSection` select).
- R1b 1 is fixed by F1's speech batch; check the joined line reads as 1.8.2's (name and orientation, then materials) once it is merged.
- Not yours: the material panel (K1), rectangles (M1).

### M3, scanner

- R1b 7, R1b 19.
- R2 21 (the garbage; ask T1 for a new measure on `fixture-scanner-stress`), R2 23, the dead `TileScan.Distance` of R2 32.
- R1a 23: tests for `GridFlood`.
- R1b 2 is fixed by F1's speech batch; check the joined line once it is merged.

### M4, map extras

- R1b 4, 8, 9, 22.
- R2 16, R2 17 (`RoomsAreaScanner`, `PathCheck`, `TrackedLines`, `ColonyStatus`, `DisinfectPanel`, `SweeperActivity`), R2 24 (`DisinfectPanel`, `SweeperRangeSection`), R2 31 (`AreaScanUtil` mass, `Ruler` sounds, select from a list).

### A1, audio

- R2 15: a missing or failed sound is `Log.Error` (`Sonifier.cs:84`, `Sequencer.cs:135`, `FootstepPlayer.cs:52`).
- `Sonifier.Playing` of R2 32.

### E1, events

- R1b 5, 6, 29, 30.
- R1a 22: `EVENTS.DEMOLIOR_DESTROYED` becomes the released `DEMOLIOR.DESTROYED`.
- R2 29: call K3's `WorldList.SwitchTo` once it is merged.

### X1, mod menu

- R1a 9, R1a 21.

### S4, front end (in addition to the message already sent)

- R2 5 (`CLUSTER_SELECTOR_HINT`), R2 12 (`OfferControls`), R2 15 (`MainMenuScreen.cs:68`), R2 17 (`ClusterReadout`), R2 18 (`PauseMenuScreen.cs:48`).
- R1c 25 has moved to F1.

### S5, management (in addition to the message already sent)

- R1a 4: the schedule's "grid" role.
- R2 3, R2 14, R2 15 (`ScheduleHelper` sounds), R2 17 (`ResourceHelper`, `ColonySummaryScreen`), R2 24 (`ResourcesScreen`, `SchedulesScreen`), R2 25, the dead members of R2 32 in your files.

### S6, research, skills, codex (in addition to the message already sent)

- R2 17 (`CodexWidgetText`, `CodexArticle`, `ResearchTreeScreen`, `ResearchHelper`), R2 20, R2 24 (the codex tree per render), R2 31 (one link list screen).
- R1a 22: `RESEARCH.IN_QUEUE` becomes the released `STATES.QUEUED`.
- R2's note: unassigning a booster by pressing the slot icon's own toggle instead of the direct call, if the icons are active while the panel shows.

### S7, space and cosmetics (in addition to the message already sent)

- R2 5 (`SET_START_FIRST`), R2 6 (the barter result reads the game's labels; by code only, never confirmed in the game), R2 17 (`StarmapHelper`), R2 24 (`BaseStarmapScreen`), R2 31 (the cluster scanner's copies of the tile scanner's code).

## For D1

- Unused strings: the lists in R2 33 and R1c 23, with those in the plan's Status.
- `changes.md` lines for the items recorded as intended above.
- Legacy files: the closing sections of the three R1 files say which are safe to delete.

## R3: nothing withheld from speech

`review-R3.md` lists every place the rewrite withholds, merges, limits or delays a spoken line, against 1.8.2. The owner's rule is in `CLAUDE.md` ("Nothing is withheld from speech"). "R3 7" means entry 7 of that file. The same rules as above apply to these fixes.

Fix, by thread:

- M4: R3 1, 7, 8, 9 (following speaks every status gained and lost, every new errand with its progress, and "idle", as 1.8.2); R3 11 ("alert off" on arriving at a calm world from one under alert, as 1.8.2).
- E1: R3 2 (the settling gate applies only to the events 1.8.2 gated: resource discovered, trapped, world discovered, world and colony diagnostics, sweepers, with notifications held as now; every other event is spoken whenever it happens, and the one-second count does not start over on a pause); R3 3 (the event history survives the mod being switched off and on); R3 5 (a notification is spoken even if it is gone a frame later, as 1.8.2).
- K3: R3 10 (every overlay change is spoken); R3 12 (a building's status lines are each said, as 1.8.2, though the text repeats); R3 13 ("clean" and each source's germs are said, as 1.8.2).
- M2: R3 14 (a line drawn over an existing line says its length and "placed", as 1.8.2).
- M1: R3 15 ("canceled" is said when a tool ends, a menu opening or not; it must come before the menu's own lines, which was the fault that led to its removal).
- K1: R3 17 (no hint is dropped for being a substring of another part); R3 19 (Tab into a part says the groups the remembered place is inside); R3 37 (Enter on a disabled dropdown says "unavailable"); R3 45 (the save name field always says what it is, then its text). For each of R3 24, 25, 28, 30, 31, 32 and 33: remove the suppression, or keep it only if without it the player would hear something false or the same answer twice, and then say so in a comment at the place with the case. The default is to remove.
- K2: R3 41 (Enter on an Actions tab button always answers, as 1.8.2 did for the same button; silence after a press is not an answer).
- S6: R3 49 (every link is listed), R3 50 (a booster the game did not assign says why, as 1.8.2), R3 69 (no cap on codex nesting; if the game cannot nest deeper, say so in a comment and make deeper an error).
- S7: R3 52 (a launch refused with no failing condition is spoken, not only logged; a second launch does not lose the first's answer), R3 53 (the failing conditions and warnings are listed as the game lists them, as 1.8.2).
- X1: R3 55 (a player's binding removed at load because it clashes with a mod key is spoken once, naming both).
- F1: R3 56 (several lines appearing on the crash dialog in one frame are all spoken).

Kept, with the reason (the owner can overrule any of these):

- R3 4: the event history keeps the last 200 lines. Every line was spoken when it happened.
- R3 16: a group and the control inside it with the same name are said once ("Game difficulty", not "Game difficulty, Game difficulty").
- R3 18, 20, 21, 22, 23, 26, 27, 29, 34, 35, 36, 38, 39, 40: how the navigator and the screen manager read a landing. 34's empty group and 35's Tab on one part are the owner's decisions.
- R3 42, 43, 44, 46, 47, 48, 51, 54, 57, 58: no information a player needs is lost, or the case is fixed elsewhere (47 is now an error; 43 leaves out a stale row rather than read it wrong).
- List 2 (counts and delays): the 0.2 second wait and the count on identical lines are what make "x5" possible, which the owner accepted.

## R4: the confirming review

`review-R4.md`: about 120 assigned findings closed; what is left, by thread. The same rules as above.

- M1: `Orders` returns every build, replace and deconstruct order on a cell, and the demolish order (the first regression, and the plan's open item); the tool switch patch does nothing while the mod stands aside; the sandbox spawner's sample copies the cell's entity as the game does; R1b 13's remainder (a marked sweep item's temperature and warnings in the Temperature overlay); `Placement.DragSound` calls `ToolSounds.Drag`.
- K1: a press that blanks a live part says the line once; a material's stock and "insufficient" are live again; a failed interface sound in `Press` is `Log.Error`.
- S4: Shuffle name says the new name once; the cluster line's trait count uses the game's translated header.
- K3: an overlay change made while the mod stood aside is not spoken on its return.
- S7: the refused launch with no failing condition logs `Log.Error` again.
- S1: one shared `LiveLabel` (`SideScreenNodes.cs` goes; `StatusPanelRows` uses the shared one).
- F1: `GameReceives` and its summary agree, with a test: a mod menu that owns the keyboard for the moment does not count, so a hint read in a menu is kept. The `IsEssential` summary goes back where it belongs.
- E1: `EventPipeline.Collapse` merges only identical lines that follow each other, so "gained, ended, gained" is never heard as "x2, ended"; the two stale comments in `EventsCore.cs`.
- M4: following has no same-chore skip: an errand taken up again is spoken, as 1.8.2.

Ruled: the save screen's time and date are spoken as two parts ("17:22:25, 10 / Dec / 2026"); the game writes them with nothing between, which reads as one number. Recorded, not a rule break.

Recorded, not fixed before release: the rectangle summary's own walk; the sweeper's fetch-chore walk per render; the germ area scan's own copy of the source walk (fix with a per-source callback when `GermSources` is next touched).

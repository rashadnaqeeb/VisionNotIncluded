# Review R4: confirming review of wave 5's fix round

The code at the head of `rewrite` after the fix round (0e02203c; d4a877be changes only the plan), checked against the five reviews, `wave5-fixes.md`, `rulings.md` and `CLAUDE.md`. Every entry below was verified in the code. `./test.sh`: 1348 passed, 0 failed. Not reviewed, as asked: `OniAccess/Map/Scanner/` and `ClusterScanner.cs`, so R1a 10, R1b 7 and 19, R1c 18, R2 21 and 23, the scanner part of R1a 23, `TileScan.Distance` (R2 32) and the cluster scanner copies (R2 31) are not confirmed here.

Numbering: `wave5-fixes.md` numbers R1b and R2 as their first versions did. Later commits moved one finding in each file to the end, so from R1b 8 and from R2 9 on, the current files number one lower. The numbers below are `wave5-fixes.md`'s.

## Close-out

About 120 assigned findings and pieces were checked. All are closed except these:

- R1b 13 (the sweep readout), partly closed.
  - File: `OniAccess/Map/Tools/Sections/SweepToolSection.cs:20-23`, with `OniAccess/Map/Cursor/Readout/Sections/DebrisSection.cs:28`.
  - What the code does: an item marked for sweep is now named through `DebrisNameHelper` ("Loose Sandstone"), but the sweep section still claims it, and the debris section skips claimed items.
  - What a player loses: in the Temperature overlay, a marked item's temperature and state-change warnings are not read. The finding named this, and 1.8.2 read them.
  - Severity: a player can notice.
  - Fix: let the sweep section add the debris section's temperature form in the Temperature overlay, or stop claiming the item and say only the order.
- R2 31 (one shared `LiveLabel`), not closed.
  - File: `OniAccess/UI/GraphNodes.cs:70` and `OniAccess/Screens/Details/SideScreens/Sections/SideScreenNodes.cs:14`.
  - What the code does: K1 added `GraphNodes.LiveLabel`, but the old `SideScreenNodes.LiveLabel` remains. All eight `.LiveLabel()` calls are in `OniAccess.Screens.Details` namespaces, so C# binds every one to the old copy. The old copy makes only the first label live; the new one makes every label live. Nothing calls the new one. `StatusPanelRows.cs:90-93` keeps a third inline copy.
  - What the next developer trips on: a change to the shared method changes nothing on the side screens.
  - Severity: health.
  - Fix: delete `SideScreenNodes.cs`, add `using OniAccess.UI;` where missing, and use it in `StatusPanelRows`.
- R3 7 (following's errands): closed, but the one skip left is not recorded.
  - File: `OniAccess/Map/Extras/Tracking/Following.cs:144-148`.
  - What the code does: a begun errand is skipped when it is the same `Chore` object as the last one. The game raises `BeginChore` once per `ChoreDriver.BeginChore`, so it fires only when the same chore begins again with nothing begun in between (it ended, then was taken up again). 1.8.2 had no such skip. The comment says what is skipped, not why.
  - What a player loses: that errand resuming, rarely.
  - Severity: breaks a rule (an exception to "nothing is withheld" needs its reason at the place and an entry in `rulings.md`).
  - Fix: remove the skip, or state the case in the comment and in `rulings.md`.

Waiting for D1, not a finding: R1c 23 (`HANDLERS.PAUSE_MENU` and `BUTTONS.TOGGLE_ALL` unused). R3 3 is moot: the event history is gone, by the owner's decision.

## Regressions

- New: routing the tool readouts through `Orders` (R2 10) loses orders where two buildings share a cell.
  - Files: `OniAccess/Game/Orders.cs:126-134` (`AddFirst` keeps only the first build, replace or deconstruct order), used by `Map/Tools/Sections/CancelToolSection.cs:16-19`, `DeconstructToolSection.cs:16, 29` and `PrioritizeToolSection.cs:26`.
  - What the code does: before the round, each tool section tested every layer's object itself. Now it asks `Orders`, which returns only the first object on the cell with a build or deconstruct order, before the tool's filter is applied.
  - What a player hears:
    - The deconstruct tool reads a second marked object on the cell (a wire under a marked pipe) by its name alone, without "marked for deconstruct". That is false.
    - The cancel and prioritize tools leave out the second order. With a filter that hides the first object's layer (cancel with only Wires on, a pipe and a wire both planned), the cell says nothing of the order the tool would cancel.
  - Severity: a player can notice.
  - Fix: make `Orders.Collect` return every build, replace and deconstruct order on the cell (all layers), and the demolish order, which also closes the plan's first open item.
- New: M1's tool switch patch runs while the mod stands aside.
  - File: `OniAccess/Map/Tools/ToolModes.cs:239-241` (`PlayerController_ActivateTool_Patch`).
  - What the code does: the postfix calls `ToolModes.Sync()` with no `ModToggle.StandsAside` check, so with the mod switched off or the crash dialog up, a tool the game turns on or off still starts or ends a mode: the cancel sound, `ToolMenu.ClearSelection`, re-selecting the copy source, the harvest filter menu. With the crash dialog up, speech is not muted, so "canceled" and the tool's name are spoken over it.
  - What a player hears: the mod acting while off, which R1a 1's fix exists to stop.
  - Severity: a player can notice.
  - Fix: return at once from the postfix when `ModToggle.StandsAside`.
- New: sampling with the sandbox spawner says "no sampling", which is false.
  - File: `OniAccess/Map/Tools/SandboxMode.cs:200-209`.
  - What the code does: `Sample` refuses every tool but brush, sprinkle and fill. Its comment says only those answer the game's `SandboxCopyElement` key, but `SandboxSpawnerTool.OnKeyDown` (game, lines 98-117) answers it too: it copies the entity on the cell into `SandboxTools.SelectedEntity`.
  - What a player hears: "no sampling" on the spawner, and they cannot copy an entity as the game allows.
  - Severity: a player can notice.
  - Fix: for the spawner, copy the cell's entity as the game's spawner does and say what was copied.
- New: a press that blanks a live part says the line twice.
  - Files: `OniAccess/UI/GraphNavigator.cs:718-728` (`Answered`), with `OniAccess/UI/Graph/LiveWatch.cs:88-94`.
  - What the code does: `Answered` now appends whatever `_live.Poll` returns that `GraphAnnouncer.Says` does not find in the answer. When a press blanks a live part (a choice deselected, "unavailable" gone) or reshapes the line, `AnswerPress` answers with the line's own parts ("Option A"), and `Poll` returns the whole line ("Option A, radio button, tooltip"). `Says` compares whole pieces, so the whole line is appended.
  - What a player hears: "Option A, Option A, radio button, ...". This is the code path. The tester has not run it.
  - Severity: a player can notice.
  - Fix: in `Answered`, drop the poll's whole-line result when the answer is already the start of that line, or use only one of the two.
- New: Shuffle name on the duplicant selection screen says the new name twice.
  - Files: `OniAccess/Screens/FrontEnd/OfferControls.cs:162-167`, with `DuplicantSelectionScreen.cs:117-120`.
  - What the code does: `ShuffleNow` speaks the new name as a key answer. The Shuffle name line has no state line and its value is the same name, so the navigator's press watch (`AfterPress`, `AnswerPress`) also speaks the changed value. `_pressedLine` is cleared only when focus leaves the line, and focus stays on it. Two bare names are not merged by the batch.
  - What a player hears: "Bubbles. Bubbles", or the second cutting off the first. This is the code path. The tester has not run it.
  - Severity: a player can notice.
  - Fix: drop the `Tts.Speak` in `ShuffleNow` and let the line's changed value answer.
- New: a material's stock and "insufficient" are no longer live.
  - File: `OniAccess/UI/Controls/MaterialPanelNodes.cs:157-164`.
  - What the code does: K1 moved the amount and "insufficient" into the label (R1b 11), which is not live. Before the round they were a live value part and a live disabled part.
  - What a player loses: while focused on a material, a change in stock or in "insufficient" is silent until the next landing.
  - Severity: a player can notice.
  - Fix: mark the label live (`.LiveLabel()`), or keep the amount as a live value part.
- New: an overlay change made while the mod was off is spoken when it comes back on.
  - File: `OniAccess/Map/Cursor/MapOverlay.cs:59-70`.
  - What the code does: the overlay listener stays subscribed while the mod stands aside and sets `_due`, but `Tick`, which speaks it, does not run then. `_due` is cleared only by `Reset`.
  - What a player hears: on switching the mod back on, an overlay name spoken as if the overlay had just changed.
  - Severity: a player can notice, rarely.
  - Fix: clear `_due` while the mod stands aside.
- New: the refused-launch log was turned from an error into a warning.
  - File: `OniAccess/Screens/SpaceCosmetics/Starmap/LaunchWatch.cs:45`.
  - What the code does: when the game refuses a launch and no condition fails, the player hears "{0} not launched" without the reason, and the log is `Log.Warn` (it was `Log.Error`).
  - Severity: breaks a rule (a fallback to something worse is an error, and an error is never downgraded).
  - Fix: keep the line and log `Log.Error`.
- New: the cluster line's trait count is now English in every language.
  - Files: `OniAccess/Screens/FrontEnd/ClusterReadout.cs:41`, `OniAccess/Strings/FrontEndStrings.cs:6`.
  - What the code does: `TRAIT_COUNT = "{0} World Traits"` replaced the game's translated `COLONYDESTINATIONSCREEN.TRAITS_HEADER`.
  - What a player hears: "World Traits" in English until L1 translates the new key.
  - Severity: breaks a rule (prefer the game's strings).
  - Fix: `"{0} {1}"` with the game's `TRAITS_HEADER` as `{1}`.
- New: the save screen changes game text.
  - File: `OniAccess/Screens/FrontEnd/SaveGameScreen.cs:39-47` (`SaveDates.Split`).
  - What the code does: inserts ", " between the game's time and date ("1:17:5810 / Dec / 2026"), which the game writes with nothing between. The reason is sound and stated at the place, but game text is changed and there is no ruling.
  - Severity: breaks a rule.
  - Fix: the owner rules on it and it is recorded in `rulings.md`, or it goes.
- New: the key hint check contradicts its own documentation.
  - File: `OniAccess/Input/ModInputRouter.cs:156-176` (`GameReceives`).
  - What the code does: the summary says a mod menu that owns the keyboard for the moment does not count. The code asks `InputManager.Claims`, which counts the focused menu's live keys and, with type-ahead, every bare letter. In every menu, a tooltip hint on Enter, an arrow or a letter is left out, though the key may work in the game once the menu closes.
  - What the next developer trips on: which of the two is the owner's ruling is not settled in the code. The tests replace `GameReceives`, so neither is tested.
  - Severity: health. If the summary is the intent, a player loses those hints.
  - Fix: F1 decides, then makes the code and the summary agree and adds a test.
- New: two comments are wrong after the round.
  - Files: `OniAccess/Input/InputAction.cs:91` (the `IsEssential` summary now sits above `GameAction`, which has two summaries, and `IsEssential` has none); `OniAccess/Events/EventsCore.cs:25-28` and `:32-33` (says everything raised after a load is dropped or held, and names "the history"; now only gated events are dropped, and there is no history).
  - Severity: health.
  - Fix: move the summary back; reword the two comments.

Older, made worse or not covered by the round:

- `OniAccess/Events/EventPipeline.cs:78-92` (`Collapse`): identical lines of one event are merged at the first line's place even when another line came between. Following's status lines are one event, and the round removed their repeat window, so a status gained, ended and gained again inside one 0.2 second batch is heard as "Low oxygen x2, Low oxygen ended": the player is told it ended while it stands. `CLAUDE.md` names this case. Severity: a player can notice, rarely. Fix: merge only lines that follow each other.
- `OniAccess/UI/Controls/Press.cs:224-231`: a failed interface sound is `Log.Warn` ("only the sound is lost"). This round made a slider's step at its end silent, so the boundary sound is the whole answer, as it is for `Press.Refused`. A1's ruling made the same failure an error in the other sound players. Severity: breaks a rule. Fix: `Log.Error`.
- `OniAccess/Map/Building/Placement.cs:589-596` (`DragSound`) copies `ToolSounds.Drag` without its missing-sound check, so a missing sound fails without a log. Severity: health. Fix: call `ToolSounds.Drag`.

Checked and clean: the speech batch matches the ruling and `/speech` logs after the batch; no two fixes undo each other in the shared code or in `Placement.cs`; every changed shared signature reached its callers; every hook added in the round is undone in `Dispose`; every released key removed or reworded is in `strings-removed.txt`; every glued sentence assigned became one `LocString`; no new dedupe, cooldown or cap on speech was added. The round's new silences are the slider's end (the owner's ruling), the remade control's first frame and the cancelled edit's return, each with its case stated at the place.

## The four items left open

- `Orders` finds only the first build or deconstruct order and no demolish (R2 10). A player loses, now more than before (see the first regression above). Fix before release.
- The rectangle summary keeps its own walk (`Game/RectangleGeometry.cs:96-120`). It is the same walk as `RectangleSelection`, and nothing is lost today. The next developer has to change two walks. Record it.
- The sweeper's fetch-chore walk runs once per render (`SweeperRangeSection.cs:120`, with `FindLiveChore` per label at `:433`). It costs time per render on a colony with many chores, but nothing is lost or wrong. Record it, and measure it if the scanner thread's stress save is slow there.
- `GermTally` has no per-source count, so the germ area scan walks the sources itself (`Map/Extras/AreaScan/DiseaseAreaScanner.cs:23-41, 55-75`, a copy of `GermSources.Collect`). Nothing is lost today. A source added to `GermSources` will not reach the area scan, and the two will disagree without warning. Fix when `GermSources` is next touched, with a per-source callback both use; record until then.

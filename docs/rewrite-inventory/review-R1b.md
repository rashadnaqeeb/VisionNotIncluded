# Review R1b: parity for the map, audio and events

Reviewer R1b, wave 5. Reviewed at `rewrite` 84714e50 against 1.8.2 (`legacy/`, and `main` or the `v1.8.2` tag for files already moved out of `legacy/`). Areas: K3 (map core and cell readout), M1 (tools), M2 (building), M3 (scanner), M4 (map extras), A1 (audio), E1 (events and notifications).

Counts: 6 lost, 5 differs, 19 minor. T1 ran one batched request on rewrite 84714e50 (base game, fixture-midgame, saves to a scratch file); its answers are under each finding.

Clean in substance:
- The cell readout. Every overlay profile has the same sections, in the same order, with the same text and the same rules for leaving parts out. The status filter, the A key, the I key and building settings all match.
- The scanner's taxonomy. All category and subcategory keys are identical; the one addition is Buildings, "Other". The routing tables match, the spoken text of each entry matches, and bridges are listed as 1.8.2 listed them.
- Audio. Every earcon matches for each cell condition, overlay and move cause, and all 18 settings keep their keys and defaults.
- The bookmark file. `oniaccess-bookmarks.yml` is compatible.

The findings that remain are below, lost first.

## Lost

### 1. Choosing a building says only its materials, not its name

- Area: M2, placement (root cause in the speech batch, F1's)
- New code: `OniAccess/Map/Building/Placement.cs:129-130`; `OniAccess/Speech/SpeechBatch.cs:19-25`
- 1.8.2: `legacy/OniAccess/Handlers/Build/BuildToolHandler.cs:202-205`. The name and orientation interrupted, then the material summary was queued.
- What the new code does:
  - `Entered` speaks the name as `KeyAnswer`, then the material summary as `KeyAnswer`, in the same frame.
  - `SpeechBatch.Add` clears the frame's earlier lines whenever an interrupting line arrives, so only the materials are sent.
  - The same happens through `Placement.Restart` (choosing the building already in hand) and when the game's copy-building key starts placement.
- What the player loses: the building's name and orientation, for example "Liquid Valve, facing up". They hear only "Copper Ore, 400 kg".
- Why testing missed it: the dev server's `/speech` tap is called in `SpeechManager.Output` (`OniAccess/Speech/SpeechManager.cs:438`), before the batch drops anything. T1's transcripts show both lines, but only the last is spoken.
- Severity: lost
- Suggested fix: in `SpeechBatch.Add`, let an interrupting line clear only lines that were not themselves answers to the key, so all of one key's answers are joined. Failing that, speak the material summary as a queued kind here.
- T1 skipped item 5 (the sent-utterance capture). The fault is certain from the code.

### 2. Scanner category, subcategory and search changes do not say the category, subcategory or query

- Area: M3 (same root cause as finding 1)
- New code: `OniAccess/Map/Scanner/TileScanner.cs:186` speaks every line of the answer as `KeyAnswer` in one frame. The answers are built in `OniAccess/Map/Scanner/Core/ScanNav.cs`:
  - Ctrl+PageUp and PageDown: the category name (`:444-445`), then the entry (`Land`, `:320`).
  - Shift+PageUp and PageDown: the subcategory name (`:467`), then the entry.
  - Search: the query (`:614`), then the first result.
- 1.8.2: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerNavigator.cs`:
  - `:183` interrupted with the category name, then `:188` queued the item.
  - `:212` and `:216` did the same for a subcategory.
  - `:159` and `:162` did the same for search.
- What the new code does: `SpeechBatch.Add` drops each earlier line, so only the entry line is sent.
- What the player loses: which category or subcategory they are now in, and confirmation of the search they typed. They hear an entry with no heading, and cannot tell what list they are browsing.
- Severity: lost
- Suggested fix: the same speech batch fix as finding 1. Failing that, join the answer's lines into one `KeyAnswer` in `TileScanner.Speak`.
- Not checked in the game (T1 skipped item 5); certain from the code.

### 3. The priority tool no longer names debris marked for sweeping

- Area: M1, tool readout
- New code:
  - `OniAccess/Map/Tools/Sections/PrioritizeToolSection.cs:33-37` claims every item it reads.
  - `:56-57`: a marked sweep item reads only "marked for sweep, {priority}".
  - `OniAccess/Map/Cursor/Readout/Sections/DebrisSection.cs:28` skips claimed items.
- 1.8.2: `OniAccess/Handlers/Tiles/ToolProfiles/Sections/PrioritizeToolSection.cs:40-50` on `main` did not claim items, so the debris section still named each one ("Loose Sandstone").
- What the player loses: which item is marked. Two marked items read "marked for sweep, priority 5, marked for sweep, priority 5", with no names. M1 fixed the same fault in the sweep section (commit 9ac89634), but not here.
- Severity: lost
- Suggested fix: add the item's name (through `DebrisNameHelper`) to the marked-for-sweep line, or do not claim pickupable items in this section.

### 4. The germ overlay's disinfect panel closes on every save

- Area: M4, disinfect panel (Shift+G)
- New code:
  - `OniAccess/Map/Extras/DisinfectPanel.cs:52`: `IsActive` needs the germ overlay and the diagram in the current frame.
  - `:54`: `OnPop` clears `_open`.
  - The comment at `:61-62` says the timelapse is handled, but only `Build` handles it.
- 1.8.2: `legacy/OniAccess/Handlers/Tiles/DisinfectSettingsHandler.cs:169-197`. It found the controls again on the next key and closed only if the diagram was really gone (commit 3266914).
- What the new code does:
  - Every save, including the autosave each cycle, takes a timelapse screenshot (`SaveLoader.cs:895`). That switches the overlay to None for one frame (`Timelapser.cs:207-208, 224`).
  - In that frame `IsActive` is false, so the screen manager pops the panel, and it does not come back.
- What the player loses: the panel closes under them at each autosave, without a word of its own. The next arrow key moves the map cursor instead of the slider.
- Severity: lost
- Suggested fix: keep the panel active while `Game.Instance.timelapser.CapturingTimelapseScreenshot` is true, as `TileCursor` already does through its private `Timelapsing` check.
- T1 confirmed (item 1): after a save the map was on top and the panel was gone; Down moved the map cursor.

### 5. "Saved" is silent after a load until the game has run for a second, and possibly on Quit with save

- Area: E1, the "Saved" event
- New code:
  - `OniAccess/Events/Colony/GameLifecyclePatches.cs:15-17` raises `GameEvents.Saved`.
  - That event is not held at load (`OniAccess/Events/EventGroups.cs:44`).
  - `OniAccess/Events/EventDispatcher.cs:61` drops any event that is not held while `Settling`.
  - `Settling` is `!LoadGate.IsReady` (`EventsCore.cs:28`), which stays true until the game has run unpaused for a second.
  - Also, `EventDispatcher.SceneLoading` (`:108-114`) clears what was raised in the frame of a scene swap.
- 1.8.2: `OniAccess/Patches/GameLifecyclePatches.cs:17-24` at `v1.8.2` spoke "Saved" at once, with no gate. `parity-E1.md:98` lists it as not gated.
- What the new code does:
  - A save loads paused. A save made before the player has unpaused for a full second (Ctrl+S, or the pause menu's Save) says nothing.
  - The pause menu's Quit with save saves and swaps scenes in the same frame, so the line is likely cleared before it is spoken.
  - It now also queues. It answers the player's own Save press, so under the rulings it should interrupt.
- What the player loses: no confirmation that the save was written.
- Severity: lost
- Suggested fix:
  - Raise "Saved" with `RaiseAsAnswer` when the player pressed Save, and otherwise as held at load.
  - For Quit with save, speak it from `LoadGate.BeforeSceneLoad`, as F1 did for world generation's "complete".
- T1 confirmed (item 2): a save after a fresh load, never unpaused, wrote the file and said nothing. After 2 s of running, a second save said "Saved". Quit with save was not tested (the pause menu would write the fixture).

### 6. A duplicant trapped while the mod is switched off is never announced

- Area: E1, trapped duplicant
- New code: `OniAccess/Events/Colony/TrappedDuplicantAlertPatch.cs:25-35` updates `_trappedByWorld` on every check, even while the mod is off. The raise is dropped by `EventDispatcher.Raise`, because `Loading` is true while the mod is off.
- 1.8.2: `OniAccess/Patches/TrappedDuplicantAlertPatch.cs:23-24` at `v1.8.2` returned before touching its state while the mod was off or the gate was closed. The first check afterwards therefore saw the change and announced it.
- What the player loses: after switching the mod back on, a walled-in duplicant goes unannounced until it is freed and trapped again. The notification tracker re-announces what stands when the mod comes back on (`NotificationTracker.cs:36-38`); this alert does not.
- Severity: lost (only across switching the mod off and on)
- Suggested fix: skip the state update while `!ModToggle.IsEnabled`, or clear `_trappedByWorld` when the mod is switched on.

## Differs

### 7. Following says a new errand only when its text differs from the last one, and without its progress

- Area: M4, following (the mod's follow and the game's Follow Cam)
- New code: `OniAccess/Map/Extras/Tracking/Following.cs:24-26, 146-150`. It compares the errand's text, not the chore, and passes `progress: false`.
- 1.8.2: `OniAccess/Handlers/Tiles/DupeNavigator.cs:212-220` on `main`, and `legacy/OniAccess/Handlers/Tiles/BotNavigator.cs:179-187`. Every `BeginChore` was spoken, with "N%" for a duplicant. See `parity-M4.md:40`.
- What the player hears differently: a duplicant digging tile after tile says "Dig" once, then nothing. A resumed errand no longer says how far along it is. The only change M4 listed as deliberate is the 10-second limit on repeated status lines.
- Severity: differs
- Suggested fix: skip only when the same `Chore` object begins again (remember the chore, not its text).
- T1 (item 4): inconclusive on the digs (low oxygen interrupted the test; "Dig" was said once for 2 tiles dug, but two duplicants share the name). A probe on `ChoreDriver.SetChore` showed every chore with its own id and none set twice, so the reason in the code comment was not observed.

### 8. The germ area scan averages over cells, not over germ sources

- Area: M4, the big cursor's area scan in the germ overlay
- New code: `OniAccess/Map/Extras/AreaScan/DiseaseAreaScanner.cs:26-46` with `OniAccess/Game/GermSources.cs`. It sums every source on a cell into one tally, then divides by the number of cells that carry the germ.
- 1.8.2: `OniAccess/Handlers/Tiles/AreaScan/DiseaseAreaScanner.cs:17-56` on `main`. Every source (the cell, the building, each item, each pipe) added one to the divisor. See `parity-M4.md:120`.
- What the player hears differently: a larger number wherever a cell has more than one source. A cell of polluted water with 1,000 germs under a pipe carrying 1,000 read "1,000" in 1.8.2 and reads "2,000" now.
- Severity: differs
- Suggested fix: count one per source again (`GermTally` keeps a source count per germ type), or have the owner accept the per-cell average and record it.

### 9. Disinfect's confirm line ends in "at priority" with nothing after it

- Area: M1, the disinfect tool
- New code:
  - `OniAccess/Map/Tools/DragToolMode.cs:274-287`: the priority is "" when `TakesPriority` is false.
  - `:83`: `TakesPriority` reads whether the game shows the priority buttons, and the game's `DisinfectTool` never does.
  - `OniAccess/Strings/ToolsStrings.cs:35`: `CONFIRM_DISINFECT` is "marked {0} for disinfection at priority {1}".
- 1.8.2: `OniAccess/Handlers/Tools/ToolHandler.cs:615-627, 788-793` on `main` gave disinfect a priority.
- What the player hears: "marked 3 for disinfection at priority", an unfinished sentence, after every disinfect. For the same reason, the tool's opening line drops its priority and the digit keys say "no priority". Those two are true, since the game always makes disinfect chores at priority 5. No ruling covers any of the three.
- Severity: differs
- Suggested fix: give disinfect a confirm line without the priority (a new key, leaving the old key's English alone), and record the other two changes.

### 10. The material picker in the info panel lost its order, its word for low stock, and its starting place

- Area: M2, the info panel (I) material choice
- New code: `OniAccess/Map/Building/BuildInfoScreen.cs:65-66`, through `OniAccess/UI/Controls/MaterialPanelNodes.cs:88-94` (the game's own order) and `:138-159` (the label).
- 1.8.2: `legacy/OniAccess/Handlers/Build/MaterialPickerHandler.cs`:
  - `:101-146`: materials with enough stock first, then the rest marked ", insufficient".
  - `:51-52` and `:149-168`: focus started on the chosen material.
- What the player hears differently:
  - Materials the colony lacks enough of are mixed in with usable ones.
  - Low stock is called "unavailable", while the placement summary calls the same condition "insufficient".
  - The player must hunt for the "selected" line.
- Severity: differs
- Suggested fix: order the slot's lines with sufficient stock first, start focus on the selected toggle, and say "insufficient" for `!enoughMass` (an option on K1's `MaterialSlot`).

### 11. W in Spaced Out refuses while only one world is discovered

- Area: K3, the world list
- New code: `OniAccess/Map/Cursor/WorldListScreen.cs:37`. `Rows().Count < 2` refuses with "only one world".
- 1.8.2: `OniAccess/Handlers/Tiles/TileCursorHandler.cs:919-923` on `main` opened the list whenever Spaced Out was on. `WorldSelectorHandler.cs:107-133` read each world's type, diagnostic opinion and status line.
- What the player loses: until a second world is discovered, there is nowhere to hear the start world's opinion and status line. The refusal outside Spaced Out is correct.
- Severity: differs
- Suggested fix: refuse only outside Spaced Out, and open a list of one row.
- T1 (item 6): on fixture-spacedout-dlc the list has 3 rows, the asteroid and two rocket interiors, so a rocket counts as a world. A fresh Spaced Out start was not tried; until the first rocket, a colony with one discovered asteroid gets the refusal.

## Minor

### 12. The sweep readout drops "Loose" and "Bottled"

- Area: M1
- New code: `OniAccess/Map/Tools/Sections/SweepToolSection.cs:27-29` names each item with `KSelectable.GetName()` and claims it.
- 1.8.2: `SweepToolSection.cs:12-38` on `main` claimed nothing, so the debris section named the item through `DebrisNameHelper`.
- What the player hears: "Water" for a bottle of water. In the Temperature overlay, the item's temperature is no longer read.
- Severity: minor
- Suggested fix: use `DebrisNameHelper.GetDisplayName` in the sweep section.

### 13. The attack and capture readouts drop "ready to shear"

- Area: M1
- New code: `OniAccess/Map/Tools/Sections/AttackToolSection.cs:20` and `CaptureToolSection.cs:18` claim the critter. `OniAccess/Map/Cursor/Readout/Sections/EntitySection.cs:31-36` skips claimed critters, and it is the only place that says "ready to shear".
- 1.8.2: the tool sections on `main` claimed nothing, so the entity section still read "{critter}, ready to shear".
- What the player hears: the critter without its shear state, while aiming the capture tool at a ranch.
- Severity: minor
- Suggested fix: add the `IShearable` check to the two tool sections.

### 14. Copy settings closes silently after a refused Enter

- Area: M1
- New code: `OniAccess/Map/Tools/ArmedToolMode.cs:101-106` says "no matching building" and leaves without "done".
- 1.8.2: `legacy/OniAccess/Handlers/Tools/CopySettingsHandler.cs:114-124` queued "done" after every Enter.
- What the player hears: no sign that the tool closed. A refusal on Space leaves the tool open, so after a refusal the player cannot tell which state they are in.
- Severity: minor
- Suggested fix: queue `TOOLS.DONE` in the no-target branch too.

### 15. A one-material building has no info panel line naming its chosen material

- Area: M2
- New code: `OniAccess/UI/Controls/MaterialPanelNodes.cs:57-60, 107-117`. A single slot's header is "Select Refined Metal:, 400 kg"; the chosen material is added to the header only for groups with several slots.
- 1.8.2: `legacy/OniAccess/Handlers/Build/BuildInfoHandler.cs:279-322` had one row per slot, such as "Refined Metal: Copper, 400 kg, insufficient".
- Severity: minor
- Suggested fix: add the chosen material, and "insufficient" where it applies, to the single-slot header.

### 16. Build categories with nothing researched are listed, and open to silence

- Area: M2
- New code: `OniAccess/Map/Building/BuildMenu.cs:34-44`
- 1.8.2: `legacy/OniAccess/Handlers/Build/BuildMenuData.cs:126-127` skipped empty categories.
- What the player hears: early in a colony, several category names that say nothing when opened. This was deliberate in commit 505a1eb2, to match the plan screen, but no ruling or status line records it.
- Severity: minor
- Suggested fix: record it as intended, or restore the skip.

### 17. Enter on a blocked cell with no line start says "invalid", not "obstructed"

- Area: M2, utility lines
- New code: `OniAccess/Map/Building/Placement.cs:525-526, 546-548`
- 1.8.2: `legacy/OniAccess/Handlers/Build/BuildToolHandler.cs:589-594` said "obstructed", which Space still says.
- Severity: minor
- Suggested fix: test the cell with `CheckValidPathPiece` first, and refuse with "obstructed".

### 18. Alt+PageDown on an item that has vanished says "gone" and stays stuck

- Area: M3
- New code: `OniAccess/Map/Scanner/Core/ScanNav.cs:517-518`
- 1.8.2: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerNavigator.cs:247-269, 396-466` pruned the item silently and moved on to the next.
- What the player hears: a refusal with "gone", repeated on every Alt+PageDown until PageUp or PageDown is pressed. The Home and End ruling does not cover this key.
- Severity: minor
- Suggested fix: land on the neighbouring item's first instance, as `CycleItem` does.

### 19. Backslash on the tracked entity's own cell no longer sets the Backspace return point

- Area: M4
- New code: `OniAccess/Map/Extras/Tracking/Tracking.cs:128-131` selects the entity and returns before `ReturnPoint.Arm` at `:134`.
- 1.8.2: `legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:570, 694-696` always set the return point. See `parity-M4.md:21`.
- Severity: minor
- Suggested fix: record it as intended (it is arguably better), or set the return point as 1.8.2 did.

### 20. A doubled word is dropped from errand lines

- Area: M4
- New code: `OniAccess/Map/Extras/Tracking/TrackedLines.cs:63-65` leaves out the target when its name equals the chore type ("Dig", not "Dig, Dig").
- 1.8.2: `DupeNavigator.cs:298-299` on `main`
- What the player loses: nothing. It is reported only because it changes a spoken line without a record.
- Severity: minor
- Suggested fix: a line in `changes.md`.

### 21. The disinfect slider and its number field are two lines

- Area: M4
- New code: `OniAccess/Map/Extras/DisinfectPanel.cs:67-68`
- Rule: `rulings.md`, "Decided by the owner": a slider and its number field are one line. 1.8.2 had them separate.
- Severity: minor
- Suggested fix: use `b.SliderWithField`.

### 22. An unexplored cell can now say more than "unexplored"

- Area: K3, cell readout
- New code: `OniAccess/Map/Cursor/Readout/TileReadout.cs:76-81, 101`. Sections marked `SectionVisibility.Always` run in the fog: `Map/Tools/Sections/SelectionSection.cs:9`, `Map/Building/Readout/LineSections.cs:12`, `ExtentSection.cs:11, 23`.
- 1.8.2: `OniAccess/Handlers/Tiles/TileCursor.cs:318-319` at `v1.8.2` said only "unexplored". See `parity-K3.md:84`.
- What the player hears: "unexplored, selected", or a build's extent, during a tool or build. Nothing hidden leaks, because these sections read the player's own selection and plan.
- Severity: minor
- Suggested fix: record it as intended.

### 23. The big cursor's size carries over into the next colony

- Area: K3
- New code: `OniAccess/Map/Cursor/TileCursor.cs:277-292` resets the return point, room and biome for a new game, but not `CursorSize`. `CursorSize.cs:111-114` is reset only when the module is disposed.
- 1.8.2: `TileCursorHandler.cs:223-247, 268-287` on `main` made a new cursor at 1 by 1 for each game.
- What the player hears: the first arrow in the next colony moves by 9 or 21 cells and reads an area summary, with nothing said about the size.
- Severity: minor
- Suggested fix: reset `CursorSize` beside `ReturnPoint.Clear()` in `TileCursor.Enter`.

### 24. The coordinate mode setting's values say "off", "append", "prepend"

- Area: K3
- New code: `OniAccess/Map/Cursor/CursorSettings.cs:50-55` uses `CONFIG.MODE_OFF`, `MODE_APPEND` and `MODE_PREPEND`.
- 1.8.2: `ConfigHandler.cs:252-268` on `main` used `TILE_CURSOR.COORD_OFF`, `COORD_APPEND` and `COORD_PREPEND` ("coordinates off", and so on). Those three keys (`OniAccess/Strings/MapCursorStrings.cs:10-12`) now have no caller, and they are on no D1 list.
- Severity: minor
- Suggested fix: use the three `COORD_*` strings, or list them for D1.

### 25. Arrow keys with an extra modifier now do nothing

- Area: K3
- New code: `OniAccess/Input/KeyboardBinding.cs:61` requires an exact modifier match. The bindings are at `OniAccess/Map/Cursor/CursorRegistration.cs:24-47`.
- 1.8.2: `TileCursorHandler.cs:367-441` on `main` checked modifiers loosely, so Ctrl+Shift, Ctrl+Alt and Alt+Shift with an arrow still skipped.
- What the player hears: nothing, for a skip pressed with Shift still held.
- Severity: minor
- Suggested fix: none needed, unless the owner wants the loose chords back as second bindings.

### 26. A key that leaves the cursor where it is no longer replays the cell's sounds

- Area: A1, with K3, M3 and M4
- New code: no move raises no `Moved` event, so `OniAccess/Audio/LandingAudio.cs` plays nothing.
- 1.8.2: `UpdateAudioForCell` ran after every key in `TileCursorHandler` on `main`.
- Affected keys: a skip at the world edge, H or a bookmark with nothing set, scanner Home with nothing chosen, Backslash on the target's own cell, and an auto-move onto the cursor's own cell. They are silent apart from their spoken answer, where 1.8.2 replayed the footstep, the earcons, the shape tones and the flow tone.
- Severity: minor
- Suggested fix: keep it and add a line to `changes.md`.

### 27. Pipe shape tones changed at bridge ends

- Area: A1
- New code: `OniAccess/Audio/ShapeEarconPlayer.cs:38-50` walks the network's layers, which include LogicGate for automation, and skips a bridge that still has a `Constructable`.
- 1.8.2: `ShapeEarconPlayer.cs:210-221, 245-248` on `main`
- What the player hears: an extra tone at automation bridge ends, and none for planned bridge ends. This now matches the spoken shape, but nothing records the change.
- Severity: minor
- Suggested fix: record it as intended.

### 28. A duplicant freed right after a load is announced as trapped and never as freed

- Area: E1
- New code: `OniAccess/Events/EventGroups.cs:50-51`. `DupeTrapped` is held at load and `DupeFreed` is not, and the dispatcher drops events that are not held (`EventDispatcher.cs:61`).
- 1.8.2: `TrappedDuplicantAlertPatch.cs:23-24` at `v1.8.2` compared states only once the gate opened.
- What the player hears: "{name} is trapped" for a duplicant freed within the first second of running, with nothing to correct it.
- Severity: minor
- Suggested fix: hold `DupeFreed` at load too, or drop a held trapped line whose world is no longer trapped.

### 29. Notifications standing at a load come about 2 seconds after the first unpause, and a short unpause says nothing

- Area: E1
- New code: `OniAccess/Events/Notifications/NotificationTracker.cs:154-165` waits 1 second after `Settling` ends. `Settling` itself needs one unbroken second of running (`OniAccess/Util/LoadGate.cs:69-80`), and the pipeline adds 0.2 seconds (`EventPipeline.cs:22`).
- 1.8.2: `Handlers/Notifications/NotificationAnnouncer.cs:62-75` (legacy) and `Util/LoadGate.cs:30-39` at `v1.8.2` spoke one second after the first unpause, even if the game was paused again.
- Severity: minor
- Suggested fix: drop the announcer's extra second after the gate, or count the gate's second from the first unpause, as 1.8.2 did.

### 30. Scanner network runs are keyed by the game's network id, which the game renumbers

- Area: M3, Networks and Automation wire runs, and the network groups under Warnings
- New code:
  - `OniAccess/Map/Scanner/Sources/NetworkSource.cs:87-99`: the key is `"net:" + type + ":" + networkId + ":" + prefab`.
  - `:98`: `_runOfCell` is keyed by cell alone, across all six rows.
  - `WarningSource.cs:132, 266, 271, 350, 354, 362`: the keys contain the network id.
  - `ScanNav.cs:282-291`: an instance is found again by its key, and otherwise by `Covers`.
- 1.8.2: `legacy/OniAccess/Handlers/Tiles/Scanner/GridScanner.cs:600-624` stored a run as a fixed list of cells. `ScannerNavigator.cs:300-317` sent Home to that run.
- Game: `UtilityNetworkManager.cs:82-99, 406-409`. On any change to a network type, every network of that type is cleared and its ids are handed out again.
- What the new code does: after the player builds or removes any wire, pipe, rail or tube, the remembered key can match nothing, or match a different run that now has the old id. Where a wire and a pipe cross, the `Covers` fallback can find the wrong row's run.
- What the player hears differently: Home jumps to another network of the same type, or says "gone" for a run that still exists. Alt+PageDown can continue on another network's instances.
- Severity: minor (not reproduced)
- Suggested fix: key a run by something stable, such as its lowest cell or the instance id of its first piece, and key `_runOfCell` by row and cell.
- T1 (item 3): not reproduced. On fixture-midgame, after a new Liquid Pipe network was built and the networks were rebuilt, Home went to the same run, and Alt+PageDown counted the new fifth network. The renumbering is real in the game's code, but in this case it kept the order. Left as a risk to check if a player reports a wrong jump.

## Must-not-lose quirks

Every quirk in the parts of `rewrite-must-not-lose.md` for these areas is still handled, or no longer applies, apart from findings 4 (the timelapse toggle for the disinfect panel) and 6 (the trapped state while the mod is off). Ones that no longer apply:
- The overlay subscription retry: `OverlayScreen.GetMode` is safe to call before the screen is ready.
- 1.8.2's fog leak in neighbour scans (ports, bridge middles, tube links, joint plates) is now closed.

## Legacy files

Only files still under `legacy/` that `legacy-owners.md` or `rulings.md` give to these areas.

Safe to delete (fully carried):
- `legacy/OniAccess/Handlers/Tiles/Overlays/OverlayProfileRegistry.cs`
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/ToolProfileRegistry.cs` (the mechanism is in `Readout/ToolProfiles.cs`, the drag tools in M1's registration, the build composers in M2's)
- `legacy/OniAccess/Handlers/Build/ActionMenuHandler.cs`
- `legacy/OniAccess/Handlers/Build/FacadePickerHandler.cs`
- `legacy/OniAccess/Handlers/Tools/MoveToLocationHandler.cs`
- `legacy/OniAccess/Handlers/Tools/PlaceToolHandler.cs`
- `legacy/OniAccess/Handlers/Tools/ToolFilterHandler.cs`
- `legacy/OniAccess/Handlers/Tools/ToolPickerHandler.cs` (dropped by ruling)
- `legacy/OniAccess/Handlers/Sandbox/SandboxParamMenuHandler.cs`
- `legacy/OniAccess/Handlers/Sandbox/SandboxSelectorHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryEditorHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryManagerHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/GridScanner.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/GridUtil.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/IScannerBackend.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScanEntry.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerSnapshot.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/UnionFind.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/NetworkLayerConfig.cs`
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/OrderRouter.cs` (marked "carry" but never moved; `Game/Orders.cs` and `Sources/OrderSource.cs` cover it)
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/TileRouter.cs`
- `legacy/OniAccess/Handlers/Tiles/SearchInputHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/BotNavigator.cs`
- `legacy/OniAccess/Handlers/Tiles/ExternalFollowListener.cs`
- `legacy/OniAccess/Handlers/Tiles/EntityPickerHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs`
- `legacy/OniAccess/Handlers/Tiles/GameStateMonitor.cs`
- `legacy/OniAccess/Handlers/Notifications/NotificationAnnouncer.cs`
- `legacy/OniAccess/Handlers/Notifications/NotificationMenuHandler.cs`
- `legacy/OniAccess/Handlers/Notifications/NotificationSubmenuHandler.cs`
- `legacy/OniAccess/Handlers/Notifications/MessageDialogFrameHandler.cs` (carried by S4 in `Screens/FrontEnd/MessageDialogScreen.cs`)
- `legacy/OniAccess/Patches/ScreenLifecyclePatches.cs`, for these areas (E1's only piece, the `KModalButtonMenu.Unhide` guard, was carried by S4)
- `legacy/OniAccess.Tests/Program.cs`, for these areas (the readout tests have moved)

Partly carried:
- `legacy/OniAccess/Handlers/Build/MaterialPickerHandler.cs`: the order, the word "insufficient" and the starting focus (finding 10).
- `legacy/OniAccess/Handlers/Tools/CopySettingsHandler.cs`: "done" after a refused Enter (finding 14).
- `legacy/OniAccess/Handlers/Tiles/DisinfectSettingsHandler.cs` (M4's by ruling; `legacy-owners.md` still says M1): surviving the timelapse overlay toggle (finding 4).
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerNavigator.cs`: the silent prune on Alt+PageDown (finding 18).

Reference only, shared:
- `legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs`. The parts of K3, M1, M3, M4, A1 and E1 are carried: keys, overlay changes, the I key, tool modes, the follow ticks, the scanner keys, the notification set-up and the load gate tick. The gaps are findings 23, 25 and 26. No objection to deleting it once those are settled.

Already moved out of `legacy/` and checked against `main`: all 15 files under `Audio/`, the readout `Sections/`, `GlanceComposer`, `Conduit/`, `TileCursor.cs`, `WorldSelectorHandler.cs`, the `Skip/` folder, `GridCoordinates.cs`, and E1's patches. Nothing is missing from them beyond the findings above.

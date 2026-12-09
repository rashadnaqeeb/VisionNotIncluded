# Probes for the tester

Questions the files cannot answer, collected by F2's readers per area, each phrased as a request for T1: what to set up, what to press, what to check. Unless a line says otherwise, a probe runs on the released 1.8.2 build. Paths are under `legacy/OniAccess/` unless given in full.

## F1, K1, X1

All on the released 1.8.2 Debug build unless stated. "Record" means: send the spoken lines from `/speech`, the `/gui` dump, and any log lines.

### Screen lifecycle (for F1's screen manager)

1. Screen stack at rest. Load the mid-game fixture. With nothing open, eval and record, for every entry of `KScreenManager.Instance.screenStack` (private): type name, `IsScreenActive()`, `gameObject.activeInHierarchy`, and the canvas group alpha when it has one. Repeat with each of these open in turn: details screen (select a building), priorities, vitals, consumables, research, skills, schedule, report, codex, resources browser (`AllResourcesScreen`), diagnostics browser, starmap or cluster map. Then close each and record again. Question: is each screen on the stack while shown, does it stay on the stack while hidden, and what does `IsScreenActive()` report while hidden.
2. Details screen hidden by `SetActive(false)`. Select a building, then close the details screen by opening the build menu or another management screen (the path that calls `RootMenu.CloseSubMenus`). Record whether `DetailsScreen` is still on the screen stack and what `IsScreenActive()` and `gameObject.activeInHierarchy` say.
3. Pause menu during save confirmation. Open the pause menu, press Save, wait for the save confirmation or file-name dialog. Record the screen stack with `IsScreenActive()` for `PauseScreen` and the dialog. Close the dialog and record again.
4. Main menu under the intro video. Can the first-launch Spaced Out intro video be shown again (a debug flag or the `VideoScreen` prefab played over the main menu)? If yes, record the screen stack while it plays, and whether `MainMenu` is active under it.
5. Load screen at boot. Launch to the main menu with at least one old-format save loose in the save folder if possible (else any). Record the screen stack: is `LoadScreen` on it and active before the player opens Load Game?
6. Minion select. Start a new game to duplicant selection. Record whether `MinionSelectScreen` is on the screen stack and `IsScreenActive()`, given that its `OnSpawn` never calls `base.OnSpawn`.
7. Colony summary re-open. Open the colony summary (retired colonies) from the main menu, close it, open it again. Record the screen stack both times and whether it is the same instance.
8. Supply closet screens. Open the supply closet, open the inventory, back out, open it again; open the outfit browser and the duplicant browser. Record the screen stack each time, and list which open screens are not `KScreen`s and so are not on the stack at all.
9. Error dialog. If there is a safe way to bring up `ReportErrorDialog` (a debug command), record how it appears relative to the screen stack. Otherwise answer only whether such a way exists.
10. Several instances. Are there ever two live instances of one screen class on the stack (two confirm dialogs, nested info dialogs)? Try deleting a save from the load screen, then cancel. Record the stack.

### Global keys and input routing

11. Help key while editing text. On the save screen's file-name dialog, press Enter on the name field to edit, then type Shift+/ (a question mark). Record: does the help list open, and does a "?" land in the field? Then press Escape and check the field. Same with F12. (Keyboard injection may not reach the text field; if `/input` cannot test this, say so and it goes to the owner.)
12. Ctrl+Shift+F12 with the game's debug mode. Is the game's debug mode on in the tester's setup? If yes, press Ctrl+Shift+F12 on the map: record whether the game's "Debug Trigger Error" fires as well as the mod toggle.
13. Mod toggle off. On the map, toggle the mod off with Ctrl+Shift+F12. Record speech, then press the game's pause key and an overlay key and check the game acts. Then check whether earcons or the flow tone still sound (owner check if audible only), whether the mouse stays locked to the old cursor cell, and whether the pause still sounds unmuffled. Toggle on and record what is spoken and the `/gui` stack. Repeat with the details screen open, and with duplicant selection open.
14. Type-ahead injection. On the main menu, send `/input` body `key L`. Record whether type-ahead reacts. The code says it cannot, since letters come from `Input.inputString`; confirm so the tester's notes can say how to drive type-ahead (eval on the search object, or a new `type` route).

### Settings screen

15. Left and Right on settings rows. Open Settings (F12), open the Tile Cursor Settings section, move to "Announce biome changes". Press Right, then Left. Record what is spoken and whether the value changed. Then move to "Tile cursor coordinate mode" and do the same. The code says Right is silent and Left goes back to the section list; README says Left and Right toggle.
16. Number rows. On "Footstep volume", press Right, Shift+Right, Ctrl+Right, Ctrl+Shift+Right and Enter; record each spoken value. Expected from code: steps of 0.01, 0.1, 0.25, 0.5, and Enter 0.01, displayed with two decimals.
17. Speech output row. Record the row's full spoken text under screen reader output on the Mac with VoiceOver (and with Macaw if installed): what name does Prism give its backend?

### Translations

18. Language codes. For each of the six shipped translations (es, fr, ko, pt, ru, zh), set the game's language (the three translation mods the owner has may be needed) and record `Localization.GetCurrentLanguageCode()` and the log line "Loaded translation from ..." or "No translation file found for language ...". Question: does every one of the six resolve to its `.po` by the code or the part before the first underscore?

### Key bindings screen

19. Baseline. Open Options, Key bindings. Record the spoken first row, then Tab through every category recording "category, first row". Enter on one row, record "Press a key for ...", press a key, record the re-spoken row. Then set the game to a non-English language and find an unbound action: record what is spoken (the code checks for empty or the literal "None").

### Dialog and options baselines

20. Options baseline. Open each options sub-screen (Audio, Graphics, Game, Data, Feedback, Credits) and record every item in order with Down, including what each slider and picker says. This is the parity baseline for the options redesign, since today's list comes from crawling the live hierarchy. Note any item whose label looks like an object name ("Always Play Music" from `alwaysPlayMusicButton`) or a title-cased missing-string key.
21. Graphics Apply. In Graphics options, change the resolution or full-screen picker and record whether "Apply" appears at the end of the list and what it says when pressed.
22. Confirm dialog baseline. Record the spoken lines for: quit to main menu from the pause menu; delete a save from the load screen; a mods screen warning (`InfoDialogScreen` or `CustomizableDialogScreen`) if one can be triggered; the patch notes screen if it can be shown. Note whether any dialog has a disabled button the mod leaves out.

### Speech (owner checks, audible only)

23. VoiceOver queueing. With speech output set to screen reader and VoiceOver running, trigger two queued lines in a row (open the help list: "Help" then the first entry). Does VoiceOver speak both, or does the second cut the first? This decides how the speech manager's queue must work on the Mac. Owner check: the tester's speech is muted.
24. Loadstar against the Mac stream. Once F1 has Loadstar's system voice, compare four short queued lines against today's streamed voice: gaps between lines, clicks at line edges, long lines over 200 characters spoken to the end, loudness against the game's music. Owner check.
25. Control silences the system voice. With speech output on the system voice, start a long line (open the help list on the map) and press Control alone. Owner check.

### Update check

26. Local install. On the tester's local (non-Workshop) Debug build with "Check for updates at launch" on, launch to the main menu and record the log lines starting "Update check:". Confirm whether the release feed is reachable from the rig and the tag compares. If the running version is older than the latest tag, record when "Your mod is out of date" is spoken relative to the main menu's own lines.

## K2

All of these can run on the 1.8.2 build with eval, before K2 writes code. Any mid-game fixture save works unless a step says otherwise.

### Show order and target

- Close the details screen. Select a building. In a postfix on `DetailsScreen.OnShow(true)`, log `DetailsScreen.Instance.target`, then log it again on the next frame. Expected from the source: null at show, the building one frame later or later in the same call. Repeat with a different building selected while the screen is already open: does the screen hide and show again (`OnCmpDisable` then `OnShow`), and what is `target` at that `OnShow`?
- With the same two selections, log `UserMenuScreen.selected` (find it under `DetailsScreen.Instance.UserMenuPanel`) at `OnShow` and one frame later. Is it still the previous object at `OnShow`?

### Side screen tabs

- Log the order of `DetailsScreen.sidescreenTabs` (each `type`) and the sibling order of their `tabInstance` objects. Is it Config, Errands, Material, Blueprints?
- Select a building with a Config side screen. Click the Material tab's `tabInstance` (a building that allows reconstruct, such as a tile), then click Config's. On the frame of the click and the next, log whether each Config `screenInstance` is `activeInHierarchy` and whether its labels hold text. Is anything readable on the frame of the click?
- Select a duplicant. Log which `SideScreenRef` entries have `tab == Errands` and their screen types. Is `MinionTodoSideScreen` the only one? Are there any other side screens outside the Config tab?
- Select a building with two or more Config side screens (a Smart Battery has a logic and a battery screen; a storage bin has several). Log the `sideScreens` list order of the active ones and their `GetSideScreenSortOrder` and sibling index. Do the two orders differ?

### Escape and close

- With the cluster map open (Spaced Out save), select an asteroid object so the details screen opens over it, disable the mod (Ctrl+Shift+F12), press Escape. Which closes: the details screen or the cluster map?
- Log `DetailsScreen.CloseButton.gameObject.activeInHierarchy` and `isInteractable` with a building selected. If live, signal a click on it: does the screen close and play the Back sound, as `DeselectAndClose` does?

### Main tab switching

- Select a duplicant. Click the game's `DetailTabHeader.tabs["DETAILS"]` `MultiToggle` (through the mod's click helper). Does the Properties panel become active with the duplicant as target, the same as calling `ChangeTab("DETAILS")`?

### Chores panel

- Select a building with pending errands (a fabricator with a queued order and no ingredients). Switch to the Errands main tab by clicking its toggle. On the first frame, without calling `BuildingChoresPanel.Refresh`, count the active children of `choreGroup`'s "EntriesContainer". Do this again after reopening the same building with the Errands tab already selected. Is the count ever 0 when chores exist?

### User menu

- Select a door. Log each `UserMenuScreen.buttonInfos` entry: `text`, `iconName`, `isInteractable`, and whether `buttonGo` is non-null, active and has a `KButton`. Signal a click on the Open/Close button's `KButton` (with `PlayPointerDownSound`). Does the door change state and the menu refresh, the same as calling `onClick`? After the click, are the old `buttonGo` objects destroyed?
- Find a disabled user menu button (for example Empty Storage on an empty storage bin, or Deconstruct on a building that cannot be deconstructed, if either is disabled rather than absent). Signal a click on its `KButton`: does the game refuse (no action, a sound)?
- Select a Smart Battery or any `CopyBuildingSettings` building with the details screen open and the mod disabled, press the game's Copy Settings key (Backslash by default). Does the game's own shortcut through `UserMenuScreen` start the copy settings tool?

### Priority

- Select a building that can be prioritised. Log whether the user menu's `PriorityScreen` object is active, and the `priority` of each of its basic buttons and of the emergency button. Click the button for 7 through its `KToggle`. Does `Prioritizable.GetMasterPriority()` become basic 7, and does `Priority_Tool_Confirm` play once?
- Set a building to the high class if any path in the current game allows it (the `button_toggleHigh` is hidden in the user menu). If none, say so; the old code treats high as 5.

### Biomes and storage groups

- Select an asteroid (world) in the Status tab. Compare the `worldBiomesPanel` row's description label `GetParsedText()` with `STRINGS.SUBWORLDS.{BIOME}.DESC`. Is the label still cut short in this build?
- Select a storage bin holding two kinds of the same category (for example sandstone and granite). Without calling `ManualTriggerOnExpanded`, are the group's `contentRows` empty? After calling it, does the group look expanded to a sighted player?

### Tooltips

- In a side screen with a control whose prefab ToolTip is disabled (the old fix 5ae17fa found these; any Config screen with a "MISSING.STRINGS" tooltip text), log the disabled ToolTip's text and confirm it is a missing key. Name the screen so S1 to S3 know where it appears.

## K3

Questions only the running game answers. All on the released 1.8.2 build unless marked otherwise. Paths are under `legacy/OniAccess/`.

### Overlays without a profile

- Set up: mid-game save, default view. Activate the Harvest tool, then cancel; activate the Prioritize tool, then cancel. Check the spoken lines: is "default view" spoken when each tool switches the game to its own overlay (`HarvestWhenReady`, `Priorities`), and again when it switches back? The registry names every unprofiled overlay "default view" (`Handlers/Tiles/Overlays/OverlayProfileRegistry.cs:39-43`; game `HarvestTool.cs:39`, `PrioritizeTool.cs:22`).
- Same save: in the Temperature overlay, switch the game's temperature sub-mode to heat flow (and to thermal conductivity if the legend offers it). Is any overlay change spoken, and does `OverlayScreen.GetMode()` stay `Temperature`? Eval `OverlayScreen.Instance.GetMode()` after each switch.

### World switch speech order (Spaced Out save with two asteroids)

- Press W, pick the other asteroid, Enter. Record every spoken line in order. The star wipe patch speaks the world name with interrupt (`Patches/WorldPatches.cs:33-45`), and the cursor's own world-switch line also interrupts once `activeWorldId` changes (`Handlers/Tiles/TileCursorHandler.cs:326-331`). Is the world name heard, or cut off by the cell line? How many frames pass between the two?
- Repeat with the game's own number hotkey for worlds, if bound, and from the starmap.

### Entities in one cell

- Sandbox save: put two duplicants on the same cell (move-to both to one tile and pause when they arrive). Arrow onto the cell. Are both names read? `EntitySection` reads only `Grid.Objects[cell, ObjectLayer.Minion]` (`Handlers/Tiles/Sections/EntitySection.cs:18-26`). Eval the Minion layer object and the list of `Components.LiveMinionIdentities` whose cell is that cell.

### Build preview in the readout

- Mid-game save: open the build menu, pick a plain Tile, move the cursor over an empty gas cell and over an existing tile. What does the cursor readout say? `SkipGrid` hides the preview the game parks in the tile layer for skips only (`Handlers/Tiles/Skip/SkipGrid.cs`); the building section does not (`Handlers/Tiles/Sections/BuildingSection.cs:20-35`). Is the preview read as an existing tile, or does the build tool profile cover it?

### Fog in neighbour scans

- Sandbox save: find a building with automation ports, or a radbolt building, whose body lies in unrevealed cells within 5 tiles of a revealed cell (a POI building at the edge of the fog works; the sandbox Reveal tool can open a corridor up to it). In the Automation and Radiation overlays, stand on the revealed cells next to the fog. Is any name or port from the unrevealed area spoken? The port scan reaches 5 cells without a visibility check (`BuildingSection.cs:412-471`).

### Tooltip capture timing

- Mid-game save, default view. Through the dev server, press Right and then I in the same frame, then in consecutive frames. Does I describe the new cell or the previous one? The capture is the last finished hover draw (`Handlers/Tiles/TooltipCapture.cs:17-21`).
- Open the details screen of a building, close it with Escape, and press I in the next frame. Does I read the cell's tooltip, or "no tooltip" because no hover card was drawn while the screen was open?

### Mouse lock in menus

- Mid-game save: open a management screen (Vitals) and a side screen. Eval `KInputManager.isMousePosLocked` and `lockedMousePos` while each is open, and after closing. Today `MousePointerSync` moves the lock to the focused widget and restores it (`Input/MousePointerSync.cs`). With that gone in the rewrite, the question is whether the game's hover sounds or hover card fire in menus when the lock stays on the map cell; record whether hover sounds play while arrowing in a menu with footstep earcons on (`Patches/HoverSoundPatches.cs` silences them only while the lock is set).

### Lock zoom

- Mid-game save with "Lock zoom level" on: zoom the camera out with the game's zoom keys, then press an arrow. Eval `Camera.main.orthographicSize` before and after. Is it 10 after the move (`TileCursor.cs:436-437`)? With the setting off, is the zoom kept?

### Camera pan arrival

- Mid-game save: open a notification that focuses the camera on a cell of the same world (for example a stress alert on a duplicant). Record the spoken lines. Is the cell spoken once when the pan ends (`TileCursor.cs:279-285`), and does the cursor end on the notification's target (`Handlers/Notifications/NotificationActivator.cs:83`)? Are earcons played for the new cell (today the same-world notification jump does not call the audio update)?

### Timelapse

- Mid-game save with timelapse screenshots enabled in the game options: let a cycle end while the cursor is away from the Printing Pod, in the Temperature overlay. Record spoken lines and the cursor cell before and after. Expected today: no overlay announcement, no world switch line, cursor unchanged (`TileCursor.cs:250-260`; `TileCursorHandler.cs:295-296`).

### Status filter id

- Mid-game save: build a Critter Trap (reusable trap) and leave it unarmed. In the default view and in the Crops overlay, arrow onto it. Is the "needs arming" status spoken in each? Expected today: spoken in the default view, missing in Crops, because `StatusFilter` lists "TrapNeedsArming" while the game's id is `CREATURE_REUSABLE_TRAP.NEEDS_ARMING` (`Handlers/Tiles/Sections/StatusFilter.cs:74`).

### World edge in a rocket interior

- Spaced Out save with a built rocket: switch to the rocket interior, walk the cursor to each edge with arrows and with Ctrl+Arrow. Is "Negative" heard at the interior's edge, and does a skip end on "map edge" rather than leaving the interior? (`TileCursor.cs:386-416`)

## S1

All on the 1.8.2 build unless said otherwise, speech muted, lines read from `/speech`. "Open the Configuration tab" means select the building, open its details, and move to the side screen section. For each, report every line heard while pressing Down from the section's first item to its last, then what the step asks.

### One eval for the whole family

1. With a save loaded (base game, then Spaced Out), for every `BuildingDef` prefab, call `IsValidForTarget(prefab)` on each of the 30 S1 side screen instances in `DetailsScreen.Instance`'s side screen list, and list the prefab ids each returns true for. Confirms the "Shown for" lists, and that IntSlider, DualSlider and NToggle match nothing and MultiSlider only the debug light generator.
2. In the same eval, list each S1 screen's `SidescreenTabTypes` from `DetailsScreen.sideScreens`. The old code reads only the Configuration tab; any S1 screen registered under another tab was never read.

### Sliders

3. Atmo Sensor: Down through the section. Then on the slider press Right once, Shift+Right once, Ctrl+Right once. Report each line, the sensor's `Threshold` after each, and whether the number field line repeats the units.
4. Atmo Sensor: on the Above and Below picker press Right. Report the picker line and which description is appended.
5. Liquid Meter Valve and Conveyor Meter: Down through the section; press Right on the slider; report the line and `LimitValve.Limit` before and after.
6. Gas Valve and Liquid Valve: press Right, Shift+Right; report lines and `Valve.DesiredFlow`.
7. Storage Bin: Down through the section; report the slider's label and value, whether `slider.wholeNumbers` is true, and the line after one Right.
8. Smart Battery: Down through the section. On the activate (low) slider press Left until it reaches the deactivate value, then once more. Report the lines and whether the last press was silent.
9. BUFFER Gate: report the slider and number field lines, and the line after Right. Space Heater: the same.
10. Timer Sensor in seconds mode, then after pressing the mode button (cycles mode): Down through the section in each mode. Report slider lines and values, and what the mode button says.
11. Cycle Sensor: Down through the section; press Right on the first slider. Report the slider line before and after (is its label the percent value label or the header).

### Toggles and checkboxes

12. Automated Notifier, freshly built: Down through the section. Report the type picker line. Press Enter on the pause toggle; report the line spoken and `LogicAlarm.pauseOnNotify`. Do the same for zoom. Report whether pause and zoom were merged into one picker.
13. Signal Counter: Down through the section. Report which buttons are listed (increment, decrement, mode, reset), and the advanced mode line after Enter.
14. Switch, while unpaused: press Enter once; report the line and `ToggledOn()`. Pause, press Enter; report the line, `ToggleRequested` and `ToggledOn()`; unpause and report `ToggledOn()`. Then wire a Power Shutoff to automation and confirm no switch section appears.
15. Same Switch with the mod disabled through the mod toggle: does the game's own Return polling toggle it.
16. Conveyor Loader: the "Allow Manual Use" line before and after Enter, and `Automatable.GetAutomationOnly()`.
17. Critter Drop-Off: the auto-wrangle line before and after Enter.
18. Liquid Tepidizer: the turbo mode line before and after Enter; report `toggle.states.Length`.

### Pickers and rows

19. Pneumatic Door: the picker line; press Right twice. Report each line, `CurrentState` and `RequestedState`, and the description text.
20. Ice Maker: the picker line and the line after Right.
21. Spice Grinder: the picker and description lines, before and after Right.
22. Space Scanner, base game with a rocket built, and Spaced Out with a rocket: the picker line and members.
23. Automation Receiver (Spaced Out) with two Automation Broadcasters on different worlds: Down through the section. Report how a row reads and whether range and world are heard. Remove all broadcasters and report the section.
24. Ribbon Reader: Down through the rows; Enter on bit 3; report the lines.
25. Radbolt Generator (Spaced Out): Down through the direction, slider and progress sections. Report the section headers (the progress bar's title in particular) and whether the progress line carries a tooltip.

### Buttons and checklists

26. Rover's Module (Spaced Out) on a rocket: report the button line, and the line when the button is disabled.
27. Fossil dig site placed with the sandbox story trait tool: report the description, group and item lines.

## S2

All on the 1.8.2 build unless noted. Base game unless noted.

1. TagFilterScreen never shows. Place a Storage Bin, select it, open the details screen. Eval: list `DetailsScreen.Instance.sideScreens` with each entry's prefab type and whether its `screenInstance` exists and is active. Check whether any entry's prefab is a `TagFilterScreen`, and whether any `TagFilterScreen` instance is active. Same check for `RoleStationSideScreen`.
2. Which tab hosts each S2 screen. From the same list, report the `tab` value of the entries for `OwnablesSidescreen`, `BionicSideScreen`, `MinionTodoSideScreen`, `AssignableSideScreen`, `AccessControlSideScreen`, `ComplexFabricatorSideScreen`, `TreeFilterableSideScreen`, and how many entries there are of `FilterSideScreen` (expected two: `isLogicFilter` false and true).
3. Planter mutation options (Spaced Out save with at least one mutated seed discovered, sandbox allowed). Place a Farm Tile, select it, choose a plant that has a discovered mutant. Report what the 1.8.2 Configuration tab speaks for the mutation options: how many are reachable, and their labels and states. Eval: the child count of `PlanterSideScreen.mutationContainer` and the `CurrentState` of each `subspeciesToggles` key. Expected from the code: only the first option is reachable.
4. Receptacle entry labels at walk time. Place a Pedestal and a Planter Box. Open the Configuration tab and report every entry spoken in each category, then eval each `ReceptacleToggle.title.GetParsedText()` and `.text`. Check whether any entry is missing from speech while present in `entityToggles`, and whether `Player.log` has "blank label ... (ReceptacleToggle)" warnings.
5. Receptacle reading order. On the Pedestal with nothing chosen, then with an item chosen (awaiting delivery), then occupied: report the full spoken order of the Configuration section (subtitle, description, button, categories, occupant name, descriptor lines).
6. Access control EmptyRow. Place a Pneumatic Door in a colony with no Bionic duplicants (Bionic Booster Pack save) and the robots section opened. Eval: for each section content, list children with their active state and whether they have a `HierarchyReferences`. Report what 1.8.2 speaks inside an empty section.
7. Access control rotation. Build a Pneumatic Door rotated to horizontal. Eval: `GetComponent<Rotatable>()` on it (null or not) and `Building.Orientation`. In 1.8.2, set one duplicant to custom and block "passing from bottom to top". Order that duplicant to move up through the door and check it refuses; then down and check it passes.
8. Flat tag filter and ammunition rows. Build a Meteor Blaster. Report what 1.8.2 speaks for the ammunition screen and the target selection screen: the header line and each row. Eval for one row: the sibling order of `Label`, `Icon`, `Toggle` under the row, the `Toggle`'s `states.Length`, and `headerLabel.text` on `MissileSelectionSideScreen` (never set in code). Then toggle Blastshot off and check whether the target selection screen disappears and what is spoken.
9. Suit dock timing. Build an Atmo Suit Dock. On 1.8.2, press "Request suit" (or the initial config button) and report the line spoken right after the press. Check whether it already names the new state ("Cancel request").
10. Storage filter All toggle timing. Storage Bin, Configuration tab: press Enter on All. Report the line spoken after the press and whether it matches the new state.
11. Bionic slot routing (Bionic Booster Pack save). Select a Bionic duplicant. Check that `BionicSideScreen.ownableSidescreen` is not null after the screen spawns. Press a booster slot and report which screen opens (`OwnablesSecondSideScreen`) and what 1.8.2 speaks. Repeat with the details screen opened on a Bionic duplicant first in a fresh session (to see whether spawn order changes `ownableSidescreen`).
12. Recipe queue close. Microbe Musher, open a recipe's queue. Is there a close button on the secondary side screen (`DetailsScreen.sideScreen2`)? Eval its children. Report `sideScreen2Title.text`.
13. Recipe queue wrap. Microbe Musher, a recipe at queue 97: in 1.8.2 press Ctrl+Right (10 steps). Report the count after and the sound heard (expected: passes through Forever to 6 with the move sound, not the boundary sound).
14. Pajama Cubby. On a save with the Gravitas facility (or spawned with sandbox or eval), select the Pajama Cubby and report what 1.8.2 speaks; press Enter on an item row and confirm nothing changes.
15. Storage Tile with nothing discovered. On a fresh colony, place a Storage Tile and report the 1.8.2 speech. Then discover one item and check the list rebuilds while the screen is open.

## S3

Run on the 1.8.2 Debug build unless a probe says otherwise. "Dump" means the `/gui` dump of the details screen's side screen panel plus the lines spoken while moving through the Configuration tab.

### Spaced Out save with a built rocket on a Rocket Platform

1. Side screen tabs and order. Select a Spacefarer Module, then a Rocket Control Station inside it, then the Rocket Platform. For each, list which side screen classes are active and under which details tab (Config, Errands, Material, Blueprints), in the game's on-screen order. Check: every S3 rocket screen is on the Config tab, and the on-screen order matches `GetSideScreenSortOrder()` descending.
2. Launch button. With the rocket not ready, then ready with a warning (for example no crew), press the launch button once and read it again; press again. Report the label and tooltip after each press, and whether the old mod spoke the new label without re-reading.
3. Landing pad dropdown. Build two Rocket Platforms on the destination asteroid, make one unusable (for example too short for the rocket). Open the rocket's destination screen. Report the old mod's spoken line for the pad item. Then, by eval, open `launchPadDropDown` (`openButton` click) and dump its rows under `ssOverlayCanvas`: row labels, `button.isInteractable`, tooltips. Does clicking a row with `KButton.SignalClick` select the pad?
4. Clear destination button. On the destination screen, what does the old mod say for the clear destination button: its own label or the screen title fallback? Dump the button's child LocText text.
5. Rocket Platform waiting rows. With two rockets in flight targeting this asteroid, select the platform. Report the old mod's item list: are craft names and Land buttons separate items, in what order?
6. Self-destruct. Rocket in space: press the self-destruct button once, report the new label and what the old mod spoke. Do not press twice on a save you need.
7. Pilot and crew with a Robo-Pilot Module and a pilot duplicant: report the info line spoken.
8. Crew assignment secondary screen. Press edit crew. Toggle a duplicant. Report: rows spoken, whether the off-world group appears with a duplicant on another asteroid, and whether the row order changes after a toggle (`identityRowMap` reuse).
9. Rocket module picker. Press Add module. Report the opening line, a not buildable module's line, choosing a material the colony lacks (sound and line), and the line after Build (does the picker reopen and replace?).

### Spaced Out, in flight (select the rocket on the cluster map)

10. Flight utility. Rocket with two Rover's Modules (or Orbital Cargo Modules): report the numbered group names. Assign the same duplicant to both through the old mod's Left and Right. Does the game accept it? Then open the game's dropdown on the second module by eval and report whether that duplicant's row is disabled.
11. Cargo collector and Drillcone. Rocket with a Research Module and a Drillcone at a POI. Report the spoken lines for both screens when the rocket is selected on the cluster map and when the module is selected through the rocket interior. Do the gathering texts change while open?
12. Starmap Location Sensor. Build one in a rocket interior or on an asteroid. Report the old mod's items: are the world names attached to their toggles, and what state words are spoken? Dump one row's hierarchy (children order of `Label`, `Icon`, `Toggle`).
13. Interplanetary Launcher. Report the slider's spoken label (which LocText it borrowed), the value format, and the number field's label and unit. Does typing into the field work, and does `numberInput.Activate()` in `SetTarget` take keyboard focus?

### Base game save

14. Printing Pod, while printables are not available: report the old mod's lines for the Configuration section. Is the time until the next printing spoken anywhere? Dump `viewImmigrantsBtnText.text` and the immigrants button's tooltip. Then by eval confirm `Traverse.Create(screen).Field<LocText>("timeLabel").Value` returns null without throwing.
15. Printing Pod not operational (sandbox: break or disable it if possible): is the Printing Pod side screen hidden by the game?
16. Command Capsule on a base game rocket: report each launch condition line. Find a condition in Warning state (orange) and report what the old mod said for it.
17. Artwork. Paint a Blank Canvas, select it. Report the style list, Apply's spoken label and the game's own text on `applyButton`, Clear's label. Press Apply: does the details screen close?
18. Great Monument part: report the style list and the flip button label.
19. Pixel Pack: report the palette count and the spoken names of the last three swatches of the pastel row.
20. Geotuner with one studied and one unstudied geyser: report each row's line, then press the unstudied geyser's row: is anything spoken or heard?
21. Ordinary door (Pneumatic Door): does the Configuration tab contain anything from `SealedDoorSideScreen`? Then a sealed Gravitas door: report the label and button.
22. Telescope (base game): report the analysis target line and button.
23. Research Station: report the description line with an active research using two research types.
24. Meteor Blaster during Demolior (Prehistoric Planet Pack, base game): report the two lines; wait one cycle with the screen open and read again. Do the values change?

### Bionic Booster Pack and Frosty Planet Pack

25. Remote Controller with two docks: report rows and "selected".
26. Geothermal Heat Pump (repaired): report the related entities rows and whether a row's label carries the selected entity in bold markup in the spoken text.

### Debug and story

27. Instant build mode on: select any building. Report the Auto Plumber buttons' spoken labels.
28. Printerceptor (Hijacked Headquarters story trait): report the lines while locked and after the passcode is unlocked.
29. Neural Vacillator idle, working, and consumed: report what the Configuration tab says in each state (is the section absent when idle?).
30. A Gravitas lore object (desk or computer): report the button label and whether it is disabled after use.
31. Artifact Analysis Station after analysing an artifact: press the row. Which screen opens, and does the mod read it?

## S4

Each is a question the source cannot settle. Most can run on the 1.8.2 Debug build with `/gui` and eval.

### Finding screens

- MinionSelectScreen on the screen stack. Start a new game through to duplicant selection. Dump `KScreenManager`'s screen stack. Is `MinionSelectScreen` on it, and does `IsActive()` return true? Its `OnSpawn` skips the base, so `Activate` may never run.
- LoadScreen at the main menu. Launch to the main menu without opening Load. Is `LoadScreen.Instance` on `KScreenManager`'s stack, and what do `IsActive()` and `gameObject.activeInHierarchy` return? Repeat with an old-format save loose in the save root so the migration panel shows.
- Intro video over the main menu. On a fresh profile (first-launch intro), dump the stack while the video plays. Which of `MainMenu` and `VideoScreen` is on top, and are both active?
- Pause menu during save confirmation. Open the pause menu, choose Save, overwrite an existing save so the confirm dialog shows. What are `PauseScreen.gameObject.activeSelf` and `IsActive()` while the dialog is up?

### Crash dialog

- Keys while `ReportErrorDialog` is up. If the rig can raise the crash dialog (a thrown exception through eval with the crash reporter allowed), press Return and a letter. Does `ModInputRouter.OnKeyDown` receive them while `KScreenManager.DisableInput(true)` is set? Log from the router.
- What the crash dialog shows. In both modes (submit error, disable mods), what text is in `CrashLabel`, `messageInputField` and the mod list? The old mod reads only `CrashLabel`.

### Main menu

- Resume button text. With a save present, read both `LocText`s under `Button_ResumeGame`, with `.text` and `GetParsedText()`. Does the old mod speak the colony name and cycle anywhere (tooltip or label)? Expected from code: only the first label.
- DLC status words. For an owned-but-inactive DLC and an unowned DLC, compare `MainMenu.GetDLCStatusString(id)` with the mod's "Owned, not active" and "Not owned". Is the game's label empty in any of the six translations the mod ships?
- News boxes. How many frames after the main menu opens do `boxA` to `boxC` become active, and does `headerLabel.text` differ from `GetParsedText()`?

### Colony setup

- Cluster arrows. On the destination screen, press the panel's `rightArrowButton` (MultiToggle) on the last cluster. Does anything change, is a sound played? And the game's `PanLeft` and `PanRight` actions: do they reach the screen with the mod running?
- Trait timing. After pressing `rightArrowButton`, on which frame do `GetTraitDescriptors()` return the new cluster's traits?
- Customize tabs. Press `menuTabs[4]` (settings) with `customSettings` open. Does the settings panel show, and do the main-list items (Shuffle, Coordinates) come back after `CustomizeClose` plus pressing `menuTabs[1]`?
- Story rows. Compare the active children of `storyContentPanel.storyRowContainer` in order with `Db.Get().Stories.resources`, including with the story shuffle used. Is child 0 the inactive template, and does the order match?
- Mixing toggles. Press a DLC row's Checkbox MultiToggle. What is `CurrentState` on the same frame and the next? Which state means enabled?
- Settings rows. Press a list row's `CycleRight`. Is `ValueLabel.text` stale until `Refresh()`? Is `ValueToolTip` current after it?
- Seed row. Is the seed row's `Input` field editable, and does typing a seed there take effect like the Coordinates field?
- Mode buttons. Press `ModeSelectScreen.survivalButton` with pointer events. Does it move on to the next screen at once, and does it play a sound the old `onClick` call skipped?

### Duplicant selection and printing pod

- Container readiness. On the printing pod and duplicant selection, how many frames after the screen shows is each container's `stats` (or `carePackageInstanceData`) set? The old code allows 10 retries.
- Reroll timing. Press `reshuffleButton`. On which frame does `characterNameTitle.titleText` show the new name?
- Hidden shuffle name button. Is `randomNameButton` ever active? Does pressing it while inactive rename the duplicant?
- Filters through the dropdown. Open `archetypeDropDown` and press a row. Does that do the same as the old call to `onEntrySelectedAction` (reroll with the interest), and what is spoken?
- Print through the select toggle. Press a container's `selectButton`, then `proceedButton`. Is `proceedButton` interactable on the same frame, and is the right offer printed?
- Reject dialog labels. Read `confirmRejectionBtn` and `cancelRejectionBtn` child `LocText` with `.text` and `GetParsedText()`. Still empty?

### Load and save

- Save list rebuild. On the load screen, delete a save from the detail view. Are the row objects destroyed and recreated, or updated in place?
- Save clones. On the save screen, are save rows active in hierarchy on the frame the screen opens? The old code needed `activeSelf`.

### Mods and translations

- Mod rows. Toggle a mod. Is every entry under `entryParent` destroyed and recreated? Is the `Description` tooltip spoken by the old mod on a mod row?
- Workshop language button. With a Workshop language pack subscribed, read its `Title` with `.text` and `GetParsedText()`. Does `GetParsedText` give the formatted title (`UGC_MOD_TITLE_FORMAT`)?

### Videos and messages

- Victory loop descriptions. Trigger a victory loop (debug). Are loop descriptions spoken once or on every loop? Is the video volume at 0.3 after the switch to the loop clip (a new `audioHandle`)?
- Video clip names. List every clip name `VideoScreen` plays in the game's assets. Any without descriptions, or with different case from the table?
- Event popup timing. Discover a story trait (debug). On the frame `EventInfoScreen` activates, are `eventHeader` and `eventDescriptionLabel` already filled?
- Story message timing. Same check for `StoryMessageScreen.titleLabel` and `bodyLabel` during a victory sequence.
- Welcome text. On a new colony, does `WattsonMessage.message` read the welcome text with `GetParsedText()`, so the layout lookup can go?

## S5

All on the 1.8.2 build unless said otherwise. Base game save with several duplicants unless said otherwise.

### Schedule

- Timetable rows added by the old mod. Open the schedule screen, Enter on a schedule row, choose "Add timetable row". Then dump `/gui` for that `ScheduleScreenEntry`: how many timetable row objects does it hold, against `schedule.GetBlocks().Count / 24`? Paint a block in the new row with Space and check whether the matching `ScheduleBlockButton` changed. Repeat with "Delete timetable row". This says whether calling `Schedule.InsertTimetable` and `RemoveTimetable` directly leaves the screen out of sync.
- Pressing the game's row buttons. On the same screen, eval a `KButton` click on a row's `DuplicateButton`, `DeleteButton`, `RotateLeftButton` and `ShiftUpButton`. Check the schedule's blocks change as expected and whether the shift button plays its sound when clicked from code.
- Reorder. Ctrl+Down on the first schedule with three schedules. Check the game's entries are rebuilt in the new order (`/gui`) and no error is logged.

### Priorities

- What a priority cell is. Open the priorities screen and dump `/gui` for one duplicant cell, one column header, the row priority column and the toolbar buttons: the component types (`KButton`, `MultiToggle` or other) and which handler a left and a right click reach. The rewrite needs this to press the cell for Shift+Up and Down, and the header for Shift+0 to 5.
- Column set over disabled groups. On a duplicant with a trait that disables a group, use the game's column header control to set that column, then read `GetPersonalPriority` for that duplicant and group. Compare with the old mod's Shift+digit, which skips the duplicant.

### Consumables

- The per-row super checkbox. Open the consumables screen and find the `SuperCheckConsumable` column in `/gui`. Click it on one duplicant's row and on the header: which permissions change, and are diet-restricted ones touched?
- Header toggle with a world filter. Spaced Out save with duplicants on two asteroids. Open consumables, press Tab until one asteroid is filtered, Enter on a food's header. Check `IsPermitted` for a duplicant on the other asteroid. Then do the same with an eval click on the game's header checkbox and compare.

### Resources

- Category placement. Open the resource browser (Shift+I) in a save with several foods. For one food (for example Mush Bar) and one item that is also a material, note the category the mod lists it under, then dump the game's `AllResourcesScreen` rows and find which category's fold-out holds that resource's row. Report any resource the two place differently.
- Pin through the game's toggle. Eval a click on a resource row's `PinToggle`. Check `pinnedResources` and `DiscoveredResources.newDiscoveries` for that tag before and after.

### Diagnostics

- Closed criteria rows. Open the diagnostics browser (Shift+D). With a diagnostic's criteria closed (its `SubrowToggle` off), eval a click on one criterion's `PinToggle`. Does `IsCriteriaEnabled` change? Then open the row with `SubrowToggle` and repeat.

### Colony summary

- Explorer order. From the main menu with two or more retired colonies, open the colony summary, arrow to the second colony and press Enter. Check that the spoken header names the same colony as the game's detail title in `/gui`.
- Achievement progress. In game, open the colony summary from the report screen, Tab to Achievements, arrow onto an achievement in progress (for example one with a count). Check that progress lines follow the description, and that no error is logged.

### Report

- Reading the game's report screen after pressing its buttons. Open the report, eval a click on `prevButton`, then read the screen's `currentReport.day` and the title. Check that a click on `prevButton` on cycle 1 does nothing (it should not be interactable).

## S6, S7

### S6 Research, skills, codex

- Research points row by mode. Load a base game save and a Spaced Out save on the 1.8.2 build. Open Research (the game's research hotkey), Tab to Queue. Check: what row 0 says in each mode ("banked research points: ..." or "no banked research points"), and whether `Research.Instance.UseGlobalPointInventory` is true in each (eval).
- Research DLC filter. In a base game save with Spaced Out installed, eval for each tech the unlocked items where `Game.IsCorrectDlcActiveForCurrentSave(item)` is false. If any, open Research and find that tech in Browse: does the mod speak the item in "unlocks"? The game's own entry hides it.
- Skills DLC filter. In a base game save with Spaced Out installed, open Skills, Enter on a duplicant, Tab to Skills, open Locked and Available. Check whether Master Miner (`Mining4`, Spaced Out only) or any other skill appears that the game's screen does not show (eval: skills where `Game.IsCorrectDlcActiveForCurrentSave(skill)` is false and not deprecated).
- Skills opened on a duplicant. Select a duplicant who is not first alphabetically, open Skills from the details screen and separately by clicking a different row in the game (eval `SkillsScreen.CurrentlySelectedMinion = <proxy>` then reopen). Check: the Duplicants tab lands on that duplicant, and the Skills tab shows that duplicant's points, not row 0's.
- Booster decrement button. With a bionic duplicant with an assigned booster, eval a click on the game's `AssignmentDecrementButton` for that booster type. Check: the booster stays assigned (the game's `DecrementBoosterAssignment` condition is inverted). Then press Minus in the mod's Boosters list and check "booster unassigned" and the count drops.
- Booster increment with no free slot. Bionic duplicant with every unlocked slot used and a free booster in the world. Click the game's `AssignmentIncrementButton` by eval. Check what the game does (assigns anyway, queues, or nothing), to decide whether pressing it needs the mod's empty-slot refusal.
- Learning by pressing the game's control. Eval a left-click `PointerEventData` on the `SkillWidget` of an available skill for the selected duplicant. Check: the skill is mastered, a sound plays, and the screen refreshes; and on a locked skill nothing happens.
- Research toggle. Eval `toggle.Click()` (or the `KToggle` press the controls layer will use) on the `ResearchEntry` of an unqueued tech, then again on it once queued. Check: first selects with its prerequisites queued, second cancels the whole queue, and which sounds play.
- Hat for an unowned hat. Pick a hat from the hat list whose skill the duplicant has mastered but whose hat they do not own yet (if `GetAllHats` offers one). Check `TargetHat` and whether a chore is ever created; the mod says "queued" regardless.
- Codex recipe and conversion links. Open the codex article of a fabricator with recipes (for example the Microbe Musher) and of a converter building (the Electrolyzer). Go to a recipe or conversion line and press Enter. Check: does it follow a link or open a link menu, or does nothing happen? Eval `CodexCache.FormatLinkID(<ingredient tag>.ProperName())` and whether it is a key of `CodexCache.entries`.
- Codex unlock while reading. Open an article and move down several lines. Trigger an unlock by eval (`Game.Instance.unlocks.Unlock(<some lock id>)`) while the codex is open. Check: does the content cursor jump to the top and speak the first line?
- Codex video button. Open a tutorial article with a video. Eval whether the instantiated `VideoWidget` for it is active under the codex's content pane and whether clicking its `button` plays the video, so the rewrite can press it.
- Codex history buttons. Follow two links, then eval clicks on `backButtonButton` and `fwdButtonButton`. Check the article changes and `ChangeArticle` fires each time.

### S7 probes (on 1.8.2)

Base game starmap (base game save with a research or command module rocket):

- Launch refused by a flight condition. Set up a grounded rocket whose RocketPrep and RocketStorage conditions pass but a RocketFlight condition fails (for example no pilot, if that is a flight condition, or check `PopulateConditionSet(RocketFlight)` on the modules first). Open the starmap, Rockets tab, Space. Check: does the mod say "{name} launched" while the rocket stays grounded?
- Pre-selected rocket. Build two rockets. Select the second one's command module, open the starmap. Check which rocket Space launches and which rocket the Destinations tab name says it is assigning to. The code suggests the first rocket replaces the pre-selection.
- Destination assignment line. With a grounded active rocket, Destinations tab, Enter on a destination. Check whether "{destination} assigned to {rocket}" is heard in full or cut off by "Destination details".

Cluster map (Spaced Out save with several asteroids, a rocket and fog):

- Notification focus. Trigger a notification whose focus target is a space entity (a rocket in flight), open it from the notification list. Check where the hex cursor starts and what is spoken: the active world's hex or the entity's hex.
- Ctrl+Enter world switch. Cursor on another revealed asteroid, Ctrl+Enter. Check what is spoken, whether the map stays open, and whether the tile cursor lands on the new world.
- Destination pick from an already open map. Open the map, select a rocket with Enter, in its details open the destination side screen and press its select-destination button. Pick a hex with Enter. Check that the map closes and focus returns to the side screen, and that "destination set, N hexes" is heard.
- Destination pick out of range. In destination mode, pick a revealed hex beyond the rocket's range. Check whether the game accepts it (its `SelectHex` only checks for a path) and what the game's hover status text says for that hex.
- Status items on I. Press I on an asteroid, a POI and a harvestable resource container. Check whether anything beyond the name is spoken.
- Peeked hex with an asteroid. Find a hex the telescope has peeked that holds an asteroid. Check it reads "UNKNOWN OBJECT DETECTED!" and that the scanner lists it under Unknown.

Supply Closet (main menu, signed in and offline):

- Item drop count. With unopened drops, open Claim blueprints. Check whether the unopened count label is spoken on open (commit 180ddc9 says it may be empty).
- Data collection warning. With data collection disabled in privacy settings, open any Supply Closet sub-screen for the first time in a session. Check whether the game's warning popup appears and whether anything is spoken.
- Barter state. Buy a blueprint, return to the gallery and reopen the same blueprint's details. Check that the owned count and filament line show the new values. Then press Escape on the barter result panel and check what closes.
- Outfit designer unsaved changes. Change a slot in the designer and press Escape. Check what the game shows (its `preventScreenPop` dialog) and whether it is read.
- Duplicants outfit name. In the Duplicants screen details, Left or Right on the type row, then Down. Check that the outfit name line belongs to the new type and not the previous one (the game's description panel may refresh a frame late).
- Wardrobe locked type. Open the wardrobe from a duplicant's change-outfit button (locked to one type). Press Left and Right on the type row. Check whether the mod lets the type change and whether the game's list agrees.

Printerceptor (save with Hijacked Headquarters and databanks):

- Print after an unaffordable default. With databanks below the cost of the game's default selection (Squirrel egg) but enough for another entry, choose that entry and press Print. Check whether anything prints.
- Personality lookup in a translation. With a translation mod active, open the Supply Closet Duplicants list. Check whether the appearance descriptions are spoken (the key is built from `Personality.Name`, which may be translated).

## M1, M2

All on the 1.8.2 build unless noted. Paths are under `legacy/OniAccess/`.

### Building

1. Panel state while placing. Choose any affordable building from the action menu (Tab). While in placement, read through the dev server: `PlanScreen.Instance.ProductInfoScreen.materialSelectionPanel.gameObject.activeInHierarchy`, `...AllSelectorsSelected()`, and each selector's `gameObject.activeSelf` and `CurrentSelectedElement`. Check: is the panel active in the hierarchy while the mod places (so `AllSelectorsSelected()` can be used as the safety test for `GetSelectedElementAsList`)? Repeat with a building you cannot afford (prebuild state) and with a two-material building (Storage Tile) where you lack the glass.

2. Copy building with a building selected. Build a rotatable building (for example a liquid bridge) turned away from its initial orientation and made of a material other than the one the game picks by default. Select the built building, press the game's copy-building key. Check the spoken orientation and material summary against the game's actual orientation (`BuildTool.Instance.GetBuildingOrientation`) and the selectors' choices. The game copies the source's materials and rotation after the mod's announcement (PlanScreen.cs:838-851).

3. Copy building twice. With the copied building already selected in the plan screen, press the copy-building key again. Check: does the game close the recipe (select tool) instead of re-entering placement, and what does the mod say?

4. Material or facade change resets rotation. In placement of a four-way building, press R twice ("down"), press I, choose a different material in the picker, Escape back to placement, then read the orientation (R then Shift+R, or read `BuildTool.Instance.GetBuildingOrientation`). Same with a facade change. Check: does the orientation return to the def's initial one without being announced? (`BuildTool.Activate` re-runs `OnActivateTool`, which resets the orientation.)

5. Reverse rotation sound. In placement of a four-way building, press Shift+R. Check the game's sound log: does HUD_Rotate play three times?

6. Sandbox materials. With sandbox on, choose a building whose material you have none of. Check: is it buildable (the game treats sandbox as sufficient)? Press Space: does the mod say "placed, no material available"? Press I, open the material picker: are materials marked "insufficient" and refused with the error sound, although the game would accept them?

7. Sandbox shows unresearched buildings. With sandbox on in a new colony, compare the game's plan screen category contents with the action menu. Check: does the game list unresearched buildings that the mod's menu leaves out?

8. One-per-world building cancelled by the game. Find a def with `OnePerWorld` set (dev server: list `Assets.BuildingDefs` where `OnePerWorld`). Choose it, then make the game switch to the select tool without the mod's Escape (for example right-click through the dev server, or a game tool hotkey followed by Escape). Check: does the mod say "placed" although nothing was placed?

9. Sandbox tool during placement. In placement, with sandbox on, press a game sandbox tool hotkey (for example the brush). Check: the mod says "canceled"; is any sandbox mode entered, or are Space and Enter dead?

10. Auto material switch. Place a building until the selected material runs short of one more copy while another material has enough. Check: does the game switch the first slot's material by itself (`ProductInfoScreen.Update`), and is anything spoken?

### Tools

11. Harvest from the action menu. Tab, Tools, Harvest, choose "do not harvest". Check the speech log: is the tool's activation line spoken twice? Then confirm on a plant and check the plant is set to do not harvest.

12. Filter after a utility overlay. Activate Deconstruct, press F, choose "Buildings". Switch to the power overlay, then back to no overlay. Check: the mod says "filter removed"; read `DeconstructTool.Instance.currentFilters`: is Buildings back on (the game restores the player's filter) rather than All?

13. Cancel all. Activate Cancel with filter All, press Ctrl+Delete on a map with dig orders, attack marks and capture marks. Check speech ("cancelled All on entire map" with the game's filter name) and that attack and capture marks are also gone.

14. Move-to through the game's click. On an entity's details, start move-to, move the cursor to a reachable cell, wait one frame, and through the dev server call `MoveToLocationTool.Instance.OnLeftClickDown(Grid.CellToPosCCC(cell, Grid.SceneLayer.Move))`. Check: does `DebugHandler.GetMouseCell()` equal the cursor cell, so the rebuild can press the tool instead of calling `SetMoveToLocation`? Also check the sound (HUD_Click or Negative).

15. Copy settings through the tool's drag. With copy settings armed from a configured building, call `CopySettingsTool.Instance.OnLeftClickDown` and `OnLeftClickUp` at a matching building's cell. Check: settings applied, the game's confirm sound and the "Settings Applied" pop-up, the tool still armed afterwards (so Space can stay in the mode).

### Sandbox

16. Enter after one corner. With the sandbox brush active, press Space once, move, press Enter. Check: does the mod say "no valid cells" and leave the tool without painting?

17. Painted count. Brush a rectangle that covers some foundation tiles. Check: the spoken "applied to N cells" against the cells actually changed.

### Disinfect settings

18. Slider path. Germ overlay, Shift+G, enable auto-disinfect, move the slider with Right. Check that the threshold in the game's panel and its tooltip match. Then compare with the rebuild's path: set `slider.value` and invoke `slider.onMove` through the dev server; check the same result.

## M3

Each is a test request for T1 on the 1.8.2 build unless it says otherwise. Paths under `legacy/OniAccess/Handlers/Tiles/Scanner/`.

### Timing (the end state's target)

- P1. Old scanner phase timing on the stress save. Set up: the stress save (full map revealed, long pipe, wire and rail runs, much debris, many orders). Press End five times. Check, per press: total time of `RunAllBackends`, and inside it `GridScanner.Scan` split into ForwardPass, ExtractClusters and ResolveBoxOrderTargets, then each backend's `Scan` (especially `EntityBackend.ScanGravitasProps`, which walks every cell, and `WarningBackend.Scan`). Also time the validate-and-sort step after the backends (`ScannerNavigator.cs:106-108`), which validates every entry against the cursor before the snapshot is built. This is the baseline the plan already asks T1 for; it is listed so the split by phase is not forgotten.
- P2. How was the stress save revealed? If fog of war was turned off rather than every cell revealed, `Grid.Visible` stays 0 and the grid scan skips those cells while entity sources (which use `Grid.IsVisible`) list everything. Set up: the stress save. Check `Grid.Visible` on a deep unexplored cell and `PropertyTextures.IsFogOfWarEnabled` by eval. If they disagree, the timing understates element clustering.

### Coverage

- P3. Buildings the router drops. Set up: each fixture save (mid-game, late with rockets, Spaced Out, sandbox with every DLC building placed if possible) and one with the owner's Workshop mod "Falling Sand" enabled. Press End once. Check Player.log for "BuildingRouter: unmapped building" lines, and by eval list every `Components.BuildingCompletes` item that is not a KAnimTile or utility and whose `PrefabID` the router returns null for. These are what the catch-all group must hold.
- P4. Transit tube orders. Set up: place a transit tube build order and a deconstruct order on a built transit tube. Press End, go to Zones > Orders. Check whether either is listed (OrderRouter's layer list has no TravelTube layer).
- P5. Tiles under construction. Set up: place a plain tile build order and leave it unbuilt. Press End. Check whether Solids > Tiles lists it as a tile as well as Zones > Orders listing "build Tile", and whether the element under it is missing from the element clusters.
- P6. Rocket interiors and crystal caverns. Set up: Spaced Out save with a rocket interior world and, if any asteroid has it, a Crystal Caverns zone. Switch to that world, press End, go to Zones > Biomes. Check the spoken biome names (expected today: "Rocket Interior Biome" and "Crystal Caverns Biome" in English, also in another language).
- P7. Vacuum. Set up: a vacuum pocket in view. Press End, Gases > Unsafe. Check that "Vacuum" is listed with no mass part.
- P8. Robots' living warnings. Set up: a Sweepy or Rover drowning or entombed. Press End, Warnings > Living. Check whether robots appear (the life status scan requires a `CreatureBrain`).
- P9. Remote worker without a dock. Set up: a remote worker whose dock was deconstructed, if the game allows it. Press End, Life > Robots. Check whether it is listed.

### Staleness of the old scanner (to confirm the faults listed in parity)

- P10. Debris taken into storage. Set up: a loose item visible, press End, find it under Debris. Let a duplicant store it. Cycle back to it with Alt+PageUp/Down, then Home. Check whether it is still announced and where Home lands.
- P11. Emptied pipe. Mark a pipe for emptying, press End, find "empty pipe ..." under Zones > Orders. Let it be emptied. Cycle back. Check whether it is still listed.
- P12. Moving critter. Mark a critter for capture, press End, find "capture ..." and press Home after the critter has walked away. Check where the cursor lands.
- P13. Mass after mining. Press End, find a solid cluster and note its count and mass. Dig part of it, cycle away and back. Check that the count falls and whether the mass stays the same.

### Speech and order

- P14. First PageDown after End. Press End, then PageDown. Check whether the second item of the current subcategory is spoken (expected from the code).
- P15. Home with no scan. Load a save, do not press End, press Home, then Backspace. Check what is spoken for each (expected: nothing, then the cell readout of the same cell).
- P16. Search subcategory order. Search for a short word that matches in many categories (for example "o"). Cycle subcategories with Shift+PageDown. Check whether they come in taxonomy order (expected: not guaranteed).
- P17. Search merging wild and tame. With a tame and a wild critter of the same species, search its name. Check whether they are one item with two instances.
- P18. Direction earcon on Home. With direction earcons on, cycle to an entry, move the cursor away, press Home. Check by eval `ScannerDirectionEarcon.Instance` channel state after Home (README says it plays; code says it does not).
- P19. Speech after search confirms. Search for a word with a match. Check that the spoken lines are the query, then the first result, and nothing from the tile cursor screen reactivating cuts it off.
- P20. Warnings after loading a second save. Load save A, press End, check Warnings lists something known. Return to the main menu, load save B with a known broken building, press End. Check Warnings > Damage lists it (the status tables are static and built once).
- P21. Thermal Gas Fissure and Tidal Spring visibility. On an Aquatic DLC map, before revealing one, press End. Check whether either is listed under Geysers while still covered (attach-point sources have no `Uncoverable` check, only a visibility check on the origin cell).

## M4, A1

Each is for the 1.8.2 build unless it says otherwise. File paths are under `legacy/OniAccess/`.

### Audio

- Earcons and the game's volume sliders. Setup: any colony, footstep and passability earcons on, utility presence on. Steps: in the game's Audio options set Master to 0, then SFX to 0, then UI to 0, moving the cursor between each. Check: which slider, if any, silences the mod's `.ogg` earcons (played on the core system's master channel group, Audio/EarconScheduler.cs:131-139) and which silences the footsteps (game events, Audio/FootstepPlayer.cs:70). Tells A1 whether earcon volume is independent of the game's mix.
- Flow tone after the mod is turned off. Setup: Plumbing overlay, flow sonification on, cursor on a pipe carrying water so the tone plays. Steps: Ctrl+Shift+F12. Check: does the tone stop? Nothing in the toggle path stops `SonifierController` (ModToggle.cs:27-49; Audio/Sonifier.cs:59-61).
- Flow tone when leaving to the main menu. Same setup. Steps: quit to the main menu from the pause menu. Check: does the tone stop, and does `Player.log` show a repeating exception from `Sonifier.Update` (it samples `Game.Instance` flows every frame while active)?
- Bridge endpoint left behind. Setup: Plumbing overlay, flow sonification on, a liquid bridge in use. Steps: deconstruct the bridge, lay a plain pipe through its old input cell carrying water at a different fill, cursor on that cell; also load another save that has an empty pipe at the same cell index. Check: whether the tone follows the cell's own contents or the old output cell's (the map is never cleared, Conduit/BridgeFlowCapture.cs:25-38). An empty cell is the case that falls back.
- Bookmark set sound. Setup: any colony, default key bindings. Steps: Ctrl+1. Check: does "UserNavPoint_set" play twice (the mod plays it, Handlers/Tiles/CursorBookmarks.cs:88, and the game's own Ctrl+1 binding also fires, UserNavigation.cs:113-127)? Then Shift+1 from elsewhere: does the cursor land on the cell where Ctrl+1 was pressed, also when the camera was clamped at the map edge (the game stores the camera position, the mod the cursor cell, whichever ran last wins)?
- Follow movement earcon under the game's own Follow Cam. Setup: follow movement earcons on. Steps: select a critter, press its "Follow Cam" user menu button, close the details screen. Check: the tone plays per tile moved, and status and chore lines are spoken (Handlers/Tiles/ExternalFollowListener.cs).

### Map extras

- Red alert across worlds. Setup: Spaced Out colony with two discovered asteroids, red alert on one only. Steps: switch worlds with the world selector both ways. Check: is "Red Alert" or "Red Alert off" announced on the switch although nothing toggled (Handlers/Tiles/GameStateMonitor.cs:26-27, 57-69)?
- Trend window. Setup: a colony a few cycles in. Steps: S, then eat or add a large amount of food and press S again after 30 and after 150 game seconds. Check: when "rising" appears and disappears; README says a 10-minute history, the code compares 30 s and 150 s averages.
- Temperature area scan over vacuum. Setup: a 5x5 big cursor half over a vacuum pocket at about 20 C. Steps: Temperature overlay, land the cursor. Check: is the spoken average near 20 C or near half of 293 K? `Grid.Temperature` of vacuum cells is averaged in (Handlers/Tiles/AreaScan/TemperatureAreaScanner.cs:13-16; the band code treats 0 K as vacuum).
- Big cursor during building placement. Setup: pick any building to place, set the cursor to 3x3 with Shift+Up. Steps: arrow right twice. Check: does the cursor move 3 cells, and is the area scan spoken instead of the placement readout (Handlers/Tiles/TileCursor.cs:307-316)? Does Space place one building or nothing?
- Big cursor edge clamp. Setup: 21x21 cursor, cursor 3 cells above the bottom edge of the world. Steps: arrow right. Check: the cursor also moves up so the area fits (Handlers/Tiles/TileCursor.cs:186-191), and what is spoken.
- Bookmark on another asteroid. Setup: Spaced Out, two asteroids. Steps: Ctrl+1 on one, switch to the other, Shift+1 and Alt+1. Check: Shift+1 says "no bookmark"; what does Alt+1 say (it measures to a cell on another world, Handlers/Tiles/CursorBookmarks.cs:50-54)?
- Fast travel on a colony never saved. Setup: start a new colony, do not save. Steps: Shift+V, Create new, name it, Escape, Shift+V again; then save, reload, Shift+V. Check: whether the point exists before and after the first save (`SaveLoader.GetActiveSaveFilePath` may be empty, Handlers/Tiles/FastTravel/FastTravelStorage.cs:79-96, 121-125).
- Ruler on another world. Setup: Spaced Out, two asteroids. Steps: Ctrl+B on one, switch worlds, arrow around. Check: whether ruler sounds play on the second world where its row or column crosses (the ruler is a global cell, Handlers/Tiles/CursorRuler.cs:72-87).
- Sweeper pickup earcon footprint. Setup: an Auto-Sweeper with debris in reach, pickup earcons on. Steps: put the cursor on each cell of the sweeper in turn and wait for a pickup. Check: on which cells the earcon plays (only cells where the sweeper is on the Building layer, Audio/SweeperPickupEarcon.cs:37).
- Two duplicants on one cell in the area scan. Setup: 3x3 cursor over a spot where two duplicants stand on the same cell (a bed or a doorway). Check: "1 dupe" or "2 dupes" (Minion layer holds one object per cell, Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:130-131).
- Duplicant list order. Setup: colony with four duplicants. Steps: `]` four times, save and reload, `]` four times. Check: is the order the same across the reload? It is the game's `LiveMinionIdentities` order, which the end state keys by identity.

## E1

All on the 1.8.2 build unless said otherwise. Each says what to set up, what to do, and what to record from `/speech`.

- Notifications held while a screen is open. Mid-game save, unpaused. Open the details screen of any building (or the priorities screen). Cause a new notification while it is open (for example `/eval` a `Notification` added through `NotificationManager.Instance.AddNotification`, or let a duplicant get stressed). Wait 5 seconds, then close the screen back to the map. Record whether the notification title is spoken while the screen is open, or only after returning to the map. The code says only after returning, because the announcer ticks from the map handler only.
- Pause, speed, cycle and alert announcements while a screen is open. Same setup. Open the research screen, then from `/eval` change speed (`SpeedControlScreen.Instance.SetSpeed(2)`) and toggle red alert. Close the screen. Record what is spoken and when: the code says nothing while the screen is open and then only the latest state on return (one speed line, one alert line).
- Notifications restored from a save. Save a colony that has at least two active notifications of different titles and one titled group with several members (for example two "Stress" alerts). Load it. Before unpausing, record any speech. Unpause. Record the lines and their order, and whether any title is spoken twice (once from the seed, once again if the game re-adds it through `notificationAdded` after the map handler starts).
- Demolior at load (Prehistoric Planet, DLC4 save with Demolior already detected and below 100 percent health). Load the save, unpause, and record whether "Demolior detected" or "Demolior N%" is spoken without anything happening. These patches have no load gate.
- Demolior damage step after load. Same save. Damage the impactor once (Meteor Blaster, or `/eval` `DealDamage`). Record the health line. The static last-percent starts at 100 after a game restart, so the first hit may speak a step the player already heard before saving.
- World switch name and cell readout (Spaced Out, two discovered asteroids). On the map, open the world list with W and pick the other asteroid. Record every line spoken in order. Check whether the world name from the star-wipe patch is heard in full or cut off by the cell readout the map speaks when the active world changes (both interrupt today).
- Trapped state across loads (Spaced Out or base). Make save A with a duplicant trapped on world 0 (wall them in with sandbox), unpause until "X is trapped" is heard, then load save B where nobody is trapped. Unpause and wait 10 seconds. Record whether "X no longer trapped" is spoken for save A's duplicant. The per-world state is static and never cleared.
- Trapped state on a rocket. Put a duplicant alone in a rocket interior and wall them in. Record that nothing is spoken (the game's check skips module interiors).
- Message dialog side effects. Trigger a `DiscoveredSpaceMessage` (base game: a duplicant reaches the surface) or a `GenericMessage` with a click focus. Open it from the notification menu (Shift+N, Enter). Then do the same with the mouse on the game's own notification. Compare: does the game play the surface stinger or move the camera on the mouse path but not the mod's path? The mod calls `message.OnClick()` only for messages without a dialog; the game always calls it.
- Large impactor notification activation (DLC4). With the Demolior notification present, open it from Shift+N. Record the cursor cell and what is spoken, and whether the camera is above the impact zone. Compare with clicking the game's own notification: is there a game control (custom prefab button) the mod should press instead of computing the sky cell?
- Diagnostic worsening while the game's own flash is running. On the map, make one pinned diagnostic worsen twice within 1 second (for example toggle oxygen in sandbox). Record whether the mod speaks twice while the game flashed once.
- Pause muffling. Pause the game, play any game sound (move the cursor with footstep earcons on). Confirm the sound is not muffled. Unpause and pause again; confirm still not muffled.
- Hover sounds. With the tile cursor moving the locked mouse across the HUD (pan the cursor to the screen edge under the top bar), confirm no button hover sounds. Then open a menu (mouse unlocked) and hover with the real mouse: hover sounds should play.
- Mod toggle re-announcement. Mid-game, unpaused, with three active notifications. Press Ctrl+Shift+F12 twice (off, on). Record whether all three notification titles are spoken again about 1 second after the mod comes back on.
- Hot reload re-announcement (Debug build). Same as above but reload the module instead of toggling. Record the lines.

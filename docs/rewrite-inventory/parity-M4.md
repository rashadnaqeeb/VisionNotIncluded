# Parity: M4 Map extras

M4 owns the map's extra tools: duplicant and robot tracking and following (one class), numbered bookmarks and jump home, named fast travel points, the ruler, the big cursor and its area scan, the entity picker, the colony status readouts, Auto-Sweeper activity, and the conduit flow tracking behind the flow readout. Sources are under `legacy/OniAccess/`; paths below are relative to that folder unless they start with `legacy/` or name a doc.

All keys below are map keys, read while the tile cursor is live (today in `Handlers/Tiles/TileCursorHandler.cs` `Tick`, which also runs under the tool, build and sandbox handlers because they do not capture all input). On the Mac, Ctrl is Control except with an arrow key or Space, where it is Option, and Alt is Command (README intro).

## Duplicant tracking

- `[` and `]` cycle backward and forward through the living duplicants on the active world, wrapping at both ends. (Handlers/Tiles/DupeNavigator.cs:37; Handlers/Tiles/TileCursorHandler.cs:513-535; README "Duplicant tracking")
- The list is `Components.LiveMinionIdentities.GetWorldItems(activeWorldId)` in the game's own order, re-read on every key. (Handlers/Tiles/DupeNavigator.cs:222)
- Changes: today the current duplicant is an index into that list (`_dupeIndex`), clamped to the last entry when the list shrinks, so a death or a transfer silently moves the cursor to another duplicant. The end state keys focus by identity ("Focus follows the thing", rewrite-end-state.md "The rules"). (Handlers/Tiles/DupeNavigator.cs:17, 29-35)
- No duplicants on the world: the game's "Negative" sound and "no duplicants". (Handlers/Tiles/DupeNavigator.cs:40-44)
- Cycle announcement order: name, then "Trapped Duplicants" diagnostic name (the game's `STRINGS.UI.COLONY_DIAGNOSTICS.TRAPPEDDUPLICANTDIAGNOSTIC.ALL_NAME`) if trapped, then critical statuses, then position relative to the cursor, then current task. Parts joined with ", ". Interrupts. (Handlers/Tiles/DupeNavigator.cs:227-243; changes.md 472, 477)
- Position is "N up" or "N down", then "N left" or "N right", vertical first, each part omitted when zero; nothing when the duplicant is on the cursor cell. Uses the scanner's `AnnouncementFormatter.FormatDistance`. (Handlers/Tiles/Scanner/AnnouncementFormatter.cs:56-92)
- Task part: the current chore's type name; then the chore target's name if it is not the duplicant itself (for a `FetchAreaChore` the first delivery's destination, for a `FetchChore` its destination); then the work progress as "N%" when the workable shows a progress bar and progress is not negative. No chore: "idle". (Handlers/Tiles/DupeNavigator.cs:292-330; changes.md 348)
- Changes: progress reads the private `Workable.showProgressBar` by reflection today; typed access in the end state. (Handlers/Tiles/DupeNavigator.cs:289-290, 303)
- Status checks, in speaking order: the suffocation collapse status (`SuffocatingIncapacitated`, read through its live entry so the game fills in the time until death), incapacitated, critical health, injured (from `Health.State`), severe wounds, suffocating, holding breath, nervous breakdown, stressed, scalding, exiting hot (overheating), exiting cold (hypothermia), sick (any infection), starving, entombed, fleeing, bionic critical battery, bionic offline, then the practical suit worn (atmo suit, jet suit, lead suit or oxygen mask, by `GameTags.Suit`). Labels are the game's status item names except incapacitated, critical health, injured and sick, which are mod strings. (Handlers/Tiles/DupeNavigator.cs:336-411; Util/WornSuit.cs; README "Duplicant tracking"; changes.md 215)
- Trapped is tested only for a duplicant that is basically idle (Idle, RecoveringBreath or MakingMess tag) and never inside a rocket interior. Not trapped if it can reach a non-idle duplicant on its world, the world's first Printing Pod, any Teleporter receiver, or its own assigned bed on its world. (Handlers/Tiles/DupeNavigator.cs:245-287)
- Changes: the trapped test copies `TrappedDuplicantDiagnostic.CheckTrapped` and `CanReachAnyEscape` but drifts from them: the game checks only the first warp receiver but also beds in child worlds (rocket interiors). With a publicized assembly the game's own private methods can be called instead. (~/oni-rig/game-source/Assembly-CSharp/TrappedDuplicantDiagnostic.cs:56-102)
- Backslash: if the cursor is on the current duplicant's cell, selects it and opens its details screen (activates the select tool if another tool is active, selects null, then the duplicant, so the details screen opens even when it was already selected). Otherwise jumps the cursor to the duplicant's cell and speaks the tile. (Handlers/Tiles/DupeNavigator.cs:55-82; README "Duplicant tracking")
- Backslash always arms the Backspace return point at the pre-press cell, even when it selected instead of moving. (Handlers/Tiles/TileCursorHandler.cs:575-582)
- A jump to a cell outside the active world's bounds says nothing. (Handlers/Tiles/DupeNavigator.cs:75-77; Handlers/Tiles/TileCursor.cs:288-289)
- Shift+Backslash checks whether the current duplicant (or bot, see below) can reach the cursor cell: "here" when it stands there, "reachable, cost N" from `Navigator.GetNavigationCost`, else "unreachable, nearest reachable 3 right 1 up" from a ring search up to 20 cells around the cursor (closest to the cursor, ties broken by closeness to the entity), else "unreachable, no reachable tiles nearby". The offset reads horizontal first, unlike the cycle position. No entity: "Negative" and "no duplicants" or "no bots". The code is in `Handlers/Tiles/PathabilityChecker.cs`, which is not on M4's file list (see contradictions). (Handlers/Tiles/PathabilityChecker.cs:15-125; changes.md 510)

## Robot tracking

- Shift+`[` and Shift+`]` cycle the bots on the active world: every `Brain` with the `GameTags.Robot` tag (Sweepy, Rovers, Biobot, Flydo), plus each Remote Worker that is out of its dock (docked ones are left out). Sorted by `KPrefabID.InstanceID` so the order is stable. (Handlers/Tiles/BotNavigator.cs:194-218; changes.md 398, 432)
- No bots: "Negative" and "no bots". (Handlers/Tiles/BotNavigator.cs:38-43)
- Bot announcement: name, statuses, position, task. No trapped check, no progress percentage. (Handlers/Tiles/BotNavigator.cs:220-233, 254-271)
- Two bots with the same name get a number: "Sweepy 2", numbered by instance id. (Handlers/Tiles/BotNavigator.cs:239-252)
- Bot statuses, in order, spoken by the status item's plain `Name`: low battery, low battery with no charger, dead battery, dead battery (Flydo), can't reach station, dust bin full, working, unloading storage, moving to charge station, the creature health status, then the Remote Worker's unreachable dock, no home dock, low power, out of power, high gunk, full gunk, low oil, out of oil. (Handlers/Tiles/BotNavigator.cs:291-331)
- Backslash, Shift+Backslash and Ctrl+Backslash act on whichever kind was cycled last (duplicants or bots); duplicants until a bot key is pressed. (Handlers/Tiles/TileCursorHandler.cs:513-583; README "Duplicant tracking")
- Changes: duplicant and bot tracking become one class (rewrite-plan.md "Wave 3", M4). The bot list today is also an index.

## Following

- Ctrl+Backslash, and Ctrl+Shift+Backslash for 1Password users on Windows, start following the current duplicant or bot: the game camera follows it (`CameraController.SetFollowTarget`) and "following <name>" is spoken. No entity: "Negative" only, nothing spoken. (Handlers/Tiles/DupeNavigator.cs:84-100; Handlers/Tiles/BotNavigator.cs:83-99; Handlers/Tiles/TileCursorHandler.cs:561-568; changes.md 50, 471)
- While following, the tile cursor tracks the camera centre each frame without speaking (camera sync, Handlers/Tiles/TileCursor.cs:266-277).
- While following, the target's status items are spoken as they are added (the item's name) and removed ("ended <name>"), queued. For a duplicant, status items in the `Main` category are skipped, because the chore announcement covers them; for a bot they are not skipped. (Handlers/Tiles/DupeNavigator.cs:166-186; Handlers/Tiles/BotNavigator.cs:161-177; commit 8fafc5a)
- On `GameHashes.BeginChore` the new task is spoken, queued, in the cycle announcement's task format. (Handlers/Tiles/DupeNavigator.cs:212-220)
- For a duplicant only, putting on or taking off a practical suit is spoken, queued: the suit name, or "ended <suit name>". (Handlers/Tiles/DupeNavigator.cs:188-210; changes.md 215)
- `[` and `]` while following a duplicant move the follow to the new duplicant silently (the cycle announcement is the speech). Cycling duplicants while following a bot stops the bot follow and starts following the duplicant, and the reverse for Shift+brackets. (Handlers/Tiles/TileCursorHandler.cs:513-558; Handlers/Tiles/DupeNavigator.cs:48-49)
- Any cursor movement stops following: moving snaps the camera with `CameraController.SnapTo`, which clears the game's follow target, and the next frame sees no target and detaches without a word. Anything else that clears the follow target (the game's own Follow Cam button) ends it the same way. (Handlers/Tiles/DupeNavigator.cs:104-108; ~/oni-rig/game-source/Assembly-CSharp/CameraController.cs:879-881; README "Duplicant tracking")
- Changes: the end of a follow is silent today; under "a key that does nothing says so" and plain feedback, consider whether to say it. Open question, not a requirement.
- Game Follow Cam: when the game's own camera follow is turned on for any entity (the "Follow Cam" user menu button on duplicants, critters and bots) and the mod is not following, the mod attaches the same listeners: status added (name), status removed ("ended <name>"), chore begun (the chore type name only, or "idle"), all queued. `Main` category statuses are skipped for duplicants only. Detaches when the follow target changes or clears. (Handlers/Tiles/ExternalFollowListener.cs; changes.md 397)
- Changes: three follow implementations (duplicant, bot, external) become the one class; the external path speaks a shorter chore line than the mod's own follow today.
- Changes: follow status and chore lines are game-started and queue today; in the end state they go through the event dispatcher with a setting and history (rewrite-end-state.md "Speech, events, settings").
- The follow movement earcon is A1's (see parity-A1.md).

## Numbered bookmarks and jump home

- Ctrl+1 to Ctrl+0 (main row or numpad) store the cursor cell in the game's own bookmark slot 1 to 10 (`UserNavigation.hotkeyNavPoints`, index 0 to 9, 0 key is slot 10), with the camera's current orthographic size. Plays the game's "UserNavPoint_set" sound with parameter `userNavPoint_ID`. Speaks "bookmark N set", queued, not interrupting. (Handlers/Tiles/CursorBookmarks.cs:72-90; Handlers/Tiles/TileCursorHandler.cs:650-669; Input/InputUtil.cs:63-70; changes.md 532)
- The mod writes the slot itself so a player who rebinds the game's Set Bookmark keys still gets the bookmark; the game's own Ctrl+digit binding is not consumed and also fires. (commit a9b3578; docs/hotkey-reference.md "Bookmarks")
- Changes: slots are read and written by reflection on private members today; typed access in the end state. The game's private `UserNavigation.SetHotkeyNavPoint` does the write and plays the sound. (Handlers/Tiles/CursorBookmarks.cs:17-38; ~/oni-rig/game-source/Assembly-CSharp/UserNavigation.cs:113-127)
- Shift+1 to Shift+0 jump the cursor to a bookmark and speak the tile, playing "UserNavPoint_recall" with the slot parameter. An empty slot (orthographic size 0) or a bookmark outside the active world's bounds says "no bookmark". Arms the Backspace return point only if the cursor moved. The game's Go To Bookmark binding is consumed. (Handlers/Tiles/CursorBookmarks.cs:40-48, 150-164; Handlers/Tiles/TileCursorHandler.cs:653-661, 771-774; changes.md 99)
- Alt+1 to Alt+0 report the bookmark without moving: "here. <coords>" when the cursor is on it, else "<distance>. <coords>", where distance is the vertical-then-horizontal "N up 2 left" form and coords are relative to the Printing Pod. Empty slot: "no bookmark". (Handlers/Tiles/CursorBookmarks.cs:50-70)
- H jumps the cursor home and speaks the tile, playing the game's "Click_Notification" sound. Home is the active Printing Pod, or inside a rocket interior the first Rocket Control Station. None: "no printing pod". Arms Backspace. The game's Camera Home binding is consumed. (Handlers/Tiles/CursorBookmarks.cs:92-130; Handlers/Tiles/TileCursorHandler.cs:629-647; commit 57376e4)
- Alt+H reports direction and distance to home like Alt+digit. Not on the Mac, where Command+H hides the app: the key is swallowed there and the help line is hidden. (Handlers/Tiles/TileCursorHandler.cs:630-635, 188; changes.md 201)
- Every jump (bookmark, home, fast travel) resets the temperature band earcon and plays the landing earcons (A1). (Handlers/Tiles/TileCursorHandler.cs:641-642, 656-657, 760-761)

## Named fast travel points

- Shift+V (without Ctrl or Alt) opens the fast travel menu for the active world. Plays "HUD_Click_Open", speaks "Fast travel", then the focused row queued. (Handlers/Tiles/TileCursorHandler.cs:604-608; Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:84-98; README "Bookmarks and jump home")
- Rows: one per point on the active world, sorted by name ignoring case, each "<name>, <coords>", then a last row "Create new". (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:44-61; Handlers/Tiles/FastTravel/FastTravelStorage.cs:31-37)
- Type-ahead searches point names only; "Create new" is excluded. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:28-32)
- Enter on a point: "HUD_Click_Close", the menu closes without saying "closed", and the cursor jumps to the point and speaks the tile; arms Backspace; works when the menu was opened from build or tool mode. A point whose cell is outside the world's bounds jumps nowhere and says nothing. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:126-139; Handlers/Tiles/TileCursorHandler.cs:756-764; changes.md 245)
- Right on a point opens its actions: Rename, Relocate, Delete. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:63-78; changes.md 246, 250)
- Create new: a text prompt "Name for new fast travel point"; a blank name does nothing; otherwise the point is stored at the cursor cell and world as it was when Create new was pressed, "Created <name>" is spoken, and focus lands on the new point. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:141-152)
- Rename: a prompt "Rename fast travel point" filled with the current name; a blank name does nothing; "Renamed to <name>"; focus returns to the point's Rename action. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:154-164)
- Relocate: moves the point to the cursor cell, "Relocated <name>". The world id is not updated; the menu only lists the active world's points, so the cursor is on the same world. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:166-171)
- Delete: removes at once, no confirmation, "Deleted <name>", focus back to the point list. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:173-180)
- Escape: "closed" and "HUD_Click_Close". (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:100-113)
- The mod string "no fast travel points" exists but is never spoken, since "Create new" is always present. (OniAccessStrings.cs FAST_TRAVEL.EMPTY)
- Storage: `oniaccess-bookmarks.yml` in the colony folder of the active save, never inside the save. A save in the colony's `auto_save` folder uses the parent colony folder, so manual saves and autosaves share one file. Loaded lazily when the colony folder changes; every change is written at once. (Handlers/Tiles/FastTravel/FastTravelStorage.cs:18-136; rewrite-end-state.md "What stays identical for players")
- File format, which must not change: YAML, top-level `Points` list, each with `Id` (GUID without dashes), `Name`, `WorldId`, `Cell` (the global grid cell index), written with defaults emitted, read ignoring unknown properties. (Handlers/Tiles/FastTravel/FastTravelPoint.cs; Handlers/Tiles/FastTravel/FastTravelStorage.cs:21-23, 108, 131)
- Changes: a failed load or save logs a warning and carries on, so the player silently loses points; by the error rule this costs a feature and is `Log.Error`. A colony with no save path yet skips the write with a warning. (Handlers/Tiles/FastTravel/FastTravelStorage.cs:115-135)
- Changes: the menu is a `NavTreeHandler` today; it becomes a graph screen with submenus (rewrite-end-state.md "Deleted", "From ATS").

## Ruler

- Ctrl+B places the ruler at the cursor cell: an invisible cross along that cell's row and column. "ruler set". One ruler at a time; placing again moves it. Works on unrevealed cells. (Handlers/Tiles/CursorRuler.cs:25-29; README "Ruler")
- Ctrl+Shift+B clears it: "ruler cleared", spoken even when there was none. (Handlers/Tiles/CursorRuler.cs:31-35)
- Proximity sounds whenever the cursor cell changes, for any reason (keys, jumps, camera sync, follow): on the crosshair cell the game's "HUD_Click" UI sound; on the ruler's row or column the game's "ScheduleMenu_Select" with `Drag_Count` 12 (higher); one row or column away from either line "ScheduleMenu_Select" with `Drag_Count` 4 (lower); further away silence. No setting and no volume control. (Handlers/Tiles/CursorRuler.cs:54-110; Handlers/Tiles/TileCursorHandler.cs:347)
- Changes: the sound is polled every frame today; in the end state it hangs off the cursor's "moved" event (rewrite-end-state.md "The map").
- Skips stop when they step onto a ruler line the start cell was not on, so the crosshair is a stop from every direction. `EntersRulerLine` is called by the skip engine (K3). (Handlers/Tiles/CursorRuler.cs:43-52; Handlers/Tiles/Skip/SkipEngine.cs:72; changes.md 75)
- The ruler stores a global grid cell, so it is not tied to a world.
- The ruler survives menus opening and closing; it is dropped only when the colony view is torn down. (Handlers/Tiles/TileCursorHandler.cs:249-250, 281; changes.md 484)

## Big cursor

The code is in the tile cursor and tool files, not in M4's list (see contradictions).

- Shift+Up steps the size up through 1x1, 3x3, 5x5, 9x9, 21x21 (radius 0, 1, 2, 4, 10); Shift+Down steps down. Each change plays the game's "HUD_Click_Deselect" and speaks "<n>x<n>", interrupting. At the largest or smallest size nothing is played or spoken. The area is not re-read on a size change. (Handlers/Tiles/TileCursor.cs:23, 43-44, 119-133; Handlers/Tiles/TileCursorHandler.cs:376-392; README "Big cursor")
- Ctrl+Shift+Down resets to 1x1 with the same sound and "1x1"; already 1x1, nothing. (Handlers/Tiles/TileCursor.cs:135-139; Handlers/Tiles/TileCursorHandler.cs:367-374; changes.md 541)
- Changes: silent no-ops become spoken refusals ("Each key is registered once. A key that does nothing in the current state says so", rewrite-end-state.md "The map").
- The size resets to 1x1 when the colony view is rebuilt, which includes loading a world. (Handlers/Tiles/TileCursorHandler.cs:224-229; README "Big cursor")
- With a big cursor, arrows move the centre by the full width. The centre is clamped on both axes so the whole area stays inside the active world, so the first move near an edge can also shift the other axis. If the clamped centre does not change: "Negative" sound, no speech. (Handlers/Tiles/TileCursor.cs:174-196)
- Ctrl+Arrow and Alt+Arrow skips ignore the size and move cell by cell. (README "Big cursor")
- Landing speaks the area scan for the active overlay instead of the tile readout, then coordinates in the coordinate mode (of the centre), then the rectangle dimensions while a tool rectangle is pending. No biome change and no room name prefix are spoken in this mode. (Handlers/Tiles/TileCursor.cs:302-316)
- With a big cursor the area scan replaces the tool and build profile readouts too, because the size test comes first. (Handlers/Tiles/TileCursor.cs:307-316, 325-333)
- Shift+K and the coordinate modes report the centre cell; the mouse is locked to the centre cell; earcons and footsteps play for the centre cell only. (Handlers/Tiles/TileCursor.cs:207-209, 198; Handlers/Tiles/TileCursorHandler.cs:776-793)
- In a drag tool, Space with a big cursor adds the whole area (clamped to the world) as one rectangle, plays the drag sound for its area and speaks the rectangle summary. Enter with nothing selected applies the whole area and confirms. The Disconnect tool (line mode) ignores the size. The centre cell must be revealed or the tool says "unexplored". (Handlers/Tools/ToolHandler.cs:290-312, 349-360; Handlers/Tiles/TileCursor.cs:146-156; README "Rectangle selection"; changes.md 546)
- Sandbox tools take the area on Space the same way. Build placement does not use the area. (Handlers/Sandbox/SandboxToolHandler.cs:221-222, 282-283; README "Sandbox")

## Area scan

- The scan runs on the cells of the area inside the active world; unrevealed cells are counted and left out of every measure. All scans start with "N% unexplored" when any cell is unrevealed, rounded, at least 1%. (Handlers/Tiles/TileCursor.cs:357-374; Handlers/Tiles/AreaScan/AreaScanUtil.cs:13-20; README "Big cursor")
- Percentages throughout are of the whole area including unrevealed cells, rounded, with 1% as the floor for anything present. (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:89-96; Handlers/Tiles/AreaScan/MaterialsAreaScanner.cs:27-33)
- Which scan: Light, Radiation, Decor, Disease, Oxygen, Temperature, Crops, Rooms and Materials have their own; the default view, Power, Plumbing, Ventilation, Conveyor, Automation, Exosuit and any other overlay use the default scan. The mapping is registered in the overlay profiles (K3). (Handlers/Tiles/Overlays/OverlayProfileRegistry.cs:32-37, 62-125)
- Default scan, in order: solid %, liquid %, gas %, vacuum % (each only when present); buildings by type, most first, "N <name>"; duplicants "1 dupe" or "N dupes"; critters "1 critter" or "N critters"; orders by type, most first, "N <tool name>"; "empty" when nothing at all. (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:23-87)
- Default scan buildings: objects on the Building and AttachableBuilding layers, each counted once however many cells it covers, named by `Def.Name` (a building under construction counts under the same name as a finished one). Plants (`Growing`) are skipped, and so are buried, unrevealed `Uncoverable` objects such as buried geysers. Tiles on the foundation layer are not counted. (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:98-126; commits 319b849, c4cfe10, 329a156)
- Default scan duplicants count cells with something on the Minion layer, so two duplicants on one cell count as one. Critters count every `CreatureBrain` in each cell's pickupable chain. (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:128-142)
- Default scan orders use the game's tool names: Dig (dig placer), Mop (mop placer), Build and Deconstruct (found on every building layer, pipes, wires and bridges included, through the scanner's `OrderRouter.GetSameTypeOrderObject`, each order object once), Harvest and Uproot (on Building and AttachableBuilding), and Sweep (`MARKFORSTORAGE`, once per cell holding any debris tagged Garbage). (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:144-198; changes.md 157; commit a21944c)
- Materials: every element by share of the area, most first, "<element> N%". No mass. (Handlers/Tiles/AreaScan/MaterialsAreaScanner.cs; changes.md 540)
- Oxygen: "Oxygen N%: <median mass>" and "Polluted Oxygen N%: <median mass>" for the cells holding each; neither present: "Oxygen 0%: 0g". Mass formatted by the mod as g below 1 kg, whole kg below 1000 kg, else tonnes with one decimal, with the game's unit suffixes. (Handlers/Tiles/AreaScan/OxygenAreaScanner.cs; Handlers/Tiles/AreaScan/AreaScanUtil.cs:30-36)
- Temperature: "average <temperature>" over revealed cells, formatted by the game. (Handlers/Tiles/AreaScan/TemperatureAreaScanner.cs)
- Light: "average <lux>", integer mean, formatted by the game. (Handlers/Tiles/AreaScan/LightAreaScanner.cs)
- Decor: "average +N decor" or "average -N decor": the mean of `GameUtil.GetDecorAtCell`, each cell capped at `DecorMonitor.MAXIMUM_DECOR_VALUE`, truncated to an integer. (Handlers/Tiles/AreaScan/DecorAreaScanner.cs)
- Radiation: "average <rads>", formatted by the game. (Handlers/Tiles/AreaScan/RadiationAreaScanner.cs)
- Disease: for each germ type, "<germ name> <average>", the average being total germs over the number of germ sources found; sources are the cell's element, objects on the Building and FoundationTile layers and the items in their storage, the pickupable chain, and liquid, gas and rail contents. None: "no germs". Order is not defined. (Handlers/Tiles/AreaScan/DiseaseAreaScanner.cs; changes.md 401; commit 2d7c640)
- Rooms: each distinct room once: "<room type>" or "N <room type>" when several of a type; rooms with no type or the neutral type as "N uncategorized"; none: "no rooms". (Handlers/Tiles/AreaScan/RoomsAreaScanner.cs)
- Crops: plants on the Building layer grouped by name, most first, "N <plant>, P% grown" (average growth). None: "no plants". (Handlers/Tiles/AreaScan/CropsAreaScanner.cs)
- A scan that throws logs `Log.Error` and speaks "scan error". (Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:14-21 and each scanner)
- Changes: the end state says each readout section declares its own visibility so fog rules live in one place; the area scan does its own fog test today (rewrite-end-state.md "The map").

## Entity picker

- Enter on a revealed cell collects every selectable object there: the single objects on the Building, FoundationTile, Backwall, Minion, wire, conduit, conveyor, automation wire and gate layers and their connector layers; everything in the pickupable chain; and anything whose collider covers the cell centre (this is how the element's selection object is found). Only active, selectable objects. The element's selection object is dropped when its alternate object is already listed. (Handlers/Tiles/EntityPickerHandler.cs:93-173)
- The collision query is deliberate: a switch to object-layer lookups was tried and reverted. (commits 80a8508, 0123976, b05a86f, d703256)
- Order: buildings on the Building layer, then tiles and utilities, then duplicants, critters, debris and props, then backwalls (drywall, Gravitas lab walls), then the element. (Handlers/Tiles/EntityPickerHandler.cs:175-187; changes.md 58)
- Unrevealed cell: "unexplored". Nothing selectable: "nothing to select". Exactly one: it is selected at once and the details screen opens, nothing else spoken. (Handlers/Tiles/TileCursorHandler.cs:801-818)
- Two or more: "HUD_Click_Open", "select an object" queued, then the first row queued. (Handlers/Tiles/EntityPickerHandler.cs:53-62)
- Row label: the game's hover-card block that starts with the object's name (each block used once, case-insensitive), else the debris display name (with the Loose and Bottled prefixes); then the building's settings from `BuildingSettings.Describe`, after a comma. (Handlers/Tiles/EntityPickerHandler.cs:195-229; README "Entity picker"; changes.md 100)
- Enter on a row: the picker closes first, then the select tool is activated if needed and the object selected, opening its details screen. The close must come before the select. (Handlers/Tiles/EntityPickerHandler.cs:69-79; commit 0bb3e36)
- Escape: "closed". Closing plays "HUD_Click_Close". (Handlers/Tiles/EntityPickerHandler.cs:64-91)
- Changes: the object list and the hover-card labels are captured once when the picker opens; in the end state the screen declares its rows from the live cell on each render and focus is keyed by the object (rewrite-end-state.md "The rules").

## Colony status readouts

- Q: "Block <hour>, cycle <n>" (hour 0 to 23 from `ScheduleManager.GetCurrentHour`, cycle from `GameUtil.GetCurrentCycle`, which matches the on-screen clock), then ", Red Alert" or ", Yellow Alert" (the game's notification names) for the active world. (Handlers/Tiles/GameStateMonitor.cs:81-91; changes.md 139, 304; commit 0cda89e)
- Shift+Q: the game's "Time Played: N hours" with two decimals. (Handlers/Tiles/GameStateMonitor.cs:98-102)
- S: colony summary for the active world, parts joined with ", ", in order: (Handlers/Tiles/GameStateMonitor.cs:104-212; README "Colony status")
- S part 1, Prehistoric Planet (DLC4) only, while the Demolior impactor exists: "Demolior N%, <cycles left>". (Handlers/Tiles/GameStateMonitor.cs:109-123; changes.md 511)
- S part 2: "N dupes"; with Spaced Out, "<on this world>/<cluster total> dupes". (Handlers/Tiles/GameStateMonitor.cs:125-135)
- S part 3, only if any: "N sick". (Handlers/Tiles/GameStateMonitor.cs:137-148)
- S part 4: rations as the game's calorie format, then ", rising" or ", falling". (Handlers/Tiles/GameStateMonitor.cs:150-161)
- S part 5: "N% stress" for the highest stress on the active world, then a trend. (Handlers/Tiles/GameStateMonitor.cs:163-172)
- S part 6, Bionic Booster (DLC3) only and only when a bionic duplicant lives on the world: electrobank energy in the game's joule format, then a trend. (Handlers/Tiles/GameStateMonitor.cs:174-199)
- S prefix: "<world name>: " when the cluster has another discovered world. Nothing at all is spoken if every part failed. (Handlers/Tiles/GameStateMonitor.cs:201-211; changes.md 303; commits 5bb8958, cee1051)
- Trends compare the world tracker's average over the last 30 game seconds with the last 150: rising or falling beyond 500 kcal for rations, 1 point for stress, 10000 J for electrobanks, otherwise no trend word. The game's `Tracker.GetDelta` is not used because its baseline starts at -1 and reports a false rise. README says "10-minute history"; the code says 150 seconds. (Handlers/Tiles/GameStateMonitor.cs:223-233; commit 486ca11)
- Each S part is guarded on its own and a failure there is `Log.Error`. (Handlers/Tiles/GameStateMonitor.cs:214-221)
- Ctrl+R toggles red alert on the active world. Nothing is spoken by the key; the state change is announced by the monitor below. (Handlers/Tiles/GameStateMonitor.cs:93-96; Handlers/Tiles/TileCursorHandler.cs:610-615)
- Changes: Ctrl+R calls `AlertManager.ToggleRedAlert` directly and so misses the game's click sound; the game's control is `MeterScreen.RedAlertButton` (a `MultiToggle`), which the end state presses. (~/oni-rig/game-source/Assembly-CSharp/MeterScreen.cs:26, 56-86)
- Backtick cycles the game speed slow, medium, fast, wrapping, playing the game's "Speed_Change" with `Speed` 1 to 3. Pausing is not touched. The speed is announced by the monitor. (Handlers/Tiles/GameStateMonitor.cs:72-79; Handlers/Tiles/TileCursorHandler.cs:361-365)
- Changes: backtick calls `SpeedControlScreen.SetSpeed` and `OnSpeedChange` directly; the game's controls are the slow, medium and fast `KToggle`s on `SpeedControlScreen`, whose click handlers play the same sound. (~/oni-rig/game-source/Assembly-CSharp/SpeedControlScreen.cs:70-84)
- Automatic lines, all interrupting today: pause ("Pause", the game's pause button tooltip string), unpause ("unpaused, <speed>"), a speed change on its own (the game's "SLOW", "MEDIUM", "FAST"), a new cycle ("Cycle N"), red alert on ("Red Alert") and off ("Red Alert off"), and, only when red alert did not change, yellow alert on and off. The first frame only records state, so a load does not announce a pause. (Handlers/Tiles/GameStateMonitor.cs:16-70, 244-251; commit 449aef2; README "Colony status")
- The alert lines compare the active world's alert state frame to frame, so switching worlds can announce another world's alert change. (Handlers/Tiles/GameStateMonitor.cs:19, 26-27)
- Changes: these automatic lines are game events: in the end state they queue and go through the event dispatcher with a setting each (rewrite-end-state.md "Speech, events, settings"). See contradictions for which thread owns them.
- README lists more readouts under "Colony status" whose code is outside M4's files: D (pinned diagnostics, worst first, "<name>: <message or opinion>, <value>", or "no alerts"; Handlers/Tiles/TileCursorHandler.cs:836-878), Shift+D (opens the game's diagnostics screen), Shift+P (pinned resources; Handlers/Resources/ResourceHelper.cs:236), Shift+I (resource browser), W (world selector). See contradictions.

## Auto-Sweeper activity

- The I key's tooltip summary leads with the arm's state when the cell holds an Auto-Sweeper and the summary is the sweeper's own block, or when there is no summary at all: "arm off" (not operational), "arm idle" (no fetch-area chore, or nothing to report), "collecting <item>, <amount>, from <source>", "holding <item>, <amount>, delivering to <building>, <coords>", or "delivering to <building>, <coords>" when the claw is empty. The I key itself is K3's. (Handlers/Tiles/SweeperActivity.cs:26-92; Handlers/Tiles/TileCursorHandler.cs:972-994; changes.md 105)
- The amount being collected is the chore's reserved amount, or the whole pile while the reservation is still zero. What is held is read from the arm's own storage, not the chore. (Handlers/Tiles/SweeperActivity.cs:83-109)
- Item amounts: countable items (rations, artifacts) in units, others as mass, both formatted by the game; a zero mass per unit falls back to mass. (Handlers/Tiles/SweeperActivity.cs:118-125)
- Sources: the building holding the item ("<name>, <coords>"), or the coordinates where loose debris lies. (Handlers/Tiles/SweeperActivity.cs:131-147)
- While an Auto-Sweeper is the open details screen target, each completed pickup is spoken, queued, "Picked up <item>, <amount>, from <source>", and each completed delivery "Dropped <item>, <amount>, to <building>, <coords>". Setting "Auto-Sweeper activity readout", Miscellaneous, on by default. Silent while the mod is off or the load gate is closed. (Patches/SweeperActivityPatches.cs; ModConfig.cs:40; changes.md 106)
- The pickup is caught by a prefix on `Pickupable.OnCompleteWork`, because after the body runs the item sits in the arm and its source is gone; the amount comes from the worker's `PickupableStartWorkInfo`. (Patches/SweeperActivityPatches.cs:47-76)
- The delivery is caught by a prefix on `FetchAreaChore.StatesInstance.DeliverComplete`, mirroring the body's success checks so a delivery about to fail is not announced; the amount is the smaller of what the arm carries and the delivery's requested amount. (Patches/SweeperActivityPatches.cs:78-111)
- The pickup prefix also fires the sweeper pickup earcon (A1). The pickup hook runs for every pickup in the colony, so its checks are ordered cheapest first. (Patches/SweeperActivityPatches.cs:30-44, 56-57)
- Changes: the narration lines are game-started; the must-not-lose list makes "Auto-Sweeper pickups and deliveries" an event (rewrite-must-not-lose.md "Notifications and events").
- The details screen's "In Range" list for a sweeper is `Handlers/Screens/Details/SweeperRangeSection.cs`, owned by the details threads, not M4.

## Conduit flow readout

The readout text is composed in the tile readout's conduit section (K3); M4 owns the tracking and wording underneath.

- Flow direction readout setting: Utility Readouts, on by default. In the plumbing, ventilation and conveyor overlays a line's readout gains its recent flow, and in the power overlay the circuit load. (ModConfig.cs:33; Handlers/Tiles/Sections/ConduitSection.cs:87-117; README "Utility readouts")
- Flow history: once per game second (when the flow manager's own one-second update runs), the last flow direction and content of every conduit is recorded into a 20-sample ring per conduit type (gas, liquid, rail). The history clears when that network's conduits are rebuilt. (Conduit/FlowTracker.cs; Patches/ConduitFlowPatches.cs:13-46)
- Flow wording: each content with its direction shares over the sampled window, most-moved content first, directions largest first: "Water, 80% right 15% up"; several contents joined with ", ". A rail sample whose item was destroyed in the same step keeps its direction and is spoken without a name. (Conduit/FlowSpeech.cs:12-59; Conduit/FlowTracker.cs:107-121; changes.md 385, 39)
- Nothing moved in the window: "empty" if the cell is empty now, else "not flowing". No samples yet: nothing. (Conduit/FlowSpeech.cs:17-23; commit 8f0d4dc)
- When nothing moved and the cell is not a Flow Conflict, the routing the network will use is added: "will flow left", "will flow down and right", "will flow up, left and right". (Conduit/FlowRouting.cs:12-77; Handlers/Tiles/Sections/ConduitSection.cs:94-99; changes.md 24)
- Flow Conflict, the game's hover-card test: the network has an intake, this cell is not one, and the routing gives the cell no way out. Spoken with the game's own "Flow Conflict" text whether or not the game's Pipe Flow filter is on. Also used by the scanner's warnings (M3). (Conduit/FlowRouting.cs:42-58; Handlers/Tiles/Scanner/Backends/WarningBackend.cs:427)
- Power: "<N> percent", the circuit's watts used over its maximum safe wattage, truncated, can exceed 100. (Handlers/Tiles/Sections/ConduitSection.cs:104-116; changes.md 383)
- Liquid and gas bridge input cells: the game's flow solver never records a direction for them because the bridge drains them in the same step, so the mod captures each bridge transfer (element and direction from input towards the bridge's origin) and uses it for the input cell. Recorded only when the input cell's mass actually fell during the bridge update. Rail bridges are a different class and are not captured. (Conduit/BridgeFlowCapture.cs; Patches/ConduitFlowPatches.cs:48-82; commits 6afff83, 9fc1b1c)
- The capture also keeps a map from each bridge's input cell to its output cell, which the flow sonifier uses (A1). That map is never cleared today. (Conduit/BridgeFlowCapture.cs:25-38, 52-66)
- The trackers are created on `Game.OnPrefabInit`, and again on a module reload mid-game, and their rebuild subscriptions are undone on dispose. (Conduit/FlowTracker.cs:37-56; ModuleMain.cs:110, 127; commit 798a3cb)
- Changes: the patches read the private `elapsedTime`, `inputCell` and `outputCell` through `Traverse`; typed access in the end state. (Patches/ConduitFlowPatches.cs:17-18, 36-37, 52-63)

## Game sounds used by M4 features

- "Negative": no duplicants, no bots, big cursor at the world edge. (Handlers/Tiles/DupeNavigator.cs:41; Handlers/Tiles/BotNavigator.cs:39; Handlers/Tiles/TileCursor.cs:170, 193, 515-517)
- "HUD_Click_Deselect": big cursor size change. (Handlers/Tiles/TileCursorHandler.cs:370)
- "UserNavPoint_set" and "UserNavPoint_recall" with `userNavPoint_ID`: bookmarks. "Click_Notification": jump home. (Handlers/Tiles/CursorBookmarks.cs:98, 132-148)
- "HUD_Click", "ScheduleMenu_Select" with `Drag_Count`: ruler. (Handlers/Tiles/CursorRuler.cs:89-110)
- "Speed_Change" with `Speed`: backtick. (Handlers/Tiles/GameStateMonitor.cs:235-242)
- "HUD_Click_Open" and "HUD_Click_Close": fast travel menu and entity picker. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:85, 111, 129; Handlers/Tiles/EntityPickerHandler.cs:54, 65)

## Help lines

- Today's help lines for these keys come from `Handlers/Tiles/TileCursorHandler.cs:156-213`: "Increase or decrease cursor size", "Reset cursor to 1x1", "Select object at cursor", "Read cycle status", "Read total playtime", "Read colony status", "Toggle red alert", cycle game speed, "Jump to Printing Pod", "Distance to Printing Pod" (not on Mac), "Set bookmark", "Jump to bookmark", "Distance to bookmark", "Place ruler at cursor", "Clear ruler", "Cycle through duplicants", "Cycle through bots", "Jump cursor to current duplicant, or open details", "Follow current duplicant with camera" (listed for both follow keys), "Check if current duplicant can reach cursor tile", "Open fast travel menu". Reuse their keys.

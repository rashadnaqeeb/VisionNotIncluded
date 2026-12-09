# Parity: M1 Tools

M1 owns the modes for the game's drag tools (dig, cancel, deconstruct, prioritize, disinfect, sweep, attack, mop, capture, harvest, empty pipe, disconnect, paste blueprint), rectangle selection, tool filters, priority keys in tools, target counts, the armed-tool mode for copy settings, move-to and place, the sandbox tools with their parameter menu and selectors, and the germ overlay's disinfect settings panel. The building tool is M2.

All paths below are under `legacy/OniAccess/` unless they start with `~/oni-rig` or `docs`.

## Entering and leaving a tool mode

- A tool mode is entered whenever the game's active tool changes to a tool, however it was turned on (the game's own tool hotkeys included): the tile cursor listens to the game's ActiveToolChanged event (hash 1174281782), pops any tool modes above itself and pushes the mode for the new tool. (Handlers/Tiles/TileCursorHandler.cs:935-970; docs/hotkey-reference.md "Tile Cursor"; changes.md 555)
- Which mode: a sandbox tool type gets the sandbox mode; CopySettingsTool, MoveToLocationTool and PlaceTool get their own modes; any other DragTool gets the tool mode. BuildTool, UtilityBuildTool and WireBuildTool are left to M2, and nothing is pushed while the build mode or the action menu is on top. (Handlers/Tiles/TileCursorHandler.cs:935-970)
- Changes: one mode per game tool, entered whenever the game's tool turns on, is the end state's own rule; the dispatcher lives in the tile cursor today. (docs/rewrite-end-state.md "Building and tools")
- The key that turned the tool on is ignored for one frame, so a game tool hotkey bound to a digit does not also set a priority. (Handlers/Tools/ToolHandler.cs:131, 208-212; Handlers/Sandbox/SandboxToolHandler.cs:103, 146-149; commit ce66588)
- A DragTool the mod has no entry for (the game's DebugTool) still gets the tool mode, announced as "tool". (Handlers/Tools/ToolHandler.cs:534; Handlers/Tiles/TileCursorHandler.cs:968)
- When the game switches to the select tool by itself (any mode): speak "canceled", play Tile_Cancel, leave the mode. (Handlers/Tools/ToolHandler.cs:151-157; Handlers/Sandbox/SandboxToolHandler.cs:133-139; Handlers/Tools/CopySettingsHandler.cs:44-50; MoveToLocationHandler.cs:46-52; PlaceToolHandler.cs:43-49; commit a0492de)
- Leaving the tool or sandbox mode clears the game's tool menu selection (`ToolMenu.ClearSelection`), activates the select tool, and makes the next overlay change within two frames queue instead of interrupt, so "canceled" or the confirm summary is not cut off by the overlay name the game restores. (Handlers/Tools/ToolHandler.cs:660-671; Handlers/Sandbox/SandboxToolHandler.cs:451-462; Handlers/Tiles/TileCursorHandler.cs:40, 299-312)
- Tab in a tool, sandbox or armed-tool mode is not consumed: it reaches the tile cursor, which activates the select tool (so the mode says "canceled" and closes) and opens the action menu. (Handlers/Tiles/TileCursorHandler.cs:355-359, 795-799)
- Shutting down: if the player controller is gone when the mode starts, it logs a warning and does nothing. (Handlers/Tools/ToolHandler.cs:103-106; commit b5b01d8)

## Tool list (Tools category of the action menu)

- Twelve tools, in this order: Dig, Cancel, Deconstruct, Prioritize, Disinfect, Sweep (ClearTool, game name from MARKFORSTORAGE), Attack, Mop, Capture, Harvest, Empty Pipe, Disconnect. Names are the game's `STRINGS.UI.TOOLS.<X>.TOOLNAME`. (Handlers/Tools/ToolHandler.cs:762-837)
- The list is the first category of the action menu, opened with Tab from the map; the action menu itself is M2's screen. Type-ahead finds tools alongside buildings. (Handlers/Build/ActionMenuHandler.cs:71-102; README "Tools", "Building")
- Choosing a tool activates it through the game's tool menu entry for that tool name (`ToolMenu.ChooseCollection` then `ChooseTool`, both private, called by reflection); if no entry exists, it activates the matching `PlayerController.tools` entry and plays the ClickObject UI sound. (Handlers/Tools/ToolPickerHandler.cs:81-123)
- Changes: choosing a tool should press the tool's own toggle (`ToolMenu.ToolInfo.toggle`) rather than call `ChooseTool`. (docs/rewrite-end-state.md "The rules"; ~/oni-rig/game-source/Assembly-CSharp/ToolMenu.cs:12-58, 527-555)
- The game ignores choosing the tool that is already selected in its tool menu (`ToolMenu.ChooseTool` returns early), which is why every exit clears the tool menu selection. (~/oni-rig/game-source/Assembly-CSharp/ToolMenu.cs:527-532; Handlers/Tools/ToolHandler.cs:668)
- Harvest picks its mode first: choosing Harvest opens the filter menu with "when ready" and "do not harvest" read from the harvest tool's own options, before the tool is active. (Handlers/Tools/ToolInfo.cs:12; Handlers/Tools/ToolHandler.cs:818-823; Handlers/Tools/ToolFilterHandler.cs:91-103; Handlers/Build/ActionMenuHandler.cs:157-164; changes.md 110; commit 5298543)
- Dropped: `ToolPickerHandler` as a menu ("tool menu") is never opened by anything; only its static activation helpers and its help list are used. (Handlers/Tools/ToolPickerHandler.cs; no `new ToolPickerHandler` anywhere under legacy/OniAccess)
- Game tool hotkeys stay live on the map and enter the tool's mode. Overwritten by mod keys on the map: Disinfect (by tooltip read), Disconnect (by the diagnostic browser), and the sandbox Sample and Sprinkle hotkeys (by Shift+K and Shift+N). The Sweep hotkey was given back to the game. (README "Tool hotkeys"; docs/hotkey-reference.md "Tile Cursor", "Overwritten Game Functions"; changes.md 310)

## Tool mode announcement

- On entry it speaks, interrupting: tool name, then filter name, then priority: "Dig, priority 5", "Deconstruct, All, priority 5", "Cancel, All", or just the name. Formats ACTIVATION_WITH_FILTER "{0}, {1}, {2}", ACTIVATION "{0}, {1}", ACTIVATION_PLAIN "{0}". (Handlers/Tools/ToolHandler.cs:132, 533-565)
- Priority text: "priority N" for basic, "emergency priority" for top priority, read from the tool menu's priority screen. Only for tools that take a priority. (Handlers/Tools/ToolHandler.cs:538-548; changes.md 76)
- Filter text: the name of the one radio filter that is on, from `STRINGS.UI.TOOLS.FILTERLAYERS.<name>.NAME`. A menu with any checkbox (inclusive) filter, which is the dig tool's, names no filter. (Handlers/Tools/ToolHandler.cs:567-586; changes.md 109)
- When the mode is uncovered again (after the filter menu closes), the announcement is spoken again with the new filter. (Handlers/HandlerStack.cs:93-97; Handlers/Tools/ToolHandler.cs:100-133)

## Rectangle selection (tool mode)

- Space: set the first corner ("corner set", drag sound with tile count 1), then the opposite corner, which completes a rectangle and speaks its summary. Several rectangles can be added before confirming. (Handlers/Tools/ToolHandler.cs:288-344; README "Rectangle selection")
- Rectangle summary: "{w}x{h}, {valid} valid" or "{w}x{h}, {valid} valid, {invalid} invalid". A cell is invalid when it is outside the map, unrevealed, or the tool's count for it is 0; valid adds the count. (Handlers/RectangleSelection.cs:221-270; commit 9071d4b)
- For the paste blueprint tool the valid number is the count over all usable cells at once, and only unusable cells are invalid. (Handlers/RectangleSelection.cs:218-258; Handlers/Tools/ToolHandler.cs:705-714)
- Space on an unrevealed cell: Negative sound and "unexplored"; nothing is set. (Handlers/Tools/ToolHandler.cs:291-295; commit d956d71)
- With the big cursor (radius above 0), Space adds the whole cursor area as one rectangle and speaks its summary; the drag sound uses the area. (Handlers/Tools/ToolHandler.cs:297-311; README "Rectangle selection"; changes.md 546)
- Disconnect is a line tool: it ignores the big cursor, and the second corner must be in the same row or column and at most one cell away, else "adjacent cells only". (Handlers/Tools/ToolHandler.cs:313-330; Handlers/Tools/ToolHandler.cs:830-835)
- Docs differ: README says the disconnect tool "always uses single-cell selection"; the code uses two corners limited to adjacent cells. (README "Rectangle selection"; Handlers/Tools/ToolHandler.cs:313-330)
- While a first corner is pending, moving the cursor plays the tool's drag sound with tileCount = width + height - 1. (Handlers/Tools/ToolHandler.cs:214-222; Handlers/RectangleSelection.cs:212-216)
- Drag sound: the tool's drag sound event at the cursor position with the "tileCount" parameter; Tile_Drag for most tools, Tile_Drag_NegativeTool for Cancel and Disconnect. (Handlers/RectangleSelection.cs:272-282; Handlers/Tools/ToolHandler.cs:656-658, 762-837)
- Changes: the game has the sound names as `DragTool.GetDragSound` and `GetConfirmSound` (protected virtual); use them instead of the table. The table's ConfirmSound field is never read. (~/oni-rig/game-source/Assembly-CSharp/DragTool.cs:275-283; CancelTool.cs:28-36; Handlers/Tools/ToolInfo.cs:16)
- Ctrl+G toggles single-cell mode: "single selection" (a pending first corner is cleared) or "rectangle selection". In single mode Space adds the cursor cell as a 1x1 rectangle, plays the drag sound with 1 and says "selected"; it does not check whether the cell is already selected. (Handlers/Tools/ToolHandler.cs:472-493; changes.md 405)
- Shift+Space removes the cursor cell from the completed rectangles by splitting the rectangle that contains it into up to four rectangles, and says "cleared"; it says nothing when the cell is in no rectangle, and it ignores a pending corner. (Handlers/Tools/ToolHandler.cs:466-470; Handlers/RectangleSelection.cs:104-140; changes.md 406)
- Docs differ: the hotkey reference calls Shift+Space "Clear rectangle" in the tool table and omits Ctrl+G. (docs/hotkey-reference.md "Tool Handler")
- The setting "Rectangle size while selecting" (Off, Append, Prepend; Off by default) adds "{w}x{h}" of the pending rectangle to each cursor readout, outside the coordinates. The tool mode reports its pending corner only in rectangle mode; sandbox only for rectangle tools; M2's build rectangle mode as well. (Handlers/Tiles/TileCursor.cs:453-479; ModConfig.cs:24; Handlers/ConfigHandler.cs:270-282; changes.md 107; commit b645e4c)
- The readout says "selected" first for a cell in the selection (filled rectangles; hollow rectangles only on their edges). (Handlers/Tiles/ToolProfiles/Sections/SelectionSection.cs; Handlers/RectangleSelection.cs:34-45)

## Confirming (Enter in tool mode)

- With no selection: on an unrevealed cell, Negative and "unexplored" and the mode stays; with the big cursor (not Disconnect) the cursor area is selected; otherwise the cursor cell. (Handlers/Tools/ToolHandler.cs:346-361; README "Rectangle selection")
- With a pending first corner, Enter completes the rectangle at the cursor (visibility and the Disconnect adjacency rule checked first). (Handlers/Tools/ToolHandler.cs:363-384; changes.md 444)
- Counts are taken before anything is submitted, because the tool changes the cells. (Handlers/Tools/ToolHandler.cs:403; commit 9071d4b)
- Count total 0: "no valid cells", Negative, leave the tool. (Handlers/Tools/ToolHandler.cs:403-409)
- Each rectangle is submitted as a mouse drag: `OnLeftClickDown` at one corner and `OnLeftClickUp` at the other, positions from `Grid.CellToPosCCC(cell, SceneLayer.Move)`. (Handlers/Tools/ToolHandler.cs:411-426)
- The game's confirm sound is silenced for every rectangle but the last, through a patch on `DragTool.GetConfirmSound` that returns null while a flag is set. (Patches/DragToolPatches.cs; Handlers/Tools/ToolHandler.cs:412-426)
- Then the summary is spoken and the tool is left. The tool is one-shot: every confirm exits. (Handlers/Tools/ToolHandler.cs:428-429)
- Summary format: the tool's confirm string with {0} count, {1} priority (the number, or "emergency priority"), {2} "item" or "items". Strings: dig "marked {0} for digging at priority {1}", mop, disinfect, sweep, deconstruct ("marked {0} for ... at priority {1}"), cancel "cancelled {0} {2}", prioritize "updated {0} {2} to priority {1}", harvest "set harvest on {0} plants at priority {1}", attack, capture, empty pipe "marked {0} pipe cells for emptying at priority {1}", disconnect "disconnected {0} segments", paste blueprint "blueprint applied to {0} {2}". (Handlers/Tools/ToolHandler.cs:588-643; OniAccessStrings.cs TOOLS)
- Dig with the plants filter on also counts plants to uproot: ", 1 plant to uproot" or ", {n} plants to uproot" is added; when only plants are found the line is just the plant count. (Handlers/Tools/ToolHandler.cs:593-650; changes.md 184; commit 99534f3)
- Cells are counted once across overlapping rectangles, and only valid, revealed cells. (Handlers/Tools/ToolHandler.cs:589-610)
- The confirm count is the mod's prediction of what the tool will mark, not a reading of what it did.

## Target counts per tool

Each counts a cell as 0 or 1 unless noted. Filters are the tool's current filters.

- Dig: 0 on a foundation tile or an existing dig order; a solid cell counts when the Tiles filter is on; a non-solid cell with a natural backwall counts when the Natural Backwall filter is on. (Handlers/Tools/ToolHandler.cs:859-868)
- Dig uproot: the Building layer object, else the Plants layer one, if it has `IDigActionEntity` and is not already marked for uproot or carve; each object once. Mirrors `DigAction.Uproot`. (Handlers/Tools/ToolHandler.cs:843-857)
- Mop: no mop order, not solid, liquid, a solid cell below, and mass at most 150 kg. (Handlers/Tools/ToolHandler.cs:870-877)
- Sweep: any item in the cell's pickupable chain, not a duplicant, that is clearable. (Handlers/Tools/ToolHandler.cs:879-895)
- Disinfect: any object on any of the 45 layers with `Disinfectable` and germs. (Handlers/Tools/ToolHandler.cs:897-905)
- Harvest: a harvest-designatable plant at the cell or whose area covers it. (Handlers/Tools/ToolHandler.cs:907-914)
- Deconstruct: an object with `Deconstructable` or `Demolishable` whose filter layer is on. (Handlers/Tools/ToolHandler.cs:916-927; changes.md 515)
- Cancel: any object whose filter layer is on. (Handlers/Tools/ToolHandler.cs:929-938)
- Prioritize: a prioritizable object (icon shown, prioritizable) whose prioritize filter layer is on, walking pickupable chains and skipping duplicants. (Handlers/Tools/ToolHandler.cs:940-965)
- Empty pipe: an object on an active filter's object layer with `IEmptyConduitWorkable`. (Handlers/Tools/ToolHandler.cs:967-976)
- Disconnect: a building on an active filter layer whose complete prefab has `IHaveUtilityNetworkMgr`. (Handlers/Tools/ToolHandler.cs:978-990)
- Attack: every faction member at the cell that the duplicants do not assist (more than 1 per cell possible). (Handlers/Tools/ToolHandler.cs:992-1001)
- Capture: every capturable that allows capture at the cell. (Handlers/Tools/ToolHandler.cs:1003-1010)
- Paste blueprint: from a duplicant source, every other duplicant with a wearable accessorizer; from a building, every other building of the same type with a facade; each once over all cells. Mirrors `CopyCosmeticsTool.OnDragTool`. (Handlers/Tools/ToolHandler.cs:716-754)
- Changes: the filter checks are hand copies of `FilteredDragTool.IsActiveLayer`, `GetFilterLayerFromGameObject` and `PrioritizeTool.GetFilterLayerFromGameObject`, which are public; use them. (Handlers/Tools/ToolHandler.cs:1012-1118; ~/oni-rig/game-source/Assembly-CSharp/FilteredDragTool.cs:30-53, 155-207; PrioritizeTool.cs:26; docs/rewrite-end-state.md "Building and tools")
- The cancel count does not include the attack and capture marks the cancel tool also clears in `OnDragComplete`. (~/oni-rig/game-source/Assembly-CSharp/CancelTool.cs:54-60; Handlers/Tools/ToolHandler.cs:929-938)

## Cancel all on map (Ctrl+Delete, cancel tool only)

- Drags the cancel tool over the active world's whole bounds and speaks "cancelled {filter} on entire map", then leaves the tool. No count and no zero check. (Handlers/Tools/ToolHandler.cs:432-451; changes.md 336)
- The filter name is the active radio filter's game name; when none is found, the literal English "all" is spoken. (Handlers/Tools/ToolHandler.cs:447)
- In other tools the key is consumed and does nothing, silently. (Handlers/Tools/ToolHandler.cs:265-269, 432-435)

## Priority (0 to 9 in tool mode)

- 0 sets emergency (top priority, value 1), 1 to 9 set basic priority; it plays the game's priority confirm sound and speaks "emergency priority" or "priority N". Keypad digits work too. (Handlers/Tools/ToolHandler.cs:256-263, 499-513; changes.md 532)
- It is set on the tool menu's priority screen (`ToolMenu.Instance.PriorityScreen.SetScreenPriority`). (Handlers/Tools/ToolHandler.cs:510)
- Changes: the priority screen has its own buttons (`buttons_basic`, the emergency button); pressing them replaces calling `SetScreenPriority` and playing the sound by hand. (~/oni-rig/game-source/Assembly-CSharp/PriorityScreen.cs:40-60, 96-140; docs/rewrite-end-state.md "The rules")
- Cancel, Disconnect and paste blueprint take no priority: the digit is consumed and nothing is said. (Handlers/Tools/ToolHandler.cs:256-263, 770-775, 830-835)
- Changes: a key that does nothing in the current state says so. (docs/rewrite-end-state.md "The map")

## Filters

- F opens the filter menu for tools that have one: Dig, Cancel, Deconstruct, Prioritize, Harvest, Empty Pipe, Disconnect. In other tools F is consumed silently. (Handlers/Tools/ToolHandler.cs:250-254, 519-523, 762-837; README "Filters")
- The menu lists the parameter menu's current toggles except disabled ones, named `STRINGS.UI.TOOLS.FILTERLAYERS.<name>.NAME`; focus starts on the one that is on. (Handlers/Tools/ToolFilterHandler.cs:85-89, 105-128)
- Radio filters speak "name" plus ", selected" for the current one, role radio. Checkbox filters (dig) speak "name, on" or "name, off", role toggle. (Handlers/Tools/ToolFilterHandler.cs:61-83; changes.md 156)
- Enter on a radio filter: it is applied, any selection is cleared, the name is spoken with ", selection cleared" when there was one, and the menu closes. (Handlers/Tools/ToolFilterHandler.cs:146-199; README "Filters")
- Enter on a checkbox filter toggles it, speaks "name, on/off" and the menu stays open. (Handlers/Tools/ToolFilterHandler.cs:163-166, 190-192; changes.md 184)
- Applying sets the shared ToggleData states and invokes the parameter menu's private `OnChange` by reflection. (Handlers/Tools/ToolFilterHandler.cs:158-179)
- Changes: press the live widget's MultiToggle, or use the game's public `ToolParameterMenu.TryClickToggle(name)`, which runs the game's own `ChangeToSetting` and `OnChange`. (~/oni-rig/game-source/Assembly-CSharp/ToolParameterMenu.cs:181-212, 259-268; docs/rewrite-end-state.md "The rules")
- Escape closes with "closed". An empty toggle list logs a warning, says "closed" and closes. Open and close play HUD_Click_Open and HUD_Click_Close. (Handlers/Tools/ToolFilterHandler.cs:105-142, 201-210)
- From the Harvest pick (before activation), choosing a mode activates the tool first, then applies the mode, then enters the tool mode. The choice is read before activation because activation closes the menu. (Handlers/Tools/ToolFilterHandler.cs:150-156, 196-198; commit 5298543)
- The parameter menu keeps the last tool's toggles after `ClearMenu`, so it cannot be read for a tool that is not active yet. (Handlers/Tools/ToolFilterHandler.cs:91-95; ~/oni-rig/game-source/Assembly-CSharp/ToolParameterMenu.cs:214-222)

## Overlay-driven filters

- Switching to the power, liquid, gas, conveyor or automation overlay while a filtered tool is active makes the game switch the tool's filter; the mode clears any selection and queues "filtered" or "filter removed", with ", selection cleared" when there was a selection. (Handlers/Tools/ToolHandler.cs:159-183; README "Filters")
- The mode predicts the filter from the overlay id, because its handler runs before the tool's. Any other overlay is predicted as All and spoken as "filter removed". (Handlers/Tools/ToolHandler.cs:185-202; commit 96fd8fc)
- The game actually does more: in a utility overlay it sets every other filter to Disabled, and on leaving it restores the player's own saved filter, which need not be All; it does nothing during a timelapse capture. The mod's "filter removed" can be wrong after a player chose a filter. (~/oni-rig/game-source/Assembly-CSharp/FilteredDragTool.cs:106-145, 226-275)
- Dig ignores overlays: the dig tool overrides the overlay handler, so nothing is announced. (Handlers/Tools/ToolHandler.cs:163-166; ~/oni-rig/game-source/Assembly-CSharp/DigTool.cs:28-34)
- Tools keep the overlay's readout: the tool's sections are put in front of the current overlay's sections. (Handlers/Tiles/ToolProfiles/ToolProfile.cs; Handlers/Tiles/TileCursor.cs:325-333; changes.md 316)

## Escape in tool mode

- "canceled", Tile_Cancel, leave the tool. (Handlers/Tools/ToolHandler.cs:274-282)

## Tool readouts (cursor readout while a tool is active)

Prepended to the overlay's sections: "selected" first, then the tool's section.

- Dig: "missing dig skill" when the cell's solid element needs a dig perk no duplicant on that world has (hardness 50 and up very firm, 150 nearly impenetrable, 200 super-duper hard, 251 radioactive, 255 unobtanium); then "dig order, {priority}" or "dig order". (Handlers/Tiles/ToolProfiles/Sections/DigToolSection.cs; changes.md 305)
- Mop: "mop order, {priority}" or "mop order". (Handlers/Tiles/ToolProfiles/Sections/MopToolSection.cs)
- Disinfect: for the building, the tile and every item in the cell: "marked for disinfect", or "{name}, {germ name}, {count}" when it carries germs. (Handlers/Tiles/ToolProfiles/Sections/DisinfectToolSection.cs)
- Sweep: for each clearable item (not duplicants, not critters): "marked for sweep, {priority}", "marked for sweep", or its name. Marked means it has the Garbage tag. (Handlers/Tiles/ToolProfiles/Sections/SweepToolSection.cs)
- Attack: each hostile or neutral living thing: "{name}, marked for attack" or "{name}". (Handlers/Tiles/ToolProfiles/Sections/AttackToolSection.cs)
- Capture: each capturable: "{name}, marked for capture", "{name}, {game's not capturable text}", or "{name}". (Handlers/Tiles/ToolProfiles/Sections/CaptureToolSection.cs)
- Harvest: a plant on the building layer reads the game's "when ready" or "do not harvest" filter name. (Handlers/Tiles/ToolProfiles/Sections/HarvestToolSection.cs)
- Deconstruct: for each object on the building, tile, backwall and conduit layers that the filter allows and can be deconstructed or demolished: "marked for deconstruct, {priority}" (or without priority) when marked, then its name. (Handlers/Tiles/ToolProfiles/Sections/DeconstructToolSection.cs; changes.md 355, 517)
- Cancel: for each filtered object: "dig order", "mop order", "marked for deconstruct", or "constructing {name}". (Handlers/Tiles/ToolProfiles/Sections/CancelToolSection.cs)
- Prioritize: for each filtered prioritizable object, items included: "dig order, {p}", "constructing {name} {p}", "deconstructing {name} {p}", "marked for sweep, {p}", "mop order, {p}", or "{name} {p}". (Handlers/Tiles/ToolProfiles/Sections/PrioritizeToolSection.cs)
- Empty pipe: per filtered pipe type: "{liquid|gas|solid}, empty" or "{type}, {element}, {mass}". (Handlers/Tiles/ToolProfiles/Sections/EmptyPipeToolSection.cs)
- Disconnect: "liquid", "gas", "solid" for each filtered pipe type present, and "wire". (Handlers/Tiles/ToolProfiles/Sections/DisconnectToolSection.cs)
- Priorities in these lines read "emergency priority" for top priority. (Widgets/PriorityWidget.cs:69-74; changes.md 76)
- Building, tile and backwall objects a section reads are claimed, so the overlay's building section does not read them again. (Sections listed above; docs/rewrite-must-not-lose.md "Tile cursor and readouts")

## Armed tools: copy settings, move-to, place

- These three are tools the game arms from a selected object; each is a mode over the tile cursor with Space, Enter and Escape. (Handlers/Tools/CopySettingsHandler.cs; MoveToLocationHandler.cs; PlaceToolHandler.cs)
- Changes: one armed-tool mode for all three. (docs/rewrite-end-state.md "Building and tools")

### Copy settings

- Entered when the game arms CopySettingsTool (the details screen's backslash key, or the game's own button). Announces "{source name}, copy settings", or the game's "Copy Settings" name when the source has no name. (Handlers/Tools/CopySettingsHandler.cs:133-150; docs/hotkey-reference.md "Details Screen"; changes.md 554, 565)
- Space applies to the building at the cursor and stays; Enter applies, queues "done" and leaves. (Handlers/Tools/CopySettingsHandler.cs:52-63, 120-124; changes.md 565)
- Applying: the target is the object on the source's layer at the cursor (`CopyBuildingSettings.ResolveLayer`, `ResolveTarget`), not the source itself, then `CopyBuildingSettings.ApplyCopy`. (Handlers/Tools/CopySettingsHandler.cs:82-99)
- Success: HUD_Click and "{target name}, {game's Settings Applied text}" (`STRINGS.UI.COPIED_SETTINGS`). (Handlers/Tools/CopySettingsHandler.cs:100-113)
- Failure: Negative and "no matching building". (Handlers/Tools/CopySettingsHandler.cs:114-118)
- Farm tiles: when both are planters and the effective seed (the occupant's seed, else the requested one) still differs after applying, Negative and "settings not applied". (Handlers/Tools/CopySettingsHandler.cs:101-106, 152-168; changes.md 414; commit 00aa026)
- A destroyed source is checked with Unity's null test before any component lookup; the managed wrapper outlives the object and lookups on it throw. (Handlers/Tools/CopySettingsHandler.cs:86-99; changes.md 94; commit a091739)
- Leaving (Enter or Escape) tells the details screen not to announce itself when it reopens. Escape: "canceled", Tile_Cancel. (Handlers/Tools/CopySettingsHandler.cs:65-73, 127-131)
- Changes: the game's copy settings tool is a drag tool (`OnDragTool` collects targets, `OnDragComplete` applies); a one-cell drag drives it instead of calling `ApplyCopy`. (~/oni-rig/game-source/Assembly-CSharp/CopySettingsTool.cs:35-62; docs/rewrite-end-state.md "Where calling the game directly is allowed")

### Move-to

- Entered when the game arms MoveToLocationTool (from an entity's details). Announces "move to, {name}", or the game's Move To tool name. (Handlers/Tools/MoveToLocationHandler.cs:111-125; README "Move-to-location")
- Space or Enter: a destroyed target gives Negative and "target gone"; an unreachable cell gives Negative and "unreachable"; otherwise the destination is set, HUD_Click plays, the mode closes and "destination set" is spoken. (Handlers/Tools/MoveToLocationHandler.cs:54-103; changes.md 93; commit a091739)
- The target is the tool's navigator, else its movable; `CanMoveTo` is false for both a missing target and an unreachable cell, so the target is checked first, as the game's own click does. (Handlers/Tools/MoveToLocationHandler.cs:127-136; ~/oni-rig/game-source/Assembly-CSharp/MoveToLocationTool.cs:82-99)
- It calls the private `SetMoveToLocation` by reflection. (Handlers/Tools/MoveToLocationHandler.cs:98)
- Changes: the game's `OnLeftClickDown` does the same checks and sounds using the mouse cell, which the cursor's mouse lock sets. (~/oni-rig/game-source/Assembly-CSharp/MoveToLocationTool.cs:82-99; docs/rewrite-end-state.md "Where calling the game directly is allowed")
- Leaving tells the details screen not to announce itself. Escape: "canceled", Tile_Cancel. (Handlers/Tools/MoveToLocationHandler.cs:64-72, 105-109)
- The game's Move To hotkey is blocked globally on the map; Move To is reached from the details screen. (Input/ModInputRouter.cs:31-39; docs/hotkey-reference.md "Overwritten Game Functions")

### Place (cargo lander)

- Entered when the game arms PlaceTool (from a rocket's cargo module). Announces "place, {name}", or the game's Place tool name. (Handlers/Tools/PlaceToolHandler.cs:109-126; changes.md 564)
- Space or Enter: if `Placeable.IsValidPlaceLocation` fails, Negative and the game's reason, or "invalid location" when it gives none. Otherwise the mode is closed first, then the tool is clicked at the cell, HUD_Click plays and "placed" is spoken. (Handlers/Tools/PlaceToolHandler.cs:71-102)
- The place tool deactivates itself after a successful placement; closing the mode first keeps that from being read as "canceled". (Handlers/Tools/PlaceToolHandler.cs:95; ~/oni-rig/game-source/Assembly-CSharp/PlaceTool.cs:69-83)
- Escape: "canceled", Tile_Cancel, select tool. (Handlers/Tools/PlaceToolHandler.cs:61-69, 104-107)
- Changes: "placed" is spoken after the game shows the result, not predicted. (docs/rewrite-end-state.md "Building and tools")

### Paste blueprint

- The game arms CopyCosmeticsTool from a selected building or duplicant; it is a drag tool and gets the ordinary tool mode, named by the game's tool name, with no filter and no priority. (Handlers/Tools/ToolHandler.cs:701-714)

## Sandbox

- Shift+S (the game's key) toggles sandbox mode; the mod speaks "sandbox tools on" or "sandbox tools off" from a patch on `Game.SandboxModeActive`'s setter. Changes: this becomes an event, owned by E1. (Patches/SandboxPatches.cs:12-26; README "Sandbox"; docs/rewrite-must-not-lose.md "Notifications and events")
- When sandbox is on, the action menu has a "Sandbox Tools" category after Tools, listing the game's sandbox tools by their tool menu text, Sample excluded. (Handlers/Build/ActionMenuHandler.cs:79-113, 263-276; commit f4ddef7)
- Rectangle tools: Brush, Sprinkle, Heat, Stress, Clear Floor, Destroyer, Fog of War (Reveal), Critter. Single-cell tools: Fill (flood), Spawner, Story Trait. Sample is a sandbox tool too when the game arms it. (Handlers/Sandbox/SandboxToolHandler.cs:36-59; README "Sandbox")
- Announcement: the tool's menu text, else "sandbox tool". (Handlers/Sandbox/SandboxToolHandler.cs:437-449; commit ed18b5a)
- Space: rectangle tools set corners (same speech and sounds as tools, Tile_Drag) or, with the big cursor, add the area; single-cell tools apply at the cursor and stay. (Handlers/Sandbox/SandboxToolHandler.cs:162-178, 209-241, 325-337)
- Unrevealed cells give Negative and "unexplored", except that the Fog of War tool's rectangles may use them. Single-cell Space always needs a revealed cell. (Handlers/Sandbox/SandboxToolHandler.cs:65, 209-218, 325-334; changes.md 297; commit 0475ada)
- Shift+Space (rectangle tools): removes the last rectangle whose selected cells include the cursor, "rectangle cleared"; silent otherwise. (Handlers/Sandbox/SandboxToolHandler.cs:250-255; Handlers/RectangleSelection.cs:142-157)
- Ctrl+Space (Option on the Mac): sample the cursor cell into the parameter menu with `SandboxSampleTool.Sample`, "sampled"; unrevealed cells refused. (Handlers/Sandbox/SandboxToolHandler.cs:162-166, 412-422)
- Enter, rectangle tools: with no selection the cursor cell or big-cursor area is used; the cells of all rectangles' bounding boxes (revealed, or any for Fog of War) are painted at once by filling the brush's `cellsInRadius`, clearing `visitedCells`, setting `currentCell` and calling the private `Paint`; "applied" for one cell, "applied to {n} cells"; then the tool is left. No cells: "no valid cells", Negative, leave. (Handlers/Sandbox/SandboxToolHandler.cs:279-318, 364-406)
- A pending first corner counts as a selection but is not completed by Enter, so Enter after one corner says "no valid cells" and leaves. (Handlers/Sandbox/SandboxToolHandler.cs:279-309; Handlers/RectangleSelection.cs:54)
- The spoken count is the mod's cell count; the game's `Paint` skips cells on other worlds and, for most tools, foundation cells. (~/oni-rig/game-source/Assembly-CSharp/BrushTool.cs:239-257)
- Enter, single-cell tools: apply at the cursor, then leave. (Handlers/Sandbox/SandboxToolHandler.cs:320-323)
- Story Trait: the game's placement error (filtered for speech) is spoken with Negative and nothing is placed. (Handlers/Sandbox/SandboxToolHandler.cs:342-349; commit f4ddef7)
- Fill: the count is computed after syncing the tool's mouse cell to the cursor (`OnMouseMove`), then `OnLeftClickDown`; it speaks "applied" or "applied to {n} cells". (Handlers/Sandbox/SandboxToolHandler.cs:351-361; Handlers/Tiles/ToolProfiles/Sections/FloodFillSection.cs:21-29)
- Fill extent: every cursor readout ends with "fills {n} cells of {element}" or "fills 1 cell of {element}", and so does the activation announcement on a revealed cell. (Handlers/Sandbox/SandboxToolHandler.cs:105-117; Handlers/Tiles/ToolProfiles/Sections/FloodFillSection.cs; changes.md 69)
- While a corner is pending (rectangle tools), moving plays Tile_Drag with the tile count. (Handlers/Sandbox/SandboxToolHandler.cs:151-160)
- F opens the parameter menu; Escape: "canceled", Tile_Cancel, leave. (Handlers/Sandbox/SandboxToolHandler.cs:186-203, 428-431)
- Big cursor works for rectangle tools as for drag tools. (README "Sandbox")

### Sandbox parameter menu

- Rows in the game's order, only those whose row is active: entity, element and story selectors; noise scale, noise density, mass, temperature, temperature additive, stress additive sliders; disease selector; disease count and morale sliders; then the target layer control when shown. The brush radius slider and brush shape are left out, because rectangles replace them. (Handlers/Sandbox/SandboxParamMenuHandler.cs:45-108; commit ed18b5a)
- Selector row: "{label}, {value}", the value read from the button's text. (Handlers/Sandbox/SandboxParamMenuHandler.cs:126-136)
- Slider row: "{label}, {value}[ {unit}]", rounded to the slider's decimal places. (Handlers/Sandbox/SandboxParamMenuHandler.cs:138-153; commit ed18b5a)
- Target layer row: "Target Layer, {the game's foreground or background tooltip text}"; Enter clicks the other layer's MultiToggle and speaks the row. (Handlers/Sandbox/SandboxParamMenuHandler.cs:92-118, 169-177)
- Left and Right adjust a slider: whole-number sliders by 1, 10, 100, 1000 with no modifier, Shift, Ctrl, Ctrl+Shift; others by 1, 10, 25, 50 percent of the range; the value is rounded and set through `SliderValue.SetValue`, which updates the input field and the sandbox settings. Sounds Slider_Move, Slider_Boundary_Low, Slider_Boundary_High; speaks "{label}, {value}" when it changed. (Handlers/Sandbox/SandboxParamMenuHandler.cs:182-227; Handlers/BaseMenuHandler.cs:140-149; changes.md 254; commit 7ecbfa3)
- Enter on a selector opens the selector picker. Escape: "closed". (Handlers/Sandbox/SandboxParamMenuHandler.cs:159-167, 240-249)
- Rows are rediscovered when the game refreshes the menu on a tool change. Dropped: the patch on `RefreshDisplay` that triggers it; the screen is declared fresh on every render. (Patches/SandboxPatches.cs:28-38; docs/rewrite-end-state.md "The rules")
- Changes: the game's selector option buttons are KButtons that call `onValueChanged` and close the panel; the picker should press them rather than call `onValueChanged`. A slider may be set and its `onMove` fired, the end state's listed exception. (~/oni-rig/game-source/Assembly-CSharp/SandboxToolParameterMenu.cs:816-824, 939-966; docs/rewrite-end-state.md "Where calling the game directly is allowed")

### Sandbox selector picker

- Categorized selectors (element, entity) list the selector's filter categories, each with the options that pass its condition; flat selectors (disease, story) list all options. Empty categories are kept but skipped. (Handlers/Sandbox/SandboxSelectorHandler.cs:48-77, 118-147)
- Options are named by the selector's `getOptionName`. Type-ahead searches options across categories. (Handlers/Sandbox/SandboxSelectorHandler.cs:68-77, 89-96)
- Enter sets the option, says "selected" and returns to the parameter menu. Escape: "closed". (Handlers/Sandbox/SandboxSelectorHandler.cs:79-83, 103-112)
- Changes: the option list is built once when the picker opens; the end state declares it live. (Handlers/Sandbox/SandboxSelectorHandler.cs:20-22; docs/rewrite-end-state.md "The rules")

## Disinfect settings (germ overlay)

- Shift+G on the map, only in the germ (disease) overlay, opens the overlay legend's disinfect panel; elsewhere nothing happens. (Handlers/Tiles/TileCursorHandler.cs:598-602, 925-929; changes.md 476)
- Three rows: "auto-disinfect, on|off" (toggle), "{game's threshold prefix}, {n} {game's germ units}" (slider), "threshold, {n} {units}" (text field). Slider and field rows are skipped while auto-disinfect is off. (Handlers/Tiles/DisinfectSettingsHandler.cs:51-73, 141-167)
- Enter on the toggle clicks the game's toggle and speaks the row. Enter on the field starts editing; Enter again confirms and the row is queued. (Handlers/Tiles/DisinfectSettingsHandler.cs:75-91, 136-139)
- Left and Right move the slider by 1, 10, 100 or 1000 steps of 1000 germs; at an end it plays the boundary sound; otherwise it writes the save game's threshold and the field's display directly, plays Slider_Move and speaks the row. (Handlers/Tiles/DisinfectSettingsHandler.cs:93-114)
- Changes: the diagram's slider has an `onMove` listener that stores the value; fire it instead of writing `SaveGame.minGermCountForDisinfect`. (~/oni-rig/game-source/Assembly-CSharp/DisinfectThresholdDiagram.cs:50-66; docs/rewrite-end-state.md "Where calling the game directly is allowed")
- The timelapse screenshot turns the overlay off and on, which destroys and recreates the diagram; the controls are looked up again on the next key and the panel closes if the diagram is gone. (Handlers/Tiles/DisinfectSettingsHandler.cs:169-197; changes.md 419; commit 3266914)
- Opening queues the first row; Escape plays HUD_Click_Close and closes. (Handlers/Tiles/DisinfectSettingsHandler.cs:33-42, 121-134)

## Mod strings used

- `STRINGS.ONIACCESS.TOOLS.*` (all but the BUILD_MENU ones), `STRINGS.ONIACCESS.HELP.TOOLS_HELP.*`, `STRINGS.ONIACCESS.SANDBOX.*`, `STRINGS.ONIACCESS.DISINFECT_SETTINGS.*`, `STRINGS.ONIACCESS.HANDLERS.DISINFECT_SETTINGS`, `STRINGS.ONIACCESS.CONFIG.RECT_SIZE_MODE`, and `STRINGS.ONIACCESS.BUILD_MENU.PLACED` for the place tool. (OniAccessStrings.cs:84, 115, 247-262, 947-1060, 2252-2260, 2403-2430)
- Text built outside a LocString: the "all" fallback in cancel all. (Handlers/Tools/ToolHandler.cs:447)

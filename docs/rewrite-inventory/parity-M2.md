# Parity: M2 Building

M2 owns the action menu's build categories (read from the game's plan screen), choosing a building, the build info panel with its material and facade pickers, placement of ordinary buildings, rectangle and hollow placement for one-cell buildings, utility line placement, rotation and orientation names, extents, port layout, build priority, quick cancel of a construction, the readout while placing, and the game's copy-building hotkey. Drag tools are M1.

All paths below are under `legacy/OniAccess/` unless they start with `~/oni-rig` or `docs`.

## Action menu

- Tab on the map opens the action menu; if another tool is active, the select tool is activated first (which ends that tool's mode). (Handlers/Tiles/TileCursorHandler.cs:355-359, 795-799; README "Building")
- Top level, in order: "Tools" (M1's tool list), "Sandbox Tools" when sandbox mode is on (M1), then the build categories. (Handlers/Build/ActionMenuHandler.cs:71-91; commit 3786705)
- Three levels for building: category, subcategory, building. Enter or Right opens a level, Left goes back, Up and Down move, Ctrl+Up and Ctrl+Down jump between groups, Home and End, type-ahead. (Handlers/Build/ActionMenuHandler.cs:28-37; Handlers/NavTreeHandler.cs:63-70; README "Building")
- At the building level, Up and Down run on across subcategories and categories without backing out. (README "Building")
- Type-ahead searches only things that can be chosen: tools, sandbox tools and buildings, across all categories. (Handlers/Build/ActionMenuHandler.cs:180; README "Building")
- Opened from the map, the first item is spoken queued (not interrupting). Sounds HUD_Click_Open and HUD_Click_Close. Escape: "closed". (Handlers/Build/ActionMenuHandler.cs:175-216)
- The game's own `PlanScreen.OpenCategoryByName` (tutorial messages call it for Plumbing, Food, Medicine, Oxygen) is redirected to the action menu, focused on that category; if the category has nothing visible, "Tools" is spoken queued and focus stays on Tools. The game's category panel does not open. (Patches/BuildMenuPatches.cs:7-15; Handlers/Build/ActionMenuHandler.cs:53-56, 191-193, 222-233; ~/oni-rig/game-source/Assembly-CSharp/Tutorial.cs:190-254)
- Returning from placement with Tab reopens the menu on the same building (in its category first, else anywhere) and speaks it with its parent, interrupting. (Handlers/Build/ActionMenuHandler.cs:58-65, 182-190, 235-257; README "Building")
- The game's build category hotkeys (Plan1 to Plan16) are blocked on the map and in placement; the building search key is blocked because `PlanScreen.OnKeyUp` crashes on a null `BuildingGroupScreen`. (Input/ModInputRouter.cs:20-39; Handlers/Build/BuildToolHandler.cs:409-412; docs/hotkey-reference.md "Overwritten Game Functions")
- Changes: the whole tree is built once when the menu opens, so labels (cost, missing materials, state) are frozen until it reopens; the end state reads it live. (Handlers/Build/ActionMenuHandler.cs:177; docs/rewrite-end-state.md "Building and tools", "The rules")

## Which categories and buildings are listed

- Categories come from `TUNING.BUILDINGS.PLANORDER` in its order. A category is left out when its DLC is not active, when it is marked hide-if-not-researched and none of its buildings is researched, or when it has no listed building. (Handlers/Build/BuildMenuData.cs:52-66, 119-136, 376-387)
- A building is listed when its def exists, is available, is shown in the build menu, matches the save's DLC, and the plan screen's state for it is neither Invalid nor Tech (not researched). (Handlers/Build/BuildMenuData.cs:88-96)
- The game shows unresearched buildings in sandbox mode and instant build mode; the mod never lists them. (~/oni-rig/game-source/Assembly-CSharp/PlanBuildingToggle.cs:110-121; Handlers/Build/BuildMenuData.cs:96)
- Subcategories are grouped in the order their first building appears in the plan order. The game moves some subcategories last (`LAST_SUBCATEGORIES`), so its visible order can differ. (Handlers/Build/BuildMenuData.cs:84-110; ~/oni-rig/game-source/Assembly-CSharp/PlanScreen.cs:323, 1652-1673)
- Category name: `STRINGS.UI.BUILDCATEGORIES.<NAME>.NAME` with link formatting stripped. Subcategory name: `STRINGS.UI.NEWBUILDCATEGORIES.<KEY>.BUILDMENUTITLE`, else the raw key. (Handlers/Build/BuildMenuData.cs:389-400)
- Changes: the end state reads the build menu from the game's plan screen. (docs/rewrite-end-state.md "Building and tools")

## Building label in the menu

- Order: name; size "{w}x{h}" (not for pipes and wires); cost; effect text with links stripped; then, when materials are missing, the game's "Missing resources" text and the cost list; for any other state that is not Complete, the game's reason from `PlanScreen.GetTooltipForRequirementsState`. (Handlers/Build/BuildMenuData.cs:402-425; changes.md 557)
- Cost: material names with one shared mass when all amounts are equal ("Copper Ore, Gold 400 kg"), otherwise a mass after each ("Iron 100 kg, Glass 50 kg"). Not shown when materials are missing, because the missing list repeats it. (Handlers/Build/BuildMenuData.cs:427-463)
- The size "x" and the ": " after "Missing resources" are joined in code, not in a LocString. (Handlers/Build/BuildMenuData.cs:405, 434-436)

## Choosing a building

- The mod opens the building's category in the plan screen, then calls `PlanScreen.OnSelectBuilding` with the category's toggle for that def; this runs the game's own chain: product info, automatic material choice, and the prebuild or build tool. (Handlers/Build/BuildMenuData.cs:138-163)
- A flag is set while it opens the category so the redirect patch lets the game's call through. (Handlers/Build/BuildMenuData.cs:146-151; Patches/BuildMenuPatches.cs:11)
- The plan screen's selected-button property is cleared first, because `OnSelectBuilding` on the already selected button closes the recipe and switches to the select tool. (Handlers/Build/BuildMenuData.cs:156; ~/oni-rig/game-source/Assembly-CSharp/PlanScreen.cs:904-908; commit 2ca7ba5)
- Changes: the plan screen's building toggle (a `PlanBuildingToggle`, whose click calls `OnSelectBuilding`) is the control to press, the selected-button rule still applies. (~/oni-rig/game-source/Assembly-CSharp/PlanBuildingToggle.cs:75-79; docs/rewrite-end-state.md "The rules")
- The placement mode is put in place before the game's tool changes, and its tool-change handling is muted during the selection, so the game's switch to the prebuild or build tool does not close it. (Handlers/Build/ActionMenuHandler.cs:142-155; commits 55d4beb, 82951a4)
- If there is no toggle for the def: Negative and "not buildable"; the menu does not come back. (Handlers/Build/ActionMenuHandler.cs:146-152)
- Then the first announcement: the building name and orientation, interrupting. In the prebuild state (the game will not let it be built) the game's prebuild error is added: "{name and orientation}, {error}". Otherwise the material summary is queued after it. (Handlers/Build/BuildToolHandler.cs:191-207; changes.md 35)
- Name and orientation: "{name}" for buildings that cannot rotate, "{name}, vertical" or "{name}, horizontal" for two-way buildings, "{name}, facing {direction}" for the rest. (Handlers/Build/BuildMenuData.cs:349-363; commits e92509a, 29f4b39)
- Material summary: one part per recipe slot, "{material}, {required mass}" or "{material}, {required mass}, insufficient", joined with commas. An empty slot is named by its category, with compound categories read "A or B". Sufficient means enough on the active world and related worlds, or the game allows insufficient builds. (Handlers/Build/BuildMenuData.cs:293-347; changes.md 35; commit dde85a0)
- Each slot is read from its own material selector (the panel's private `materialSelectors`); the panel's `CurrentSelectedElement` is only the first slot. (Handlers/Build/BuildMenuData.cs:293-303; ~/oni-rig/game-source/Assembly-CSharp/MaterialSelectionPanel.cs:68-78)
- The material summary is read after the selection, when the game has filled the panel; the selection is synchronous. (Handlers/Build/BuildToolHandler.cs:195-206; ~/oni-rig/game-source/Assembly-CSharp/ProductInfoScreen.cs:395-405; commit 6a3647c)

## Game tool changes during placement

- The game switches to the build tool (for example, a missing material arrives): the build readout is turned on and the material summary is queued. (Handlers/Build/BuildToolHandler.cs:243-247)
- The game switches to the prebuild tool: the build readout is turned off and the game's prebuild error is spoken, interrupting. (Handlers/Build/BuildToolHandler.cs:249-256)
- The game switches to the select tool: "placed" for a one-per-world building (the game drops the tool after placing it), "canceled" for others; Tile_Cancel; the mode closes and the next overlay change is queued. (Handlers/Build/BuildToolHandler.cs:233-240; ~/oni-rig/game-source/Assembly-CSharp/BuildTool.cs:500-503)
- Any other tool (a game tool hotkey while placing): "canceled", Tile_Cancel, the mode closes and the matching mode is entered for copy settings, move-to, place, or a drag tool. Sandbox tools are not handled here, so a sandbox tool turned on during placement gets no mode. (Handlers/Build/BuildToolHandler.cs:258-274; Handlers/Tiles/TileCursorHandler.cs:940-943; changes.md 555; commit 4387992)

## Placement keys (ordinary buildings)

- Space: place one copy at the cursor and stay. Enter: place and leave. (Handlers/Build/BuildToolHandler.cs:322-355, 420-421; README "Building")
- In the prebuild state, Space, Enter, R and Shift+R play Negative and speak the game's prebuild error (or "not buildable"). (Handlers/Build/BuildToolHandler.cs:284-291, 334-370)
- Unrevealed cell: Negative and "unexplored". The game's build tool would place there. (Handlers/Build/BuildToolHandler.cs:424-429; commit d956d71)
- Build tool not active: Negative and "not buildable". (Handlers/Build/BuildToolHandler.cs:430-434; commit 559784d)
- The cursor is not the game's origin: it stands on the bottom-left cell of the footprint for the current rotation, or on the input end for a flow building, and the origin is computed from it. (Handlers/Build/BuildToolHandler.cs:81-117; README "Building"; changes.md 504)
- Validation, at the origin: the build tool's visualizer is moved to the position first (`Grid.CellToPosCBC(origin, def.SceneLayer)`), then `BuildingDef.IsValidPlaceLocation` with the visualizer, position and orientation; if that fails and the def has a replacement layer, again with `replace_tile: true`. (Handlers/Build/BuildToolHandler.cs:435-449; commits 304c754, e2bb65c)
- The visualizer must be moved first: validation reads linked cells from the visualizer's transform, and the game's `TryBuild` silently skips buildings with logic ports when the visualizer is not on the cell. (Handlers/Build/BuildToolHandler.cs:438-441; ~/oni-rig/game-source/Assembly-CSharp/BuildTool.cs:333-338; commits 304c754, 2e18da4)
- Invalid: Negative and the game's fail reason, or "obstructed". (Handlers/Build/BuildToolHandler.cs:446-448)
- Before each click the build tool's private `lastDragCell` is reset to -1, or a second placement on a cell where a construction was just cancelled is skipped. (Handlers/Build/BuildToolHandler.cs:452-456; ~/oni-rig/game-source/Assembly-CSharp/BuildTool.cs:335; commit 338dd28)
- Then `OnLeftClickDown` and `OnLeftClickUp` at the position, and "placed", or "placed, no material available" when the materials are not on hand. One-per-world buildings say nothing here: the game drops the tool and the tool-change handler says "placed". (Handlers/Build/BuildToolHandler.cs:457-469)
- Material check: `BuildingDef.MaterialsAvailable` with the panel's selected list, or instant build mode. The game's own check also counts sandbox mode, so in sandbox the mod can say "no material available" when the game does not. (Handlers/Build/BuildToolHandler.cs:472-483; ~/oni-rig/game-source/Assembly-CSharp/BuildTool.cs:480-498)
- "placed" is predicted from the mod's own validation, not read from the game's result. Changes: "placed" is spoken after the game shows the result (the game's `PostProcessBuild` receives the built object or null). (Handlers/Build/BuildToolHandler.cs:464-467; ~/oni-rig/game-source/Assembly-CSharp/BuildTool.cs:459-504; docs/rewrite-end-state.md "Building and tools")
- Enter and Escape both leave through the same path: the mode closes, the next overlay change is queued, the select tool is activated and Tile_Cancel plays; only Escape says "canceled". (Handlers/Build/BuildToolHandler.cs:1338-1365)
- The game's own rotate key is consumed during placement so it does nothing; R and Shift+R rotate. (Handlers/Build/BuildToolHandler.cs:407-408)

## GetSelectedElementAsList

- `MaterialSelectionPanel.GetSelectedElementAsList` Debug.Asserts that every selector whose object is active has a selection; the assert logs an error, which ends the session. The old code reads selectors directly everywhere except `HasSufficientMaterials`, which guards only the first slot. (Handlers/Build/BuildToolHandler.cs:472-483; Handlers/Build/BuildMenuData.cs:293-303; Handlers/Build/MaterialPickerHandler.cs:149-168; changes.md 237)
- It is safe when `MaterialSelectionPanel.AllSelectorsSelected()` returns true. That test needs at least one selector active in the hierarchy, so the panel is active, and the selectors are the panel's direct children, so for each of them active in the hierarchy equals active itself; none of them may be unselected. The game makes the same test before its own call. The info panel already guards with it. (~/oni-rig/game-source/Assembly-CSharp/MaterialSelectionPanel.cs:80-95, 125-130, 198-210; ProductInfoScreen.cs:440-444; PlanScreen.cs:2025-2048; Handlers/Build/BuildInfoHandler.cs:300-302; commit 9cb8aa1)
- A slot stays unselected whenever the game's automatic choice finds no material with enough on hand (outside sandbox and instant build), which is any building the colony cannot afford, the second slot of a two-material building included. (~/oni-rig/game-source/Assembly-CSharp/MaterialSelector.cs:429-500)
- The old call in `HasSufficientMaterials` runs only while the build tool is active, which the game enters only after the same test; when stock changes the plan screen redoes the selection and the test in one call. The one case found where the build tool stays active with an empty slot is the debug setting that allows insufficient builds. (Handlers/Build/BuildToolHandler.cs:430, 472-483; ~/oni-rig/game-source/Assembly-CSharp/ProductInfoScreen.cs:424-452; PlanScreen.cs:973-980)
- The getter refills and returns the very list the active build tool holds as its materials, so calling it rewrites the tool's materials. Read the build tool's `selectedElements` for what the tool will build with. (~/oni-rig/game-source/Assembly-CSharp/MaterialSelectionPanel.cs:80-95; BuildTool.cs:121-124; PlanScreen.cs:2041-2046)

## Rotation (R, Shift+R)

- Pipes and wires and unrotatable buildings: "not rotatable". Build tool not active: nothing. (Handlers/Build/BuildToolHandler.cs:710-736)
- R calls the build tool's `TryRotate` once. Shift+R calls it three times for four-way buildings and once for two-way ones. (Handlers/Build/BuildToolHandler.cs:718, 730-734; changes.md 506)
- After rotating: "{orientation}", then the game's fail reason (or "obstructed") if the building no longer fits at the cursor, then the extent. (Handlers/Build/BuildToolHandler.cs:738-759; README "Building")
- Orientation is read from the visualizer's `Rotatable`. (Handlers/Build/BuildMenuData.cs:365-374)

## Orientation names

- Two-way R90 buildings: Neutral is "vertical", the other "horizontal". (Handlers/Build/BuildMenuData.cs:192-195; commit 7b16265)
- FlipH: "left" when flipped, else "right". FlipV: "down" when flipped, else "up". (Handlers/Build/BuildMenuData.cs:196-203)
- Four-way: Neutral "up", R90 "right", R180 "down", R270 "left". (Handlers/Build/BuildMenuData.cs:220-225)
- Horizontal flow buildings name the output direction, shifted a quarter turn (Neutral reads "right"). (Handlers/Build/BuildMenuData.cs:212-219; changes.md 479, 527; commit 716dfcf)
- The radbolt joint plate (horizontal flow with both radbolt ports) is shifted the other way (Neutral reads "left"). (Handlers/Build/BuildMenuData.cs:179-182, 205-211; commits 32d430c, fa0ee15)
- Heavi-watt joint plates (high-watt bridge tile rule): R90 and R270 "vertical", else "horizontal". (Handlers/Build/BuildMenuData.cs:171-174; changes.md 486; commit b104559)
- The transit tube crossing: Neutral "horizontal", else "vertical". (Handlers/Build/BuildMenuData.cs:175-178; commit 110f626)
- Horizontal flow means: logic gate layer (any size), or wider than tall and either has a conduit port, is a wire bridge or high-watt bridge, or has both radbolt ports. (Handlers/Build/BuildMenuData.cs:245-258; changes.md 370; commit a8c430b)
- Vertical flow means: taller than wide, both conduit ports, fully rotatable; that is the valve family. (Handlers/Build/BuildMenuData.cs:260-271; changes.md 133)
- These names are also used outside placement: the bridge orientation on the tile cursor and the blueprint rotation button on the details screen. (Handlers/Tiles/Sections/ConduitSection.cs:285-296; Handlers/Screens/Details/BlueprintTab.cs:245-256; changes.md 65)

## Anchor and extent

- Ordinary buildings: the cursor is the bottom-left cell of the rotated footprint. (Handlers/Build/BuildToolHandler.cs:81-93; changes.md 504)
- Flow buildings (horizontal or vertical): the cursor is the rotated input end; vertical flow uses the def's utility input offset, horizontal flow uses the leftmost placement offset (the first one with the smallest x). (Handlers/Build/BuildToolHandler.cs:95-103; Handlers/Build/BuildMenuData.cs:229-291; changes.md 133, 479)
- Extent for multi-cell buildings: "extends {parts}". Ordinary buildings name only "{n} right" and "{n} up" from the bottom-left. Flow buildings name right, left, up and down from the input end, in that order. One-cell buildings say nothing. (Handlers/Build/BuildToolHandler.cs:761-820; changes.md 504)
- The extent is spoken last in every cursor readout while placing, so it can be interrupted. (Handlers/Tiles/ToolProfiles/Sections/BuildExtentSection.cs; docs/rewrite-must-not-lose.md "Tile cursor and readouts")

## Port layout (Shift+P)

- Lists the ports of the building being placed for its current rotation: "{label}, {offset}" with offsets "here" or "{n} left|right {n} up|down" from the cursor's reference cell (input end for flow buildings, else bottom-left). (Handlers/Build/BuildToolHandler.cs:1066-1110, 1276-1302; changes.md 505)
- Ports are grouped by kind in the order first found: primary conduit input and output, secondary conduit ports by type (gas, liquid, solid), power input and output, logic ports, logic gate ports, radbolt input and output. Items in a group are joined with commas, groups with ". ", and a final full stop. (Handlers/Build/BuildToolHandler.cs:1066-1110)
- Conduit port labels come from the tile cursor's building section (semantic names such as "filtered gas output" first); generic secondary ports are numbered "{label} {n}" when a type has more than one generic port, counting the primary. (Handlers/Build/BuildToolHandler.cs:1112-1191; changes.md 550)
- Logic ports read the game's port descriptions; logic gates read the game's gate port names (single input or output, inputs one to four, outputs one to four, controls one and two). (Handlers/Build/BuildToolHandler.cs:1205-1262; changes.md 371; commit b3488ba)
- Labels "power input", "power output", "radbolt input", "radbolt output". (Handlers/Build/BuildToolHandler.cs:1193-1203, 1264-1274)
- No ports: "no ports". (Handlers/Build/BuildToolHandler.cs:1078-1082)
- Moved from P to Shift+P so the game's Prioritize hotkey stays on P. (changes.md 469)

## Priority (0 to 9 in placement)

- 0 is emergency, 1 to 9 basic; plays the game's priority confirm sound and speaks "emergency priority" or "priority N". (Handlers/Build/BuildToolHandler.cs:392-398, 1317-1332)
- It is set on the plan screen's priority screen (`ProductInfoScreen.materialSelectionPanel.PriorityScreen`), which is the one the build tool uses for placed buildings; the tool menu's priority screen is ignored by the build tool. (Handlers/Build/BuildToolHandler.cs:1328-1329; ~/oni-rig/game-source/Assembly-CSharp/PlanScreen.cs:2113-2116; commit 838bb4c)
- Changes: press the priority screen's button instead of calling `SetScreenPriority`. (docs/rewrite-end-state.md "The rules")

## Quick cancel (Shift+Space, outside rectangle mode and without a utility start)

- Looks for a construction of the same building at the cursor cell on the building, tile, backwall, wire, liquid, gas, solid and automation layers; triggers the game's Cancel event on it, plays Tile_Confirm_NegativeTool and says "canceled". None: Negative and "nothing to cancel". (Handlers/Build/BuildToolHandler.cs:1013-1048)

## Rectangle mode (one-cell buildings)

- Ctrl+G cycles: "rectangle mode", "hollow rectangle mode", "single mode". Only for one-cell buildings that are not pipes or wires; otherwise "rectangle mode not available". Single mode clears the selection. (Handlers/Build/BuildToolHandler.cs:836-864; changes.md 135, 489)
- Space sets corners: "corner set" and drag sound 1, then the summary "{w}x{h}, {n} valid[, {m} invalid]" or "hollow {w}x{h}, {n} valid[, {m} invalid]"; the drag sound uses the area or, for hollow, the perimeter. Unrevealed: Negative, "unexplored". (Handlers/Build/BuildToolHandler.cs:866-890; Handlers/RectangleSelection.cs:184-270)
- Valid cells are counted by moving the visualizer to each cell and validating as for a single placement. (Handlers/Build/BuildToolHandler.cs:985-993)
- Rectangle mode ignores the big cursor. (Handlers/Build/BuildToolHandler.cs:866-890)
- Shift+Space: removes the last rectangle whose placed cells include the cursor, "rectangle cleared"; else, with a pending corner, clears everything, "selection cleared"; else, outside every rectangle, quick cancel; in the open middle of a hollow rectangle it does nothing. (Handlers/Build/BuildToolHandler.cs:892-906; Handlers/RectangleSelection.cs:142-170)
- Enter: with no selection, place at the cursor and leave; with a pending corner, complete it at the cursor first; then place on every valid revealed cell (edges only for hollow), resetting `lastDragCell` before each click, and say "placed {n}, priority {p}" and leave. None placed: "no valid cells", Negative, leave. (Handlers/Build/BuildToolHandler.cs:908-983; changes.md 267)
- The priority in that line is the plan screen's priority as a number or "emergency priority"; if it cannot be read, a warning is logged and "5" is spoken. (Handlers/Build/BuildToolHandler.cs:995-1007)
- While a corner is pending, moving plays Tile_Drag with width + height - 1. (Handlers/Build/BuildToolHandler.cs:306-314)
- Help lists differ by mode (single with or without rectangle support, rectangle). (Handlers/Build/BuildToolHandler.cs:119-161)

## Utility lines (pipes, wires, rails, automation wire)

- A building is a utility when its def is both a tile-animated piece and a utility; it uses the wire tool if its complete prefab has a `Wire`, else the utility tool. (Handlers/Build/BuildMenuData.cs:165-167; Handlers/Build/BuildToolHandler.cs:700-704; ~/oni-rig/game-source/Assembly-CSharp/PlanScreen.cs:2039-2046)
- Space with no start: the cell must be revealed and a valid path piece, else "unexplored" or "obstructed" with Negative; then "start set" and drag sound 1. (Handlers/Build/BuildToolHandler.cs:489-510)
- A valid path piece mirrors the game's private `BaseUtilityBuildTool.CheckValidPathPiece`: not-in-tiles defs refuse cells with a tile or a door; the def's object and tile layers may hold only existing utility pieces (objects with `KAnimGraphTileVisualizer`). So lines can start on and cross existing lines. (Handlers/Build/BuildToolHandler.cs:646-666; ~/oni-rig/game-source/Assembly-CSharp/BaseUtilityBuildTool.cs:170-194; changes.md 562; commit ffdb9db)
- Space with a start: the end must share a row or column, else "must be a straight line"; every cell on the line must be valid, else "invalid"; both with Negative. Then the line is drawn as a drag: `OnLeftClickDown` at the start, the tool's protected `OnDragTool(cell, i)` for each later cell in order (by reflection), `OnLeftClickUp` at the end. It says "{n} cells, placed" and stays, with the start cleared. (Handlers/Build/BuildToolHandler.cs:512-546, 605-622, 668-690; README "Building")
- Enter with a start: the same, then leave. Enter without a start: place one piece at the cursor (valid piece required), "placed", leave. (Handlers/Build/BuildToolHandler.cs:548-603)
- Shift+Space with a start: "start cleared". (Handlers/Build/BuildToolHandler.cs:326-330)
- While a start is set, moving the cursor to a cell that would make a valid straight line plays Tile_Drag with the line length. (Handlers/Build/BuildToolHandler.cs:298-305, 1371-1379)
- The utility line never reports missing material; the game's own path builder shows the no-material effect per piece. (Handlers/Build/BuildToolHandler.cs:543-545; ~/oni-rig/game-source/Assembly-CSharp/BaseUtilityBuildTool.cs:460-466)
- No active utility tool: logged as an error and nothing is spoken. (Handlers/Build/BuildToolHandler.cs:527-531, 556-560)
- Changes: `CheckValidPathPiece` is private and callable through the publicized reference; use it instead of the copy. (docs/rewrite-end-state.md "The rules")

## Readout while placing

- Ordinary buildings, in order: the active utility overlay's line (see below), the building section, the build order priority, the element, orders, support buildings, the extent. (Handlers/Tiles/ToolProfiles/ToolProfileRegistry.cs:52-60)
- Utility lines, in order: the utility overlay's line, the building section, the build order priority, the element, the line status. (Handlers/Tiles/ToolProfiles/ToolProfileRegistry.cs:61-68)
- Rectangle mode: "selected", the utility line, the building section, the build order priority, the element, the extent. (Handlers/Build/BuildToolHandler.cs:163-178)
- In the prebuild state the normal overlay readout is used. (Handlers/Build/BuildToolHandler.cs:249-251)
- Utility line in the readout: a conduit sensor first reads the pipe or rail it sits on; then the active utility overlay's line section (power, gas, liquid, conveyor, automation); with no utility overlay, the section for the layer being placed, connection layers included (bridges). (Handlers/Tiles/ToolProfiles/Sections/BuildToolSection.cs:40-123; changes.md 45, 74, 434; commits 367598a, 13dcca3)
- Build order priority: the priority of a construction on the building or tile layer, or on a line layer only when the line section has already named that construction. (Handlers/Tiles/ToolProfiles/Sections/BuildToolSection.cs:125-162; changes.md 46)
- Support buildings: placing a support building reads "optimizes {names}" for buildings in its range it would boost (skipping ones that already have a non-stacking boost); placing a building that can be boosted reads "optimized by {names}" for support buildings, built or under construction, whose range covers any of its cells. (Handlers/Tiles/ToolProfiles/Sections/SupportBuildingSection.cs; changes.md 26)
- Line status, once a start is set: "invalid" for a diagonal or blocked line, else "{n} cells". (Handlers/Tiles/ToolProfiles/Sections/BuildToolSection.cs:1-38)

## Info panel (I in placement)

- Rows in order: "description: {effect} {description}"; "attributes: {name} {value}, ..."; "requirements: ..." and "effects: ..." from the game's descriptors for the finished building; "material effects: {name} {sign}{value}, ..." for the first slot's material; "category: {room labels}" for the room constraints the building counts for (some hidden: refrigerator, farm station, luxury bed, massage table, mess table, nature reserve, park, spice station, de-stressing building, machine shop); "facade: {name or default}" when it has facades; then one row per material slot "{category}: {material or None}, {required mass}[, insufficient]". (Handlers/Build/BuildInfoHandler.cs:97-322; changes.md 483)
- Material effect value: the material's modifier times the base attribute, absolute, when the building has that attribute, else the raw modifier; "+" added when not negative. Floats are formatted as they come. (Handlers/Build/BuildInfoHandler.cs:158-203)
- Material slot rows are read only when every selector has a selection, otherwise "None"; this is the guard that keeps `GetSelectedElementAsList` from asserting. (Handlers/Build/BuildInfoHandler.cs:299-313; commit 9cb8aa1)
- Enter on a material row opens the material picker; Enter on the facade row opens the facade picker; other rows do nothing. Escape closes silently. Opening speaks the first row. Sounds HUD_Click_Open and HUD_Click_Close. (Handlers/Build/BuildInfoHandler.cs:58-95)
- Changes: coming back from a picker rebuilds the rows and puts focus on the first row; focus follows the row in the end state. (Handlers/HandlerStack.cs:93-97; Handlers/Build/BuildInfoHandler.cs:58-68; docs/rewrite-end-state.md "The rules")

## Material picker

- Lists the slot's material toggles whose objects are active, in two groups: those with enough on hand first, then the rest. Label: "{name}, {amount available}", or with ", insufficient"; then the game's material descriptors (stripped of formatting); then ", selected" for the current one. Focus starts on the current one. (Handlers/Build/MaterialPickerHandler.cs:87-168; changes.md 156, 483; commit fab5b47)
- Enter on an insufficient material: Negative and the row again; the game would refuse it silently. Otherwise `MaterialSelector.TrySelectMaterial(tag, recipe)` and back to the info panel. (Handlers/Build/MaterialPickerHandler.cs:63-75, 179-197; ~/oni-rig/game-source/Assembly-CSharp/MaterialSelector.cs:317-323, 419-426)
- Sufficient means enough on the active world and related worlds, or insufficient builds allowed. The game also accepts anything in sandbox mode and instant build mode, so in sandbox the mod refuses materials the game would take. (Handlers/Build/MaterialPickerHandler.cs:113-114; ~/oni-rig/game-source/Assembly-CSharp/MaterialSelector.cs:419-426)
- A material missing from the selector's toggles is logged and nothing happens. (Handlers/Build/MaterialPickerHandler.cs:185-191)
- Type-ahead and IME input are on. Escape goes back. (Handlers/Build/MaterialPickerHandler.cs:16-24, 49, 77-85)
- Changes: press the material's toggle (its click handler is the game's select call, and it has none when there is not enough) instead of calling `TrySelectMaterial`. (~/oni-rig/game-source/Assembly-CSharp/MaterialSelector.cs:178-181, 405-414; docs/rewrite-end-state.md "The rules")

## Facade picker

- First row "default", then each facade in the def's list whose permit is unlocked: "{name}, {description}"; ", selected" on the current one, where focus starts. (Handlers/Build/FacadePickerHandler.cs:81-142; changes.md 156)
- Enter sets the facade panel's selected facade and goes back. Escape goes back. (Handlers/Build/FacadePickerHandler.cs:61-79)
- Changes: the facade panel has its own toggles to press. (docs/rewrite-end-state.md "The rules")

## Copy building (the game's copy hotkey)

- The game's copy-building hotkey copies the last selected building's order: a patch on `PlanScreen.CopyBuildingOrder(BuildingDef, string)` enters the placement mode, looks up the category from the plan screen's private tag-to-category map, and announces as for a chosen building. (Patches/BuildMenuPatches.cs:17-52; changes.md 563)
- Only when the prebuild, build or a utility build tool is actually active afterwards; otherwise a warning is logged and nothing happens, because the copy can end without entering build mode. (Patches/BuildMenuPatches.cs:33-47; changes.md 233; commit 83564bd)
- With a building selected the game uses the other overload, which copies the source's materials and rotation after the inner call; the mod's announcement runs before them. (~/oni-rig/game-source/Assembly-CSharp/PlanScreen.cs:821-851; Patches/BuildMenuPatches.cs:17)

## Mod strings used

- `STRINGS.ONIACCESS.BUILD_MENU.*`, `STRINGS.ONIACCESS.TOOLS.CORNER_SET`, `RECT_SUMMARY*`, `RECT_CLEARED`, `SELECTION_CLEARED`, `NO_VALID_CELLS`, `PRIORITY_BASIC`, `PRIORITY_EMERGENCY`, `STRINGS.ONIACCESS.HELP.TOOLS_HELP.SET_CORNER`, `CLEAR_RECT`, `CONFIRM_TOOL`, `SET_PRIORITY`, `STRINGS.ONIACCESS.GLANCE.NUMBERED_PORT`, `POWER_INPUT`, `POWER_OUTPUT`, `RADBOLT_INPUT`, `RADBOLT_OUTPUT`, `STRINGS.ONIACCESS.SCANNER.HERE`, `STRINGS.ONIACCESS.STATES.SELECTED`, `NONE`. (OniAccessStrings.cs:2110-2203 and the files above)
- Text built outside a LocString: the "{w}x{h}" size and the "Missing resources: " join in menu labels, and the "5" fallback priority. (Handlers/Build/BuildMenuData.cs:405, 434-436; Handlers/Build/BuildToolHandler.cs:1005)

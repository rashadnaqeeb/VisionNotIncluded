# Parity: K3 Map core

K3 owns the tile cursor and everything it says on its own: movement, world bounds, the mouse lock, camera sync, world switch and the world list, coordinates, skips, the readout composer with its sections and overlay profiles, the one utility-network table, the A and I readouts, and the registration of every map key. Keys that open another thread's feature are listed here as keys only, with the owning thread; the feature's own parity lines are in that thread's file.

All paths are under `legacy/OniAccess/`. "Interrupt" and "queued" say how the old code spoke a line; in the end state the caller says only what kind of line it is.

## Map keys and where they go

The old map handler polled every key in `Handlers/Tiles/TileCursorHandler.cs:310-735`. Mac column: Ctrl with an arrow key is Option, Ctrl+F is Command+F, any other Ctrl is Control, Alt is Command (`Input/InputUtil.cs:23-46`).

- Up, Down, Left, Right (no modifier): move the cursor one tile, or one cursor width when the big cursor is larger than 1x1. K3. (`Handlers/Tiles/TileCursorHandler.cs:442-461`)
- Ctrl+Arrow (Option+Arrow on Mac): skip by the active overlay's strategy. K3. (`TileCursorHandler.cs:418-441`)
- Alt+Arrow (Command+Arrow on Mac), only when no Ctrl is held: coarse skip that ignores the overlay. K3. (`TileCursorHandler.cs:394-417`)
- Shift+Up and Shift+Down, only when no Ctrl is held: grow or shrink the big cursor. Key K3, feature M4. (`TileCursorHandler.cs:376-393`)
- Ctrl+Shift+Down (Option+Shift+Down on Mac): reset the big cursor to 1x1. Key K3, feature M4. (`TileCursorHandler.cs:367-375`)
- A (no modifier): tile environment details. K3. Overwrites the game's camera pan left, which the router already blocks globally. (`TileCursorHandler.cs:467-473`; changes.md 1.0.1)
- I (no modifier): tooltip summary plus building settings. K3. Overwrites the game's Disinfect tool hotkey. (`TileCursorHandler.cs:474-483`; README "Tooltip", "Tool hotkeys")
- Shift+K: read coordinates. K3. Bare K is not consumed and stays the game's Sweep tool. (`TileCursorHandler.cs:462-466`; changes.md 1.3.0)
- W (no modifier): open the world list (Spaced Out only). K3. Overwrites camera pan up. (`TileCursorHandler.cs:587-591, 919-923`)
- Backspace (no modifier): return to the cell before the last jump. K3. (`TileCursorHandler.cs:698-711`)
- Enter (no modifier): entity picker, or direct select when one object. Key K3, feature M4. Refusal lines are listed under "Refusals". (`TileCursorHandler.cs:349-353, 801-824`)
- Tab (no modifier): action menu (build menu and tools). Key K3, feature M1 and M2; it first activates the game's SelectTool if another tool is active. Overwrites the game's CycleSpeed. (`TileCursorHandler.cs:355-359, 795-799`)
- Backtick (no modifier): cycle game speed. Key K3, feature M4 (colony status). (`TileCursorHandler.cs:361-365`)
- Q: cycle status; Shift+Q: time played. Key K3, feature M4. Q overwrites the game's MoveRelocateTo. (`TileCursorHandler.cs:489-498`)
- S (no modifier): colony status. Key K3, feature M4. (`TileCursorHandler.cs:499-503`)
- D (no modifier): diagnostics readout. Key K3, feature M4 (readout) with S5 (diagnostics). Shift+D opens the game's AllDiagnosticsScreen with `Show(true)`. Key K3, feature S5. Shift+D overwrites the game's Disconnect tool hotkey. (`TileCursorHandler.cs:504-513, 836-884`)
- Ctrl+R (Control on Mac, not with Shift): toggle red alert. Key K3, feature M4. (`TileCursorHandler.cs:611-616`)
- Shift+I: open the game's AllResourcesScreen with `Show(true)`. Key K3, feature S5. (`TileCursorHandler.cs:474-478, 826-829`)
- Shift+P: pinned resource amounts. Key K3, feature S5 or M4 (see contradictions). (`TileCursorHandler.cs:484-488, 831-834`)
- Shift+N: notification menu. Key K3, feature E1. (`TileCursorHandler.cs:593-597, 907-917`)
- Shift+G: disinfect settings, only in the Disease overlay. Key K3, feature unassigned. (`TileCursorHandler.cs:599-603, 925-929`)
- Shift+V, not with Ctrl or Alt: fast travel menu. Key K3, feature M4. (`TileCursorHandler.cs:605-609`)
- [ and ]: previous and next duplicant; a running bot follow switches to following the duplicant. Key K3, feature M4. (`TileCursorHandler.cs:514-536`)
- Shift+[ and Shift+]: previous and next bot; a running duplicant follow switches to the bot. Key K3, feature M4. (`TileCursorHandler.cs:537-559`)
- Backslash (no modifier): jump to, or select, the last-cycled duplicant or bot. Key K3, feature M4. It arms the Backspace return point. (`TileCursorHandler.cs:575-584`)
- Ctrl+Backslash and Ctrl+Shift+Backslash (Control on Mac): follow the last-cycled duplicant or bot. Key K3, feature M4. The second key exists because 1Password on Windows takes Ctrl+Backslash. (`TileCursorHandler.cs:562-569, 145`; changes.md 1.7.8)
- Shift+Backslash: can the last-cycled duplicant or bot reach the cursor tile. Key K3, feature M4 (the old code is `Handlers/Tiles/PathabilityChecker.cs`, listed below in full). (`TileCursorHandler.cs:570-574`)
- Ctrl+B (Control on Mac): place the ruler at the cursor; Ctrl+Shift+B: clear it. Key K3, feature M4. (`TileCursorHandler.cs:618-627`)
- H (no modifier): jump home. Key K3, feature M4. Arms the Backspace return point. Overwrites the game's CameraHome. (`TileCursorHandler.cs:637-644`)
- Alt+H: orient toward home. Key K3, feature M4. On Mac the key is consumed and does nothing, because Command+H hides the game. (`TileCursorHandler.cs:630-636`; changes.md 1.7.7)
- Shift+1 to 0 (and numpad): go to bookmark, arms Backspace. Alt+1 to 0: orient toward bookmark. Ctrl+1 to 0: set bookmark, spoken queued, and the game's own SetUserNav fires too because Ctrl+digits are not consumed. Digit 0 is slot 10. Key K3, feature M4. (`TileCursorHandler.cs:646-667`; hotkey-reference "NOT overwritten")
- Ctrl+F (Command+F on Mac): scanner search prompt. Key K3, feature M3. Overwrites the game's Find. (`TileCursorHandler.cs:670-674`)
- End: scanner refresh; Shift+End: toggle auto-move. Key K3, feature M3. Changes: the end state removes the manual rescan key if timing allows ("The scanner"). (`TileCursorHandler.cs:675-684`)
- Home: scanner teleport, arms Backspace; Shift+Home: orient toward the scanner item. Key K3, feature M3. (`TileCursorHandler.cs:685-697`)
- PageUp and PageDown: Ctrl cycles category, else Shift cycles subcategory, else Alt cycles instance, else cycles item. Any other modifier falls through to item. Key K3, feature M3. (`TileCursorHandler.cs:712-733`)
- Not consumed, listed in help only: the game's management screen hotkeys (Priorities, Consumables, Vitals, Research, Schedule, Skills, Colony report, Database, Starmap). Changes: the end state generates help from registrations; these nine lines need a registration that only documents a game key. (`TileCursorHandler.cs:203-213`; README "Management screens")
- Tool hotkeys of the game (Dig, Cancel, Deconstruct and so on) pass through; the game's tool-change event opens the matching mod tool mode. Feature M1. (`TileCursorHandler.cs:935-970`; hotkey-reference "NOT overwritten")
- Changes: the old code consumed keys from a hand-written list next to the poll (`TileCursorHandler.cs:42-153`) and wrote the help separately (`:156-214`). The end state registers each key once ("One registration per key").

## Cursor movement and bounds

- The cursor starts on the coordinate origin cell of the active world (below the Printing Pod, or below the Rocket Control Station inside a rocket). (`Handlers/Tiles/TileCursor.cs:69-79`)
- An arrow moves one cell. A move outside the active world plays the game's "Negative" sound and speaks nothing. (`TileCursor.cs:166-172, 515-517`)
- A blocked move also cancels pending earcons, shape earcons and stops the sonifier. (`TileCursorHandler.cs:742-746`)
- World bounds: the cell is valid, `Grid.WorldIdx[cell]` is the active world's id, and x and y are within the world's `minimumBounds` and `maximumBounds`. (`TileCursor.cs:386-398`)
- World edge for skips compares coordinates with the bounds directly, because `Grid.CellLeft` and `CellRight` return an invalid cell only at the edge of the whole grid, not at a world's edge on the shared Spaced Out grid. (`TileCursor.cs:405-416`; commit f0c5915)
- The cursor reaches every cell inside the world bounds. The camera follows as far as the game's own clamping lets it; the cursor never predicts what the camera can reach. (`TileCursor.cs:166-201`; commit 2fd8bc1, changes.md 1.3.5)
- After every move the cursor locks the mouse to the cell and snaps the camera to it, then speaks the cell with a possible biome prefix. (`TileCursor.cs:198-200`)
- A move speaks with interrupt. (`TileCursorHandler.cs:737-741`)
- With the big cursor larger than 1x1, an arrow moves by the cursor width and stops where the whole area fits inside the world; landing speaks the area scan. Feature M4; the movement code is in `TileCursor.cs:174-197`.

## Mouse lock and camera

- Every frame the mod sets `KInputManager.isMousePosLocked` and `lockedMousePos` to the screen point of the cursor cell (`Grid.CellToPosCCC(cell, Grid.SceneLayer.Move)` through `Camera.main.WorldToScreenPoint`). The game's tools and its hover card then act on the cursor cell. (`TileCursor.cs:277, 418-427`)
- The lock is released when the cursor is destroyed. (`TileCursor.cs:56-59`)
- If `Camera.main` is missing the lock is skipped with a warning. (`TileCursor.cs:419-422`)
- Camera snap: `CameraController.SnapTo(pos, 10f)` when "Lock zoom level" is on, else `SnapTo(pos)`. (`TileCursor.cs:429-440`)
- At load `CameraController.Instance` may not exist yet; the first snap waits until it does. (`TileCursor.cs:73-77, 262-265`; commit 6c016e6)
- Camera sync: while the game moves the camera itself (`CameraController.isTargetPosSet` or `followTarget` set), the cursor follows the camera's centre cell if it is valid and in bounds. (`TileCursor.cs:266-276`)
- When a pan the game started ends (`isTargetPosSet` turns false), the cell is spoken with interrupt, the earcon transition state is reset and the cell's audio plays. Following a target updates the cursor silently. (`TileCursor.cs:279-285`; `TileCursorHandler.cs:340-345`; commit 3f22148)
- Timelapse: while `Game.Instance.timelapser.CapturingTimelapseScreenshot` is true, camera sync, world-switch detection and camera snaps are skipped; when it ends the camera is snapped back and the mouse relocked. (`TileCursor.cs:38-39, 91-92, 250-260, 429-430`; commits f22673c, bfbed71)

## The "moved" event

- Today one helper plays the cell's audio after a move: if the cell is unexplored it cancels all earcons, resets the transition state, cancels shape earcons and stops the sonifier; otherwise it plays the earcon scheduler, shape earcons, footsteps and the sonifier for the cell and overlay. (`TileCursorHandler.cs:776-793`; commit a3d93f5)
- It is called after: arrow moves, both skips, world switch, end of a game pan, the duplicant or bot jump, H, bookmark go-to, scanner teleport, Backspace, and teleports from the fast travel menu. (`TileCursorHandler.cs:326-345, 396-441, 581-582, 641-642, 653-654, 693-694, 706-707, 756-764`; commit 367ac6b)
- Jumps reset the earcon transition state before playing; arrow moves and skips do not. (same lines)
- The ruler is told the cursor cell every frame, not on move. (`TileCursorHandler.cs:347`)
- Changes: the end state raises one "moved" event that earcons, footsteps and sonification hang off, so no path can skip them ("The map"). Paths that move the cursor today without the audio: the notification jump on the same world (`Handlers/Notifications/NotificationActivator.cs:59, 83`) and the silent follow in camera sync (`TileCursor.cs:272-275`).

## Cell readout: order of parts

- Parts in prepend modes: rectangle size, coordinates, biome (on arrow moves only), room name (Rooms overlay only), cell content. In append modes coordinates and then rectangle size follow the content. Parts are joined with ", ". (`TileCursor.cs:302-351, 442-467`)
- Unexplored cell: "unexplored", with coordinates attached by mode. Nothing else is read. (`TileCursor.cs:318-319`)
- Cell content comes from the active overlay's composer, changed by the active tool profile (see "Composer"). (`TileCursor.cs:321-335`)
- If every section is empty, the element is read instead: the name alone for vacuum, else "{element}, {mass}". (`TileCursor.cs:336-342`)
- Room name (Rooms overlay): the cavity's room type name, or "no room"; spoken only when it differs from the last one spoken. Reset by an overlay change and by a world switch. (`TileCursor.cs:344-345, 483-496`; `TileCursorHandler.cs:294`)
- Biome: on arrow moves only, when "Announce biome changes" is on, the biome name from the zone type leads the line when it differs from the last biome. Jumps, camera follows and world switches update the last biome without speaking it. (`TileCursor.cs:347-348, 498-513`)
- `World.Instance.zoneRenderData` is null early in load; biome reads skip until it exists. (`TileCursor.cs:499, 506`; commit 7a9fd14)
- The biome name comes from `Scanner/Routing/BiomeNameResolver` (localized since changes.md 1.1.4). (`TileCursor.cs:34`)
- Rectangle size: when "Rectangle size while selecting" is Append or Prepend and the active tool, build or sandbox mode has a pending first corner, the size of the rectangle from that corner to the cursor, such as "4x7", is attached outside the coordinates. Formatting is M1's `RectangleSelection.FormatDimensions`. (`TileCursor.cs:458-481`; changes.md 1.7.0)

## Coordinates

- Shift+K speaks "{x}, {y}" relative to the origin, interrupt. (`TileCursorHandler.cs:462-466`; `Util/GridCoordinates.cs:14-21`)
- Origin: the cell below the bottom-left of the first Printing Pod on the active world; inside a rocket interior, the cell below the first Rocket Control Station; if the cell below is invalid, the building's own cell. (`Util/GridCoordinates.cs:46-91`; changes.md 1.0.4)
- Without a Pod or Station the origin is the world's centre, but the lookup retries on every call until one is found. (`GridCoordinates.cs:46-63, 93-101`; README "Coordinates")
- The origin is cleared on world switch and re-resolved when the cursor starts. (`TileCursor.cs:96`; `GridCoordinates.cs:35-44`)
- Setting "Tile cursor coordinate mode": Off, Append, Prepend; default Off; spoken as "coordinates off", "coordinates append", "coordinates prepend". (`ModConfig.cs:23`; `Handlers/ConfigHandler.cs:252-268`)
- Dropped: `TileCursor.CycleMode` has no caller; the mode is set only in Settings. (`TileCursor.cs:223-242`)
- The coordinate format is used by many other threads (details, notifications, resources, bookmarks, fast travel, sweeper ranges). (grep `GridCoordinates`)

## World switch and the world list

- The cursor polls `ClusterManager.Instance.activeWorldId` every frame; on a change it clears the origin, moves to a pending cell if one was set for that world, else to the new origin, resets room and biome tracking, relocks the mouse and speaks the cell with interrupt, then resets the earcon transition and plays the cell's audio. It does not snap the camera. (`TileCursor.cs:91-109`; `TileCursorHandler.cs:326-331`; commit 194260e)
- Timelapse switches the active world for each screenshot; that is not a world switch. (`TileCursor.cs:92`; commit bfbed71)
- A notification on another world sets a pending cell, so the cursor lands on the notification's target after the switch. (`TileCursor.cs:86-89`; `NotificationActivator.cs:57, 81`; commit 17921ad)
- The destination world's name is spoken by a patch on both `CameraController.ActiveWorldStarWipe` overloads (E1 event). (`Patches/WorldPatches.cs:13-45`; changes.md "Switching worlds now announces the destination world name")
- W does nothing outside Spaced Out and nothing when `ClusterManager` is missing. (`TileCursorHandler.cs:919-923`)
- World list contents: discovered worlds, sorted by discovery time with rocket interiors last, and each moon moved directly after its parent, mirroring the game's `WorldSelector.SortRows`. (`Handlers/Tiles/WorldSelectorHandler.cs:73-105`)
- World list line: "active" first if it is the viewed world, then the world name, then the world type (`Strings.Get(world.worldType)`, or "rocket" for an interior), then, if the world has diagnostic display settings, the opinion word of the world's diagnostic result and `world.GetStatus()`. (`WorldSelectorHandler.cs:107-133`)
- Type-ahead matches the world name only. (`WorldSelectorHandler.cs:29-32`)
- Opening plays "HUD_Click_Open" and speaks the first world queued; Enter switches with `ActiveWorldStarWipe` and closes with "HUD_Click_Close"; Escape closes. (`WorldSelectorHandler.cs:44-71`)
- Changes: the game's `WorldSelector` holds one `MultiToggle` row per world (`WorldSelector.worldRows`) whose click calls `OnWorldRowClicked`, which refuses undiscovered worlds. The end state presses that row instead of calling `ActiveWorldStarWipe` ("Press the game's controls").

## Overlay changes

- The overlay's name is spoken on every change: the game's `STRINGS.UI.OVERLAYS.*.BUTTON` for profiled overlays, "default view" for none and for every overlay without a profile. (`Handlers/Tiles/Overlays/OverlayProfileRegistry.cs:39-43, 49-128`; `TileCursorHandler.cs:293-308`)
- A change to the same mode as last time is not spoken: the game resets the overlay to None before a management screen opens. (`TileCursorHandler.cs:297-300`; commit 6a7108c)
- Not spoken during a timelapse screenshot, which turns overlays off. (`TileCursorHandler.cs:295-296`; commit bfbed71)
- Spoken with interrupt, except within two frames after a tool, build or sandbox mode closed, when it is queued so the close line is heard. (`TileCursorHandler.cs:40, 302-307, 311-312`; callers `Handlers/Tools/ToolHandler.cs:664`, `Handlers/Build/BuildToolHandler.cs:1360`, `Handlers/Sandbox/SandboxToolHandler.cs:455`)
- The sonifier is told of the change. (`TileCursorHandler.cs:301`)
- `OverlayScreen.Instance` is null when the map first activates, and its `mode` throws until `currentModeInfo` is set; the subscription is retried each frame. (`TileCursorHandler.cs:251-266, 314-324`; commits f263f59, 116f331)
- Overlays without a profile: Harvest (the harvest tool's view), Priorities (the prioritize tool's view), PathProber, ThermalConductivity, HeatFlow, Sound. They use the default composer and are named "default view". (game `OverlayModes.cs`; `HarvestTool.cs:39`, `PrioritizeTool.cs:22`; see probes)

## Composer and sections

- A section is stateless and returns zero or more tokens for a cell; the composer joins non-empty tokens with ", ". (`Handlers/Tiles/ICellSection.cs`; `Handlers/Tiles/GlanceComposer.cs:71-87`)
- A section that throws is logged with `Log.Error` and the rest still speak. (`GlanceComposer.cs:80-83`)
- One `CellContext` per readout holds the objects already claimed; a claimed object is not read again by a later section. Conduit and automation sections claim the lines they read. (`Handlers/Tiles/CellContext.cs`; `Sections/ConduitSection.cs:66`; `Sections/AutomationSection.cs:19`)
- Default section order: Building, Element, Entity, Order, Debris. (`GlanceComposer.cs:119-123`; README "Tile cursor")
- Light, Radiation, Decor, Disease, Power, Plumbing, Ventilation, Conveyor and Automation overlays put their own section first, then the default order. (`OverlayProfileRegistry.cs:61-113, 131-142`)
- Temperature overlay: Temperature, Element, Building, Entity, Debris, Order. (`OverlayProfileRegistry.cs:85-93`; commit 7d7e4f2)
- Oxygen, Crops, Rooms, Exosuit and Materials overlays use the default sections under their own name. (`OverlayProfileRegistry.cs:82-84, 115-125`)
- A tool profile replaces the composer, puts its sections before the overlay's, or puts them after (the build extent goes after, so it can be interrupted). The profile is set by M1, M2 and sandbox modes through `TileCursor.ActiveToolProfile`. (`TileCursor.cs:325-333`; `Handlers/Tiles/ToolProfiles/ToolProfile.cs`; changes.md 1.3.0 "Tools now preserve overlay context")
- Each overlay profile also names the area scanner for the big cursor (M4). (`Overlays/OverlayProfile.cs`)
- Changes: each section declares when it is visible, so fog rules live in one place ("The map"). Today only the cursor cell is checked (`TileCursor.cs:318`); the neighbour scans in sections (ports within 5 cells, bridge middles, tube links, joint plates, wire links) do not check whether the neighbour cell is revealed.

## Building section

- Layers read, in this order: ports on the cell in utility overlays, the Building layer, replacement travel tube, FoundationTile (if a different object), replacement tile, replacement ladder, Gantry (if different from the foundation object), travel tube connection points (if the cell has no tube), Backwall (not in overlays with their own status list), replacement backwall (same condition), AttachableBuilding. (`Sections/BuildingSection.cs:17-75`)
- Per building: ports first, then the name, then tube shape, then filtered status items, then temperature details in the Temperature overlay, then the access or output point of a multi-cell building. (`BuildingSection.cs:88-149`)
- Name: "constructing {0}" with a Constructable, else "deconstructing {0}" when marked, else the name. (`BuildingSection.cs:110-123`; commit 01d7096)
- Name source: in the Decor overlay, the selectable's name as is; otherwise a non-original facade reads the building def's name, plant branches get "{0} branch", and bridges get their orientation first. (`BuildingSection.cs:889-905`; changes.md 1.2.2, 1.7.7)
- Bridge orientation: liquid, gas and conveyor bridges read their flow direction in placement's words, such as "right Liquid Bridge"; wire bridges, automation bridges and joint plates read "horizontal" or "vertical". (`ConduitSection.cs:284-312`; changes.md 1.7.7)
- Buried things (an `Uncoverable` that is not uncovered, such as a buried geyser) are not read. (`BuildingSection.cs:92-93`; commit 476e5d7)
- A hollow tile (a `SimCellOccupier` that replaces its element, on a cell that is no longer solid) is not read; the element is read instead. (`BuildingSection.cs:83-86, 94`; changes.md 1.7.6)
- Extension cells outside a building's placement cells read "{0} intake pipe" for a pumping station, "{0} lure" for a water trap trail, else the name, and nothing else. (`BuildingSection.cs:96-108, 271-279`; commit 5a54212)
- Replacement layers read "replacing with {0}". (`BuildingSection.cs:151-160`; changes.md 1.3.0)
- Backwall: name with constructing or deconstructing, then the Pixel Pack state. (`BuildingSection.cs:45-64`)
- Pixel Pack: for the pixel under the cursor (index 0 to 3 along the rotated row), "active" or "standby" and the colour name of that state's colour; the bit is the pixel's index unless the connected wire is one-bit. (`BuildingSection.cs:907-947`; changes.md 1.0.2)
- Access and output point (multi-cell buildings): "access point" on the origin cell, "output point" on the output cell, "P O I" when they are the same. The output cell comes from `ComplexFabricator.outputOffset`, `Geyser.outputOffset`, `Storage.dropOffset` or the rotated `ObjectDispenser.dropOffset`. (`BuildingSection.cs:505-548`)
- Temperature overlay: the building's temperature when the cell is vacuum or the two differ by at least one degree, then "near freezing" or "near boiling" (within 5 percent of a phase change that exists), then "near overheat" (within 5 percent of an overheat temperature under 10000). (`BuildingSection.cs:131-143`; `Sections/TemperatureWarnings.cs`; changes.md 1.1)
- Status items pass `StatusFilter` (below). (`BuildingSection.cs:473-495`)

## Ports

- Conduit overlays: primary input and output from the def's offsets rotated by orientation, then secondary ports. Labels "gas input", "liquid output", "conveyor input" and so on. (`BuildingSection.cs:550-627, 861-877`)
- Semantic labels: an `ElementFilter` output reads "filtered {0}", a `ConduitOverflow` output "overflow {0}", a `ConduitPreferentialFlow` input "priority {0}". (`BuildingSection.cs:675-695`; changes.md pre-release "Utility ports now use descriptive labels")
- Numbering: "{label} {n}" only when a building has more than one unlabelled port of that kind. (`BuildingSection.cs:560-566, 697-706`)
- Power overlay: "power input", "power output", and "connection port" on a wire bridge or joint plate's link cells. (`BuildingSection.cs:628-649`)
- Materials overlay: the building's element name is added. (`BuildingSection.cs:651-655`)
- Automation overlay: each `LogicPorts` port's game description on its cell, numbered when two ports share a description. (`BuildingSection.cs:708-721, 772-807`)
- Logic gates: `LogicGateBase.TryGetPortAtCell`; a built gate reads `LogicGate.GetPortDescription(port).name`; a gate blueprint carries only `LogicGateVisualizer` and reads the game's default names from `STRINGS.UI.LOGIC_PORTS`. (`BuildingSection.cs:723-770`; changes.md 1.6.12)
- Radiation overlay: "radbolt input", and "radbolt output, {direction}" (eight directions) or "radbolt output". (`BuildingSection.cs:809-852`; changes.md 1.0.1)
- Ports outside a footprint: in power and conduit overlays the building is found on the connection layer (`WireConnectors`, `LiquidConduitConnection`, `GasConduitConnection`, `SolidConduitConnection`); its port labels and then its name are read. (`BuildingSection.cs:292-355`)
- Automation and radiation have no port layer: buildings within 5 cells on Building and FoundationTile (and LogicGate, AttachableBuilding, Gantry, Backwall in Automation) are checked for a port on the cursor cell. (`BuildingSection.cs:412-471`; commit c390b66)
- Power overlay with no connection-layer object: the 3x3 neighbourhood is searched for a `WireUtilityNetworkLink` whose link cell is the cursor, read as "connection port" and its name. (`BuildingSection.cs:357-410`)
- A building already claimed by another section gives its port label but not its name again. (`BuildingSection.cs:405-409, 466-470`)
- The Conduction Panel occupies a connection layer across its footprint and is read in full there. (`BuildingSection.cs:333-338`; `ConduitSection.cs:347-355`; changes.md 1.8.0)

## Travel tubes

- A tube cell reads its shape from the travel tube system's connections plus its own crossing's link directions; links of neighbouring crossings are added only when the cell is not itself a crossing. (`BuildingSection.cs:162-193`; commits 9c61fde, eaa5b71)
- A cell without a tube reads "{entrance name}, connection" when it is two above a transit tube entrance, or a crossing's link cell. (`BuildingSection.cs:195-269`; changes.md 1.1.1)

## Utility lines (conduit and automation sections)

- Lines read on their own layers: Wire and WireConnectors; LiquidConduit and LiquidConduitConnection; GasConduit and GasConduitConnection; SolidConduit and SolidConduitConnection; LogicWire and LogicGate. (`GlanceComposer.cs:28-59`; `AutomationSection.cs:8-10`)
- A building registered on a line layer only for its port, and the Conduction Panel, are left to the building section. (`ConduitSection.cs:57, 333-339`)
- Bridge ends add their direction to the line's shape and are not named here; bridge blueprints add no direction. (`ConduitSection.cs:58-65`; `AutomationSection.cs:20-30`)
- Overflow and priority valves share the bridges' build rule but sit on the Building layer; they are not bridges. (`ConduitSection.cs:261-275`; changes.md 1.7.7)
- Per line: name with constructing or deconstructing, then "replacing with {0}", then the shape unless pipe shape earcons are on, then the bridge middle, then flow, then flow conflict, then wire load, then warnings. (`ConduitSection.cs:50-120`)
- Shape words: "unconnected", "ends {direction}" (the open side), "vertical", "horizontal", "{up or down} {left or right} corner", "{stem} tee junction", "cross". (`ConduitSection.cs:362-404`)
- Joint plates (power overlay): their link cells outside the 1x1 footprint are found from the 3x3 neighbourhood and add a direction. (`ConduitSection.cs:158-211`)
- Bridge middle: bridges are registered only at their ends; a cell between the ends reads "{0} middle". (`ConduitSection.cs:213-251`; commit d92be85)
- Flow readout (setting "Flow direction readout", default on, M4's conduit flow): the recent flow, such as "Water, 80% right"; if nothing moved and there is no flow conflict, "will flow {directions}"; empty lines say so. (`ConduitSection.cs:87-100`; README "Utility readouts"; changes.md 1.8.0)
- Flow conflict reads the game's `STRINGS.UI.OVERLAYS.CONDUITFLOW.CONFLICTED`. (`ConduitSection.cs:101-103`)
- Power overlay with flow readout on: "{n} percent" of the circuit's max safe wattage. (`ConduitSection.cs:104-117`; changes.md 1.1)
- Warnings: every Bad or BadMinor status item of the line, in any overlay that shows the line. (`ConduitSection.cs:122-144`; changes.md 1.8.0)
- Automation wire signal: one-bit wires read the game's "0" or "1" (`STRINGS.UI.OVERLAYS.LOGIC`), ribbon wires read four bits separated by spaces. (`AutomationSection.cs:67-84`)

## Other sections

- Element: "{name}, {mass}" or the name alone for vacuum; ", " and the game's Buried Item name when an entombed item is in the cell. (`Sections/ElementSection.cs:33-41`; changes.md 1.0.4)
- Element suppression outside the Oxygen overlay: under a foundation tile (unless hollow) the element is not read; a gas or vacuum under a Building-layer object is not read; liquids are always read; a solid under a non-foundation building is read, for entombment. (`ElementSection.cs:24-32`; commits bd6d293, 386a90d, 017cf44)
- Natural backwall: "{element} {the game's Natural Backwall label}" after the element, only on cells that are not solid; read even when the element is suppressed. (`ElementSection.cs:43-58`; commit d549b3b)
- Mass format: under 0.1 kg in whole grams, up to 10 kg with two decimals, under 5000 kg whole kilograms, above that tonnes with one decimal, with the game's unit suffixes. The code comment says grams have one decimal; the code gives none. (`ElementSection.cs:60-77`)
- Entity: the duplicant on the Minion layer, with ", {suit}" if wearing an atmo, jet, lead suit or oxygen mask; then every critter in the cell's pickupable list, with ", shearable" when fully grown. (`Sections/EntitySection.cs`; `Util/WornSuit.cs`; changes.md 1.5.0, 1.6.6)
- Order: one token, parts joined with ", ": dig (or "dig tile", "dig backwall" when the cell has both and the order takes only one), mop, sweep (first marked item only), harvest, uproot, disinfect (Building, FoundationTile, first pickupable), attack (each), capture (each), empty pipe (per conduit layer). (`Sections/OrderSection.cs:13-189`; commit 611971a)
- Order priority: "{order} {priority}", with top priority read as emergency. (`OrderSection.cs:213-226`; changes.md 1.7.5)
- Order blockers on dig, mop and sweep: "needs skill {0}", "can't store {0}", "unreachable {0}", in that precedence. (`OrderSection.cs:191-211`; commit e236644)
- Debris: each pickupable that is not a duplicant or critter, named "Bottled {0}" for liquid and gas items, "Loose {0}" for element chunks, "{0} branch" for plant branches; mass is never read. (`Sections/DebrisSection.cs`; `Util/DebrisNameHelper.cs`)
- Debris in the Temperature overlay: the item's temperature when it differs by a degree from the cell (or the cell is vacuum), and phase warnings. (`DebrisSection.cs:19-41`)
- Temperature: the cell's temperature, then "near freezing" or "near boiling" within 5 percent of a phase change. Vacuum reads nothing. (`Sections/TemperatureSection.cs`)
- Light: the game's formatted lux, always. Radiation: the game's formatted rads, always. (`Sections/LightSection.cs`; `Sections/RadiationSection.cs`)
- Decor: "{sign}{value} decor" (plus sign only when positive), capped at the game's maximum decor value, whole number. (`Sections/DecorSection.cs`)
- Disease: one "{germ}, {amount}" per germ type, summed over the cell surface, Building and FoundationTile objects and their storage, every pickupable, liquid and gas pipe contents and the conveyor item; "clean" when none. (`Sections/DiseaseSection.cs`; changes.md 1.0.5)

## Status filter

- Overlays with their own list speak only those items: Power, Gas, Liquid, Conveyor, Automation, Crops (plus every neutral item of a plant), Oxygen. (`Sections/StatusFilter.cs:37-86, 116-131`)
- Default view and other overlays: the listed neutral items (under construction, pending toggle, pending upgrade, disabled, expired, waiting for repair materials, missing requirements), and every Bad or BadMinor item not owned by an overlay. Output pipe full is spoken in both. (`StatusFilter.cs:93-143`)
- In overlays with their own list, backwalls and replacement backwalls are not read. (`BuildingSection.cs:45-46, 65-66, 879-882`)
- Changes: the ids are plain strings. "TrapNeedsArming" is not a game id (the game's is `CREATURE_REUSABLE_TRAP.NEEDS_ARMING`), so the trap warning is never heard in the Crops overlay. Use typed `Db.Get().BuildingStatusItems` references. (`StatusFilter.cs:74`; game `Database/BuildingStatusItems.cs:2008`)

## A: tile environment details

- Unexplored: "unexplored" with coordinates. (`TileCursor.cs:211-213`)
- Order: temperature with phase warnings, room type (not the neutral room), germs (not "clean"), rads (only above zero), lux (only above zero), decor, biome. Coordinates attached by mode. Spoken with interrupt. (`Handlers/Tiles/TileDetailsComposer.cs:17-36`; changes.md 1.0.1)

## I: tooltip summary

- Unexplored: "unexplored". (`TileCursorHandler.cs:973-977`)
- The game's hover card is captured as it draws: text pieces of a line are joined directly, lines within a block and blocks are joined with ", ", icons become sprite tags that `TextFilter` resolves. Patches on `HoverTextDrawer.BeginDrawing`, `BeginShadowBar`, `DrawText`, `DrawIcon`, `NewLine`, `EndDrawing`, all skipped unless `skin.drawWidgets`. (`Handlers/Tiles/TooltipCapture.cs:31-78`; `Patches/HoverTextDrawerPatches.cs`)
- The capture is the last finished draw, at most one frame behind the cursor. It depends on the mouse lock. (`TooltipCapture.cs:17-21`)
- Block choice, first match wins: (1) the overlay's own block when the overlay draws one and it does not start with a building's name (Decor, Light, Radiation, Automation always; Rooms when the cell has a cavity; Temperature in heat flow mode on a cell that is not solid); (2) in Power, Plumbing, Ventilation and Conveyor, the block of the line at the cell, without its first segment; (3) the first block starting with the name of the Building or FoundationTile object, or of the backwall when another object is present; (4) outside those four overlays, the first block that does not start with a line's name; (5) the first block. (`TooltipCapture.cs:103-152, 280-299`; commits ecafc2c, 7ab9112)
- Name stripping in (3): in the default view only when at least two segments follow the name; in other overlays the first segment is always dropped. (`TooltipCapture.cs:189-234`)
- Auto-Sweeper arm state (M4) leads the summary only when the chosen block is the sweeper's own, or stands alone when nothing was captured. (`TileCursorHandler.cs:981-994`; commit 043ae4b)
- Building settings of every building in the cell (Building, FoundationTile, AttachableBuilding, LogicGate layers) follow the summary. (`TileCursorHandler.cs:996-1003`; `Handlers/Tiles/BuildingSettings.cs:31-51`; changes.md 1.7.1)
- Nothing at all: "no tooltip". Spoken with interrupt. (`TileCursorHandler.cs:1005-1010`)

## Building settings (read by I, the picker, the details screen and copy settings)

- Joined with ", ", in this order: threshold, filter, activation range, slider, valve flow, limit valve, radbolt tank capacity, Storage Tile, counter, timer, time of day, critter counting, ribbon bits, alarm, broadcast channel, radbolt redirector, automation only, receptacle, lure. (`BuildingSettings.cs:68-92`)
- Threshold: "{value name} {Above or Below, the game's button text} {formatted threshold}". (`BuildingSettings.cs:95-108`)
- Filter: "filter {0}" or "no filter"; sensors with no element say nothing (the game's status item does); an `ElementFilter` says nothing in the overlay of its conduit type, where the game shows it. (`BuildingSettings.cs:116-149`)
- Activation range: "{label} {value}, {label} {value}", whole numbers or one decimal as the game's setting says. (`BuildingSettings.cs:155-166`)
- Slider: "{title} {value} {units}" from `ISingleSliderControl`; a missing title key logs a warning and is skipped. (`BuildingSettings.cs:169-187`)
- Valve: "flow {0}" from `DesiredFlow`, not `MaxFlow`. Limit valve: "limit {0}" in units or mass. Radbolt tank: "capacity {0}" unless infinite. (`BuildingSettings.cs:193-228`)
- Storage Tile: "filter {item}" and the game's own "Storing" line filled with the stored mass rounded down and the player's cap, because the game's line never shows and states the fixed 1000 kg. (`BuildingSettings.cs:230-253`; changes.md 1.7.10)
- Counter "count {0}" plus "advanced counting"; timer "on {0}, off {1}" in cycles or time as the sensor displays; time of day "start {0}, duration {1}" as percentages; critter sensor "counting critters", "counting eggs" or both; ribbon "bits 1, 3" or "no bits"; alarm "alarm {name}"; receiver "channel {name}"; redirector "aimed {direction}" when controllable; "automation only"; receptacle "selected {0}"; lure "bait {0}". (`BuildingSettings.cs:255-385`)
- Changes: a reader that throws loses the rest of that building's settings with only `Log.Warn`; by the error rule that is `Log.Error`. (`BuildingSettings.cs:89-91`)

## Skips

- Ctrl+Arrow walks from the cursor until the overlay's rule says stop, then jumps there and speaks "{n} tile" or "{n} tiles", then the cell readout (no biome prefix). (`Handlers/Tiles/Skip/SkipEngine.cs:21-108`)
- Already at the edge: "map edge". No change before the edge: the cursor goes to the edge cell and speaks the count and the cell. (`SkipEngine.cs:95-99`; changes.md 1.3.1)
- Fog: starting in fog, the skip stops on the first revealed cell; starting revealed, it stops on the first unrevealed cell. Inside fog nothing else is compared. (`SkipEngine.cs:57, 77-86`; commit 176003d)
- The skip stops on entering either ruler line the start cell is not on, which includes the ruler's centre from along one line. (`SkipEngine.cs:72-75`; changes.md 1.7.5)
- The skip ignores the big cursor's size. (README "Big cursor"; `SkipEngine.cs` reads only the cursor cell)
- A skip that throws logs `Log.Error` and speaks "no change till map boundary". (`SkipEngine.cs:32-35, 41-44`)
- Skip speech is interrupt; the cell's audio plays after, without resetting the transition state. (`TileCursorHandler.cs:394-441`)
- Default view and unmapped overlays: stop where the signature changes; the signature is the Building-layer prefab, else the FoundationTile prefab, else "gas" for any gas, else the element. Worldgen POI tiles count as plain tiles. (`Skip/DefaultSkipStrategy.cs`; changes.md 1.6.12)
- Alt+Arrow (coarse): floor tiles and POI tiles, ladders, plants, decorations each one zone; other buildings by prefab; then gas, liquid, solid. (`Skip/CoarseSkipStrategy.cs`; changes.md 1.0.6)
- While placing a tile, the build preview the game parks in the tile layer at the cursor is ignored by both of these. (`Skip/SkipGrid.cs`; changes.md 1.8.0)
- Oxygen: each element. Rooms: each cavity, so two neighbouring rooms of one type are separate. (`Skip/GasSkipStrategy.cs`; `Skip/RoomSkipStrategy.cs`)
- Disease: the set of germ types over the same sources as the disease readout. (`Skip/DiseaseSkipStrategy.cs`; changes.md 1.0.1)
- Temperature: eight bands at 0, 10, 20, 30, 37, 100 and 1800 C; vacuum is its own zone. (`Skip/TemperatureBand.cs`; `Skip/TemperatureSkipStrategy.cs`)
- Light: bands at 0, 500, 1000, 10000, 40000, 50000, 72000 lux. Radiation: bands at 0, 100, 300, 600, 900 rads. Decor: bands at -30, 0, 30, 60, 90, 120, using `GameUtil.GetDecorAtCell` so light decor counts. (`Skip/LightSkipStrategy.cs`; `Skip/RadiationSkipStrategy.cs`; `Skip/DecorSkipStrategy.cs`; commit 30f39ec)
- Power, Plumbing, Ventilation, Conveyor, Automation: a line rule judged step by step, not a signature. (`Skip/UtilitySkipStrategy.cs`; `Skip/UtilityPiece.cs`)
- Line rule: carry on while the line connects across the step and the entered cell continues in the skip's direction; stop on entering a junction (three or more branches), a corner or an end; stop where blueprint meets built, where two blueprint prefabs meet, and where a replacement run starts or ends; passing between two empty cells carries on. (`UtilityPiece.cs:27-40`; changes.md 1.6.11, 1.8.0)
- A bridge carries the line across its middle; at a cell under a bridge's middle, the bridge counts when it runs along the skip's axis. A bridge ending on a line counts as a branch. (`UtilitySkipStrategy.cs:40-111`; changes.md 1.7.7)
- Blueprint connections come from the game's visual grid (`GetConnections(cell, false)`); built ones from the network. (`UtilitySkipStrategy.cs:62-83`; commit de2cc39)
- Setting "Stop skips at bridge middles" (default off): stop on any bridge middle. Setting "Stop skips at building ports" (default off): a port on the line counts as a branch, from the connection layer or, for automation, from the circuit system's endpoint. (`UtilitySkipStrategy.cs:30-38, 138-153`; `ModConfig.cs:34-35`; README "Cursor skip settings")

## Utility-network table

- Changes: the end state has one table ("K3 ... the one utility-network table"). Today the same facts per network (overlay id, line layer, connection layer, replacement layer, network manager, conduit flow, conduit type, port layer, status item set) are written separately in `GlanceComposer.cs:28-58`, `Skip/SkipStrategyRegistry.cs:42-70`, `TooltipCapture.cs:236-267`, `BuildingSection.cs:305-315, 854-859`, `OrderSection.cs:164-168`, `StatusFilter.cs:37-69`, `BuildingSettings.cs:143-148`, `Scanner/Routing/NetworkLayerConfig.cs`, `Audio/ShapeEarconPlayer.cs`, and several tool profile sections.
- Travel tubes are a sixth network in the scanner's table (`NetworkLayerConfig.cs:46-52`) but have no overlay.

## Settings read

- Tile cursor coordinate mode, default Off. (`ModConfig.cs:23`)
- Rectangle size while selecting, Off, Append, Prepend, default Off. (`ModConfig.cs:24`; changes.md 1.7.0; missing from README)
- Lock zoom level when moving tile cursor, default on. (`ModConfig.cs:27`)
- Announce biome changes, default on. (`ModConfig.cs:31`)
- Pipe shape earcons, default off: when on, line shapes are not spoken. (`ModConfig.cs:29`; `ConduitSection.cs:82`; `AutomationSection.cs:48`)
- Flow direction readout, default on. (`ModConfig.cs:33`)
- Stop skips at bridge middles, stop skips at building ports, default off. (`ModConfig.cs:34-35`)

## Earcons and sounds K3 plays itself

- "Negative" on a blocked move. (`TileCursor.cs:515-517`)
- "HUD_Click_Deselect" when the big cursor's size changes (M4). (`TileCursorHandler.cs:369-392`)
- "HUD_Click_Open" and "HUD_Click_Close" for the world list. (`WorldSelectorHandler.cs:46, 69`)

## Refusals and silent cases

- Enter on an unexplored cell: "unexplored". Enter with nothing selectable: "nothing to select". (`TileCursorHandler.cs:803-813`)
- Shift+N with no notifications: "Negative" sound and the empty line. (`TileCursorHandler.cs:907-914`)
- Changes: these do nothing and say nothing today; the end state says why ("A key that does nothing in the current state says so"): Backspace with no return point (`TileCursorHandler.cs:698-711`), W outside Spaced Out (`:919-921`), Shift+G outside the Disease overlay (`:925-928`), Alt+H on Mac (`:631-635`), Shift+Up at the largest size and Shift+Down or Ctrl+Shift+Down at 1x1 (`TileCursor.cs:119-139`), D when the world has no diagnostic settings (`TileCursorHandler.cs:837-840`), Shift+N before the notification tracker exists (`:908`), and an arrow at the world edge, which only plays "Negative".

## First activation

- The first time the map activates it speaks "Colony View" queued. (`TileCursorHandler.cs:242`)
- A failed cursor start logs `Log.Error`. (`TileCursorHandler.cs:243-247`)
- Changes: the overlay subscription retries swallow an exception in two empty catch blocks (`TileCursorHandler.cs:259-263, 317-321`); the end state forbids empty catches.

## Pathability check (Shift+Backslash, feature M4)

- No current duplicant: "Negative" and "no duplicants"; no current bot: "Negative" and "no bots". (`Handlers/Tiles/PathabilityChecker.cs:15-30`)
- Entity on the cursor cell: the scanner's "here" line. (`PathabilityChecker.cs:36-37`)
- Reachable: "reachable, cost {0}" from `Navigator.GetNavigationCost`. (`PathabilityChecker.cs:39-43`)
- Unreachable: the nearest reachable cell within 20 rings of the cursor, by Manhattan distance, ties to the one nearer the entity, as "unreachable, nearest reachable {3 right 1 up}"; none: "unreachable, no reachable tiles nearby". The search covers every direction; the method comment still says half-plane. (`PathabilityChecker.cs:45-125`; commit 19bd8da)
- A failure logs `Log.Error` and speaks the "no reachable tiles" line. (`PathabilityChecker.cs:52-55`)

## Documented key overwrites (hotkey-reference "Overwritten Game Functions")

- W, A, S, D lose camera pan (blocked globally); H loses CameraHome; Tab loses CycleSpeed; I loses Disinfect; Shift+D loses Disconnect; Q loses MoveRelocateTo; Shift+0 to 9 lose GotoUserNav; Ctrl+F loses Find. Ctrl+0 to 9 still fire the game's SetUserNav. (docs/hotkey-reference.md "Overwritten Game Functions")

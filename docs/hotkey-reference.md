# ONI Hotkey Reference

Reference of all ONI key bindings and the mod's default keys. Players can rebind the mod's keys, except the menu keys, in Settings (F12), under Key bindings.
Source: decompiled `Global.GenerateDefaultBindings()` and mod source.

## How Input Works

- **Detection**: every mod key is one registration (`InputManager.Register`) in an input category. A screen declares its categories; each frame the live keys are those of every active screen's categories, focused screen first, down to an exclusive screen, plus the global keys. The same chord in two live categories goes to the higher one.
- **Suppression**: `ModInputRouter`, registered in the game's `KInputHandler` tree at priority 50 (above `PlayerController` at 20, `CameraController` at 1). It receives every `KButtonEvent` from the game's input pipeline and consumes one when its physical key (looked up in the game's live bindings, so a rebound game key is followed) is a live mod key; when a menu that owns the keyboard is up; when Command is held on a Mac; or when the action is one the mod blocks everywhere: `Plan1-16`, `PanUp/Down/Left/Right`, `Find` and `MoveRelocateTo`. The game keeps every other key.

Registering a key is enough to take it from the game while it is live. A mod key that takes a chord the game binds says so in a comment at its registration and in this document.

## Game Binding Groups

| Group | When Active | Examples |
|-------|------------|---------|
| Root | Always during gameplay | Escape, Pause, Speed, Overlays, Camera Pan, Tool activations |
| Navigation | Always during gameplay | Camera bookmarks (Ctrl+1-0, Shift+1-0) |
| BuildingsMenu | Build submenu open | A-Z letter keys for building selection |
| Building | Building selected in details | \\, [, ], Enter (toggle), / (open/close) |
| Sandbox | Sandbox tools active | Shift+letter combos for sandbox tools |
| Debug | Debug mode enabled | Backtick, Backspace, Ctrl/Alt combos |
| CinematicCamera | After Alt+S | Camera controls rebound to WASD, I/O zoom |
| Management | Management screen open | L, F, V, R, ., J, E, U, Z |

## Keys NOT Bound by ONI (Root context)

These have no Root-context game binding, making them safe for the mod without needing to suppress anything during normal gameplay:

- **Arrow keys** -- natural choice for accessibility cursor
- **PageUp, PageDown, Home, End** -- used by mod scanner
- **Ctrl+R, Ctrl+B** -- used by mod (red alert, ruler)
- **Shift+Minus, Shift+Equals, Shift+Backspace** -- were build categories 13-15 before U60, now unbound
- **Backspace** (bare) -- bound only in Debug context (DebugToggle), not Root
- **Backtick** -- bound only in Debug context (ToggleProfiler), not Root

## Screen Reader Keys -- NEVER Bind

| Key | Reason |
|-----|--------|
| Insert | NVDA modifier |
| CapsLock | NVDA/JAWS modifier |
| Insert+anything | NVDA commands |

## Mod Hotkeys by Context

### Global (always active when mod is enabled, except while typing text; Ctrl+Shift+F12 also while it is off)

| Key | Action | Game Conflict |
|-----|--------|---------------|
| Ctrl+Shift+F12 | Toggle mod on/off | Debug Trigger Error in debug mode only -- negligible risk |
| F12 | Open settings | Steam screenshot -- outside game input system, most users disable or rebind it in Steam |
| Shift+/ (?) | Context help | / is Toggle Open in Building context, but Building context isn't active when help opens |

### Tile Cursor (main gameplay)

Camera pan (WASD), build category keys (Plan1-16), Find and Move To (Q) are blocked everywhere by `ModInputRouter`. Every other game key is taken only while a mod key with that chord is live. Tool activation keys (G, C, X, M, etc.) pass through to the game, which is intentional -- the mod follows the game's active tool and enters the matching tool mode.

**Movement:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| Arrow keys | Move cursor | None | N/A -- unbound |
| Ctrl+Arrows | Skip cursor | None | N/A -- unbound |
| Alt+Arrows | Skip ignoring the overlay | None | N/A -- unbound |
| Shift+Up/Down | Change cursor radius | None | N/A -- unbound |
| Ctrl+Shift+Down | Reset cursor radius | None | N/A -- unbound |

**Information:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| I | Read tooltip | Disinfect tool activation | Taken while live |
| A | Read tile environment details | PanLeft (camera) | Globally blocked |
| Shift+K | Read coordinates | Sandbox Sample (sandbox only) | Taken while live |
| Q | Read cycle status | MoveRelocateTo (Root, since U60); BuildMenuKeyQ (build submenu) | Globally blocked (MoveRelocateTo) + Taken while live |
| Shift+Q | Read time played | None | Taken while live |
| S | Colony status summary | PanDown (camera) | Globally blocked |
| D | Read diagnostics | PanRight (camera) | Globally blocked |
| Shift+D | Open diagnostic browser | Disconnect tool activation | Taken while live |

**Duplicant Tracking:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| [ | Cycle dupe backward | BuildingUtility2 (Building context) | Taken while live |
| ] | Cycle dupe forward | BuildingUtility3 (Building context) | Taken while live |
| \\ | Jump to / select dupe | BuildingUtility1 (Building context) | Taken while live |
| Shift+\\ | Check pathability | None | Taken while live |
| Ctrl+\\ | Follow dupe or bot | None | Taken while live |
| Ctrl+Shift+\\ | Follow dupe or bot (second key; 1Password on Windows takes Ctrl+\\ for autofill) | None | Taken while live |
| Shift+[ | Cycle bot backward | None | Taken while live |
| Shift+] | Cycle bot forward | None | Taken while live |

**Colony Status:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| W | Open world selector | PanUp (camera) | Globally blocked |
| Shift+N | Open notification menu | Sandbox Sprinkle (sandbox only) | Taken while live |
| Ctrl+R | Toggle red alert | None | N/A -- unbound |
| Shift+I | Open resource browser | None | Taken while live |
| Shift+P | Read pinned resources | None | Taken while live |
| Shift+G | Open disinfect settings | None | Taken while live |
| Shift+V | Open fast travel menu | None | Taken while live |

**Scanner:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| Ctrl+F | Open scanner search | Find (game search) | Taken while live |
| End | Distance and direction to result | None | N/A -- unbound |
| Shift+End | Toggle auto-move | None | Taken while live |
| Home | Teleport to result | None | N/A -- unbound |
| Backspace | Jump back | DebugToggle (Debug only) | Taken while live |
| PageUp/Down | Cycle scanner items | None | N/A -- unbound |
| Ctrl+PageUp/Down | Cycle categories, or leave a search | None | Taken while live |
| Shift+PageUp/Down | Cycle subcategories | None | Taken while live |
| Alt+PageUp/Down | Cycle instances | None | Taken while live |

**Spatial Tools:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| Ctrl+B | Place ruler | None | N/A -- unbound |
| Ctrl+Shift+B | Clear ruler | None | Taken while live |
| H | Jump home | CameraHome (Root) | Taken while live |
| Alt+H | Orient toward home (no default key on Mac: Command+H hides the game) | None | Taken while live |

**Bookmarks:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| Ctrl+0-9 | Set bookmark (the game's own camera bookmark slot) | SetUserNav1-10 | Taken while live; the mod sets the game's slot |
| Shift+0-9 | Go to bookmark | GotoUserNav1-10 | Taken while live |
| Alt+0-9 | Orient toward bookmark | Debug actions (Debug only) | Taken while live |

**Misc:**

| Key | Action | Game Binding | Suppression |
|-----|--------|-------------|-------------|
| Backtick | Cycle game speed | ToggleProfiler (Debug only) | Taken while live |
| Return | Open entity picker | DialogSubmit / ToggleEnabled (Building) | Taken while live |
| Tab | Open action menu | CycleSpeed (Root) | Taken while live |

### Details Screen

| Key | Action | Game Binding | Why Safe |
|-----|--------|-------------|----------|
| \\ | Copy settings tool | BuildingUtility1 | Same function -- mod makes it accessible |
| Ctrl+Tab | Advance section | None | Unbound |
| Ctrl+Shift+Tab | Retreat section | None | Unbound |
| Ctrl+B | Copy building | None (bare B is CopyBuilding) | Same function as B, which types a search on this screen |

### Build Tool (placing a building)

| Key | Action | Game Binding | Why Safe |
|-----|--------|-------------|----------|
| Space | Place building (repeat) | TogglePause | Pause is not useful mid-placement |
| Shift+Space | Clear / quick cancel | None | Unbound |
| Return | Place and exit | DialogSubmit | No dialog active during placement |
| R | Rotate | ManageResearch (Management) | Management screen not open during placement |
| Shift+R | Reverse rotate | None | Unbound |
| Tab | Return to building list | CycleSpeed | Speed cycling not useful during placement |
| I | Open info panel | Disinfect tool | Tool activation irrelevant during build |
| Shift+P | Announce ports | Prioritize tool | Tool activation irrelevant during build |
| Ctrl+G | Cycle rectangle mode: single, filled, hollow (1x1) | Dig tool activation | Tool activation irrelevant during build |
| 0-9 | Set build priority | Build categories | Build submenu not open during placement |

### Tools (dig, mop, etc.)

| Key | Action | Game Binding | Why Safe |
|-----|--------|-------------|----------|
| Space | Set rectangle corner | TogglePause | Pause not useful mid-tool |
| Shift+Space | Clear cell at cursor | None | Unbound |
| Ctrl+G | Toggle single-cell selection mode | Dig tool activation | Tool activation irrelevant during tool use |
| Return | Confirm/cancel tool | DialogSubmit | No dialog during tool use |
| F | Open filter menu | ManageConsumables (Management) | Management not open during tool use |
| Ctrl+Delete | Cancel all on map (cancel tool only) | None | Unbound |
| 0-9 | Set priority | Build categories | Build menu not open during tool use |

### Cluster Map (Spaced Out starmap)

| Key | Action | Game Binding | Why Safe |
|-----|--------|-------------|----------|
| U, O, J, L, N, . | Hex navigation | Various (ManageDatabase, RotateBuilding, ManageSkills, etc.) | Management/building bindings not active on starmap |
| Arrow keys | Hex navigation (alternate) | None | Unbound |
| H | Jump to active world | CameraHome | Starmap replaces camera home function |
| Return | Select / confirm | DialogSubmit | No dialog during starmap |
| Ctrl+Return | Switch to world | None | Unbound |
| K | Read coordinates | Clear (Sweep) | Tool activation irrelevant on starmap |
| I | Read entity details | Disinfect | Tool activation irrelevant on starmap |
| Space | Set path start | TogglePause | Pause not useful during pathfinding |
| D | Calculate path | PanRight (camera) | Camera irrelevant on starmap |
| Ctrl+F | Scanner search | Find | Game search not useful on starmap |
| Scanner keys | Same as tile cursor, except Shift+PageUp/Down cycles items (no subcategories) | Same | Same reasons |

### Menus (shared by all list screens)

| Key | Action | Notes |
|-----|--------|-------|
| Up/Down | Navigate items | Arrow keys unbound by game |
| Ctrl+Up/Down | Jump groups | Unbound |
| Home/End | First/last item | Unbound |
| Return | Activate item | |
| Tab/Shift+Tab | Navigate tabs | Tab overwrites CycleSpeed on these screens |
| Left/Right | Adjust/collapse/expand | Unbound |
| Escape | Close the screen, from any depth | |
| Alt+Up/Down | Review the current item line by line | Command on a Mac |
| A-Z | Type-ahead search | Overwrites build submenu keys, but build menu isn't open on these screens |

### Tables (vitals, consumables, priorities)

| Key | Action | Notes |
|-----|--------|-------|
| Up/Down/Left/Right | Navigate cells | Arrow keys unbound |
| Home/End | First/last cell | Unbound |
| Return | Sort column / activate | |
| A-Z | Column search | |
| Tab/Shift+Tab | Switch worlds | |

### Schedule Screen

| Key | Action | Notes |
|-----|--------|-------|
| Space | Paint cell | Overwrites TogglePause -- acceptable on this screen |
| 1-4 | Select brush | |
| Ctrl+Up/Down | Reorder schedules | |
| Shift+Left/Right | Paint and move | |
| Shift+Home/End | Paint range | |
| Shift+Up/Down | Move timetable row | |
| Ctrl+Left/Right | Rotate blocks | |

### Other Screen-Specific Keys

**Research tree**: a grid of tiers and categories. Left/Right along the tier, Up/Down within the category, Ctrl+Up/Down change tier, Shift+Up prerequisite, Shift+Down what it leads to, Return to queue research.

**Skills tree**: the same grid keys as research, Return to learn skill. Boosters have Assign and Unassign buttons on their row.

**Resource Browser**: Space to toggle pin, Shift+C to clear pins.

**Diagnostic Browser**: Space to toggle pin/criterion.

**Notification Menu**: Delete to dismiss notification.

**Codex**: Alt+Left or Backspace for history back, Alt+Right for history forward.

**Consumables Table**: Return on column header toggles checkbox.

**Priority Table**: 0-5 set the cell, Shift+0-5 the whole column, Shift+Up/Down adjust the cell, Ctrl+Up/Down the column, Ctrl+Left/Right the row, Ctrl+R reset all.

## Management Screen Hotkeys (base game, active from gameplay)

These open management screens. The mod doesn't override them.

| Key | Screen |
|-----|--------|
| L | Priorities |
| F | Consumables |
| V | Vitals |
| R | Research |
| . | Schedule |
| J | Skills |
| E | Report |
| U | Database (Codex) |
| Z | Starmap |

## Overwritten Game Functions

Keys where the mod suppresses the original game function. Only listed if the game function becomes inaccessible through that key while the mod is active.

| Key | Game Function Lost | Mod Function | Why Acceptable |
|-----|-------------------|--------------|----------------|
| W, A, S, D | Camera pan | S = colony status, W = world selector, D = diagnostics, A = tile environment details. | Camera panning not useful to blind players; tile cursor replaces it |
| H | CameraHome (jump to Printing Pod) | Jump to home bookmark | Printing Pod reachable via scanner |
| Tab | CycleSpeed | Action menu (tile cursor), tab navigation (menus) | Speed cycling moved to backtick |
| K | Clear (Sweep) tool activation | (no longer consumed — passes through to game) | N/A |
| I | Disinfect tool activation | Read tooltip / info | Tools activated via mod action menu |
| Shift+D | Disconnect tool activation | Open diagnostic browser | Tools activated via mod action menu |
| 1-0, -, =, CapsLock+1-4 | Plan 1-16 (build category hotkeys) | Bookmarks (with Ctrl/Shift/Alt), build priority (in tool context). CapsLock+1-4 is left to the screen reader | Build menu navigated through mod's menu handler |
| Q | MoveRelocateTo (Move To / Relocate To for the selected object) | Read cycle status | Move To stays in the selected object's action menu; a hotkey for it is no use without sight of the target cell |
| Shift+0-9 | GotoUserNav (camera bookmarks) | Go to mod bookmark | Mod bookmarks replace camera bookmarks |
| Ctrl+F | Find (game search) | Scanner search | Mod scanner replaces game search |
| Ctrl+0-9 | SetUserNav (set camera bookmark) | Set bookmark, in the same game slot | The mod writes the game's slot, so the game's bookmark is still set |
| Space (build/tool only) | TogglePause | Place/confirm building or tool area | Backtick pauses; pausing mid-placement not useful |

**NOT overwritten** (game function passes through alongside mod):
- **N bare** -- not consumed; Capture (Wrangle) tool activation still fires
- **G, C, X, M, B, P, Y, T** -- tool activation keys pass through intentionally; the mod follows the game's active tool

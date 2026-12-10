# D1: changed sentences in the player documents

Every sentence D1 changed in `getting-started.md`, `README.md` and `docs/hotkey-reference.md`, the old text and the new, for the owner to read. Where a change adds a line or a paragraph, the old text is the line it follows, and the new text repeats it with the addition. The unreleased section of `changes.md` is new in full and is not repeated here.

## getting-started.md

1. Old:
  > End scans your entire asteroid and catalogs everything: elements, buildings, creatures, debris. Results are organized into a four-level hierarchy.

   New:
  > The scanner catalogs everything on your asteroid: elements, buildings, creatures, debris. Results are organized into a four-level hierarchy.

2. Old:
  > Home teleports the cursor to whichever patch you've selected. Ctrl+F searches by name if you already know what you're looking for. The scan is not live-updated -- press End again to refresh.

   New:
  > Home teleports the cursor to whichever patch you've selected, and End tells you how far away it is. Ctrl+F searches by name if you already know what you're looking for. The scanner is always up to date.

3. Old:
  > and the `native`, `translations`, and `audio` folders directly

   New:
  > and the `Module`, `native`, `licenses`, `translations`, and `audio` folders directly

## README.md

1. Old:
  > The list supports type-ahead search, so you can type part of a key name to jump to it.

   New:
  > The list supports type-ahead search, so you can type part of a key name to jump to it.
  >
  > Every mod key can be changed in Settings (F12), under Key bindings at the end. Help always names the keys you have.

2. Old:
  > **Shift+Up/Down** cycles the cursor size:

   New:
  > **Shift+Up/Down** steps the cursor size up or down:

3. Old:
  > - **End** -- perform a full scan. Results are organized into categories (Solids, Liquids, Gases, Buildings, Networks, Automation, Debris, Zones, Life, Warnings), each with subcategories and an "all" subcategory. Each item announces its name, distance from you, and list position, sorted by distance from the cursor. Destroyed entities are silently pruned.
  > - **Ctrl+PageUp/Down** -- cycle categories

   New:
  > Results are organized into categories (Solids, Liquids, Gases, Buildings, Networks, Automation, Debris, Zones, Geysers, Life, Warnings), each with subcategories and an "all" subcategory. The scanner is always up to date. Each item announces its name, distance from you, and list position, sorted by distance from the cursor.
  >
  > - **Ctrl+PageUp/Down** -- cycle categories, or leave a search

4. Old:
  > - **Home** -- teleport the cursor to the current instance

   New:
  > - **Home** -- teleport the cursor to the current instance, or say "here" if it is already there

5. Old:
  > - **Shift+Home** -- announce distance from the cursor to the current item

   New:
  > - **End** -- announce distance and direction from the cursor to the current item, without moving

6. Old:
  > and distances are measured from where you scanned rather than the cursor's current position

   New:
  > and distances are measured from where you started cycling rather than the cursor's current position

7. Old:
  > Escape cancels the search.

   New:
  > Escape closes the prompt; Ctrl+PageUp/Down leaves the search.

8. Old:
  > **Ctrl+G** -- toggle rectangle mode (single-cell buildings only). Space sets corners, Enter fills the rectangle

   New:
  > **Ctrl+G** -- cycle rectangle mode: single, filled, hollow (single-cell buildings only). Space sets corners, Enter fills the rectangle

9. Old:
  > Trends are "rising" or "falling" based on 10-minute history

   New:
  > Trends are "rising" or "falling", comparing the last 30 seconds with the last 150

10. Old:
  > right-arrow into an entry to rename or delete it

   New:
  > right-arrow into an entry to rename, relocate or delete it

11. Old:
  > The action buttons section has context actions (e.g., cancel building, empty storage), priority adjustment, and links to the codex entry or rename.

   New:
  > The action buttons section has context actions (e.g., cancel building, empty storage), priority adjustment, and links to the codex entry or rename.
  >
  > **Ctrl+B** copies the building, and **Backslash** copies its settings to other buildings: move the cursor to one and press Space, or Enter to apply and finish.

12. Old:
  > Left/Right adjusts the queue count using the same step sizes as sliders.

   New:
  > Left/Right adjusts the queue count by 1, with Shift by 5, Ctrl by 10, Ctrl+Shift by 25.

13. Old:
  > - **Ctrl+Up/Down** -- adjust all priorities in the current column by 1

   New:
  > - **Ctrl+Up/Down** -- adjust all priorities in the current column by 1
  > - **Ctrl+R** -- reset all priorities
  > - **Tab/Shift+Tab** -- switch worlds (Spaced Out DLC). The Consumables and Vitals screens do this too

14. Old:
  > Enter selects a tech for research. Space jumps to it in the Tree tab.

   New:
  > Enter selects a tech for research.

15. Old:
  > Navigates the tech tree as a graph. Up moves to a prerequisite, Down to a dependent, Left/Right cycles siblings. Enter selects a tech. Announces "root node" or "dead end" at boundaries.

   New:
  > Shows the tech tree as a grid: each row is a tier, each column one of the game's categories. Left/Right walk the tier, Up/Down stay in the category, Ctrl+Up/Down change tier. Shift+Up goes to a prerequisite and Shift+Down to what it leads to. Enter selects a tech. The skills tree works the same way.

16. Old:
  > Enter drills in, Backspace goes back, Ctrl+Up/Down jumps between groups, and type-ahead search filters items at the current level.

   New:
  > Enter drills in, Left goes back, Ctrl+Up/Down jumps between groups, and type-ahead search jumps to a match.

17. Old:
  > **I** reads detailed entity status items, only available on rockets and showers.

   New:
  > **I** reads each entity's status items (most useful on rockets and meteor showers).

18. Old:
  > category (Asteroids, Rockets, POIs, Meteor Showers, Unknown), item, instance.

   New:
  > category (All, Asteroids, Rockets, Points of interest, Meteor showers, Unknown), item, instance.

19. Old:
  > Most menu screens support type-ahead: start typing to filter. Matches are ranked in five tiers from start-of-string exact matches down to substring matches.

   New:
  > Most menu screens support type-ahead: start typing to jump to a match. Matches are ranked from start-of-string exact matches down to substring matches and abbreviations ("ga pi" for gas pipe), with matches in your current group first.

20. Old:
  > **F12** opens the settings screen. All settings persist across sessions. Navigate with Up/Down, toggle with Enter or Left/Right. Type-ahead search works here too. Settings are organized into seven sections.

   New:
  > **F12** opens the settings screen; F12 again or Escape closes it. All settings persist across sessions. Navigate with Up/Down, switch with Enter, change choices and numbers with Left/Right. Type-ahead search works here too. Settings are organized into eight sections, followed by your key bindings.

21. Old:
  > shown only while the system voice is selected.

   New:
  > shown only while the system voice is speaking.

22. Old:
  > ### Tile cursor settings

   New:
  > ### Interface
  >
  > - **Verbose interface** -- says more about where you are in menus, such as the part of a screen you move to. Off by default
  > - **Check for updates at launch** -- tells you when a new version is out. Not shown for a Steam Workshop copy, which Steam updates. On by default
  >
  > ### Tile cursor settings

23. Old:
  > Off by default
  > - **Lock zoom level when moving tile cursor**

   New:
  > Off by default
  > - **Rectangle size while selecting** (Off / Append / Prepend) -- controls whether the size of a rectangle being selected is included in tile announcements. Off by default
  > - **Lock zoom level when moving tile cursor**

24. Old:
  > ### Scanner settings

   New:
  > ### Game events
  >
  > One switch for each thing the mod announces on its own, such as pause, speed changes, new cycles, alerts and notifications, grouped by topic. All are on by default.
  >
  > ### Scanner settings

25. Old:
  > - **Follow movement volume** -- volume for follow movement earcons (0-200%)

   New:
  > - **Follow movement volume** -- volume for follow movement earcons (0-200%)
  > - **Auto-Sweeper pickup earcons** -- plays a sound when an Auto-Sweeper picks something up. On by default
  > - **Auto-Sweeper pickup volume** -- volume for Auto-Sweeper pickup earcons (0-200%)

26. Old:
  > Most are off by default (footstep earcons are the exception).

   New:
  > Most are off by default (footstep and Auto-Sweeper pickup earcons are the exceptions).

27. Old:
  > Active when cycling scanner entries (PageUp/Down, Alt+PageUp/Down, Home).

   New:
  > Active when cycling scanner entries with any of the Page keys.

28. Old:
  > They are not mod keys, so the game allows remapping them.

   New:
  > They are game keys, remapped in the game's own Input Bindings menu.

## docs/hotkey-reference.md

1. Old:
  > Reference of all ONI key bindings and mod key assignments.

   New:
  > Reference of all ONI key bindings and the mod's default keys. Players can rebind the mod's keys in Settings (F12), under Key bindings.

2. Old:
  > The mod uses two mechanisms together:
  >
  > - **Detection**: `UnityEngine.Input.GetKeyDown()` in handler `Tick()` methods (via `KeyPoller`). The mod only checks keys in the handler currently on top of its `HandlerStack`, so keys are naturally scoped to the active mod screen.
  > - **Suppression**: `ModInputRouter`, registered in the game's `KInputHandler` tree at priority 50 (above `PlayerController` at 20, `CameraController` at 1). It receives every `KButtonEvent` from the game's input pipeline and consumes events the mod claims, preventing game handlers from seeing them.
  >
  > Suppression works through three mechanisms in `ModInputRouter`:
  > 1. **`_globalBlockedActions`**: Always blocks `Plan1-16`, `PanUp/Down/Left/Right`, `Find` and `MoveRelocateTo` regardless of handler state.
  > 2. **`CapturesAllInput`**: When the active handler has this flag (screen handlers like menus, tables, cluster map), ALL non-passthrough keys are consumed.
  > 3. **`ConsumedKeys`**: Per-handler list of specific physical keys to consume when `CapturesAllInput` is false (used by `TileCursorHandler`, `BuildToolHandler`, `ToolHandler`).
  >
  > When the mod uses a key, it must also suppress the game's binding for that key via one of these mechanisms, or the game action will fire alongside the mod action.

   New:
  > - **Detection**: every mod key is one registration (`InputManager.Register`) in an input category. A screen declares its categories; each frame the live keys are those of every active screen's categories, focused screen first, down to an exclusive screen, plus the global keys. The same chord in two live categories goes to the higher one.
  > - **Suppression**: `ModInputRouter`, registered in the game's `KInputHandler` tree at priority 50 (above `PlayerController` at 20, `CameraController` at 1). It receives every `KButtonEvent` from the game's input pipeline and consumes one when its physical key (looked up in the game's live bindings, so a rebound game key is followed) is a live mod key; when a menu that owns the keyboard is up; when Command is held on a Mac; or when the action is one the mod blocks everywhere: `Plan1-16`, `PanUp/Down/Left/Right`, `Find` and `MoveRelocateTo`. The game keeps every other key.
  >
  > Registering a key is enough to take it from the game while it is live. A mod key that takes a chord the game binds says so in a comment at its registration and in this document.

3. Old:
  > ### Global (KeyPoller -- always active when mod is enabled)

   New:
  > ### Global (always active when mod is enabled, except while typing text; Ctrl+Shift+F12 also while it is off)

4. Old:
  > ### Tile Cursor (TileCursorHandler -- main gameplay)

   New:
  > ### Tile Cursor (main gameplay)

5. Old:
  > Camera pan (WASD), build category keys (Plan1-16) and Move To (Q) are globally blocked by `ModInputRouter._globalBlockedActions`. Other game bindings are suppressed per-key via `ConsumedKeys` on the tile cursor handler. Tool activation keys (G, C, X, M, etc.) are NOT consumed and pass through to the game, which is intentional -- the mod detects tool activations via `OnActiveToolChanged` and pushes appropriate tool handlers.

   New:
  > Camera pan (WASD), build category keys (Plan1-16), Find and Move To (Q) are blocked everywhere by `ModInputRouter`. Every other game key is taken only while a mod key with that chord is live. Tool activation keys (G, C, X, M, etc.) pass through to the game, which is intentional -- the mod follows the game's active tool and enters the matching tool mode.

6. Old:
  > | Ctrl+Arrows | Skip cursor | None | N/A -- unbound |

   New:
  > | Ctrl+Arrows | Skip cursor | None | N/A -- unbound |
  > | Alt+Arrows | Skip ignoring the overlay | None | N/A -- unbound |

7. Old:
  > | I | Read tooltip | Disinfect tool activation | ConsumedKey |

   New:
  > | I | Read tooltip | Disinfect tool activation | ConsumedKey |
  > | A | Read tile environment details | PanLeft (camera) | Globally blocked |

8. Old:
  > | Ctrl+Shift+\\ | Follow dupe or bot (second key; 1Password on Windows takes Ctrl+\\ for autofill) | None | ConsumedKey |

   New:
  > | Ctrl+Shift+\\ | Follow dupe or bot (second key; 1Password on Windows takes Ctrl+\\ for autofill) | None | ConsumedKey |
  > | Shift+[ | Cycle bot backward | None | ConsumedKey |
  > | Shift+] | Cycle bot forward | None | ConsumedKey |

9. Old:
  > | Shift+P | Read pinned resources | None | ConsumedKey |

   New:
  > | Shift+P | Read pinned resources | None | ConsumedKey |
  > | Shift+G | Open disinfect settings | None | ConsumedKey |
  > | Shift+V | Open fast travel menu | None | ConsumedKey |

10. Old:
  > | End | Refresh scanner | None | N/A -- unbound |

   New:
  > | End | Distance and direction to result | None | N/A -- unbound |

11. Old:
  > | Home | Teleport to result | None | N/A -- unbound |
  > | Shift+Home | Orient toward result | None | ConsumedKey |

   New:
  > | Home | Teleport to result | None | N/A -- unbound |

12. Old:
  > | Ctrl+PageUp/Down | Cycle categories | None | ConsumedKey |

   New:
  > | Ctrl+PageUp/Down | Cycle categories, or leave a search | None | ConsumedKey |

13. Old:
  > | Alt+H | Orient toward home | None | ConsumedKey |

   New:
  > | Alt+H | Orient toward home (no default key on Mac: Command+H hides the game) | None | ConsumedKey |

14. Old:
  > | Ctrl+0-9 | Set bookmark | SetUserNav1-10 | Game binding passes through (both fire) |

   New:
  > | Ctrl+0-9 | Set bookmark (the game's own camera bookmark slot) | SetUserNav1-10 | ConsumedKey; the mod sets the game's slot |

15. Old:
  > ### Details Screen (DetailsScreenHandler)

   New:
  > ### Details Screen

16. Old:
  > | Ctrl+Shift+Tab | Retreat section | None | Unbound |

   New:
  > | Ctrl+Shift+Tab | Retreat section | None | Unbound |
  > | Ctrl+B | Copy building | None (bare B is CopyBuilding) | Same function as B, which types a search on this screen |

17. Old:
  > ### Build Tool (BuildToolHandler -- placing a building)

   New:
  > ### Build Tool (placing a building)

18. Old:
  > ### Tool Handler (ToolHandler -- dig, mop, etc.)

   New:
  > ### Tools (dig, mop, etc.)

19. Old:
  > | Shift+Space | Clear rectangle | None | Unbound |
  > | Return | Confirm/cancel tool |

   New:
  > | Shift+Space | Clear cell at cursor | None | Unbound |
  > | Ctrl+G | Toggle single-cell selection mode | Dig tool activation | Tool activation irrelevant during tool use |
  > | Return | Confirm/cancel tool |

20. Old:
  > ### Cluster Map (ClusterMapHandler -- Spaced Out starmap)

   New:
  > ### Cluster Map (Spaced Out starmap)

21. Old:
  > | Scanner keys | Same as tile cursor | Same | Same reasons |

   New:
  > | Scanner keys | Same as tile cursor, except Shift+PageUp/Down cycles items (no subcategories) | Same | Same reasons |

22. Old:
  > ### Menus (BaseMenuHandler -- shared by all list screens)

   New:
  > ### Menus (shared by all list screens)

23. Old:
  > | Left/Right | Adjust/collapse/expand | Unbound |

   New:
  > | Left/Right | Adjust/collapse/expand | Unbound |
  > | Escape | Close the screen, from any depth | |
  > | Alt+Up/Down | Review the current item line by line | Command on a Mac |

24. Old:
  > ### Tables (BaseTableHandler -- vitals, consumables, priorities)

   New:
  > ### Tables (vitals, consumables, priorities)

25. Old:
  > | A-Z | Column search | |

   New:
  > | A-Z | Column search | |
  > | Tab/Shift+Tab | Switch worlds | |

26. Old:
  > ### Schedule Screen (SchedulesTab)

   New:
  > ### Schedule Screen

27. Old:
  > | 0-9 | Select brush | |

   New:
  > | 1-4 | Select brush | |

28. Old:
  > | Shift+Home/End | Paint range | |

   New:
  > | Shift+Home/End | Paint range | |
  > | Shift+Up/Down | Move timetable row | |
  > | Ctrl+Left/Right | Rotate blocks | |

29. Old:
  > **Research TreeTab**: Up/Down/Left/Right for tree navigation, Return to queue research.

   New:
  > **Research tree**: a grid of tiers and categories. Left/Right along the tier, Up/Down within the category, Ctrl+Up/Down change tier, Shift+Up prerequisite, Shift+Down what it leads to, Return to queue research.

30. Old:
  > **Skills TreeTab**: Up/Down/Left/Right for tree navigation, Return to learn skill, +/- for boosters.

   New:
  > **Skills tree**: the same grid keys as research, Return to learn skill. Boosters have Assign and Unassign buttons on their row.

31. Old:
  > **Priority Table**: Shift+Up/Down to adjust priority value.

   New:
  > **Priority Table**: 0-5 set the cell, Shift+0-5 the whole column, Shift+Up/Down adjust the cell, Ctrl+Up/Down the column, Ctrl+Left/Right the row, Ctrl+R reset all.

32. Old:
  > **Codex ContentTab**: Alt+Left or Backspace for history back, Alt+Right for history forward.

   New:
  > **Codex**: Alt+Left or Backspace for history back, Alt+Right for history forward.

33. Old:
  > | W, A, S, D | Camera pan | S = colony status, W = world selector, D = diagnostics. A is globally blocked but unused by mod. |

   New:
  > | W, A, S, D | Camera pan | S = colony status, W = world selector, D = diagnostics, A = tile environment details. |

34. Old:
  > | Ctrl+F | Find (game search) | Scanner search | Mod scanner replaces game search |

   New:
  > | Ctrl+F | Find (game search) | Scanner search | Mod scanner replaces game search |
  > | Ctrl+0-9 | SetUserNav (set camera bookmark) | Set bookmark, in the same game slot | The mod writes the game's slot, so the game's bookmark is still set |

35. Old:
  > - **Ctrl+0-9** (SetUserNav) -- both mod bookmark and game camera bookmark fire

   New:
  > (removed)

36. Old:
  > tool activation keys pass through intentionally; mod detects tool changes via `OnActiveToolChanged`

   New:
  > tool activation keys pass through intentionally; the mod follows the game's active tool

37. In every table's Suppression column, "ConsumedKey" (33 cells, including "Globally blocked (MoveRelocateTo) + ConsumedKey") became "Taken while live": the per-handler list of consumed keys is gone, and a mod key now takes its chord from the game only while it is live.

## Left as they were, though they are tables

`docs/hotkey-reference.md` is written in tables. D1 changed cells and added rows inside them rather than reshaping the document; turning it into lists is a separate decision.

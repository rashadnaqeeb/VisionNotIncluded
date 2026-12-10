# Review R5: the scanner rework (P1)

Reviewed: `rewrite-p1` at fb0cd554 (the nine commits from fef4a161, and fb0cd554 on top), against `rewrite`. Files: `OniAccess/Map/Scanner` (core, sources, `TileScanner`), the cluster map scanner's key change, and the scanner tests. `./test.sh` passes (1363 tests) and `./build.sh --release` compiles with no warnings.

Verdict: no finding where the player is told something false, and no broken rule. One health finding, one note on the off-grid gap P1 named, and two gaps in the tests. The tester's run of world changes between keys (below) passed every step. Safe to merge.

## Findings

### 1. Health: the scanner keeps the last colony's objects and its high-water buffers after the colony is left

- Where: `OniAccess/Map/Scanner/TileScanner.cs:33` (the navigator is made once and dropped only by `Reset` at line 43, which only the module's `Dispose` calls); `OniAccess/Map/Scanner/Core/ScanTypes.cs:135` (`ScanEntryPool.Reset` only rewinds the index); the reused objects that hold game references: `ScanEntry.Data` and `Source`, `NetworkSource.Run.First` (`Sources/NetworkSource.cs:77`), `WarningSource.Warning.Thing` (`Sources/WarningSource.cs:40`), `SnapItem.Nearest`, and the navigator's own `_entries` list.
- What the code does: every pool, the list builder and the grid-sized flood arrays (`GridFlood`, `ElementSource._foundation`) live as long as `TileScanner._nav`. An entry slot is cleared only when the next scan takes it again. Loading another save changes `MapId`, which resets the navigator's position but not its sources, so nothing is let go.
- Sequence: play fixture-scanner-extreme, press Debris and Solids (tens of thousands of entries, about 35 MB of entries per P1), quit to the main menu and load a small colony. The pools stay at their high-water size for the rest of the session, and every slot past what the new colony fills still points at a destroyed `Pickupable`, `GameObject` or `Building` of the old colony. A destroyed component's managed object stays alive while referenced, with everything its fields reach, so the old colony's graph can outlive the colony by much more than the 35 MB of entries. Within one colony the same happens on a smaller scale: when the map empties (debris swept up), the slots above the new count keep the swept items.
- What the player hears: nothing wrong. Slots past the scan's count are never in a list, and every slot handed out is blanked by `Take` (checked field by field, and tested). This costs memory only.
- Severity: health.
- Fix: make a new navigator when the game instance changes (keep the `Game.Instance` it was built for in `TileScanner.Nav` and rebuild when it differs, releasing `CellSetFlood` too), so a new colony starts with empty pools and no references into the old one.
- Measured by the tester (step 13 below): about 8 MB kept after leaving fixture-scanner-extreme-run for fixture-fresh.

### 2. Note: the off-grid gap P1 named is reachable for one sim tick at a railgun launch

- Where: `OniAccess/Map/Scanner/Sources/TileScan.cs:36` and `:43` (`CellOf(Pickupable)`, `AtGridEdge`).
- What the code does: it trusts the game's kept cell for an item the game tracks with `deleteOffGrid` true, unless that cell is within two cells of the grid's edge. The game does not update the kept cell when an item moves to a cell that is not on the grid (`Pickupable.OnCellChange` returns early).
- The game's own code moves `deleteOffGrid` items off the grid only by `RailGunPayload.MoveToSpace` and `TravellingCargoLander.MoveToSpace`, and both clear `deleteOffGrid` first. Their `MoveToWorld` sets it back only after `StartLand` has already put the item on the grid, in the same transition, so there is no window there.
- One window exists: `RailGunPayload.UpdateLaunch` moves a payload up 35 cells per second, 7 cells per sim tick (dt 0.2), with `deleteOffGrid` still true, and calls `MoveToSpace` only on the tick after the payload has left its world. On a world whose top is the top of the grid, the payload can leave the grid from a kept cell up to about 7 cells below the edge, more than the two-cell margin. For the rest of that tick (a fraction of a second of game time) a scanner key lists the payload in Debris at the cell it just left. Worlds that do not touch the grid's top are safe, because the cells above them are valid and belong to no world, so the seen test drops the payload.
- Severity: not a finding to act on: the window is one sim tick, and the payload really was there an instant before. Recorded so the margin's reason is known; widening it to 8 cells would close it at no real cost.

### 3. Tests: what the offline tests cover and what they do not

Covered, and each would fail on the matching staleness:

- A pooled entry handed out again is blank in every field (`ScanOrderTests.AnEntryTakenAgainForTheNextScanIsBlank`).
- One builder reused over 300 random maps gives the same lists as a plain build for categories, searches and player categories (`EveryKindOfListIsInTheOrderOfThePlainWayOverRandomMaps`).
- Through the navigator with a pooled source: a thing destroyed, moved, renamed, grown or made between keys (`ScanStalenessTests`, first four tests); a search and a keyword category seeing the world as it is.
- Both floods: a dug cell or cancelled order between floods changes the runs, the cluster map, and the cells of a run; the shared arrays are left empty (`ACellChangedBetweenFloodsChangesTheRuns`, `AnOrderCancelledOrPlacedBetweenFloodsChangesTheRuns`, `GridFloodCellsTests.OneFloodLeavesNothingBehindForTheNext`).

Not covered (all need game objects, so they are the tester's):

- `DebrisRouter.Memo` with a tag added between scans (an item marked for sweep), and `TileScan.CellOf(Pickupable)`.
- The per-scan state of `OrderSource` (flags, the Disinfectable memo), `NetworkSource` runs and `Covers`, and `WarningSource`'s pooled warnings and network cells.
- Finding a run again through `Covers` after its key changed (its lowest cell dug), through the navigator: the test source's `Covers` always says no.
- A source that throws in the middle of a scan, followed by a good key; a world switch or a save loaded between keys.
- Nit: the blank-entry test lists `ScanEntry`'s fields by hand, so a field added later and not cleared in `Take` would pass it. Checking every field by reflection would catch that.

## What I checked and found clean

Staleness, structure by structure:

- `ScanEntryPool`: reset at the start of each source's scan, and `Take` writes every field of `ScanEntry`. A source is scanned at most once per gather; a key that builds several categories (Ctrl+PageDown past empty ones) uses only the last build, and every earlier view is discarded before use.
- `SnapBuilder`: `Begin` clears the category, parts, part references, last part, name table and its front cache; `NewItem`, `NewSub` and the part allocation write every field. The per-entry distance and next arrays are read only along chains written this build. The sorted-instances cache is cleared by `Begin` and `SortItems`. The navigator keeps only values across keys (`SnapItemId`, `ScanKey`, positions, indexes), never a pooled object; `ScanAnswer.Entry` is used by Home before the next key.
- Source buffers: `ElementSource` recomputes the route and wanted flag of every element and the foundation map on each scan; `TileSource`, `OrderSource`, `NetworkSource`, `WarningSource`, `DebrisSource`, `BuildingSource` clear their tables, lists and memos at the start of each scan, and every pooled `Run`, `Warning` and `Net` is fully written on reuse. Mass, `Covers` and the warning words read the flood or the game within the same key as the scan.
- `GridFlood` clears its cluster map on each `Begin` and reads only inside the active world's rectangle; arrays are reallocated when the grid size changes (another save). `CellSetFlood`'s shared arrays are left empty in a `finally`, floods never nest, and `Release` is called on unload.
- Remembered facts: the tag memo is emptied every scan and keyed by prefab and the game's tag hash, which every `AddTag` and `RemoveTag` marks dirty (only the Preserved tag, in no row, is left out); a wrong answer would need two items of one prefab whose differing tags combine to the same 32 bits on one scan. `Disinfectable` is added only to building prefabs at load (`BuildingLoader`), so the per-prefab answer holds. `WarningSource`'s tables hold status definitions of the one `Db`. `Diggable.GetCell` is the cell the order was placed on. A pickupable's kept cell is updated every frame, paused or not (`CellChangeMonitor` in `Game.Update`).
- The cases walked through the code: a tile dug, an item carried off, stored, destroyed or fallen out of the world, a building built, deconstructed or replaced, an order placed or cancelled, an element melting, a critter dying, a world switch and a save loaded. Each is read fresh from the game's lists and grid on the next key.

Order and identity: instances sort by distance, row, column, then as found; items by rank, nearest distance, then as found; the nearest kept during the walk agrees with the first of the sorted instances (also tested). Nothing depends on pool order: entries are listed in the order the game's lists give them. Finding the entry again (Home, End, Backspace, Alt+PageUp and PageDown) is by value keys, with `Covers` read in the same key; network `Covers` now asks the game directly and agrees with the old per-scan table. The debris key changed from the game object's instance id to the pickupable's, which is stable for the object's life.

Reload: `TileScanner.Reset` drops the navigator and all its pools and buffers on `Dispose`; `BuildingSource` and `CellSetFlood` statics are reset there. `ScanProbe` keeps only stage names.

Rules: no new catch; the only catches (a source throwing, a Landed subscriber throwing) log through `Log.Error`. `ScanProbe.Begin` and `Mark` are `[Conditional("DEBUG")]`, so their calls and arguments are gone from a Release build; `Profile`, `DebrisCost`, `Transcript` and `LastTiming` are inside `#if DEBUG`; the Release build compiles. No mod string added or changed.

## Request to the tester

Sent to T1 on fb0cd554 with fixture-scanner-stress: twelve steps that change the world between two scanner keys (a dug cell, an item destroyed, moved and stored, an item marked and unmarked for sweep, dig and deconstruct orders placed and cancelled, a building built and destroyed, a wire cut, a liquid cell changed, a power warning made, a save loaded in between), each with the line expected before and after, and a memory measurement for finding 1.

Result: all twelve steps pass. In each, the key after the change spoke the world as it now was:

- A dug Sandstone cell split its run (207 to 208 instances).
- A destroyed Ice was "gone" on Home and never spoken again, with the count one lower.
- A moved Ice was spoken at its new place.
- A stored Ice left Debris.
- A sweep mark cancelled and placed again changed its cell's count from 3 to 2 and back, and the item stayed in Debris > Materials in both states.
- A dig order and a deconstruct order appeared when placed and went when cancelled.
- A built Storage Bin raised the search's count to 2 and fell back to 1 when destroyed.
- A cut wire split its run, and Home still found the run.
- Water turned to Ice lowered the run from 78 to 77 cells.
- A building with its wire deleted showed "No Power Wire Connected".
- After a save was loaded, the next key started fresh in the new colony.

No error was logged by these steps. Memory (step 13): after fixture-scanner-extreme-run was left for fixture-fresh, dropping the navigator freed about 8 MB (12,199 MB to 12,191 MB, approximate). Finding 1 is therefore real but small at that save's size, and stays a health item.

# Rewrite: what must not be lost

Game quirks and behaviours the old code learned, collected by the December 2026 review. Each came from a real bug or a real discovery. A thread rebuilding an area reads its part here first, and the parity review in wave 5 checks every line.

This came from reading the old code, not from running it. F2 checks it against the code and extends it. File names are the old ones, on `main`.

## Tile cursor and readouts

- The mouse is locked to the cursor cell every frame, so the game's tools act there (`TileCursor.cs`).
- Camera sync for pans the game starts, the timelapse guards, and the overlay subscription deferred during load.
- World bounds by world index plus the world's minimum and maximum, and world-switch handling.
- Object layers: ports outside a building's footprint, the radius-5 scan for automation and radbolt ports (`Sections/BuildingSection.cs`), bridges registered only at their ends, joint plates, tube entrances, hollow tiles, buried geysers, and the build preview parked in the tile layer (`Skip/SkipGrid.cs`).
- Port numbering, and the filtered, overflow and priority labels.
- `StatusFilter`'s lists of status items per overlay. Its ids are plain strings today; check them against the game at load.
- An object claimed by one section is not read again by another. Section order per overlay. Build extent is spoken last.
- Tooltip block priority rules (`TooltipCapture.cs`).
- Fog: nothing under unrevealed cells is read. Two past fixes were fog leaks.
- The Mac modifier mapping and the documented key overwrites.
- The Backspace return point is armed only when the cursor actually moved.
- Skips compare a per-overlay signature, not the readout text, because mass and temperature differ on every cell.
- A working duplicant must not be announced as idle when the task read fails.

## Scanner

- Unrevealed cells and buried geysers are skipped.
- Elements: cells under built tiles are excluded. Backwall counts only behind cells that are not solid.
- Network runs cluster by the game's network id plus the prefab. Bridges are single entries, not duplicated.
- Orders: the 15 building layers and 9 replacement layers, the dig target (tile or backwall), sweep through the pickupable chain, one entry for a building that covers several cells.
- Things outside the usual registries: Gravitas props, Minnow sites, oil wells, and fissures and tidal springs through their attach points.
- Debris exclusions, facade names, the Loose and Bottled prefixes, the branch-to-trunk rule for farm trees, transformers carrying a Battery component.
- Neutral rooms are skipped. A room's cavity can be null.
- Duplicants are hidden from browsing but found by search and by custom categories.
- `BuildingRouter`'s tables and its lowercase category keys.
- The warning tables, and that each warning re-tests and re-words itself at speech time.
- Taxonomy keys are saved in players' configs. Keep them, or migrate them.
- "Scan failed" is a different line from "empty".
- Auto-move measures from where the scan started.
- Clustering, mass detail and the direction earcon are things ATS's scanner does not have.

## Building, tools and sandbox

- Flow buildings anchor on their input end. All others anchor bottom-left (`BuildMenuData.cs`).
- Orientation names per rotation type, with the exceptions for bridges, gates, radbolt buildings and transit tubes.
- Move the visualizer before validating. Reset `lastDragCell` before each click.
- Try `replace_tile` when plain validation fails.
- `GetSelectedElementAsList` can assert, which ends the session. The old code still calls it at `BuildToolHandler.cs:477`, so F2 checks when it is safe.
- Utility cells accept existing conduits.
- `currentTogglesData` is stale before a tool activates. Harvest picks its mode first.
- Dig ignores the overlay filter switches.
- Sandbox sliders must go through `SliderValue.SetValue`.
- Sync the flood tool's mouse cell before counting.
- Suppress confirm sounds for all but the last rectangle.
- Build priority lives on the plan screen, not the tool menu.
- The bridge flow capture. Clear it when a bridge is removed or another save loads.
- Live readouts per tile while aiming, several rectangles with exclusion and hollow mode, a count before confirming, and the game's drag sounds.

## Details screen and side screens

- `DetailsScreen` is one instance that shows and hides. Side screens are created lazily. Panels are not filled on the frame they open.
- Collapsed categories leave their rows inactive and unclickable: tree filter rows, access control sections, filter and receptacle categories.
- Storage rows exist only after `ManualTriggerOnExpanded`.
- `TreeFilterableSideScreen.OnSpawn` focuses its search field, which swallows type-ahead and keeps rows hidden.
- `PlayerControlledToggleSideScreen` polls Return itself, which caused a double toggle. Its true state is `ToggleRequested` XOR `ToggledOn`.
- `KToggle.isOn` is inverted on the threshold switch. Use `ImageToggleState`.
- `MultiToggle` has four states. In access control, state 0 means allowed, and the directions rotate with the building.
- The alarm's default type matches none of its toggles.
- A slider's label is one frame behind. `ForceMeshUpdate` fixes it.
- User menu buttons are stale until the menu's selected target matches.
- `TargetPanel.SetTarget` does nothing for the same target. The chores panel needs `Refresh`.
- Biome text is cut short by the text component. Read it from `WorldContainer`.
- Tooltips of disabled controls can hold missing-string keys. Sprite private-use characters must be stripped.
- Secondary screens: replace, do not stack, when cycling recipes. Suppress the pop. Restore focus on return.
- Rocket module labels are blank, so read the building. The N-toggle tells queued from selected. Fetch errand headers take the material from `tagsFirst`.
- Recipe queue state is read from the row's `InfiniteIcon`, `CountLabel` and `TechRequired` references.
- The sweeper reach rules (`SweeperRangeSection.cs`), and the planter extent line.
- Landing pads that are excluded from the list.
- Recipe unavailability is read from label colour today. Find the game's own state for it.

## Front end screens

- `LocText.text` can still hold the prefab's placeholder after `SetText`. Use `GetParsedText` or the string itself.
- Cluster readout: name, difficulty, trait count (coloured descriptors only), planetoid count. Nearby or distant comes from `WorldPlacement.locationType`. Shuffle speaks the new traits.
- Setting rows refresh a frame late: call `Refresh`, then read `ValueToolTip`.
- Story state comes from `CustomGameSettings`. The short descriptions are used on pure vanilla.
- Character containers fill by coroutine. Order: name, interests, traits, expectations, attributes, bio.
- Care packages: read through the `GetSpawnable` methods, not the label.
- Rebinding: delay the click one frame, or Enter gets bound.
- The graphics Apply button exists only while it can be pressed.
- Saves: the migration panel comes first. Newest and auto-save flags.
- Timed video descriptions. World generation progress spoken every 25 percent.
- The world seed is spoken on the pause menu, with a button to copy it.

## Management screens

- Consumables cell: permission, quality, morale, description, diet restriction.
- Priorities: the name of the trait that disables a job.
- Colony summary: latest and peak for each statistic, and live achievement progress.
- Research: cancelling clears the whole queue. Label order is state, then progress or cost, then unlocks, then description. Search matches the names of unlocks.
- Skills: the lock reasons (blocking trait, missing prerequisites, points), granted against mastered, stored duplicants, boosters for bionic duplicants only, unassign prefers installed ones, hat "none" applies at once. Speaking a row must not select the duplicant as a side effect.
- Schedule: 24 blocks per timetable row, several rows per schedule, the no-time warnings, the paint sound's drag count.
- Starmap: "launched" is spoken only after the game confirms. `Launch` can refuse silently.
- Cluster map: the peeked, hidden and visible announcements, close on select, Escape cancels destination mode, the pending cursor jump across worlds. Speak the game's reason when there is no path.
- Codex: speech per widget type, locked content collapsed, landing on the sub-entry.
- Resources: clear `newDiscoveries` when the game would. The notify toggle is not exposed today.

## Notifications and events

- Notifications batch for 0.2 seconds and collapse by title.
- Nothing is spoken during load.
- Achievement and message dialogs opened from a notification.
- The trapped-duplicant alert works on any world, on the change to trapped and the change to freed.
- Each of these is an announcement today and becomes an event: world switch, off-world diagnostics, discovery of a world, a worsening diagnostic, a newly discovered resource, the asteroid sequence, Minnow quest rewards and the next site, Auto-Sweeper pickups and deliveries, the sandbox toggle, "saved".

## Menus and input

- Search finds leaves from any level, including ones not opened yet.
- Typed text goes through the input method editor. Search is suppressed on the frame a screen opens.
- Four adjust step sizes.
- Line review of the last spoken line.
- Tooltip text is not repeated when it matches the label.
- The Mac modifier rules: Command is swallowed, and the mod's logical Alt is Command.
- The router sits at priority 50 in the game's input tree, looks actions up in a way that survives rebinding, consumes key-up as well as key-down, and lets Escape and the mouse through.
- The game's own hotkeys can be rebound by the player. Never name them as fixed letters.

## Speech, audio and the rest

- `TextFilter` and its 25 tests.
- The gapless Mac voice, Macaw support, voice lookup by identifier, the Tolk override.
- Six translations and the sync workflow.
- All sonification and earcons, with fades so tones do not click, through the game's own audio engine.
- The pause no longer muffles audio. Hover sounds are silent while the mouse is locked.
- The dev server mutes speech while it drives the game, and the player's next physical key lifts the mute.
- The update check for installer copies.
- The mod on and off toggle.
- Named bookmarks live in `oniaccess-bookmarks.yml` beside each save (`FastTravel/FastTravelStorage.cs`). Numbered ones are in the save.
- Settings live in `oni-access-config.yml` in the mod's data folder: speech output, voice, rate, volume, earcon volumes, custom scanner categories.
- A crash while mods load must not leave the game in mod safe mode (`build.sh` clears the flag).

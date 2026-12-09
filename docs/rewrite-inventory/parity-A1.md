# Parity: A1 Audio

A1 owns the mod's non-speech audio: the earcons and footsteps that play when the cursor lands on a cell, the flow sonification tone, the direction tones (pipe shape, scanner direction, follow movement), the Auto-Sweeper pickup earcon, their settings, and the tone builder. Sources are under `legacy/OniAccess/` unless a path starts with `legacy/` or names a doc. The ruler's proximity sounds and the game sounds played by bookmarks and other map keys are M4's and listed in parity-M4.md.

## Engine

- ONI turns off Unity's own audio engine; all mod audio goes through FMOD's low-level core system (`FMODUnity.RuntimeManager.CoreSystem`), the same one the game runs. Earcon clips and generated tones are FMOD `Sound`s played with `playSound` on the default channel group; footsteps are the game's own FMOD Studio events through `KFMOD`. (Audio/AudioLibrary.cs; Audio/EarconScheduler.cs:125-142; Audio/FootstepPlayer.cs:61-78; commit 764b01b)
- Every `.ogg` in the mod's `audio/` folder is loaded at module start, keyed by file name without extension. A missing folder or a failed load logs a warning. (Audio/AudioLibrary.cs:13-36)
- Clip files, all in use: `auto-sweeper.ogg`, `impassable.ogg`, `pipe both.ogg`, `pipe gas.ogg`, `pipe liquid.ogg`, `rail.ogg`, `temp_falling.ogg`, `temp_rising.ogg`, `wire automation.ogg`, `wire both.ogg`, `wire power.ogg`. The pipe and wire presence sounds are credited to Keltosh_. (audio/; README "Credits")
- The players live on one `OniAccess_Audio` game object that survives scene loads and is destroyed when the module is disposed; sounds are released only after their channels are stopped. (ModuleMain.cs:53-62, 128-130; Audio/EarconScheduler.cs:59-66; commit 4a73c37)
- A volume setting is applied as the FMOD channel volume: 1.0 is the sound as recorded, the slider allows 0 to 2. (Audio/EarconScheduler.cs:137; Handlers/ConfigHandler.cs:299-457)
- Volume sliders are `FloatConfigItem`s from 0.00 to 2.00, step 0.01, read back with two decimals; the README calls this 0 to 200%. (Config/ConfigItem.cs:64-96; README "Settings (F12)")
- Changes: settings other than speech output and custom scanner categories are not imported (rewrite-end-state.md "Decisions from the owner"), so every earcon toggle and volume returns to the defaults below on upgrade.

## When the cursor lands on a cell

- Today one private method, `UpdateAudioForCell`, plays the landing audio for the cursor cell in this order: the earcon sequence, pipe shape tones, footstep, flow sonification. (Handlers/Tiles/TileCursorHandler.cs:776-793)
- It runs after: an arrow move, Ctrl+Arrow and Alt+Arrow skips, a world switch, the end of a camera pan the game started, Backslash jump, H, Shift+digit bookmark, scanner Home teleport, Backspace return, and a fast travel jump. (Handlers/Tiles/TileCursorHandler.cs:327-345, 402-455, 575-583, 637-659, 680-710, 737-764)
- An arrow move into the world edge plays nothing and stops all three cell players (earcon sequence, shape tones, sonifier). (Handlers/Tiles/TileCursorHandler.cs:737-747)
- On an unrevealed cell nothing plays: the earcon sequence is cancelled, the temperature band history is reset, shape tones and the sonifier stop. (Handlers/Tiles/TileCursorHandler.cs:777-784; changes.md 420)
- Every jump (as opposed to a step or skip), the world switch and the camera pan arrival reset the temperature band history first, so no band tone plays on a jump. (Handlers/Tiles/TileCursorHandler.cs:329, 343, 581, 641, 653, 693, 706, 760)
- Scanner auto-move plays the earcon sequence and the sonifier for the target cell but no shape tones and no footstep, and skips the fog test. (Handlers/Tiles/Scanner/ScannerNavigator.cs:359-372)
- A jump from the resource browser plays the earcon sequence, shape tones and the sonifier but no footstep, and skips the fog test. (Handlers/Resources/ResourceInstanceHandler.cs:75-85)
- Moves the camera makes while following (any follow target) or panning do not play landing audio; only the pan's arrival does. (Handlers/Tiles/TileCursor.cs:250-286; Handlers/Tiles/TileCursorHandler.cs:339-345)
- Changes: in the end state the cursor raises one "moved" event and all of this hangs off it, "so no path can skip them" (rewrite-end-state.md "The map"). The event must say what moved the cursor (step, skip, jump, world switch, camera sync), because today a jump resets the band history, a step does not, and camera-sync moves feed only the follow movement earcon.
- With a big cursor, landing audio is for the centre cell only. (Handlers/Tiles/TileCursorHandler.cs:776-793; Handlers/Tiles/TileCursor.cs:166-200)

## Earcon sequence

- Each earcon set returns zero or more batches for the cell; the scheduler plays the sets in priority order, each batch's clips together, with 50 ms between batches. A new cell cancels the pending sequence and stops its playing channels. (Audio/EarconScheduler.cs:13, 46-57, 95-142; commit c3fabba)
- Order: temperature band (priority 0), passability (1), utility presence (2). (Audio/TemperatureBandEarconSet.cs:8; Audio/PassabilityEarconSet.cs:5; Audio/UtilityPresenceEarconSet.cs:5)
- The batch volume is the set's volume setting at the moment of play. (Audio/EarconScheduler.cs:48-55)

## Earcon list

### Temperature band earcon

- Trigger: the cursor lands on a cell whose temperature band differs from the last cell's. All overlays. (Audio/TemperatureBandEarconSet.cs; README "Temperature band earcons")
- Sound: `temp_rising.ogg` into a warmer band, `temp_falling.ogg` into a cooler one. (Audio/TemperatureBandEarconSet.cs:27)
- Bands, from the temperature skip: below 0 C, 0 to 10, 10 to 20, 20 to 30, 30 to 37, 37 to 100, 100 to 1800, 1800 C and above (thresholds 273.15, 283.15, 293.15, 303.15, 310.15, 373.15, 2073.15 K). A cell at 0 K counts as vacuum. (Handlers/Tiles/Skip/TemperatureBand.cs)
- Vacuum on either side is silent and the next non-vacuum cell is compared with nothing, so crossing vacuum never sounds. Jumps, fog and world switches reset the history. (Audio/TemperatureBandEarconSet.cs:13-25)
- Setting "Temperature band earcons", Tile Cursor Settings, off by default. Volume "Temperature band volume", default 0.25. (ModConfig.cs:36, 46; Handlers/ConfigHandler.cs:316-326)

### Passability earcon

- Trigger: the cursor lands on a cell duplicants cannot walk through: solid and not duplicant-passable, or duplicant-impassable. All overlays. (Audio/PassabilityEarconSet.cs:11-15; README "Passability earcons")
- Sound: `impassable.ogg`.
- Setting "Passability earcons", Tile Cursor Settings, off by default. Volume "Passability volume", default 0.25. (ModConfig.cs:30, 45; Handlers/ConfigHandler.cs:294-304)

### Utility presence earcons

- Trigger: the cursor lands on a cell with wires, pipes or rail, in the default overlay only. (Audio/UtilityPresenceEarconSet.cs:9-11; README "Utility presence earcons")
- First batch, from the Wire and LogicWire layers: `wire both.ogg` when both, else `wire power.ogg` or `wire automation.ogg`. (Audio/UtilityPresenceEarconSet.cs:27-38)
- Second batch, 50 ms later, from the LiquidConduit, GasConduit and SolidConduit layers: `pipe both.ogg` for liquid and gas, else `pipe liquid.ogg` or `pipe gas.ogg`, and `rail.ogg` at the same moment when there is rail. (Audio/UtilityPresenceEarconSet.cs:40-59)
- Only the line layers are read, so a bridge or a joint plate alone does not sound.
- Setting "Utility presence earcons", Utility Readouts, off by default. Volume "Utility presence volume", default 1.0. (ModConfig.cs:28, 43; Handlers/ConfigHandler.cs:387-397)

### Footstep earcon

- Trigger: every landing above, in all overlays. Not played for scanner auto-move or a resource browser jump. (Audio/FootstepPlayer.cs:28-59; Handlers/Tiles/TileCursorHandler.cs:791)
- Sound, the game's own FMOD events: (Audio/FootstepPlayer.cs:28-115; commits 17d70e6, 6e40d74)
- A foundation cell plays "<surface>_footstep": TilePlastic, TileGlass, TileBunker, TileMetal, Carpet, TileSnow, TileWood for the Plastic, Window, Bunker, Metal, Carpeted, Snow and Wood tiles by prefab id, and "Tile" for any other.
- A solid element plays "Ore_bump_<category>", the category from the element's private `Substance.GetOreBumpSound`, falling back to RefinedMetal, RawMetal or rock by tag.
- A liquid plays "Liquid_footstep", with the `liquidDepth` parameter from `SoundUtil.GetLiquidDepth` when deeper than 0.
- Gas or vacuum plays only on a ladder: "Ladder_footstep_Plastic" for the Plastic Ladder (`LadderFast`), "Ladder_footstep" for the others. Anything else is silent.
- An event name the game does not have falls back to "Ore_bump_rock". Played at the sound listener's position. (Audio/FootstepPlayer.cs:61-78)
- Setting "Footstep earcons", Tile Cursor Settings, on by default. Volume "Footstep volume", default 1.5. (ModConfig.cs:38, 49; Handlers/ConfigHandler.cs:305-315; changes.md 389)
- Changes: `GetOreBumpSound` is called by reflection; typed access in the end state. (Audio/FootstepPlayer.cs:12-18, 107-115)

### Pipe shape earcons

- Trigger: the cursor lands on a cell in the Power, Plumbing, Ventilation, Conveyor or Automation overlay that has a line on the overlay's line layer (Wire, LiquidConduit, GasConduit, SolidConduit, LogicWire) and at least one connection. A cell without one stops any shape sequence still playing. (Audio/ShapeEarconPlayer.cs:58-96, 223-250; README "Pipe shape earcons")
- Connections: the overlay's utility network manager's `GetConnections(cell, true)`, plus the direction of a bridge whose end is on this cell (on the line or connector layer) and joint plate connections, both from the conduit readout section (K3). (Audio/ShapeEarconPlayer.cs:78-79, 210-221; commit 0eace82)
- Sound, generated tones: up 709 Hz, down 297 Hz, horizontal 457 Hz, each 55 ms with 5 ms fade in and out, with 10 ms gaps. Horizontal tones pan left or right by 0.79; up and down are centred. Wires (Power, Automation) use a pure sine; pipes and rail (Plumbing, Ventilation, Conveyor) add the second harmonic at 0.9. (Audio/DirectionTones.cs; Audio/ShapeEarconPlayer.cs:12-15, 50-56; commits 70eaa93, cad7aa9)
- Sequences: one connection, its tone. Up and down: up, down. Left and right: left, right. A corner with up: up, then the side. A corner with down: the side, then down. A T without up: left, down, right. Without down: left, up, right. Without left: up, right, down. Without right: up, left, down. A cross: up, right, down, left. (Audio/ShapeEarconPlayer.cs:132-208; commit 53d2bbe)
- When this setting is on, the conduit readout leaves out the spoken connection words. (Handlers/Tiles/Sections/ConduitSection.cs:82-85)
- Setting "Pipe shape earcons", Utility Readouts, off by default. Volume "Pipe shape volume", default 0.15. (ModConfig.cs:29, 44; Handlers/ConfigHandler.cs:398-408)

### Flow sonification

- Trigger: the cursor lands on a cell with a liquid pipe in the Plumbing overlay, a gas pipe in Ventilation, a rail in Conveyor, or any wire on a circuit in Power. The tone then plays continuously, re-sampled every frame, until the cursor lands elsewhere, the overlay changes to one without flow, the cell is unrevealed, or the setting is off. (Audio/SonifierController.cs:17-71; Audio/Sonifier.cs:59-82; README "Flow sonification")
- Sound: one generated looping sine at 262 Hz (about C4) in a one-second buffer, so the loop has whole cycles and no seam. Pitch rises with fill: pitch ratio 2 to the power of the fill ratio, so empty is C4 and full is C5. (Audio/Sonifier.cs:11-13, 44-49, 84-94; Audio/ToneGenerator.cs:79-124; commit 46c80fc)
- Liquid and gas fill: the cell's mass over the game's maximum for that pipe type. If the cell is empty and is a bridge's input cell, the bridge's output cell is read instead, because the bridge drains its input every step. (Audio/SonifierController.cs:73-95, 148-154; commit be90ecb)
- Rail fill: the mass of the one item on the rail cell over the 20 kg rail maximum; no item, silent. Items hop one cell per second, so a sparse rail beeps and a busy one holds the tone. (Audio/SonifierController.cs:109-122; changes.md 39; commit 341f099)
- Power fill: watts used over maximum safe wattage, not clamped, so an overloaded circuit goes above C5. (Audio/SonifierController.cs:97-107; changes.md 384; commit cecef34)
- Loudness: the average of "anything there" over the last 6 frames maps from silence (minus 60 dB) to the volume setting; it eases towards that target over 100 ms; the tone fades in and out over 10 ms on start and stop. (Audio/Sonifier.cs:15-24, 59-82, 131-177)
- Setting "Flow sonification", Utility Readouts, off by default. Volume "Flow sonification volume", default 0.05, which is the loudness at full presence. (ModConfig.cs:32, 47; Handlers/ConfigHandler.cs:409-419; commits 8c31cf5, 26eb04b)
- Dropped: the once-a-minute FMOD channel count log in `Sonifier.UpdateDiagnostics` was added as temporary diagnostics (commit 5ff9e83). (Audio/Sonifier.cs:40-42, 146-164)

### Scanner direction earcon

- Trigger: cycling scanner entries (the scanner thread, M3, calls it). Plays the direction from the scanner's reference cell (the cursor, or where the scan started when auto-move is on) to the entry. (Handlers/Tiles/Scanner/ScannerNavigator.cs:352-357; README "Scanner direction earcons")
- Sound: the same three generated tones as pipe shape earcons, pure sine. Same cell: one centred horizontal tone. Straight up, down, left or right: one tone, panned for left and right. Diagonal: the vertical tone, then after 10 ms the horizontal tone panned to its side. (Audio/ScannerDirectionEarcon.cs:39-70)
- Each tone's volume falls with the distance along its own axis, linearly from the full setting at 0 cells to 10% of it at 100 cells and beyond. (Audio/ScannerDirectionEarcon.cs:11-13, 72-75)
- Setting "Scanner direction earcons", Scanner Settings, off by default. Volume "Scanner direction volume", default 0.15. (ModConfig.cs:39, 50; Handlers/ConfigHandler.cs:365-375; changes.md 378)

### Follow movement earcon

- Trigger: each frame in which the game camera has a follow target (the mod's follow or the game's own Follow Cam) and the tile cursor cell differs from last frame's. (Audio/FollowMovementEarcon.cs:41-85; README "Follow movement earcons")
- Sound: one generated tone per move, pure sine, by the sign of the move: up 709 Hz centred, down 297 Hz centred, left or right 457 Hz panned, diagonals the vertical tone panned to the side. A new move stops the previous tone. (Audio/FollowMovementEarcon.cs:95-132)
- Silent and reset when the setting is off, the follow ends, the active world changes, or the cursor is gone. (Audio/FollowMovementEarcon.cs:41-93)
- Setting "Follow movement earcons", Miscellaneous, off by default. Volume "Follow movement volume", default 0.11. (ModConfig.cs:37, 48; Handlers/ConfigHandler.cs:432-442; changes.md 411)
- Changes: the follow earcon polls the cursor each frame; in the end state it takes the "moved" event with a camera-sync cause.

### Auto-Sweeper pickup earcon

- Trigger: an Auto-Sweeper occupying the tile cursor's cell on the Building layer completes a pickup. Fired from M4's prefix on `Pickupable.OnCompleteWork`, which runs for every pickup in the colony, so it checks the setting and the cursor cell before any component lookup. Silent while the mod is off or the load gate is closed. Deliveries and empty swings are silent. (Audio/SweeperPickupEarcon.cs; Patches/SweeperActivityPatches.cs:56-57; changes.md 98)
- Sound: `auto-sweeper.ogg`, played as a one-shot on its own channel, so a cursor move neither cancels it nor is cancelled by it; a second pickup stops the first. (Audio/EarconScheduler.cs:68-93)
- The call is wrapped so a failure cannot break the game's pickup; it logs a warning. (Audio/SweeperPickupEarcon.cs:40-47)
- Setting "Auto-Sweeper pickup earcons", Miscellaneous, on by default. Volume "Auto-Sweeper pickup volume", default 1.0. (ModConfig.cs:41, 51; Handlers/ConfigHandler.cs:448-458; changes.md 64)

## Tone builder

- `ToneGenerator.CreateSegmentTone` builds a mono 48 kHz float PCM sound in memory: a sum of harmonics with the given amplitudes, with a linear fade in and out. `CreateLoopingSineWave` builds the looping sonifier tone. The two share most of their code. (Audio/ToneGenerator.cs)
- `DirectionTones` holds the shared constants (frequencies, 55 ms, 5 ms fade, pans) and generates a three-tone set for a harmonic profile. Shape earcons build two sets (wire and pipe), scanner direction and follow movement one each. (Audio/DirectionTones.cs; commit 823786e)
- A failed FMOD create, lock or unlock is `Log.Error` today. (Audio/ToneGenerator.cs:34-75)
- Changes: "the tone builder tidied" (rewrite-plan.md "Waves", A1).

## Game audio fixes that touch earcons

- The game's paused snapshot (`SpeedPausedMigrated`) is stopped after every pause, so earcons and footsteps are not muffled while paused. (Patches/AudioMixerPatches.cs; commit 4746fba)
- UI hover sounds from `KButton`, `KToggle` and `KSelectable.Hover` are silenced while the mouse is locked to the cursor, because camera moves sweep the locked pointer across the interface. (Patches/HoverSoundPatches.cs; changes.md 390)
- Both patches are listed among the game-fix patches to carry (rewrite-end-state.md "Kept from ONI"); E1 carries the game-fix patches.

## Mod strings used

- Setting labels under `STRINGS.ONIACCESS.CONFIG`: `PASSABILITY_EARCONS`, `PASSABILITY_VOLUME`, `FOOTSTEP_EARCONS`, `FOOTSTEP_VOLUME`, `TEMPERATURE_BAND_EARCONS`, `TEMPERATURE_BAND_VOLUME`, `SCANNER_DIRECTION_EARCONS`, `SCANNER_DIRECTION_VOLUME`, `UTILITY_PRESENCE_EARCONS`, `UTILITY_PRESENCE_VOLUME`, `PIPE_SHAPE_EARCONS`, `PIPE_SHAPE_VOLUME`, `FLOW_SONIFICATION`, `FLOW_SONIFICATION_VOLUME`, `FOLLOW_MOVEMENT_EARCONS`, `FOLLOW_MOVEMENT_VOLUME`, `SWEEPER_PICKUP_EARCONS`, `SWEEPER_PICKUP_VOLUME`. (OniAccessStrings.cs:124-143)

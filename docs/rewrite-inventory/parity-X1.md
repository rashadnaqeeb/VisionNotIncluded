# Parity: X1 Mod menu

X1 owns the mod's own menu: the settings screen with every setting, key rebinding for mod keys (new; today mod keys are fixed), the generated help list, the voice picker, the update check and the mod on and off toggle. Settings storage, the speech backends and the toggle's teardown mechanics are F1's and are described in parity-F1.md. Paths are under `legacy/OniAccess/`.

## Settings screen: keys and speech

- F12 with no modifier opens Settings from anywhere the mod is on; F12 again closes it. (Input/KeyPoller.cs:66-72; Handlers/ConfigHandler.cs:129-136; README "Settings (F12)")
- Opening plays `HUD_Click_Open`, says "Settings" (interrupt), then queues the first row, the first section's name. (Handlers/ConfigHandler.cs:119-127; Handlers/BaseScreenHandler.cs:73-75)
- The screen is a two-level tree: sections, each opening to its rows. Up and Down move with wrap; at row level they walk on into the next section's rows, saying the new section's name first. Ctrl+Up and Ctrl+Down jump sections. Home and End stay in the current section. Right or Enter on a section opens it; Left goes back to the section list. (Handlers/ConfigHandler.cs:34-66; Handlers/NavTreeHandler.cs:128-168; Navigation/NavTree.cs:318-414)
- A row speaks "label, value"; an action row with no value speaks its label alone. Verbose interface adds the role: toggle rows "toggle", choice rows "picker", number rows "slider", action rows "button". (Handlers/ConfigHandler.cs:53-73; Config/ConfigItem.cs:61, 95, 131, 157, 188)
- Enter on a row: on and off rows flip; choice rows move to the next choice, wrapping; number rows step up by the smallest step (0.01 for volumes, 1 for voice rate and volume); action rows open their screen. Then `HUD_Click` and the row is re-spoken (not for action rows, whose new screen speaks). (Handlers/ConfigHandler.cs:79-91; Config/ConfigItem.cs:56-59, 83-85, 121-123, 153-155, 179-186)
- Left and Right on a number row adjust it with the four step levels from Shift and Ctrl, then `HUD_Click` and re-speak. Earcon volumes step 0.01, 0.1, 0.25 or 0.5; voice rate and volume step 1, 10, 100 or 1000, clamped to 0 to 100. (Handlers/ConfigHandler.cs:93-110; Input/InputUtil.cs:72-100)
- Left and Right on an on and off row or a choice row do not change it: Left goes back to the section list and Right is silent, because only number rows take Left and Right. README says "toggle with Enter or Left/Right", which the code does not do (see contradictions). (Handlers/ConfigHandler.cs:93-110; Handlers/NavTreeHandler.cs:135-152; README "Settings (F12)")
- Escape inside a section goes back to the section list; at the section list it closes Settings. Closing says "closed" and plays `HUD_Click_Close`. (Handlers/ConfigHandler.cs:138-156)
- Type-ahead searches every row of every section by its label only (not its value), including sections not opened. (Handlers/ConfigHandler.cs:58-63; Navigation/NavTree.cs:11-17)
- Every change is saved to disk at once. (Config/ConfigItem.cs:58, 92, 128, 185)
- Coming back from a screen an action row opened (the voice picker, custom scanner categories) returns the cursor to that row. (Handlers/ConfigHandler.cs:79-87, 116-127; commit 72989c2)
- Rows can appear and vanish with other settings: the voice rows follow the speech backend, and the update check row is hidden for Workshop copies. (Config/ConfigItem.cs:16-28; Handlers/ConfigHandler.cs:45-51)
- Help list: "A-Z: Type-ahead search", "Up/Down: Navigate items", "Ctrl+Up/Down: Jump to next or previous group", "Home/End: Jump to first or last", "Enter/Right: Open group", "Left: Go back", "Enter: Toggle option". (Handlers/ConfigHandler.cs:15-24)
- Number rows display their value as stored: earcon volumes as "1.50", not as a percent, though README calls the range "0-200%". (Config/ConfigItem.cs:79-81; README "Tile cursor settings")

## Every setting

Sections in order. Defaults are from `ModConfig`. Ranges are the row's clamp. (Handlers/ConfigHandler.cs:163-462; ModConfig.cs:7-55)

### Speech (hidden when the Tolk override is running)

- Speech output: "screen reader" or "system voice", default screen reader. Changing it restarts speech on the new backend at once and saves. The row ends with what is actually speaking: on a Mac with the system voice "streamed" or "AVSpeech queue, pauses between lines", otherwise Prism's name for its backend. (Handlers/ConfigHandler.cs:165-199; ModConfig.cs:8; changes.md 1.7.4)
- Voice: an action row showing the voice in use as "name, language" (on a Mac at AVSpeech's own default, the Spoken Content voice); Enter opens the voice picker. Shown only when the running backend takes voice settings. Stored as name, language and identifier, all empty by default, meaning the operating system's voice. (Handlers/ConfigHandler.cs:200-204; Speech/SpeechOutputSelector.cs:178-196; ModConfig.cs:9-16)
- Voice rate: 0 to 100. Default unset: the row shows the rate the backend is speaking at, and on a Mac speech follows the Spoken Content rate. Moving it saves the number and sets the backend's rate at once. Shown only with a voice-controlled backend. (Handlers/ConfigHandler.cs:205-213; Speech/SpeechOutputSelector.cs:30-31, 124-128; ModConfig.cs:17-18)
- Voice volume: 0 to 100, default 100. Applied at once. Shown only with a voice-controlled backend. (Handlers/ConfigHandler.cs:214-222; Speech/SpeechOutputSelector.cs:32; ModConfig.cs:19)
- README: the voice rows start configured with the default system voice, changeable in the Windows control panel or in Mac System Settings, Accessibility, Reading and Speaking. (README "Speech")

### Interface

- Verbose interface: on or off, default off. Tooltip: "for weaklings like Chaosbringer who get lost in "basic" UI". (Handlers/ConfigHandler.cs:233-238; ModConfig.cs:21; changes.md 1.6.4)
- Check for updates at launch: on or off, default on. Hidden for Steam Workshop copies. (Handlers/ConfigHandler.cs:239-244; ModConfig.cs:22; commit 34146ce)

### Tile Cursor Settings

- Tile cursor coordinate mode: "coordinates off", "coordinates append", "coordinates prepend"; default off. Applied to the live cursor at once. (Handlers/ConfigHandler.cs:252-269; ModConfig.cs:23; OniAccessStrings.cs:519-521)
- Rectangle size while selecting: "off", "append", "prepend"; default off. (Handlers/ConfigHandler.cs:270-283; ModConfig.cs:24; changes.md 1.7.0)
- Lock zoom level when moving tile cursor: default on. (Handlers/ConfigHandler.cs:284-288; ModConfig.cs:27; README "Tile cursor settings")
- Announce biome changes: default on. (Handlers/ConfigHandler.cs:289-293; ModConfig.cs:31)
- Passability earcons: default off. Passability volume 0 to 2, default 0.25. (Handlers/ConfigHandler.cs:294-304; ModConfig.cs:30, 45)
- Footstep earcons: default on. Footstep volume 0 to 2, default 1.5. (Handlers/ConfigHandler.cs:305-315; ModConfig.cs:38, 49)
- Temperature band earcons: default off. Temperature band volume 0 to 2, default 0.25. (Handlers/ConfigHandler.cs:316-326; ModConfig.cs:36, 46)

### Cursor Skip Settings

- Stop skips at bridge middles: default off. (Handlers/ConfigHandler.cs:334-338; ModConfig.cs:34; changes.md 1.7.7)
- Stop skips at building ports: default off. (Handlers/ConfigHandler.cs:339-343; ModConfig.cs:35)

### Scanner Settings

- Auto-move cursor when cycling scanner entries: default off. Applied to the live scanner at once. (Handlers/ConfigHandler.cs:351-359; ModConfig.cs:25)
- Scanner mass readout: default on. (Handlers/ConfigHandler.cs:360-364; ModConfig.cs:26)
- Scanner direction earcons: default off. Scanner direction volume 0 to 2, default 0.15. (Handlers/ConfigHandler.cs:365-375; ModConfig.cs:39, 50)
- Custom scanner categories: an action row opening the category manager. The categories are stored in the same file. (Handlers/ConfigHandler.cs:376-379; ModConfig.cs:53-54; changes.md 1.5.0)

### Utility Readouts

- Utility presence earcons: default off. Utility presence volume 0 to 2, default 1.0. (Handlers/ConfigHandler.cs:387-397; ModConfig.cs:28, 43)
- Pipe shape earcons: default off. Pipe shape volume 0 to 2, default 0.15. (Handlers/ConfigHandler.cs:398-408; ModConfig.cs:29, 44)
- Flow sonification: default off. Flow sonification volume 0 to 2, default 0.05. (Handlers/ConfigHandler.cs:409-419; ModConfig.cs:32, 47)
- Flow direction readout: default on. (Handlers/ConfigHandler.cs:420-424; ModConfig.cs:33)

### Miscellaneous

- Follow movement earcons: default off. Follow movement volume 0 to 2, default 0.11. (Handlers/ConfigHandler.cs:432-442; ModConfig.cs:37, 48)
- Auto-Sweeper activity readout: default on. (Handlers/ConfigHandler.cs:443-447; ModConfig.cs:40; changes.md 1.7.0)
- Auto-Sweeper pickup earcons: default on. Auto-Sweeper pickup volume 0 to 2, default 1.0. (Handlers/ConfigHandler.cs:448-458; ModConfig.cs:41, 51; changes.md 1.7.1, 1.7.7)

### Settings history and storage

- Seven sections with the Speech section, six under Tolk. README names six and omits Interface. (Handlers/ConfigHandler.cs:163-170; README "Settings (F12)")
- Earcon volume sliders arrived in 1.1; the menu was split into sections later; the Speech section came in 1.7.4; Cursor Skip Settings in 1.7.7; sweeper earcons moved to Miscellaneous in 1.7.7. (changes.md 1.1, 1.7.4, 1.7.7; commit 72f676c)
- Changes: the settings use WOTR's settings layer in a new file. From `oni-access-config.yml` only speech output, voice, rate, volume and custom scanner categories are imported; every other setting starts at its default, including Verbose interface and every earcon toggle and volume (end state "Decisions from the owner", "Speech, events, settings").
- Changes: the mod menu lists settings, key rebinding and help (end state "Speech, events, settings").

## Voice picker

- Opened from the Voice row. Lists the voices whose language matches the game's language by primary subtag ("en" takes en-US, en-GB and en-AU), or every voice when none matches, so the list is never empty. Rows keep the backend's own voice index, so filtering never changes what Enter or Escape apply. (Handlers/VoicePickerHandler.cs:7-14, 33-46; Speech/SpeechOutputSelector.cs:150-176)
- Each row speaks "name, language"; the name is the system's own and already carries "(Enhanced)" or "(Premium)". (Speech/SpeechOutputSelector.cs:178-183; Speech/MacSystemVoiceBackend.cs:20-21)
- Opening plays `HUD_Click_Open`, says "Voices", and queues the row of the voice in use, with the cursor on it. (Handlers/VoicePickerHandler.cs:58-69)
- Landing on a row switches speech to that voice just before the row is spoken, so every row is its own preview. (Handlers/VoicePickerHandler.cs:48-54)
- Enter keeps the voice: saves its name, language and identifier, sets it, plays `HUD_Click` and returns to Settings on the Voice row. (Handlers/VoicePickerHandler.cs:82-90)
- Escape puts back the voice that was in use when the picker opened, says "closed" and plays `HUD_Click_Close`. (Handlers/VoicePickerHandler.cs:71-80, 92-96)
- Type-ahead searches the voice labels without switching voice. (Handlers/VoicePickerHandler.cs:40-43)
- Help: "A-Z: Type-ahead search", "Up/Down: Navigate items", "Home/End: Jump to first or last", "Enter: Keep this voice", "Escape: Close". (Handlers/VoicePickerHandler.cs:24-30)
- The Spoken Content rate keeps applying under a picked voice until the player moves the rate slider, so the speed heard in the picker is the speed heard next launch. (Speech/SpeechOutputSelector.cs:91-97)

## Help list

- Shift+/ opens a navigable list, not a speech dump, of the keys that work right now. (Input/KeyPoller.cs:74-83; Handlers/HelpHandler.cs:6-14; README "Context help and mod toggle")
- The entries come from the top screen down to and including the first screen that captures all input, so on the map the map's keys and the layers above it are listed; a key listed twice keeps the topmost screen's line. (Handlers/HandlerStack.cs:264-284)
- On a tabbed screen the active tab's keys are listed, then "Tab/Shift+Tab: Switch panel" and the line review entry. (Handlers/Screens/TabbedScreenHandler.cs:34-44; changes.md 1.3.4)
- Every list ends with "F12: Open settings" and "Ctrl+Shift+F12: Toggle Vision Not Included on/off". (Handlers/HelpHandler.cs:32-47)
- On a Mac key names are rewritten (Option for Ctrl with arrows or Space, Command+F, Command for Alt) and entries the Mac does not offer are left out. (Handlers/HelpEntry.cs:17-42; changes.md 1.7.3)
- Opening plays `HUD_Click_Open`, says "Help", then queues the first entry. Entries read "key: description". An empty list says "No commands available in this context". (Handlers/HelpHandler.cs:49-70)
- Up, Down, Home, End and type-ahead work as in any list; type-ahead matches the key or the description. (Handlers/HelpHandler.cs:15, 51-54; README "Context help and mod toggle")
- Shift+/ or Escape closes help: "closed", `HUD_Click_Close`, and the screen below speaks again. (Handlers/HelpHandler.cs:72-95)
- Help on the help screen: "A-Z: Type-ahead search", "Up/Down: Step through help entries", "Home/End: Jump to first or last", "Escape: Close", "?: Close". (Handlers/HelpHandler.cs:20-30)
- The map's help lists the game's ten management screen hotkeys, named by action. (changes.md Pre-release; README "Management screens")
- Changes: help is generated from the key registrations, so it cannot drift from the keys, and lists the keys live right now (end state "The rules", "Speech, events, settings").

## Key rebinding for mod keys

- Today none: every mod key is fixed in code; only the game's own keys can be rebound, through the game's key bindings screen (K1). (docs/hotkey-reference.md "How Input Works"; Handlers/Screens/KeyBindingsHandler.cs)
- Changes: every mod key can be rebound (end state "The rules").

## Update check

- Runs once per game session at the first module load; a dev reload neither checks nor announces again. (ModuleMain.cs:70-75, 87-101)
- Skipped when "Check for updates at launch" is off, and for Steam Workshop copies (the game's mod label says the Steam platform), since Steam updates those and the Workshop upload can lag. Both cases are logged. (ModuleMain.cs:90-98; Updates/UpdateCheck.cs:28-30)
- A background thread fetches `https://api.github.com/repos/rashadnaqeeb/VisionNotIncluded/releases/latest` (the feed the installer reads) with a fixed user agent and a 10-second timeout, and reads the top-level `tag_name`. (Updates/UpdateCheck.cs:20-23, 45-57, 88-95)
- Versions compare by semver precedence: an optional "v", up to four numeric parts with missing ones as 0 (so the assembly's "1.8.0.0" equals "v1.8.0"), pre-release identifiers ranked below the release, build metadata ignored. Only a strictly newer release counts, so a dev build ahead of the release stays quiet. (Updates/UpdateCheck.cs:97-180)
- Any failure (offline, rate limit, a body that is not JSON, TLS) is only a warning in the log; the player can do nothing about it at launch. (Updates/UpdateCheck.cs:58-72; commit 34146ce)
- When newer: "Your mod is out of date. Please run the installer." is queued once, three seconds after the main menu first becomes the active screen, so the menu and any boot dialog speak first. While the mod is toggled off the message waits. (Updates/UpdateAnnouncer.cs:6-35; changes.md 1.8.1)
- Has offline tests for parsing and comparison. (legacy/OniAccess.Tests/UpdateCheckTests.cs)
- Changes: the update check is kept (end state "What comes from where").

## Mod toggle

- Ctrl+Shift+F12 toggles the whole mod. Off: "Vision Not Included off" is spoken, then all speech stops and every key passes to the game as if the mod were not installed. On: "Vision Not Included on", and the mod picks up whatever screen is open. No state dump. (ModToggle.cs:5-49; README "Context help and mod toggle")
- It is the only key that works while off. On a Mac it is Control+Shift+F12. (Input/KeyPoller.cs:24-33)
- While off: no speech, no handlers, and the router passes everything, including the keys it normally blocks (build category hotkeys, camera pan, Find, Move To) and Command combos on a Mac. (Input/ModInputRouter.cs:75, 103; Speech/SpeechPipeline.cs:83, 103)
- Patches that never check the toggle keep working while off: the pause-audio fix, hover sounds, conduit flow capture, the drag tool and hover text patches, and the Mac text-field keys. (parity-F1.md "Mod toggle"; Patches/TextFieldPatches.cs)
- Turning it off and on during duplicant selection once crashed, and once put the map handler above a menu; on rebuild, menus always go above the map. (changes.md 1.0.6; commit 4b0cb49)
- Changes: the end state keeps the toggle (end state "What comes from where"). It must tear down and restore the screen manager, the input manager's consumption and speech, which are F1's (see contradictions).

## Mod strings used

- `HANDLERS.CONFIG` ("Settings"), `HANDLERS.HELP`, `HANDLERS.VOICE_PICKER` ("Voices"); every `CONFIG.*` label and value; `TILE_CURSOR.COORD_OFF`, `COORD_APPEND`, `COORD_PREPEND`; `STATES.ON`, `OFF`; `HELP.*` key descriptions, `HELP.OPEN_CONFIG`, `HOTKEYS.TOGGLE_MOD`, `HELP.CLOSE`, `HELP.NAVIGATE`, `HELP.TOGGLE_OPTION`; `TOOLTIP.CLOSED` ("closed"); `SPEECH.NO_COMMANDS`, `MOD_ON`, `MOD_OFF`, `MOD_OUT_OF_DATE`. (OniAccessStrings.cs)

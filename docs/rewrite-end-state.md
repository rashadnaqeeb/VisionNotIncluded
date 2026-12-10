# Rewrite: the end state

What Vision Not Included looks like when the rewrite is finished. Approved by the owner and begun on 2026-12-09.

The base is `../wotr-access`. Named pieces come from `../ats-accessibility-mod`, which was rebuilt on WOTR's code in December 2026 and added to it. The work is split up in `rewrite-plan.md`. The game quirks the old code learned the hard way are in `rewrite-must-not-lose.md`.

## Why

Eight reviewers read the old code area by area in December 2026. They found the same thing everywhere: what the code knows about the game is accurate and worth keeping, and the structure around it is what causes the bugs.

- Focus is a list position everywhere. When the game adds or removes a row above the cursor, focus lands on a different item without a word, and Enter can act on a row the player has not heard.
- Keys are polled in each handler: 189 polls in 40 files. Each key is written down by hand up to three times (the poll, the consumed-key list, the help line), and nothing ties the three together.
- Screens are switched on by 42 patches on each screen's show method. Missed and doubled lifecycle events are the most repeated fix in the history.
- Private game members are read by name, about 340 times. A renamed field returns nothing, the control is dropped, and nobody is told.
- Nothing decides in one place whether speech interrupts: 525 calls interrupt and 102 queue. Lines the game starts by itself, such as notifications and diagnostics, cut off what the player was hearing.
- Side screens are read by guessing which label belongs to which control. The game has 87 side screens. 41 have a hand-written override, nearly all because the guess was wrong. About 40 rely on the guess alone.
- The scanner holds a snapshot until the player rescans, so a new warning or order is not in it.

## The rules

- Press the game's controls. A screen sends the live control a real click, or sets the live toggle, slider, dropdown or text field, so the game's own listeners, sounds and refusals come along. It does not call the method the control would have called.
- Read live. Take state from the game's screen and its objects at the moment of speaking. Cache nothing the game can change.
- Typed access. `Assembly-CSharp` is referenced publicized, so a private field is ordinary code and a rename is a build error. Reflection by name is a last resort, and each use carries a comment saying why.
- Focus follows the thing, not its position. Each control has an identity taken from the game object it stands for. If the game changes a list under the player, focus stays on the same item, or lands on its neighbour and says so. A value that changes while focused is spoken.
- One registration per key. It carries the binding, the help line and the handler. Help and the key list are generated from the registrations, so they cannot drift. Every mod key can be rebound.
- One speech rule, in one place. Only speech that answers a key the player just pressed may interrupt. Everything the game starts queues. What one frame says is one utterance.
- A screen declares its contents fresh from the live game on every render. There is no discovery step and no retry timer.
- No silent failures. This rule stays as it is today: every catch logs, and anything that costs the player speech or a feature is `Log.Error`, which ends the session. Code copied from WOTR and ATS often logs an error and carries on; each such place is reviewed against this rule, and becomes a real error or a warning.
- Game text is never changed. Mod text is a `LocString`.

### Where calling the game directly is allowed

Only where the player has no control to press:

- Building placement, tool rectangles, utility routing and the cursor itself: the mod drives the game's tools, with the cursor standing in for the mouse.
- Schedule painting, which the game does by dragging.
- Setting a personal priority with the 0 to 5 keys.
- Opening one notification out of a group. The game's entry only cycles to the next one.
- Picking a starmap or cluster map destination from a list.
- A slider's `onMove`, which setting the value does not fire.
- Opening the all-diagnostics and all-resources browsers (`AllDiagnosticsScreen.Show`, `AllResourcesScreen.Show`) while the game's HUD is hidden in screenshot mode, standing in for each sidebar panel's see-all button. With the HUD shown, the panel is unfolded by its header and the button is pressed.

Each of these names the game method it stands in for, so it can be compared again after a game update.

## Structure

The host and module split stays. The host already matches WOTR's.

- Host (`OniAccess.dll`): entry point, native speech preload, per-frame tick, module loader, dev server core. It takes ATS's loader, which checks and loads the new build before stopping the old one and rolls back if the new one fails.
- Module: everything else, hot-reloadable.

Module folders:

- `UI/Graph`: KeyGraph, GraphBuilder, GraphAnnouncer, ControlId from WOTR, with their tests. From ATS, applied by hand onto WOTR's copies: submenus, LiveWatch, GraphErrors.
- `UI`: GraphNavigator, GraphSheet for tables, type-ahead, and the node factories for this game's controls.
- `UI/Controls`: press and set helpers for `KButton`, `KToggle`, `MultiToggle`, `KSlider`, dropdowns and text fields.
- `Screens`: Screen, ScreenManager, and one class per game screen.
- `Screens/Details`: the details screen, its tabs, and one typed section per side screen class.
- `Input`: WOTR's InputManager, actions and categories, over Unity's legacy input, which is what ONI ships. `ModInputRouter` stays.
- `Speech`: WOTR's SpeechManager and `Tts` facade on Loadstar, as WOTR and ATS use it. ONI's direct Prism backend stays underneath as the fallback when Loadstar cannot load or speak. `TextFilter` and line review sit above the engine.
- `Events`: WOTR's dispatcher, with ATS's history and per-event settings.
- `Settings`: WOTR's settings layer and mod menu.
- `Map`: tile cursor, readouts, skips, scanner, tools, building, followers, bookmarks, ruler.
- `Audio`: sonification and earcons, as today.
- `Strings`: the mod's `LocString` classes, one file per area.
- `Dev`: dev routes, debug builds only.

## What comes from where

From WOTR:

- The graph and its navigator, the screen manager, the input manager, the speech manager on Loadstar, the event dispatcher, the settings layer and mod menu, type-ahead.
- Where a file exists in both WOTR and ATS, WOTR's copy is the base (the owner's decision). The ATS pieces below are applied to it by hand, and every ATS fix to that file is checked off as applied, not needed, or specific to ATS.

From ATS, because WOTR does not have them:

- Submenus in the graph. ONI's tree screens drill one level at a time, and this is the engine for it.
- LiveWatch: a value that changes under the focus is spoken.
- GraphErrors: one screen's failure does not take the others down silently.
- The reload that checks the new build first.
- The fallback from Loadstar to plain Prism.
- The fix for 80 ms stutters from the screen poll and idle rebuilds (ATS commit 4095258b).
- One frame's speech as one utterance.
- The key clash test.
- Event history and per-event settings.
- The dev routes `wait`, `log`, `quit`, `state`, `type`, and the graph dump.
- The pattern of one typed section per building panel class, and the scanner's pure core with stable entry keys.

Kept from ONI, moved onto the new spine:

- Speech: `TextFilter` and its tests, line review, and the direct Prism backend as the fallback. The gapless Mac voice, Macaw support, voice lookup by identifier and the Tolk override are kept only where Loadstar does not already do the same job as well; the foundation checks each and reports.
- All of `Audio`.
- `LocString`, the six `.po` translations and `sync-translations.py`.
- `ModInputRouter`: its place in the game's input tree, rebind-safe lookup, key-up consumption, Command handling, Escape and mouse pass-through.
- The tile readout model: stateless sections, one composer, a profile per overlay, tool profiles.
- Cursor skips, area scan, the cursor's mouse lock and camera sync.
- Scanner backends, clustering, the warnings backend, custom categories.
- Rectangle selection, conduit flow readout, tooltip text cleaning, text editing, hex and cluster math.
- The patches that fix the game or capture from it: pause muffling, repeated confirm sounds, hover sounds, Mac text keys, the side-screen Enter double toggle, tooltip capture, conduit flow.
- The dev server's automatic mute, the update check, the mod toggle.

Deleted:

- `BaseMenuHandler`, `BaseWidgetHandler`, `BaseTableHandler`, `NavTreeHandler`, `TabbedScreenHandler`, `NavigableGraph`, the `Widget` classes, `SectionMerger`.
- `HandlerStack`, `ContextDetector`, `ScreenLifecyclePatches`, `KeyPoller`, `ConsumedKey`, `HelpEntry`.
- `SideScreenWalker`, `SideScreenOverrides`, `WidgetDiscoveryUtil`.
- `validate-reflection.ps1`. The compiler does its job.
- Every `Traverse` call that only reads a private member.

## The interface

### Menus

Every menu uses the same keys. They are today's keys, on the new engine:

- Up and Down move through a list or the rows of a table. Left and Right move across a table's columns, and open, close and move in and out of a tree.
- Tab and Shift+Tab move between the parts of a screen.
- Enter presses. Escape goes back.
- Left and Right change a slider, with Shift, Ctrl and Ctrl+Shift for the three larger steps, as today.
- The priority table keeps its own keys: 0 to 5 to set a cell, Shift+Up and Down to change it by one, and the row and column keys.
- Home and End, and letters for type-ahead.
- The tooltip is spoken with the item, as today.

Three keys from WOTR and ATS are left out, because ONI has nothing for them to do:

- No key for reading details. Space would be used only for nested details in the WOTR style, where a line names another thing that opens its own details. Nothing in ONI is known to need that.
- No right-click key. In ONI's screens a right click only closes or cancels, which Escape does. The one exception found in the game's code is the duplicant counter in the top bar, where a right click cycles backward; the mod's own duplicant keys cover that.
- No Plus and Minus for numbers. ATS added those for numbers inside table cells. ONI's sliders are never in a table, and the priority table has its own keys.

A control that is disabled is still listed, and says why when the game gives a reason. Today most screens drop it.

### The map

The map keys stay as they are today. The player's existing habits are on the map, and WOTR has nothing to replace them. What changes is underneath:

- Each key is registered once. A key that does nothing in the current state says so.
- The cursor raises one "moved" event. Earcons, footsteps and sonification hang off it, so no path can skip them.
- Each readout section declares when it is visible, so fog rules live in one place.

### The scanner

- The scanner is always current. Entities, warnings and orders are rebuilt on each key press.
- Grid clusters are computed only for the category being browsed, and by walking the game's own layer lists, not by probing every cell.
- Focus stays on the same entry by key when the list changes.
- A building the scanner's tables do not know goes into a spoken catch-all group and is logged as a warning. It never disappears. It is a warning because the player loses nothing, and a building from a Workshop mod would otherwise end the session on every scan.
- The manual rescan key goes away if timing allows. If element clustering alone is still too slow on a very large map, only that category keeps it.

### Details and side screens

- One details screen. Each tab is a Tab stop: status, properties, personality, chores, errands, material, blueprint, the user menu, configuration.
- Configuration is built from one typed section per side screen class, 87 of them. A section names the game's own fields and presses the game's own controls.
- An offline test lists every side screen class in the game and fails on any without a section. A game update that adds one breaks the build, not the player's session.
- Side screens added by Workshop mods are not in the game's assembly. A small generic reader handles only those, and says the screen is unverified.

### Building and tools

- One mode per game tool, entered whenever the game's tool turns on, however it was turned on.
- "Placed" is spoken after the game shows the result, not predicted.
- Counts and filters use the game's public methods where they exist.
- Copy settings, move-to and place are one armed-tool mode.
- The build menu is read from the game's plan screen.

### Screens

Every screen is declared again on the graph. Most shrink to a third of their size, because discovery, retries, focus restore and key polling are gone.

- Redesigned: options (today a crawler over seven screens that can speak object names as labels), colony setup (three screens in one class), save and load (every label frozen at discovery).
- Changed to press the game's controls: consumables, priorities, diagnostics, research, skills, the schedule's buttons, starmap launch and analysis, resource pins, the supply closet's barter.
- Research and skills trees become tables: tiers as rows, categories as columns, each entry linking to its prerequisites and to what it unlocks. This replaces today's movement along prerequisites.
- The cluster map's destination pick goes through the game's own `SelectHex`, and speaks the game's reason when there is no path.

### Speech, events, settings

- WOTR's speech manager decides interrupt or queue. Callers say which kind of line it is, not how to speak it.
- Role words and positions stay behind today's verbosity setting, with today's default.
- Game events go through one dispatcher. Each has a setting. Each spoken event goes to a history the player can review, with its map location where it has one.
- Settings use WOTR's layer: a bad file is set aside, not overwritten. The mod menu lists settings, key rebinding and help.
- The settings live in a file with a new name. `oni-access-config.yml` is read once for the import and never written, so a player can go back to 1.8.2 with their settings intact.
- F12 stays the settings key. The context help key lists the keys live right now, generated from the registrations.

### Strings

`LocString` and `.po` stay. The game generates the template and loads the translations itself, and a missing key cannot compile.

- Translations are matched to strings by key alone. A string that survives keeps its key and its exact English, or its six translations are lost.
- The one file of 1,442 strings is split into one file per area as `partial` classes, which changes no key.
- An offline test compares the keys and English with the 1.8.2 template. Anything removed or changed must be listed with its reason.
- Strings that arrive with WOTR's and ATS's code become `LocString`s at each call site, not key lookups at run time.
- `sync-translations.py` gains a check for keys nothing uses.

### Dev tooling and tests

- The build only compiles. Deploying into the game and reloading are a separate script. Today's `build.sh` does all three at once, which cannot work with many worktrees.
- Builds compile against a pinned copy of the game's assemblies, not Steam's live folder.
- `scripts/run-game.sh` and the dev server stay.
- The reload refuses a broken build and keeps the old one running.
- WOTR's `audit` skill is added, with "press the game's controls" as its first check.
- About 275 of today's roughly 520 test checks cover standalone logic and move across. About 185 test the old framework and go with it.
- New tests: the graph, submenus, LiveWatch, key clashes, settings save and load, the event pipeline, the scanner's navigation, and the side screen registration test.

## What WOTR does not solve as written

The foundation has to build these:

- Selective key consumption. ONI's own hotkeys stay live on the map, so the router asks the input manager whether a key is one of the mod's right now. WOTR mutes the whole game keyboard.
- Finding screens. The screen manager reads the game's own screen stack and asks each screen whether it is active. It has to cope with several live instances of one class and with screens that are not `KScreen`s (the outfit screens, the error dialog).
- Four adjust step sizes. The graph has two.
- Search scopes from `NavTree`: current level, roots, fixed depth, grouped results, and search over leaves that have not been opened yet.
- WOTR's string calls rewritten to `LocString` references.
- The hex cursor, and modifier actions on the schedule grid.

## What stays identical for players

An update has to land cleanly on what players already have.

- The mod's `staticID` (`OniAccess`), its folder name, and `OniAccess.dll` at the top level of `release.zip`, with `Module/` and `native/` beside it.
- The `STRINGS.ONIACCESS` keys of every string that survives.
- The scanner's taxonomy keys, which custom categories in players' settings refer to.
- `oniaccess-bookmarks.yml`, the named bookmarks file kept beside each save: same name, same format. Numbered bookmarks are in the save itself.
- The speech output a player chose. Output mode, voice, rate and volume are imported, because a Mac player using the system voice without VoiceOver would otherwise get silence and a settings menu they cannot hear.
- The Workshop item and the Loadstone package identity.

## To prove

Before anything else is built, in the foundation's first step:

- The module compiles against a publicized `Assembly-CSharp`, and Mono allows the private access at run time on the Mac. ATS proved the same mechanism on its own game. The whole design rests on this one.

In the rest of the foundation:

- Loadstar on ONI. Its Mac library in WOTR is built for Intel only and ONI runs natively on Apple Silicon, so a universal build comes first. Then: speech through VoiceOver and through Macaw, the system voice, and whether it is gapless as ONI's own Mac voice is.
- The screen manager over the game's screen stack, on the details screen with a dialog open over it.
- The input manager and `ModInputRouter` together: the mod's keys are consumed, the game's own hotkeys still work on the map.
- The cost of describing a screen on every render, measured on a long list built from live codex data.
- The reload rolls back on a broken build.
- A script that puts the released 1.8.2 build back into the game, so the owner can play between test sessions.

Later, by the tester and the scanner thread:

- The scanner's timing. The owner has no large save left, so the tester builds a stress save with sandbox and debug tools: a full-size map with everything revealed, long pipe, wire and rail runs, a lot of debris, and many orders. The old scanner is timed on it, and the new one against that.

Only at the end, after the owner has played (the owner's decision):

- Windows, in the VM with NVDA: private access under Windows, Loadstar, how NVDA handles the queue and interrupts, keys.

## Decisions from the owner

Answered 2026-12-09.

- Menu keys: today's ONI keys in menus and on the map, on the new engine. No details key, no right-click key, no Plus and Minus.
- Tooltips: spoken with the item, as today.
- ATS pieces: the ones listed above are ported onto WOTR's base.
- Core source: where a file exists in both WOTR and ATS, WOTR's copy is the base, and ATS's pieces and fixes are applied by hand.
- Speech: Loadstar, as WOTR and ATS use it.
- Windows: checked once, at the end, after the owner has played.
- Workshop side screens: a small generic reader for them only, announced as unverified.
- Linux: not a goal. Nobody has tried the mod on Linux. Nothing is done to break it on purpose, and nothing is done to keep it working.
- Research and skills trees: a table by tier, with links to prerequisites.
- Mod inventions with no game control, such as reordering schedules: kept, listed as allowed bypasses.
- Old settings: custom scanner categories are imported, and so is the speech output, voice, rate and volume. Everything else starts fresh. Bookmarks are not settings and are untouched.
- One rewrite, not a migration in steps.
- Models: Fable 5.2 for the orchestrator, the foundation and the three shared layers. Opus 5.5 for area threads, the tester and reviews.
- The tester uses test saves of its own. The owner's saves need no backup.

Assumed, not yet asked: `main` stays at 1.8.2 and can still take a hotfix, and nothing is released until the owner says so. On the rewrite branch the old code moves to a `legacy/` folder outside the build on day one, and files that are carried over are moved back out of it.

# Review R1a: parity for the framework and the details screens

Reviewed at `rewrite` 84714e50. Areas: F1 (foundation, dev harness excluded), K1 (controls), K2 (details framework), S1, S2, S3 (side screens), X1 (mod menu), the old test suite (`tests.md`) and the strings (`strings.md`). Every finding below was checked in the code by the reviewer. Rulings, the owner's decisions and everything the plan's Status section lists as changed on purpose, not tested, or for D1 are left out.

Counts: 4 lost, 6 differs, 13 minor.

T1 confirmed findings 1, 3 and 9 in the game (rewrite 8d2310ca, base game, fixture-midgame, no errors in the log).

## Lost

1. The mouse stays locked to the cursor cell while the mod is switched off
- Area: F1 (mod toggle) and K3 (map cursor tick).
- New code: `OniAccess/ModuleMain.cs:139` ticks every area whether or not the mod is on. `OniAccess/Map/Cursor/CursorRegistration.cs:110-118`: with the mod off, `MapInput.Live` is false, so the tick calls `TileCursor.HoldLock()` (`OniAccess/Map/Cursor/TileCursor.cs:302-304`), which runs `LockMouse()` (`:253-259`) and sets `KInputManager.isMousePosLocked = true` every frame. `TileCursor.Leave()` unlocks once when the map screen is popped, but `_cell` is kept, so `Active` stays true and the next frame locks again.
- 1.8.2: `main:OniAccess/ModToggle.cs` called `HandlerStack.DeactivateAll()`; `legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:271-280` then destroyed the cursor, which unlocked the mouse, and nothing ran while the mod was off.
- What the new code does: with the mod off in a colony, the game's mouse position stays pinned to the cursor cell. The same holds while the host's crash dialog has the keys.
- What the player loses: switching the mod off is how a sighted helper takes over. The hover card, tools and clicks act on the cursor cell, not where the mouse is.
- Severity: lost.
- Suggested fix: make the cursor area's tick (or `HoldLock`) do nothing while `!ModToggle.IsEnabled || Mod.CrashDialogUp`, and release the lock on the switch off.
- Confirmed by T1: after "Vision Not Included off", `isMousePosLocked` read True on every sample over 1.2 seconds.

2. Input method composition is forced on over the tile map and the cluster map
- Area: F1 (input), in K1's `UI/`.
- New code: `OniAccess/UI/GraphNavigator.cs:90` calls `Navigation.SetIme(screen != null)` for every screen the navigator attaches to; `OniAccess/UI/Navigation.cs:203-204` sets `IMECompositionMode.On`. The tile map (`OniAccess/Map/Cursor/MapScreen.cs:21`, `AllowsTypeahead => false`) and the cluster map are attached screens too.
- 1.8.2: `legacy/OniAccess/Handlers/BaseMenuHandler.cs:296-315` turned composition on only while a menu was active and back to Auto when it closed. The tile cursor was not a menu, so the map ran with Auto.
- What the new code does: in a colony with no menu open, a Chinese, Japanese or Korean player whose input method is in native mode has letter keys taken into composition.
- What the player loses: the map's letter keys and the game's letter hotkeys on the map, for input method users. 1.8.2 avoided this on purpose (must-not-lose, "Menus and input").
- Severity: lost (for input method users).
- Suggested fix: force composition on only for a screen with live type-ahead (`screen != null && screen.AllowsTypeahead`), Auto otherwise.

3. Sprite placeholder characters from the game's labels reach speech
- Area: K1 (`Spoken.Text`).
- New code: `OniAccess/UI/Controls/Spoken.cs:23-32` returns `LocText.GetParsedText()` unchanged. The strip of U+E000 to U+F8FF and U+FFFC exists only in `CleanTooltip` (`Spoken.cs:170-174`), used for tooltips. `OniAccess/Speech/TextFilter.cs:343-360` removes only control characters below U+0020. Nothing else in `OniAccess/` removes them.
- 1.8.2: `main:OniAccess/Widgets/WidgetOps.cs:16-17` ran every item's own text through `CleanTooltipEntry`, whose lines 161-171 removed the characters TextMeshPro puts in a parsed text where a sprite was (the code comment names the germ icon, U+E00F). Must-not-lose lists the strip.
- What the new code does: every label read through `Spoken.Text` that contains a sprite passes one private-use character per sprite to the speech engine. By then `TextFilter`'s sprite-to-word table cannot act on it. A certain case: the details screen's storage rows, where the game adds freshness and germ icons to the item name (game `SimpleInfoScreen.cs:1001-1027`; new `OniAccess/Screens/Details/Tabs/StatusPanelRows.cs:88, 143-144`).
- What the player hears: after the 1.8.2 line, whatever the voice makes of a private-use character ("symbol", a code point, or nothing), on any label with an icon.
- Severity: lost (wrong speech).
- Suggested fix: in `Spoken.Text`, remove U+E000 to U+F8FF and U+FFFC from the parsed text, as `CleanTooltip` does.
- Confirmed by T1: Ration Box rows "Nutrient Bar , 19.9 °, 1000 g, Nutrient Bar, 2,024 germs [Food Poisoning]" contained U+E00F, and the Mush Bar row U+E00D and U+E00F. T1 also heard the item name twice in each row and a double space after "Total change per cycle:"; not compared with 1.8.2 here, for K2 to look at with the fix.

4. With the verbose interface on, the tab position and the schedule's "grid" are gone
- Area: F1 (verbosity), S5 (schedules).
- New code: `VERBOSE.TAB_OF` is used only in `OniAccess/Screens/Details/EntityDetailsScreen.cs:292`; Tab between the parts of any other screen (`OniAccess/UI/GraphNavigator.cs:621-660`) adds no position. `VERBOSE.GRID` (`OniAccess/Strings/CommonStrings.cs:275`) has no user: `OniAccess/Screens/Management/SchedulesScreen.cs:142` pushes the Schedules context with no role, and `GraphSheet.Region` (`OniAccess/UI/GraphSheet.cs:81`) adds "table" only to regions with columns.
- 1.8.2: `legacy/OniAccess/Handlers/Screens/TabbedScreenHandler.cs:70-82` queued "tab X of Y" after each tab switch on research, skills, schedule, starmap, printerceptor, inventory, outfit browser and minion browser; `legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:141` said "Schedules, grid". Specified by `legacy/OniAccess.Tests/VerboseSpeechTests.cs:179` (`KindSuffixAppended`) and `:185` (`KindSuffixNotDoubledWhenBakedIn`, which has no equivalent: `GraphSheet.cs:81` appends "table" unconditionally, harmless today because no region label ends in "table").
- What the player loses: with "Verbose interface" on (off by default), the tab position on every tabbed screen but the details screen, and the cue that the schedule is a grid.
- Severity: lost (verbose only).
- Suggested fix: have the navigator add the verbose position on a Tab landing when a screen has more than one part, and give the schedule's context the `VERBOSE.GRID` role.

## Differs

5. Enter on a picker no longer steps it, and Enter on a plain slider is silent
- Area: K1 (shared nodes), seen in S1's sections.
- New code: `OniAccess/UI/GraphNodes.cs:191-204` (`Picker` has `OnAdjust` only, no `OnActivate`); `OniAccess/UI/Controls/ControlNodes.cs:127-131` (`Slider`, no `OnActivate`); `OniAccess/UI/GraphNavigator.cs:489-492` (`Activate`: a node with no activation that is not expandable takes Enter and says nothing). Used by `ThresholdSwitchSection.cs:25` (Above and Below), `ConfigureConsumerSection.cs:24` (Spice Grinder), `TemperatureSwitchSection.cs:20, 22`, `TimeRangeSection.cs:17, 19` (Cycle Sensor), and every other picker.
- 1.8.2: `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:194-195` (Enter on a picker went to the next option, spoken) and `:178-181` (Enter on a slider re-read it). Both are in `parity-S1.md`, "Keys inside a side screen section". The owner's ruling on Enter editing a number covers only sliders with a number field.
- What the new code does: Enter on these lines is consumed with no sound and no speech.
- What the player hears differently: pressing Enter to flip a threshold sensor between Above and Below, or to change the spice, does nothing and says nothing.
- Severity: differs.
- Suggested fix: give `GraphNodes.Picker` an `OnActivate` that steps +1 and `ControlNodes.Slider` one that re-reads the value.

6. Door, Space Scanner and Automated Notifier type pickers became one line per option
- Area: S1 (`DoorToggleSideScreen`, `CometDetectorSideScreen`, `AlarmSideScreen`).
- New code: `OniAccess/Screens/Details/SideScreens/Sections/DoorToggleSection.cs:20-31` (Open, Auto, Lock lines, then the description); `CometDetectorSection.cs:20-50`; `AlarmSection.cs:22-27` (one line per type under "Type:").
- 1.8.2: `legacy/OniAccess/Widgets/SideScreenWalker.cs:803` (`CollapseRadioToggles`) made the door's toggles one picker with the requested state and the description (`:856`, `:895`); `legacy/OniAccess/Widgets/SideScreenOverrides.cs:2196-2239` made the Space Scanner one picker; `:194-265` did the same for the notifier type. Left and Right cycled them (`DetailsScreenHandler.cs:226-237`, `:279-296`).
- What the new code does: each option is its own line; Enter presses it; Left and Right do nothing.
- What the player hears differently: a door's state is no longer one line with its value; the player walks three lines to find the selected one. The owner's ruling covers only the Ice Maker and Water Cooler, and doors are among the most used side screens.
- Severity: differs.
- Suggested fix: put doors, the Space Scanner and the notifier type to the owner with the Ice Maker ruling, and restore a picker if the owner wants one.

7. A screen opened by a key no longer cuts off what is being spoken
- Area: F1 (screen manager and the speech rule).
- New code: `OniAccess/Screens/Screen.cs:141-152` speaks the screen's name as `SpeechKind.ScreenChange`, which queues; `OniAccess/UI/GraphNavigator.cs:407-411` speaks the first landing the same way.
- 1.8.2: `legacy/OniAccess/Handlers/BaseScreenHandler.cs:72-74` spoke the name with `SpeakInterrupt`; `parity-F1.md` line 66: "Opening a screen speaks its name, interrupting."
- What the new code does: pressing F12, a game screen hotkey, or Enter on a button that opens a dialog while a long readout is speaking queues the new screen's name and first line behind it.
- What the player loses: the immediate answer to the key that opened the screen. The end state's rule ("only speech that answers a key the player just pressed may interrupt") allows it; F1's report left it open and no ruling settles it.
- Severity: differs.
- Suggested fix: speak the name and the first landing as a key answer when a key was pressed in the frame or two before the screen appeared, or have the owner rule.

8. On the details screen, Tab and Ctrl+Tab with nowhere to go re-read the focused line
- Area: K2.
- New code: `OniAccess/Screens/Details/EntityDetailsScreen.cs:180-183` (`CycleTab`, one tab in the group) and `:198-201` (`CycleGroup`, one group) call `ReadFocused()` (`:207-215`); its comment refers to navigator behaviour that has since changed.
- 1.8.2: `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:570` and `:585` return silently.
- What the player hears differently: in the Actions group (always one tab), and in the side group when only Config shows, Tab repeats the current line. The owner's decision "Tab or Shift+Tab on a screen with one part says nothing, as 1.8.2" applies; K1's navigator follows it (`GraphNavigator.cs:644-645`), the details screen does not.
- Severity: differs.
- Suggested fix: return without speaking in both one-member cases.

9. The settings key acts on the settings screen even when another mod screen is on top
- Area: X1.
- New code: `OniAccess/Screens/ModMenu/SettingsScreen.cs:23-26` (open if closed, else close); help is at `Layers.Mod + 20` (`HelpScreen.cs:38`); the custom category manager is its own screen at `Layers.Mod + 10` with its own open flag (`OniAccess/Map/Scanner/Custom/CustomCategoryScreens.cs:23-34`).
- 1.8.2: `legacy/OniAccess/Input/KeyPoller.cs:66-71` pushed settings on top unless settings was the active handler, and F12 closed it only from settings itself (`legacy/OniAccess/Handlers/ConfigHandler.cs:129-136`).
- What the new code does: F12 with help open opens settings beneath help (open sound, no speech, help keeps focus); F12 inside the custom category manager closes settings beneath it and says "closed" while the manager stays open.
- What the player hears: "closed" with nothing closed, or an open sound with no screen; after that, Escape from the manager lands on whatever was under settings.
- Severity: differs.
- Suggested fix: have the settings key close the mod screens above settings as well, or open settings above them, so F12 always ends in settings or out of it.
- Confirmed by T1: over help, F12 said nothing and opened settings beneath help; inside the custom category manager, F12 said "closed", settings closed beneath it and the manager kept the focus.

10. The cluster map scanner no longer orders items by kind before distance
- Area: S7 (from the old suite's specification `ClusterSnapshotItemSortBySortKeyThenDistance`, `legacy/OniAccess.Tests/Program.cs:3278`).
- New code: `OniAccess/Screens/SpaceCosmetics/ClusterMap/ClusterScanner.cs:86-90` emits entities with no rank; `OniAccess/Map/Scanner/Core/ScanSnapshot.cs:263-275` sorts by rank (set only for search) and then distance.
- 1.8.2: entries carried `SortKey = (int)entity.Layer` (`ClusterScanNavigator.cs:217` at a3af04bf) and `ClusterScanSnapshot.CompareItems` sorted by it, then distance: All listed asteroids first, then rockets, POIs, payloads, meteors, debris.
- What the player hears differently: All on the cluster map mixes asteroids, rockets, POIs and meteors by distance. No ruling or Status line covers it.
- Severity: differs.
- Suggested fix: give cluster entries a rank from `EntityLayer`, so items sort by layer, then distance, or record the change as intended.

## Minor

11. While an input method is composing, a screen's own keys still act
- Area: F1 (input).
- New code: `OniAccess/UI/GraphNavigator.cs:445` holds back only the UI category while `Navigation.Composing()`; `OniAccess/Input/InputManager.cs:276-313` fires every other live action with no composition check.
- 1.8.2: `legacy/OniAccess/Handlers/BaseMenuHandler.cs:328-332` skipped every key of the screen while `Input.compositionString` was not empty (must-not-lose, "Menus and input").
- What the player hears differently: Space pressed to pick an input method candidate also pins a resource or paints the schedule.
- Severity: minor.
- Suggested fix: in `InputManager.Tick`, skip every action outside `InputCategory.Always` while a composition is under way and a menu is focused.

12. "Loading" is no longer spoken
- Area: F1 (screen manager).
- New code: `STRINGS.ONIACCESS.HANDLERS.LOADING` (`OniAccess/Strings/CommonStrings.cs:45`) has no user, and is on no D1 list.
- 1.8.2: `legacy/OniAccess/Handlers/BaselineHandler.cs:9, 22-24` said "Loading" whenever the baseline became the top handler, which included a scene change (`legacy/OniAccess/Handlers/HandlerStack.cs:93-107`); `parity-F1.md` lines 11 and 215.
- What the player loses: the cue that a load is under way after Load or Resume; the load is silent until "Colony View".
- Severity: minor.
- Suggested fix: speak `HANDLERS.LOADING` from `LoadGate.BeforeSceneLoad`, or put the string on D1's list if the owner lets it go.

13. Codex search no longer ranks articles ahead of categories
- Area: S6 (using F1's search grouping).
- New code: `OniAccess/Screens/Knowledge/CodexDatabaseScreen.cs:194, 207` make categories searchable by name; nothing groups the results, so categories and articles rank together.
- 1.8.2: `main:OniAccess/Handlers/Screens/Codex/CategoriesTab.cs:38, 179-182` set `_search.GroupOf` so every article came before every category; `parity-F1.md` line 96.
- What the player hears differently: a word that names a category and articles in it lands on the category first.
- Severity: minor.
- Suggested fix: add a leaf-before-group rank to the search and have the codex ask for it (`Screen.SearchGroupsByRoot` cannot express this).

14. Resetting all key bindings leaves focus on the reset button
- Area: K1 (the game's key bindings screen).
- New code: `OniAccess/Screens/Common/KeyBindingsScreen.cs:98-99`.
- 1.8.2: `legacy/OniAccess/Handlers/Screens/KeyBindingsHandler.cs:210-217` moved focus to the first binding row, then said "All bindings reset to defaults".
- What the player hears differently: the same line, but Up then reaches the last binding instead of the player starting on the first.
- Severity: minor.
- Suggested fix: focus the first row's id after the reset, as `Switch` does (`KeyBindingsScreen.cs:159-162`).

15. Deprecated Thermo Switch: the threshold screen's number field is not listed
- Area: S1 (`ThresholdSwitchSideScreen` on a `TemperatureControlledSwitch`, old saves only).
- New code: `OniAccess/Screens/Details/SideScreens/Sections/ThresholdSwitchSection.cs:28` declares the field only through `SliderWithField`, which `OniAccess/UI/Controls/GraphBuilderControls.cs:31-32, 93-95` drops when the slider is hidden; the game hides it for this building (game `ThresholdSwitchSideScreen.cs:114-126`, `TemperatureControlledSwitch.cs:68`).
- 1.8.2: the generic walker listed `numberInput` whether or not the slider showed (`legacy/OniAccess/Widgets/SideScreenWalker.cs:284`).
- What the player loses: the threshold line on that screen; the building's own Temperature Switch section still sets it.
- Severity: minor.
- Suggested fix: when the slider is not shown, declare the number field on its own.

16. A planted plot's subspecies is called unavailable
- Area: S2 (`PlanterSideScreen`).
- New code: `OniAccess/Screens/Details/SideScreens/Sections/PlanterSection.cs:46, 59-63` computes availability from the colony's seed count.
- 1.8.2: read the option's `MultiToggle` state (`legacy/OniAccess/Widgets/SideScreenWalker.cs:254-282`); the game shows only the chosen option on an occupied or ordered plot and forces it to selected and available (game `PlanterSideScreen.cs:240-246`).
- What the player hears differently: once the last seed of that subspecies is planted, "Name (0), selected, unavailable", which suggests something is wrong with the plant.
- Severity: minor.
- Suggested fix: treat the option as available while the plot has an occupant or an active request, as the game's `RefreshSubspeciesToggles` does.

17. Meteor Blaster ammunition screen does not read its header
- Area: S3 (`MissileSelectionSideScreen`).
- New code: `OniAccess/Screens/Details/SideScreens/Sections/MissileSelectionSection.cs:17-29` never reads `screen.headerLabel`; the sibling `ClusterLocationFilterSection.cs:19` does read its header.
- 1.8.2: the generic walker read every visible text, including the header ("Projectile Selection", `UI.UISIDESCREENS.MISSILESELECTIONSIDESCREEN.HEADER`).
- What the player loses: the line saying what the toggles choose.
- Severity: minor.
- Suggested fix: add `b.Line(screen.headerLabel)` before the rows, after checking in the game that it shows text (not sent to T1; minor).

18. The flight utility's duplicant dropdown says "Select Duplicant" twice when nobody is chosen
- Area: S3 (`ModuleFlightUtilitySideScreen`).
- New code: `OniAccess/Screens/Details/SideScreens/Sections/ModuleFlightUtilitySection.cs:49` uses `FLIGHT.SELECT_DUPLICANT` as the label, and `OniAccess/UI/Controls/GraphBuilderControls.cs:158` adds `selectedLabel` as the value, which the game sets to the same words when nobody is chosen (game `ModuleFlightUtilitySideScreen.cs:183, 218`).
- 1.8.2: `legacy/OniAccess/Widgets/SideScreenOverrides.cs:1658` spoke only `selectedLabel`.
- What the player hears differently: "Select Duplicant, Select Duplicant".
- Severity: minor.
- Suggested fix: pass a value that is null while `ChosenDuplicant` is null.

19. The Workshop reader gives a picture button with no text and no tooltip an empty name
- Area: S3 (Workshop side screens).
- New code: `OniAccess/Screens/Details/SideScreens/Workshop/WorkshopSideScreenSection.cs:84-86` declares the button with no label fallback; other control kinds fall back to the screen title (`:59`).
- 1.8.2: `legacy/OniAccess/Widgets/SideScreenWalker.cs:749-763` fell back to the screen title, then the object's name, and `:367-371` left out a button still without a label.
- What the player hears differently: a nameless "button" line on a mod screen with an icon-only button.
- Severity: minor.
- Suggested fix: give the button case the same title fallback as the other kinds.

20. The coordinate mode setting says "off", "append", "prepend" instead of "coordinates off" and so on
- Area: X1 (settings), in K3's `CursorSettings`.
- New code: `OniAccess/Map/Cursor/CursorSettings.cs:50-55` labels both the coordinate row and the rectangle size row with `CONFIG.MODE_*`; `TILE_CURSOR.COORD_OFF`, `COORD_APPEND`, `COORD_PREPEND` (`OniAccess/Strings/MapCursorStrings.cs:10-12`) are unused and on no D1 list.
- 1.8.2: `legacy/OniAccess/Handlers/ConfigHandler.cs:261-266` used the `COORD_*` words for the coordinate row.
- What the player hears differently: "Tile cursor coordinate mode, off" where 1.8.2 said "coordinates off".
- Severity: minor.
- Suggested fix: give the coordinate row its own choices with the `TILE_CURSOR.COORD_*` strings.

21. The update line can start its delay while a boot dialog covers the main menu
- Area: X1.
- New code: `OniAccess/Screens/ModMenu/UpdateAnnouncer.cs:31-33` starts the three seconds on `ScreenManager.ScreenActivated` for `MainMenuScreen`, focused or not.
- 1.8.2: `legacy/OniAccess/Updates/UpdateAnnouncer.cs:17-21` started only once the main menu was the top handler; `legacy-owners.md` line 505 asks for that check.
- What the player hears differently: the out-of-date line queued while reading a boot dialog, where the next key may cut it off.
- Severity: minor.
- Suggested fix: start the delay when `MainMenuScreen` has the focus.

22. Three new strings repeat a released string instead of reusing its key
- Area: strings (E1, S6, M1).
- New code: `OniAccess/Strings/EventsStrings.cs:62` `EVENTS.DEMOLIOR_DESTROYED` "Demolior destroyed" (released `DEMOLIOR.DESTROYED`); `OniAccess/Strings/KnowledgeStrings.cs:16` `RESEARCH.IN_QUEUE` "queued" (released `STATES.QUEUED`); `OniAccess/Strings/ToolsStrings.cs:125` `TOOLS.NO_FILTER` "no filter" (released `GLANCE.SETTING_FILTER_NONE`).
- Rule: "Reuse the existing key for an existing string."
- What the player hears differently: a translated player hears these words in English; the released keys still carry translations.
- Severity: minor.
- Suggested fix: point the call sites at the released keys.

23. Old tests that were to move and did not
- Area: F1 and M3 tests.
- `LogWarnRoutesToWarnFn`, `LogErrorRoutesToErrorFn`, `LogBackendSwapWorks` (`legacy/OniAccess.Tests/Program.cs:1512, 1522, 1532`): the routing is unchanged in `OniAccess/Util/LogHelper.cs:11-18` and untested. A `Log.Error` routed to the warning sink would silently stop errors ending the session.
- The eight UnionFind checks (`legacy/OniAccess.Tests/Program.cs:1610-1682`): UnionFind was replaced by the flood fill in `OniAccess/Map/Scanner/Sources/TileScan.cs:99-160` (`GridFlood`), which has no test (joining runs, keeping different keys apart, buffer reuse when the world size changes, `:133-135`).
- `MacOnlyEntryHiddenOnMac` and `MacOnlyEntryShownOnWindows` (`legacy/OniAccess.Tests/HelpEntryTests.cs`): nothing tests `AddBinding(..., onMac: false)`, which Alt+H uses (`OniAccess/Map/Extras/Bookmarks/NumberedBookmarks.cs:45`).
- Severity: minor (behaviour present, unpinned).
- Suggested fix: carry the log checks, and add `GridFlood` tests over `TestGrid` and an `onMac: false` binding test.

## Checked and clean

- Side screen registry: all 88 concrete side screen classes in the game are covered: 81 by their own section, `SpecialCargoBayClusterSideScreen` by its base's section, `MinionTodoSideScreen` by the Errands tab, 5 on the declared never-shown list with reasons true to the game source. No pending lines remain (the Printerceptor has its section). All four secondary screen classes have a reader. The registration test (`OniAccess.Tests/Details/SideScreenRegistrationTests.cs:36-41`) takes its list from the game's assembly.
- Strings: all 1,442 released keys are present with unchanged English (a parser calibrated on `main` gives zero differences); `strings_template.pot` is byte-identical to `main`; `strings-removed.txt` excuses nothing; `StringsKeyTests` lets nothing through without a reason. `RECEPTACLE.ITEM_COUNT` was fixed with a new singular key, so its translations survive. No hard-coded English passed to speech was found in a grep of the areas.
- Old suite: 225 of 236 moved checks present (the 11 missing are finding 23); of 131 specifications, 89 tested, 23 implemented without a dedicated test, 17 moot or superseded, 2 not implemented (findings 4 and 10).
- F1: screen finding quirks (main menu under the load screen, minion select off the stack, hidden-by-alpha tables, `SetActive` details screen, the outfit screens, the crash dialog in the host, the `Unhide` guard), the router (priority, rebind-safe lookup, key-up consumption, Command, Escape and mouse pass-through, blocked game actions), type-ahead (ranking, diacritics, several letters a frame, suppression on open, Escape clears), line review, four step sizes, the Mac modifier rules, the speech stack (gapless Mac voice, Macaw, voice by identifier, Tolk override, Prism marshalling, Control silences), translation loading, per-generation Harmony id, the toggle's "off" before stopping.
- K1: text entry, the prompt, dialogs, file name dialog, options readers, key bindings (apart from 14), press and set helpers, tooltip cleaning, hover sounds, the focus pointer, `MaterialSelectionPanel` and `FacadeSelectionPanel` readers, text links, `GraphSheet` features.
- K2: title line, tab availability and groups, first-line and empty-tab lines, all tabs (Status, Properties, Personality, Chores, Errands, Material, Blueprint, Actions), Backslash copy settings, Ctrl+B, secondary screens and their return, appearance descriptions, sky visibility, hex cell inventory, the storage expand rule, the Workshop hook.
- S1, S2, S3: every section compared with its 1.8.2 override or walker read and with the game class; no other gaps than findings 5, 6 and 15 to 19.
- X1: every 1.8.2 setting with its default, the import, rows and steps, type-ahead in settings, voice picker, rebinding, generated help with `MapInput.GameKeys`, the update check, the toggle's listing, the custom category row.

## Legacy files

F1:
- `legacy/OniAccess/ConfigManager.cs`, `ModConfig.cs`: reference; knowledge in `Settings/LegacyImport.cs`. Safe to delete.
- `legacy/OniAccess/Handlers/BaselineHandler.cs`: partly carried; "Loading" has no home (finding 12).
- `legacy/OniAccess/Handlers/BaseMenuHandler.cs`: partly carried; the input method rule is too broad on screens and missing for screen keys (findings 2 and 11).
- `legacy/OniAccess/Handlers/BaseScreenHandler.cs`: carried apart from the interrupting name (finding 7).
- `legacy/OniAccess/Handlers/ContextDetector.cs`, `HelpEntry.cs`, `NavTreeHandler.cs`, `legacy/OniAccess/Input/KeyPoller.cs`, `legacy/OniAccess/Navigation/NavMove.cs`, `NavTree.cs`, `legacy/OniAccess/Patches/ScreenLifecyclePatches.cs`, `legacy/OniAccess/Widgets/NavItem.cs`: fully carried. Safe to delete.
- `legacy/OniAccess/Handlers/Screens/TabbedScreenHandler.cs`, `legacy/OniAccess/Widgets/NavPosition.cs`, `NavRoles.cs`, `VerboseMeta.cs`, `WidgetSpeech.cs`: partly carried; the verbose tab position and grid word are missing (finding 4).
- `legacy/OniAccess/Handlers/Screens/MainMenuHandler.cs`, `PauseMenuHandler.cs`, `ErrorScreenHandler.cs`: passed to S4 and the host by ruling; carried there. Safe for F1.
- `legacy/OniAccess.Tests/NavTreeTests.cs`: carried as specifications. Safe to delete.
- `legacy/OniAccess.Tests/HelpEntryTests.cs`, `VerboseSpeechTests.cs`: partly carried (findings 23 and 4).
- `legacy/OniAccess.Tests/Program.cs`: F1's groups carried apart from the log checks (finding 23); other areas' groups are R1b's and R1c's to confirm.

K1:
- `legacy/OniAccess/Handlers/TextPromptHandler.cs`, `Screens/ConfirmDialogHandler.cs`, `Screens/FileNameDialogHandler.cs`, `Tiles/SearchInputHandler.cs`: fully carried. Safe to delete.
- `legacy/OniAccess/Handlers/Screens/KeyBindingsHandler.cs`: carried apart from finding 14.
- `legacy/OniAccess/Handlers/Screens/OptionsMenuHandler.cs`: reference; options were redesigned as typed readers. Safe to delete.
- `legacy/OniAccess/Widgets/ButtonWidget.cs`, `HierRefToggleWidget.cs`, `SliderWidget.cs`, `TextInputWidget.cs`, `ToggleWidget.cs`: reference; carried into `UI/Controls`, apart from Enter on a slider (finding 5). Safe to delete once 5 is fixed.

K2:
- `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs`: reference; carried apart from findings 5 and 8.
- `legacy/OniAccess/Handlers/Screens/Details/ActionsTab.cs`, `BlueprintTab.cs`, `ChoresTab.cs`, `CollapsiblePanelReader.cs`, `ConfigSideTab.cs`, `ErrandsSideTab.cs`, `MaterialTab.cs`, `PersonalityTab.cs`, `PropertiesTab.cs`, `StatusTab.cs`: fully carried (`StatusTab` apart from finding 3, which is K1's). Safe to delete.
- `legacy/OniAccess/Handlers/Screens/Details/DetailSection.cs`, `IDetailTab.cs`, `SectionMerger.cs`, `StubTab.cs`: dropped. Safe to delete.
- `legacy/OniAccess/Patches/SecondarySideScreenPatches.cs`, `legacy/OniAccess/Widgets/PriorityWidget.cs`: carried. Safe to delete.
- `legacy/OniAccess/Widgets/SideScreenWalker.cs`: reference; its generic knowledge is in S3's Workshop reader, apart from the button fallback (finding 19), and the door radio collapse (finding 6).

S1, S2, S3:
- `legacy/OniAccess/Widgets/SideScreenOverrides.cs`: reference; every method's game knowledge has a typed section, apart from the picker form of the door, Space Scanner and notifier (finding 6) and the duplicant dropdown's wording (finding 18).
- `legacy/OniAccess/Handlers/Screens/RecipeQueueHandler.cs`, `OwnablesSecondHandler.cs`, `AssignmentGroupControllerHandler.cs`, `SelectModuleHandler.cs`: fully carried. Safe to delete.
- `Patches/SideScreenPatches.cs` is already gone from `legacy/`: S1's toggle patch is in `PlayerControlledToggleSection.cs:40-45`, S2's search bar patch in `ItemSelectionLines.cs:76-81`, and the tree filter patch was dropped because the game no longer activates that field.

X1:
- `legacy/OniAccess/Config/ConfigItem.cs`, `Handlers/HelpHandler.cs`, `Handlers/VoicePickerHandler.cs`: fully carried. Safe to delete.
- `legacy/OniAccess/Handlers/ConfigHandler.cs`: carried apart from the coordinate words (finding 20).
- `legacy/OniAccess/Updates/UpdateAnnouncer.cs`: partly carried; the trigger differs (finding 21).

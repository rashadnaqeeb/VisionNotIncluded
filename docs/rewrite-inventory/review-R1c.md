# Review R1c: parity of the full-screen screens

Reviewed at `rewrite` d5ce2fdf (after S7's Home and End follow-up). Areas: S4 (front end), S5 (management), S6 (research, skills, codex), S7 (space and cosmetics), and the game screens no thread claimed. Every line of `parity-S4.md` to `parity-S7.md` was looked up in the new code, each area's part of `rewrite-must-not-lose.md` was checked, and the legacy files of these areas were classed. Rulings, the plan's Status notes and the known items in the brief are not reported.

Summary: 1 lost, 10 differs, 14 minor. Nothing large is gone. The project rules hold in all four areas apart from findings 19 and 24.

## Lost

### 1. Vitals: Enter on a vital's cell says nothing

- Area: S5, vitals table.
- New: `OniAccess/Screens/Management/VitalsScreen.cs:106-118` puts the "focused" answer (`StateText`) only on the name cell; `OniAccess/UI/GraphSheet.cs:231-236` (`EmitCell`) copies the name cell's `OnActivate` to the other cells but not its `StateText`. The table opens on the first vital, Stress (`VitalsScreen.cs:96`), and the cursor jump is silent (line 115).
- 1.8.2: Enter from any column selected and focused the duplicant and said "focused" (`main:OniAccess/Handlers/Screens/VitalsScreenHandler.cs:236-245`).
- Player: Enter on the opening cell selects the duplicant and moves the camera and cursor without a word, or reads a changed stress value; "focused" is heard only from the name column.
- Severity: lost.
- Fix: have `GraphSheet.EmitCell` carry the primary's `StateText` with its `OnActivate` (K1's file), or set it on each vital cell.
- Needs T1 (request 1, step 1).

## Differs

### 2. Cluster map: a destination pick made with the map already open leaves the map open

- Area: S7, cluster map destination mode.
- New: `OniAccess/Screens/SpaceCosmetics/ClusterMap/ClusterMapView.cs:336-344` (`DestinationMode.Starting`) and `:408-411` (the prefix) never set `m_closeOnSelect`; `_returnTo` and `DetailsReturn.KeepPlace` are armed only when the map was closed.
- 1.8.2: `legacy/OniAccess/Patches/ScreenLifecyclePatches.cs:451-461` forced `m_closeOnSelect` true when the mode began on an open map, so the pick closed the map and returned to the side screen. Recorded in `rewrite-must-not-lose.md:285`.
- New behaviour: the game's `SelectHex` ends in `SetMode(Default)` (game `ClusterMapScreen.cs:696-703`) and the map stays open; the map drops a layer (`ClusterMapView.cs:37`) so the details screen beside it takes focus with nothing keeping its place.
- Player: after "destination set, N hexes" the map is still open under the details screen, and where focus lands is not decided by any code.
- Severity: differs.
- Fix: force `m_closeOnSelect` in the prefix when `map.IsScreenActive()`, as 1.8.2 did, or rule that the game's behaviour stands and arm `KeepPlace` for this case too.
- Needs T1 (request 2).

### 3. Supply closet pages and the printerceptor: Escape on Details leaves the page

- Area: S7, inventory, wardrobe, Duplicants browser, printerceptor.
- New: these are `GameScreen`s (`OniAccess/Screens/GameScreen.cs:55-56`, `BackGoesToGame`) with no Back action of their own: `Closet/ClosetPagesScreen.cs:17-18`, `Closet/InventoryPage.cs:25-30`, `Closet/WardrobePage.cs:25-28`, `Closet/DuplicantsPage.cs:21-24`, `Printerceptor/PrinterceptorChoiceScreen.cs:26-45`.
- 1.8.2: Escape (and Tab) on Details went back to the list on the same entry: `legacy/OniAccess/Handlers/Screens/Inventory/InventoryScreenHandler.cs:64-90`, `Outfits/OutfitBrowserHandler.cs:68-75`, `Outfits/MinionBrowserHandler.cs:55-110`, `PrinterceptorScreenHandler.cs:50-75`. In the printerceptor, Tab on a catalog entry opened that entry's details.
- New behaviour: Escape on Details pops the whole page back to the supply closet hub, or closes the printerceptor. In the inventory, Tab from Details wraps to Categories, not the gallery. In the printerceptor, Tab from the catalog shows the entry the game had selected, not the one under focus.
- Player: after reading one blueprint, Escape throws them out to the hub and they must find their place again; the printerceptor's details may describe a different entry from the one they were on.
- Severity: differs.
- Fix: on the Details stop, register a Back that returns focus to the list stop on the selected entry; in the printerceptor, press the focused entry's toggle before Tab shows Details.
- Needs T1 (request 1, step 6).

### 4. Codex: Escape on the content part closes the database

- Area: S6, codex.
- New: `OniAccess/Screens/Knowledge/CodexDatabaseScreen.cs` binds only Tab and Shift+Tab to the return (lines 50-58); Escape goes to the game through `GameScreen.BackGoesToGame` (`OniAccess/Screens/GameScreen.cs:56`).
- 1.8.2: Escape on the content tab went to Categories on the article being read (`main:OniAccess/Handlers/Screens/Codex/CodexScreenHandler.cs:68-76`). Parity line 143.
- Player: Escape after reading an article closes the database and loses their place in the categories. The provisional ruling covers only Escape inside the link list.
- Severity: differs.
- Fix: a Back action that calls `RevealArticle()` while the content part has focus, leaving Escape to the game on Categories.
- Needs T1 (request 1, step 3).

### 5. Duplicant selection: Escape in a slot is silent

- Area: S4, `MinionSelectScreen`.
- New: `OniAccess/Screens/FrontEnd/DuplicantSelectionScreen.cs:26` passes Escape to the game, whose `MinionSelectScreen.OnPressBack` only ends a name edit (game `MinionSelectScreen.cs:210-220`).
- 1.8.2: Escape on a duplicant slot went back to the colony part and spoke its first line (`legacy/OniAccess/Handlers/Screens/MinionSelectHandler.cs:762-779`).
- Player: silence where 1.8.2 said "Colony name, {name}". Tab still reaches the colony part.
- Severity: differs.
- Fix: a Back action that, from a slot part, focuses the colony part; Escape on the colony part stays the game's.
- Needs T1 (request 1, step 7).

### 6. Duplicant selection: Shuffle name leaves the player in a text edit

- Area: S4.
- New: `OniAccess/Screens/FrontEnd/OfferControls.cs:143-160` presses edit, then random name; the game's `EditableTitleBar.GenerateRandomName` (game `EditableTitleBar.cs:114-126`) reopens the input field and the mod starts an edit on it.
- 1.8.2: Shuffle spoke the new name and focus stayed on the button (`legacy/OniAccess/Handlers/Screens/MinionSelectHandler.cs:562-567, 606-612`).
- Player: after Shuffle, Up and Down go to the edit; a second Shuffle needs Enter or Escape first. The ruling "Shuffle name is offered only while renaming" settles where the line is, not this.
- Severity: differs.
- Fix: end the edit with the game's end-of-edit straight after the shuffle and answer the new name, or record the change.
- Needs T1 (request 1, step 7).

### 7. Management tables: the sort is the game's and persists

- Area: S5, priorities, vitals, consumables.
- New: header cells press the game's sort toggles (`OniAccess/Screens/Management/DupeTables.cs:132-136, 198-205`; `PrioritiesScreen.cs:183-186`; `VitalsScreen.cs:73-74`; `ConsumablesScreen.cs:52-55`). The game never resets its sort on show (game `TableScreen.cs:127-144`), a priority column only flips direction (game `JobsTableScreen.cs:272-313`), and ties are not broken by name (`TableScreen.SortRows`).
- 1.8.2: the sort was cleared on every open (`legacy/OniAccess/Handlers/BaseTableHandler.cs:216-219`); each column cycled high, low, cleared (`:440-461`); disabled duplicants stayed last and ties sorted by name (`legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:70-83`).
- Player: a table reopens in the order last left, without saying so; a priority sort cannot be cleared; in low-to-high order the duplicants who cannot do the errand come first.
- Severity: differs. Pressing the game's toggle is right under the rules; the three consequences have no ruling.
- Fix: a ruling; if 1.8.2's reset is wanted, press the active toggle until it clears when the table opens.

### 8. Priorities: Ctrl+Up and Ctrl+Down on a column ignore the world filter

- Area: S5.
- New: `OniAccess/Screens/Management/PrioritiesScreen.cs:319-332` steps every row in `view.rows`.
- 1.8.2: stepped only the rows the Tab world filter showed (`legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:390-410` over rows cut by `BaseTableHandler.cs:144, 159-170`).
- Player: with the filter on one asteroid, the key changes that errand for every duplicant on every asteroid.
- Severity: differs.
- Fix: step only the rows the current filter shows (`DupeTables.Rows` with `Shows`), plus the default row.

### 9. SpriteListDialogScreen (save upgrade warnings) has no reader

- Area: unclaimed screen (front end; S4 would be the natural owner).
- Game: loading a save older than save version 7.33 runs `SaveUpgradeWarning.OnLoad` (game `SaveUpgradeWarning.cs:40-60`), which opens one `SpriteListDialogScreen` per upgrade (`:104-106`, `:184-186`, `:197-199`, `:210-212`), stacked. It is a `KModalScreen` (`SpriteListDialogScreen.cs:46-49`); Escape closes it (`:51-55`).
- 1.8.2: nothing read it either (no mention in `legacy/`).
- New: nothing reads it; there is no generic modal reader, so the map stands aside under it (`OniAccess/Screens/ScreenManager.cs:256-265, 302-305`) and a warning is logged.
- Player: a returning player loading a pre-U50 colony hears silence after the load, the map keys do nothing, and the list of game changes is never heard. Escape is the way out, but nothing says so.
- Severity: differs (1.8.2 did not read it), noted because the mod looks hung.
- Fix: a `GameScreen<SpriteListDialogScreen>` in `Screens/Common` reading `titleText`, `popupMessage`, the rows under `listPanel`, and the buttons under `buttonPanel`.
- Needs T1 (request 1, step 8).

### 10. OldVersionMessageScreen has no reader

- Area: unclaimed screen (front end).
- Game: shown at the main menu when running from Steam's previous-update branch (game `MainMenu.cs:175-177`), which players choose to keep mods working after an update. Modal; body text and three buttons (`OldVersionMessageScreen.cs:20-33`).
- 1.8.2: not read.
- New: not read; the main menu stands aside under it.
- Player: a silent, unresponsive main menu at launch on that branch.
- Severity: differs (rare path).
- Fix: a small reader for `bodyText` and the confirm, forum and quit buttons.

### 11. Colony settings: a toggle row's answer lost its label and tooltip

- Area: S4, destination screen's settings panel.
- New: `OniAccess/Screens/FrontEnd/CustomizeParts.cs:89-93, 222-228`: a `Switch` with `announceOnActivate: false`, so only the live watch's changed part is spoken.
- 1.8.2: Enter spoke "label, new state, toggle tooltip" (`legacy/OniAccess/Handlers/Screens/ColonySetupHandler.cs:1190-1207`).
- Player: only "Enabled" or "Disabled"; the game's tooltip for the new state, which says what it does, is heard only by moving off and back.
- Severity: differs.
- Fix: when the state settles after a press, speak the state followed by `ToggleToolTip`.
- Needs T1 (request 1, step 7).

## Minor

### 12. Printing pod: cancelling Reject All lands on Reject All

- Area: S4. New: `OniAccess/Screens/FrontEnd/PrintingPodScreen.cs:107-113` returns focus to the pressing line. 1.8.2 spoke the offer's name (`legacy/OniAccess/Handlers/Screens/ImmigrantScreenHandler.cs:394-410, 419-423`). Player hears "Reject All" instead of the offer. Fix: record it as intended (it is the general return rule), or focus the offer's first line.

### 13. Main menu: the Buttons part has no name

- Area: S4. New: `OniAccess/Screens/FrontEnd/MainMenuScreen.cs:19` opens the part without `PushContext`, while DLC (line 29) and News (line 35) push theirs. 1.8.2 said "Buttons" on the switch (`legacy/OniAccess/Handlers/Screens/MainMenuHandler.cs:232-242`). Shift+Tab from DLC gives the first button with no part name. Fix: push `PANELS.BUTTONS` (`OniAccess/Strings/FrontEndStrings.cs:14`, now unused).

### 14. Schedule options: Left no longer closes them

- Area: S5. New: `OniAccess/Screens/Management/SchedulesScreen.cs:336-359`, a flat child screen closed only by Escape. 1.8.2 closed it with Left or Escape and read the cell (`legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:203-214`). Fix: register Left as the options screen's Back.

### 15. Research queue: Enter on the banked points row is silent

- Area: S6. New: `OniAccess/Screens/Knowledge/ResearchTreeScreen.cs:106-107`, a text node with no action. 1.8.2 clicked and read the row again (`legacy/OniAccess/Handlers/Screens/Research/QueueTab.cs:99-103`). Fix: an action that reads the row, or accept it.

### 16. Skills: duplicants listed in the game's row order, not by name

- Area: S6. New: `OniAccess/Screens/Knowledge/SkillsTreeScreen.cs:93` walks `view.sortableRows`, which the game builds world by world and sorts by its last toggle (game `SkillsScreen.cs:1150-1196`). 1.8.2 sorted by name, stored last (`legacy/OniAccess/Handlers/Screens/Skills/DupeTab.cs:104`). On a Spaced Out save the list is grouped by world with no world spoken. Fix: speak the world as a heading, or sort by name.

### 17. Research and skills trees: Up and Down do not wrap, though the comment says they do

- Area: S6. New: `OniAccess/Screens/Knowledge/TierGrid.cs:16-17` says they go round; `Nearest` (lines 120-124) returns null at the ends and no edge is wired (lines 115-116). Against the ruling that menus wrap. Fix: wire the ends round with the wrap sound, or correct the comment. Needs T1 (request 1, step 4).

### 18. Cluster map scanner: items ordered by distance only, no longer by kind first

- Area: S7. New: `OniAccess/Screens/SpaceCosmetics/ClusterMap/ClusterScanner.cs:108-123` sets no rank, so `OniAccess/Map/Scanner/Core/ScanSnapshot.cs:263-276` sorts by distance alone. 1.8.2 sorted by entity layer, then distance (`v1.8.2:ClusterScanNavigator.cs:217`, `ClusterScanSnapshot.cs:74, 92, 105-111`; parity line 71). In All, asteroids, rockets, points of interest and meteors are mixed. Fix: give each item a rank from its layer.

### 19. Research queue: cancel fails silently when the game has no entry

- Area: S6, rule "no silent failures". New: `OniAccess/Screens/Knowledge/ResearchTreeScreen.cs:122` returns with no log; `Select` in the same file logs `Log.Error` for the same case (lines 197-199). Fix: `Log.Error` there too.

### 20. Outfit designer: type-ahead only searches the open slot

- Area: S7. New: `OniAccess/Screens/SpaceCosmetics/Closet/DesignerPage.cs:41, 87`. 1.8.2 searched every item of every slot (`legacy/OniAccess/Handlers/Screens/Outfits/OutfitDesignerHandler.cs:29-45`; parity line 162). Typing a hat's name with Top open finds nothing. Fix: let the Slots stop be found by the names of the items each slot offers, or record the change.

### 21. Base game starmap: Enter on a detail line no longer toggles analysis

- Area: S7. New: `OniAccess/Screens/SpaceCosmetics/Starmap/BaseStarmapScreen.cs:202-207`; only the analyze button (`:194-195`) acts. 1.8.2 toggled analysis from any section line (`legacy/OniAccess/Handlers/Screens/Starmap/DestinationDetailsTab.cs:88-98`; parity line 111). Fix: record the change, or give the lines the analyze button's press.

### 22. Cluster map entity picker: no "closed", and the return omits "Starmap"

- Area: S7. New: `ClusterMapView.cs:288-291, 58-61`. 1.8.2 said "closed", then "Starmap" and the hex (`legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterEntityPickerHandler.cs:61-69`, `v1.8.2:ClusterMapHandler.cs:114-117`). Only the hex is heard. Fix: none needed unless the wording is wanted back.

### 23. Strings: three unused keys missing from D1's list

- Area: S4. `HANDLERS.PAUSE_MENU` (`OniAccess/Strings/CommonStrings.cs:48`; the pause menu now says the game's "PAUSED" and the coordinates, `PauseMenuScreen.cs:21`), `PANELS.BUTTONS` (finding 13), `BUTTONS.TOGGLE_ALL` (`CommonStrings.cs:206`; the mods screen reads the game's label). None is in S4's "unused now" note. Fix: add them to D1's list, or reuse `PANELS.BUTTONS`.

### 24. Two rule notes for R2

- `OniAccess/Screens/FrontEnd/VideoDescriptions.cs` was added as a new file in f3bc872e and the legacy file deleted, not carried with `git mv`; its content (119 clips, timings, `D.*` keys) matches `main` exactly, so no key changed, but `git log --follow` stops there.
- `OniAccess/Screens/Management/ColonyMapKeys.cs:63-83`: when the sidebar panel is hidden, Shift+D and Shift+I call `AllDiagnosticsScreen.Instance.Show(true)` and `AllResourcesScreen.Instance.Show(true)` directly, which is on no allowed list (it is what the panel's see-all toggle runs, minus its sound).

### 25. LoadingOverlay fills the "no screen covers" warning

- Area: unclaimed. `LoadingOverlay` (game `MainMenu.cs:481`, `SaveLoader.cs:1431`) is modal with nothing to read, so `ScreenManager` logs "No screen covers the game's modal LoadingOverlay" once a session. No effect on play; it is noise in a warning meant to flag real gaps. Fix: an empty screen or an exclusion for it.

## Requests sent to T1

- Request 1, base game, fixture-midgame (and the main menu): vitals Enter (finding 1), codex Escape (4), research tree Up at tier 1 (17), the daily report title on reopening (a doubt, not a finding: `DailyReportScreen.cs:47-52` reads the title label before the game's first `ScreenUpdate` may have rewritten it to today), the supply closet's Escape from Details (3), a new game's duplicant selection and settings toggle (5, 6, 11), and a save upgrade dialog raised by eval (9).
- Request 2, Spaced Out, fixture-spacedout-dlc: a destination pick started with the cluster map already open (2).

## Must-not-lose, by area

- Front end and screen finding (S4): every quirk is handled or no longer applies. Prefab text is read parsed in one place; the cluster readout, the arrows' reroll and clamp, late setting refreshes, toggles that settle a frame later, story wording, character containers, care packages, the reject labels, saves (migration first, newest and auto-save, the quiet activation behind the main menu), the DLC logos (now matched by sprite), mod rebuilds by static id, video descriptions, world generation every 25 percent, late event text, the pause coordinates and copy button, and the `KModalButtonMenu.Unhide` guard (`FrontEndPatches.cs:11-18`). The `CustomizeClose` tab reset no longer applies: tabs are pressed through `menuTabs`.
- Management (S5): every quirk is handled. `InsertTimetable` and `RemoveTimetable` are no longer called (the row's buttons are pressed); pins press `PinToggle`; the reorder event's reflection carries its reason and `Log.Error`.
- Research, skills and codex (S6): every quirk is handled. The codex `ChangeArticle` patch is replaced by comparing the game's current history entry each frame, which also fixes 1.8.2's jump to the top on an unlock.
- Space and cosmetics (S7): every quirk is handled except line 285 (finding 2). Line 286 no longer applies: the stuck Escape came from the mod forcing the flag. Lines 289 and 291 no longer apply: Escape is the navigator's own and the outfit-type picker presses the game's buttons.

## Game screens a player can reach, and what reads them

Every KScreen subclass in the game (225) and the dialog-like non-KScreens were checked. There is no generic reader for an unregistered modal; an unread one silences the mod under it. Screens that read nothing are findings 9, 10 and 25. Also:

- `PatchNotesScreen`: 1.8.2 read it (`legacy/OniAccess/Handlers/ContextDetector.cs:228-232`), the new mod does not, but the game never shows it (`PatchNotesScreen.ShouldShowScreen()` returns false, game `PatchNotesScreen.cs:48-51`). Not a loss.
- Debug panels behind `debug_enable.txt` (paint element, element menu, template paste, debug overlays): not read, as in 1.8.2. The sandbox parameter menu is read (`OniAccess/Map/Tools/SandboxParameters.cs`).
- Not reachable in normal play: `DLCBetaMessageScreen`, `HealthyGameMessageScreen` (both destroy themselves), `ControlsScreen` (its action has no binding), `ModErrorsScreen`, `InspectSaveScreen`, `ScenariosMenu`, `SubSpeciesInfoScreen`, `ComicViewer`, `RailModUploadScreen`, `ClippyPanel`, `CrewJobsScreen`, `CrewRationsScreen`, `DemoOverScreen`.

Read, by mod file:

- Front end: `MainMenu` (`FrontEnd/MainMenuScreen.cs`), `PauseScreen` (`PauseMenuScreen.cs`), `LoadScreen` with the migration panel (`SaveLoadScreen.cs`), `SaveScreen` (`SaveGameScreen.cs`), `ModsScreen` (`ModsMenuScreen.cs`), `LanguageOptionsScreen` (`TranslationsScreen.cs`), `VideoScreen` (`VideoPlayerScreen.cs`), `WattsonMessage`, `StoryMessageScreen`, `EventInfoScreen` (`MessageScreens.cs`), `MessageDialogFrame` (`MessageDialogScreen.cs`), `MinionSelectScreen` (`DuplicantSelectionScreen.cs`), `ImmigrantScreen` (`PrintingPodScreen.cs`), `ModeSelectScreen` and `ClusterCategorySelectionScreen` (`GameModeScreens.cs`), `ColonyDestinationSelectScreen` (`DestinationScreen.cs`), `WorldGenScreen` (`WorldGenProgress.cs`).
- Dialogs and options: `ConfirmDialogScreen`, `CustomizableDialogScreen`, `InfoDialogScreen` (`Common/ConfirmDialogScreen.cs`), `FileNameDialog` (`Common/FileNameDialogReader.cs`), `GameOverScreen` and `VictoryScreen` (`Common/EndOfColonyScreens.cs`), `InputBindingsScreen` (`Common/KeyBindingsScreen.cs`), the options screens, feedback and credits (`Common/Options/`), `ReportErrorDialog` (host, `OniAccess/CrashDialog/CrashDialogReader.cs`).
- Management and knowledge: `JobsTableScreen`, `VitalsTableScreen`, `ConsumablesTableScreen`, `ReportScreen`, `RetiredColonyInfoScreen`, `AllDiagnosticsScreen`, `AllResourcesScreen`, `ScheduleScreen` (`Screens/Management/`); `ResearchScreen`, `SkillsScreen`, `CodexScreen` (`Screens/Knowledge/`).
- Space and cosmetics: `StarmapScreen`, `ClusterMapScreen`, `PrinterceptorScreen`, `LockerMenuScreen`, `LockerNavigator` with its outfit, designer, duplicant and joy response pages, `KleiInventoryScreen`, `BarterConfirmationScreen`, `KleiItemDropScreen` (`Screens/SpaceCosmetics/`).
- Details and HUD: `DetailsScreen` and its secondary screens (`Screens/Details/`), `UserMenuScreen` (Actions tab), `PriorityScreen` (where it appears), the plan and build menus (`Map/Building/`), `ToolMenu` and `SandboxToolParameterMenu` (`Map/Tools/`), `NotificationScreen` (`Events/Notifications/NotificationMenu.cs`), `WorldSelector` (`Map/Cursor/WorldListScreen.cs`), the pinned resources and diagnostics panels (`ColonyMapKeys.cs`), overlays and the top bar through the map's own keys.

## Legacy files of these areas

S4:
- Safe to delete: `Handlers/Screens/PauseMenuHandler.cs`, `EventInfoHandler.cs`, `ModsHandler.cs`, `SaveLoadHandler.cs`, `SaveScreenHandler.cs`, `StoryMessageHandler.cs`, `TranslationHandler.cs`, `VideoScreenHandler.cs`, `WattsonMessageHandler.cs`, `WorldGenHandler.cs`, `Widgets/CharacterWidgetBuilder.cs` (once K2 and S7 confirm they no longer cite it), `Handlers/Notifications/MessageDialogFrameHandler.cs`.
- Partly carried: `Handlers/Screens/MainMenuHandler.cs` (finding 13), `ColonySetupHandler.cs` (finding 11), `MinionSelectHandler.cs` (findings 5 and 6).
- Safe once finding 12 is settled: `ImmigrantScreenHandler.cs`.
- Reference only: `Handlers/Screens/ErrorScreenHandler.cs` (now F1's host reader), `Patches/ScreenLifecyclePatches.cs` (S4's hooks are done; S7's destination hook is finding 2).

S5:
- Safe to delete: `Handlers/Screens/ConsumablesScreenHandler.cs`, `ColonySummaryHandler.cs`, `DiagnosticBrowserHandler.cs`, `ScheduleScreenHandler.cs` (dropped as ruled), `Schedule/DupesTab.cs`, `Handlers/Resources/ResourceBrowserHandler.cs`, `ResourceInstanceHandler.cs`.
- Partly carried: `Handlers/BaseTableHandler.cs` and `Handlers/Screens/PriorityScreenHandler.cs` (findings 7 and 8), `Handlers/Screens/Schedule/SchedulesTab.cs` (finding 14).
- `Handlers/Tiles/TileCursorHandler.cs`: S5's four methods are carried in `ColonyMapKeys.cs`; the rest belongs to other threads.

S6:
- Safe to delete: `Handlers/Screens/ResearchScreenHandler.cs`, `SkillsScreenHandler.cs`, `Research/BrowseTab.cs`, `Research/TreeTab.cs`, `Skills/DupeTab.cs` (finding 16 aside), `Skills/SkillsTab.cs`, `Skills/TreeTab.cs`.
- Safe once finding 15 is settled: `Research/QueueTab.cs`.

S7:
- Safe to delete: `Handlers/Screens/LockerMenuHandler.cs`, `PrinterceptorCatalogTab.cs`, `PrinterceptorDetailsTab.cs`, `StarmapScreenHandler.cs`, `ClusterMap/ClusterEntityPickerHandler.cs`, `Inventory/BarterConfirmationHandler.cs`, `Inventory/GalleryTab.cs`, `Outfits/JoyResponseDesignerHandler.cs`, `Outfits/MinionDetailTab.cs`, `Outfits/MinionDupeListTab.cs`, `Outfits/OutfitDetailTab.cs`, `Outfits/OutfitGalleryTab.cs`, `Starmap/DestinationsTab.cs`, `Starmap/RocketsTab.cs`.
- Partly carried: `ClusterMap/ClusterMapHandler.cs` (finding 2), `PrinterceptorScreenHandler.cs`, `Inventory/DetailTab.cs`, `Inventory/InventoryScreenHandler.cs`, `Outfits/MinionBrowserHandler.cs`, `Outfits/OutfitBrowserHandler.cs` (finding 3), `Outfits/OutfitDesignerHandler.cs` (finding 20), `Starmap/DestinationDetailsTab.cs` (finding 21).
- Already carried with `git mv`: the cluster map's helpers (the layer ordering of `ClusterScanSnapshot` is finding 18), `InventoryHelper`, `OutfitHelper`, `StarmapHelper`, `KleiItemDropHandler`.

# Mod strings by owner

Every `LocString` class under `STRINGS.ONIACCESS` in `legacy/OniAccess/OniAccessStrings.cs`, mapped to the thread whose strings file it should live in. F1 splits the file into one file per area as `partial` classes, which changes no key. No key is renamed and no English is changed here.

## Totals

- 1,442 strings (`public static LocString` fields), matching the plan's figure.
- 107 nested classes under `ONIACCESS`, at most three levels below it (`VIDEO.DESCRIPTIONS.<video>`). `ONIACCESS` itself holds no strings directly.
- 10 strings that nothing in `legacy/` uses (listed at the end).

Strings per owner thread, after the splits below:

- F1: 49
- K1: 33
- K2: 170
- K3: 189
- S1: 0
- S2: 22
- S3: 17
- S4: 157
- S5: 113
- S6: 91
- S7: 110
- M1: 101
- M2: 64
- M3: 120
- M4: 116
- E1: 28
- X1: 62
- A1: 0

## How I mapped them

- Each class's strings and line numbers were parsed from `legacy/OniAccess/OniAccessStrings.cs`.
- Uses were found by searching `legacy/OniAccess/`, `legacy/OniAccess.Tests/` and the host (`OniAccess/`) for `STRINGS.ONIACCESS.<path>.<KEY>`, for the alias `using D = STRINGS.ONIACCESS.VIDEO.DESCRIPTIONS;` (`legacy/OniAccess/Handlers/Screens/VideoDescriptions.cs:3`), and for the run-time key lookups described under "Run-time key lookups". No file uses `using STRINGS;` to reach `ONIACCESS` unqualified. The host uses no `ONIACCESS` string.
- A class goes to one thread when its strings serve one area, even if a few other files borrow from it. Those are listed under "Shared strings".
- A class is split only where members are used by a different area and no other. The split classes list every member and its owner.
- Side screen strings go to S1, S2 or S3 by the `SideScreenOverrides` walk method that uses them. Which family takes which side screen class follows `side-screens.md`.

## F1 Foundation

- `STRINGS.ONIACCESS.SPRITES`: 3. `Speech/TextFilter.cs`.
- `STRINGS.ONIACCESS.SEARCH`: 2. `Handlers/TypeAheadSearch.cs`, `Handlers/BaseMenuHandler.cs`. Shared: `NO_MATCH` is also spoken by the scanners (`Handlers/Tiles/Scanner/ScannerNavigator.cs`, `Handlers/Screens/ClusterMap/ClusterScanNavigator.cs`).
- `STRINGS.ONIACCESS.TABLE`: 9. `Handlers/BaseTableHandler.cs`. Shared: `STORED` is also used by `Handlers/Screens/Skills/SkillsHelper.cs` (S6).
- `STRINGS.ONIACCESS.VERBOSE`: 13. `Widgets/VerboseMeta.cs`, `Widgets/WidgetSpeech.cs`, `Verbosity.cs`, `Handlers/BaseTableHandler.cs`. Shared: `GRID` is used by `Handlers/Screens/Schedule/SchedulesTab.cs` (S5).
- Members of split classes: `SPEECH` 2, `HANDLERS` 2, `HELP` 17, `TOOLTIP` 1 (see "Split classes").

## K1 Controls

- `STRINGS.ONIACCESS.TEXT_EDIT`: 6. `Input/TextEditHelper.cs`.
- `STRINGS.ONIACCESS.KEY_BINDINGS`: 4. `Handlers/Screens/KeyBindingsHandler.cs`.
- Members of split classes: `HANDLERS` 6 (options and key bindings), `STATES` 16 (control states), `FABRICATOR` 1 (`UNAVAILABLE`).

## K2 Details framework

- `STRINGS.ONIACCESS.DETAILS.PATHING_DESC`: 20. `Handlers/Screens/Details/PropertiesTab.cs`.
- `STRINGS.ONIACCESS.DUPE_DESCRIPTIONS`: 53. Looked up by key at run time from `Handlers/Screens/Details/PersonalityTab.cs:69`, `Widgets/CharacterWidgetBuilder.cs:205` and `Handlers/Screens/Outfits/MinionDupeListTab.cs:113`. Shared with S4 (duplicant selection, printing pod) and S7 (duplicant browser); K2 is proposed because the details screen's personality tab is its main reader.
- `STRINGS.ONIACCESS.CRITTER_DESCRIPTIONS`: 60. Looked up by key at run time from `Handlers/Screens/Details/PropertiesTab.cs:161`.
- Members of split classes: `HANDLERS` 1, `HELP` 2, `INFO` 1, `DETAILS` 33.

## K3 Map core

- `STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP`: 9. `Handlers/Tiles/TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.TEMPERATURE`: 3. `Handlers/Tiles/Sections/TemperatureWarnings.cs`, `TemperatureSection.cs`.
- `STRINGS.ONIACCESS.SKIP`: 7. `Handlers/Tiles/Skip/SkipEngine.cs`, `Handlers/Tiles/TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.COLORS`: 52. `Widgets/ColorNameUtil.cs`, the Pixel Pack colour names. Shared with the side screen family that takes `PixelPackSideScreen` (S3), since `ColorNameUtil` serves both the tile readout (`Handlers/Tiles/Sections/BuildingSection.cs:942`) and that side screen (`Widgets/SideScreenOverrides.cs:64`).
- Members of split classes: `HANDLERS` 2, `HELP` 6, `STATES` 1, `TILE_CURSOR` 9, `TOOLTIP` 1, `GLANCE` 83, `SCANNER` 11, `PIXEL_PACK` 2, `WORLD_SELECTOR` 3.

## S1 Side screens one

- None. S1's side screens use shared strings only, such as `STATES`.

## S2 Side screens two

- `STRINGS.ONIACCESS.RECIPE`: 2. `Handlers/Screens/RecipeQueueHandler.cs`.
- `STRINGS.ONIACCESS.RECEPTACLE`: 3. `Widgets/SideScreenOverrides.cs` (`WalkSingleItemSelection`, `WalkPlanter`), `Widgets/SideScreenWalker.cs`.
- `STRINGS.ONIACCESS.ACCESS_CONTROL`: 11. `Widgets/SideScreenOverrides.cs` (`WalkAccessControl` and its helpers).
- Members of split classes: `HELP` 1 (`CYCLE_RECIPE`), `FABRICATOR` 3, `SIDESCREENS` 2.

## S3 Side screens three

- `STRINGS.ONIACCESS.CREW_SCREEN`: 2. `Handlers/Screens/AssignmentGroupControllerHandler.cs`, which reads `AssignmentGroupControllerSideScreen` (`AssignmentGroupControllerHandler.cs:11`).
- `STRINGS.ONIACCESS.MODULE_SCREEN`: 3. `Handlers/Screens/SelectModuleHandler.cs`.
- `STRINGS.ONIACCESS.GEOTUNER`: 1. `Widgets/SideScreenOverrides.cs` (`WalkGeoTuner`).
- `STRINGS.ONIACCESS.TELEPAD`: 2. `Widgets/SideScreenOverrides.cs` (`WalkTelepad`).
- Members of split classes: `PIXEL_PACK` 6 (`WalkPixelPack`).
- Members of split classes: `BUTTONS` 2 (`WalkRocketModule`), `SIDESCREENS` 1 (`WalkAssignPilotAndCrew`).

## S4 Front end

- `STRINGS.ONIACCESS.COLONY_SETUP`: 1. `Handlers/Screens/ColonySetupHandler.cs`.
- `STRINGS.ONIACCESS.DLC`: 3. `Handlers/Screens/MainMenuHandler.cs`.
- `STRINGS.ONIACCESS.WORLD_GEN`: 2. `Handlers/Screens/WorldGenHandler.cs`.
- `STRINGS.ONIACCESS.SAVE_LOAD`: 6. `Handlers/Screens/SaveLoadHandler.cs`.
- `STRINGS.ONIACCESS.VIDEO`: 1 directly, 102 with its subclasses. `Handlers/Screens/VideoScreenHandler.cs`.
- `STRINGS.ONIACCESS.VIDEO.DESCRIPTIONS`: no strings directly; holds the 17 per-video classes below, 101 strings, all used by `Handlers/Screens/VideoDescriptions.cs` through the alias `D`.
  - `VIDEO.DESCRIPTIONS.ARTIFACT`: 5.
  - `VIDEO.DESCRIPTIONS.ARTIFACT_LOOP`: 3.
  - `VIDEO.DESCRIPTIONS.DIGGING`: 6.
  - `VIDEO.DESCRIPTIONS.GEOTHERMAL`: 3.
  - `VIDEO.DESCRIPTIONS.INSULATION`: 10.
  - `VIDEO.DESCRIPTIONS.LARGE_IMPACTOR_DEFEATED`: 5.
  - `VIDEO.DESCRIPTIONS.LARGE_IMPACTOR_SPACE_POI`: 2.
  - `VIDEO.DESCRIPTIONS.LEAVE`: 4.
  - `VIDEO.DESCRIPTIONS.LEAVE_LOOP`: 3.
  - `VIDEO.DESCRIPTIONS.LOCOMOTION`: 10.
  - `VIDEO.DESCRIPTIONS.MORALE`: 8.
  - `VIDEO.DESCRIPTIONS.PIPING`: 6.
  - `VIDEO.DESCRIPTIONS.POWER`: 7.
  - `VIDEO.DESCRIPTIONS.SPACED_OUT_INTRO`: 15.
  - `VIDEO.DESCRIPTIONS.STAY`: 4.
  - `VIDEO.DESCRIPTIONS.STAY_LOOP`: 3.
  - `VIDEO.DESCRIPTIONS.GEOTHERMAL_LOOP`: 3.
  - `VIDEO.DESCRIPTIONS.AQUATIC_LOOP`: 4.
- Members of split classes: `HANDLERS` 12, `HELP` 2, `PANELS` 9, `STATES` 3, `BUTTONS` 2, `INFO` 13, `TOOLTIP` 2.

## S5 Management

- `STRINGS.ONIACCESS.COLONY_STATS`: 2. `Handlers/Screens/ColonySummaryHandler.cs`.
- `STRINGS.ONIACCESS.PRIORITY_SCREEN`: 18. `Handlers/Screens/PriorityScreenHandler.cs`.
- `STRINGS.ONIACCESS.VITALS_SCREEN`: 7. `Handlers/Screens/VitalsScreenHandler.cs`.
- `STRINGS.ONIACCESS.CONSUMABLES_SCREEN`: 11. `Handlers/Screens/ConsumablesScreenHandler.cs`.
- `STRINGS.ONIACCESS.SCHEDULE`: 33. `Handlers/Screens/Schedule/SchedulesTab.cs`, `ScheduleHelper.cs`, `DupesTab.cs`, `Handlers/Screens/ScheduleScreenHandler.cs`.
- `STRINGS.ONIACCESS.REPORT`: 9. `Handlers/Screens/ReportScreenHandler.cs`.
- Members of split classes: `HANDLERS` 2, `PANELS` 3, `STATES` 2, `BUTTONS` 1, `NOTIFICATIONS` 1, `DIAGNOSTICS` 6, `RESOURCES` 18.

## S6 Trees and knowledge

- `STRINGS.ONIACCESS.RESEARCH`: 26. `Handlers/Screens/Research/ResearchHelper.cs`, `QueueTab.cs`, `TreeTab.cs`, `BrowseTab.cs`. `BUCKET_AVAILABLE` and `BUCKET_LOCKED` are also used by `Handlers/Screens/Skills/SkillsTab.cs`, the same thread.
- `STRINGS.ONIACCESS.SKILLS`: 45. `Handlers/Screens/Skills/SkillsHelper.cs`, `SkillsTab.cs`, `TreeTab.cs`. Shared: one string each is used by `Handlers/Screens/AssignmentGroupControllerHandler.cs` (S3) and `Handlers/Screens/Schedule/DupesTab.cs` (S5).
- `STRINGS.ONIACCESS.CODEX`: 18. `Handlers/Screens/Codex/WidgetTextExtractor.cs`, `ContentTab.cs`, `LinkMenuHandler.cs`, `CategoriesTab.cs`. Shared: `LINK_MENU` and `FOLLOW_LINK_HELP` are also used by `Handlers/Notifications/MessageDialogFrameHandler.cs` (E1).
- Members of split classes: `HELP` 2 (`TREE_UP_DOWN`, `TREE_LEFT_RIGHT`, for the tree movement the end state replaces with tables).

## S7 Space and cosmetics

- `STRINGS.ONIACCESS.SUPPLY_CLOSET`: 2. `Handlers/Screens/LockerMenuHandler.cs`, `Handlers/Screens/Inventory/InventoryHelper.cs`.
- `STRINGS.ONIACCESS.INVENTORY`: 24. `Handlers/Screens/Inventory/InventoryHelper.cs`, `GalleryTab.cs`, `DetailTab.cs`, `BarterConfirmationHandler.cs`.
- `STRINGS.ONIACCESS.WARDROBE`: 11. `Handlers/Screens/Outfits/OutfitHelper.cs` and the outfit tabs.
- `STRINGS.ONIACCESS.OUTFIT_DESIGNER`: 1. `Handlers/Screens/Outfits/OutfitDesignerHandler.cs`, `JoyResponseDesignerHandler.cs`.
- `STRINGS.ONIACCESS.PRINTERCEPTOR`: 2. `Handlers/Screens/PrinterceptorCatalogTab.cs`, `PrinterceptorDetailsTab.cs`.
- `STRINGS.ONIACCESS.STARMAP`: 27. `Handlers/Screens/Starmap/StarmapHelper.cs` and its tabs. `HANDLER_NAME` is also used by `Handlers/Screens/ClusterMap/ClusterMapHandler.cs`, the same thread.
- `STRINGS.ONIACCESS.CLUSTER_MAP`: 11. `Handlers/Screens/ClusterMap/ClusterMapHandler.cs`, `HexPathfinder.cs`, `ClusterEntityPickerHandler.cs`, `HexCoordinates.cs`, `HexAnnouncer.cs`.
- `STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS`: 8. `Handlers/Screens/ClusterMap/HexCoordinates.cs`.
- `STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES`: 6. `Handlers/Screens/ClusterMap/ClusterScanNavigator.cs`.
- `STRINGS.ONIACCESS.CLUSTER_MAP.HELP`: 9. `Handlers/Screens/ClusterMap/ClusterMapHandler.cs`.
- Members of split classes: `HANDLERS` 8, `BUTTONS` 1 (`ACCEPT`).

## M1 Tools

- `STRINGS.ONIACCESS.TOOLS`: 69. `Handlers/Tools/ToolHandler.cs`, `MoveToLocationHandler.cs`, `CopySettingsHandler.cs`, `PlaceToolHandler.cs`, `ToolFilterHandler.cs`, `Handlers/RectangleSelection.cs`, and the tool profile sections in `Handlers/Tiles/ToolProfiles/Sections/`. Shared with M2 (`Handlers/Build/BuildToolHandler.cs`), K2 (`PRIORITY_BASIC` and `PRIORITY_EMERGENCY` in `Widgets/PriorityWidget.cs`, `COPY_SETTINGS_UNAVAILABLE` in `Handlers/Screens/DetailsScreenHandler.cs`).
- `STRINGS.ONIACCESS.HELP.TOOLS_HELP`: 12. `Handlers/Tools/ToolHandler.cs` and the other tool handlers. Shared with M2 (`Handlers/Build/BuildToolHandler.cs`).
- `STRINGS.ONIACCESS.SANDBOX`: 10. `Handlers/Sandbox/SandboxToolHandler.cs`, `Patches/SandboxPatches.cs`, `Handlers/Tiles/ToolProfiles/Sections/FloodFillSection.cs`, `Handlers/Sandbox/SandboxParamMenuHandler.cs`. `TOOLS_CATEGORY` is used by `Handlers/Build/ActionMenuHandler.cs` (M2).
- `STRINGS.ONIACCESS.SANDBOX.HELP`: 4. `Handlers/Sandbox/SandboxToolHandler.cs`.
- Members of split classes: `HELP` 1 (`OPEN_FILTER`, unused), `GLANCE` 5 (the disconnect and empty pipe tool sections).

## M2 Building

- `STRINGS.ONIACCESS.BUILD_MENU`: 64. `Handlers/Build/BuildToolHandler.cs`, `BuildInfoHandler.cs`, `BuildMenuData.cs`, `ActionMenuHandler.cs`, `MaterialPickerHandler.cs`, `FacadePickerHandler.cs`, `Handlers/Tiles/ToolProfiles/Sections/BuildToolSection.cs`, `SupportBuildingSection.cs`. Shared: `EXTENT_*` with the planter side screen (`Widgets/SideScreenOverrides.cs`, `WalkPlanter`, S2); `ORIENT_VERTICAL` and `ORIENT_HORIZONTAL` with `Handlers/Tiles/Sections/ConduitSection.cs` (K3); `START_SET` with `Handlers/Screens/ClusterMap/ClusterMapHandler.cs` (S7); `NOT_BUILDABLE` with `Handlers/Screens/SelectModuleHandler.cs` (S3); `PLACED` with `Handlers/Tools/PlaceToolHandler.cs` (M1).

## M3 Scanner

- `STRINGS.ONIACCESS.SCANNER.CATEGORIES`: 12. `Handlers/Tiles/Scanner/ScannerNavigator.cs`, `ScannerSearch.cs`. Shared: `SEARCH` is also used by `Handlers/Screens/ClusterMap/ClusterScanNavigator.cs` (S7).
- `STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES`: 54. `Handlers/Tiles/Scanner/ScannerNavigator.cs`, `CustomCategoryEditorHandler.cs`.
- `STRINGS.ONIACCESS.SCANNER.WARNINGS`: 5. `Handlers/Tiles/Scanner/Backends/WarningBackend.cs`.
- `STRINGS.ONIACCESS.SCANNER.SEARCH`: 1. `Handlers/Tiles/SearchInputHandler.cs`.
- `STRINGS.ONIACCESS.SCANNER.HELP`: 10. `Handlers/Tiles/TileCursorHandler.cs`. Shared: nine of them are also the cluster map's help (`Handlers/Screens/ClusterMap/ClusterMapHandler.cs`, S7). `REFRESH` is the manual rescan key, which the end state removes if timing allows.
- `STRINGS.ONIACCESS.CUSTOM_CATEGORY`: 15. `Handlers/Tiles/Scanner/CustomCategoryEditorHandler.cs`, `CustomCategoryManagerHandler.cs`.
- Members of split classes: `SCANNER` 23.

## M4 Map extras

- `STRINGS.ONIACCESS.BIG_CURSOR`: 28. `Handlers/Tiles/AreaScan/*AreaScanner.cs`, `AreaScanUtil.cs`, `Handlers/Tiles/TileCursorHandler.cs`, `Handlers/Tiles/TileCursor.cs`, `Handlers/Tiles/GameStateMonitor.cs`.
- `STRINGS.ONIACCESS.DUPES`: 10. `Handlers/Tiles/DupeNavigator.cs`, `TileCursorHandler.cs`, `PathabilityChecker.cs`, `ExternalFollowListener.cs`, `BotNavigator.cs`.
- `STRINGS.ONIACCESS.DUPES.PATHABILITY`: 3. `Handlers/Tiles/PathabilityChecker.cs`.
- `STRINGS.ONIACCESS.DUPES.FOLLOW`: 3. `Handlers/Tiles/DupeNavigator.cs`, `BotNavigator.cs`, `ExternalFollowListener.cs`, `TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.BOTS`: 3. `Handlers/Tiles/BotNavigator.cs`, `PathabilityChecker.cs`, `TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.RULER`: 4. `Handlers/Tiles/CursorRuler.cs`, `TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.FAST_TRAVEL`: 13. `Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs`, `TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.BOOKMARKS`: 10. `Handlers/Tiles/CursorBookmarks.cs`, `TileCursorHandler.cs`.
- `STRINGS.ONIACCESS.DISINFECT_SETTINGS`: 3. `Handlers/Tiles/DisinfectSettingsHandler.cs`, `TileCursorHandler.cs`. Tentative: the plan names no owner for this germ overlay panel (see contradictions).
- Members of split classes: `HANDLERS` 3, `HELP` 1, `TILE_CURSOR` 1, `GAME_STATE` 10, `DEMOLIOR` 1, `GLANCE` 11, `DETAILS` 2, `DIAGNOSTICS` 10.

## E1 Events

- `STRINGS.ONIACCESS.MINNOW`: 3. `Patches/MinnowPatches.cs`.
- Members of split classes: `SPEECH` 2, `GAME_STATE` 5, `DEMOLIOR` 4, `NOTIFICATIONS` 12, `WORLD_SELECTOR` 1, `RESOURCES` 1.

## X1 Mod menu

- `STRINGS.ONIACCESS.HOTKEYS`: 1. `Handlers/HelpHandler.cs`.
- `STRINGS.ONIACCESS.CONFIG`: 51. `Handlers/ConfigHandler.cs`; `HELP_KEEP_VOICE` in `Handlers/VoicePickerHandler.cs`. Every member is a settings screen label used by the one settings handler, so the class stays whole here. Its members name settings of several areas (speech output, earcon volumes, cursor skip, scanner, sweeper readout). If F1's settings layer has each area declare its own settings, the labels follow their settings; that is F1's and X1's call, not a split made here.
- Members of split classes: `SPEECH` 4, `HANDLERS` 3, `HELP` 3.

## A1 Audio

- No strings of its own. Its settings' labels are in `CONFIG` (X1).

## Split classes

Every member of each class that serves more than one area, with its owner. Line numbers are in `legacy/OniAccess/OniAccessStrings.cs`.

### `STRINGS.ONIACCESS.SPEECH` (8, line 18)

- F1: `MOD_LOADED` (`ModuleMain.cs`, `Patches/LocalizationPatches.cs`), `HANDLER_FAILED` (`Handlers/HandlerStack.cs`).
- X1: `MOD_ON`, `MOD_OFF` (`ModToggle.cs`), `MOD_OUT_OF_DATE` (`Updates/UpdateAnnouncer.cs`), `NO_COMMANDS` (`Handlers/HelpHandler.cs`).
- E1: `DUPE_TRAPPED`, `DUPE_UNTRAPPED` (`Patches/TrappedDuplicantAlertPatch.cs`).

### `STRINGS.ONIACCESS.HANDLERS` (39, line 49)

The spoken names of screens, each used by its one screen handler.

- F1: `LOADING` (`Handlers/BaselineHandler.cs`), `PAUSE_MENU` (`Handlers/Screens/PauseMenuHandler.cs`).
- X1: `HELP` (`Handlers/HelpHandler.cs`), `CONFIG` (`Handlers/ConfigHandler.cs`), `VOICE_PICKER` (`Handlers/VoicePickerHandler.cs`).
- K1: `AUDIO_OPTIONS`, `GRAPHICS_OPTIONS`, `GAME_OPTIONS`, `DATA_OPTIONS`, `FEEDBACK` (`Handlers/Screens/OptionsMenuHandler.cs`), `KEY_BINDINGS` (`KeyBindingsHandler.cs`).
- K2: `DETAILS_SCREEN` (`Handlers/Screens/DetailsScreenHandler.cs`).
- K3: `COLONY_VIEW` (`Handlers/Tiles/TileCursorHandler.cs`), `WORLD_SELECTOR` (`Handlers/Tiles/WorldSelectorHandler.cs`).
- S4: `MAIN_MENU`, `WORLD_GEN`, `MINION_SELECT`, `SAVE_LOAD`, `MODS`, `TRANSLATIONS`, `WELCOME_MESSAGE` (`WattsonMessageHandler.cs`), `STORY_MESSAGE`, `EVENT_INFO`, `VIDEO` (also `Handlers/Screens/Codex/WidgetTextExtractor.cs`), `PRINTING_POD` (`ImmigrantScreenHandler.cs`), `ERROR_SCREEN`.
- S5: `COLONY_SUMMARY`, `DIAGNOSTICS` (`DiagnosticBrowserHandler.cs`).
- S7: `SUPPLY_CLOSET` (`LockerMenuHandler.cs`), `INVENTORY`, `WARDROBE` (`OutfitBrowserHandler.cs`), `OUTFIT_DESIGNER`, `DUPLICANT_BROWSER` (`MinionBrowserHandler.cs`), `ITEM_DROP` (`KleiItemDropHandler.cs`), `PRINTERCEPTOR`, `JOY_RESPONSE_DESIGNER`.
- M4: `ENTITY_PICKER` (`Handlers/Tiles/EntityPickerHandler.cs`), `FAST_TRAVEL` (`Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs`), `DISINFECT_SETTINGS` (`Handlers/Tiles/DisinfectSettingsHandler.cs`, tentative).

### `STRINGS.ONIACCESS.HELP` (35 directly, line 208)

Help lines. The new help is generated from key registrations, so each line goes with the area that registers its key.

- F1, generic menu keys used across many screens: `CLOSE`, `NAVIGATE_ITEMS`, `JUMP_FIRST_LAST`, `SELECT_ITEM`, `ADJUST_VALUE`, `ADJUST_VALUE_LARGE`, `ADJUST_VALUE_LARGER`, `ADJUST_VALUE_LARGEST`, `TYPE_SEARCH`, `REVIEW_LINES`, `NOTHING_TO_REVIEW` (`Speech/LineReview.cs`), `MAC_OPTION`, `MAC_COMMAND` (`Handlers/HelpEntry.cs`), `SWITCH_PANEL`, `OPEN_GROUP`, `GO_BACK`, `JUMP_GROUP`.
- X1: `NAVIGATE` ("Step through help entries", `Handlers/HelpHandler.cs`), `TOGGLE_OPTION` (`Handlers/ConfigHandler.cs`), `OPEN_CONFIG` (`Handlers/HelpHandler.cs`).
- K2: `SWITCH_SECTION`, `COPY_SETTINGS` (`Handlers/Screens/DetailsScreenHandler.cs`).
- K3: `MOVE_CURSOR`, `READ_COORDS`, `CYCLE_COORD_MODE` (unused), `READ_TOOLTIP_SUMMARY`, `READ_TILE_DETAILS`, `SELECT_ENTITY` (`Handlers/Tiles/TileCursorHandler.cs`).
- M4: `CYCLE_GAME_SPEED` (`TileCursorHandler.cs`, acting through `Handlers/Tiles/GameStateMonitor.cs`).
- S2: `CYCLE_RECIPE` (`Handlers/Screens/RecipeQueueHandler.cs`).
- S4: `SWITCH_DUPE_SLOT` (`MinionSelectHandler.cs`), `SWITCH_OPTION` (`ImmigrantScreenHandler.cs`).
- S6: `TREE_UP_DOWN`, `TREE_LEFT_RIGHT` (`Handlers/Screens/Research/TreeTab.cs`, `Skills/TreeTab.cs`).
- M1: `OPEN_FILTER` (unused; the tools use `HELP.TOOLS_HELP.OPEN_FILTER`).

### `STRINGS.ONIACCESS.PANELS` (12, line 300)

- S4: `SEED`, `PLANETOIDS` (`ColonySetupHandler.cs`), `BUTTONS`, `DLC`, `NEWS`, `NO_NEWS` (`MainMenuHandler.cs`), `COLONY_NAME`, `RENAME`, `SHUFFLE_NAME` (`MinionSelectHandler.cs`). `RENAME` and `SHUFFLE_NAME` are shared with `Handlers/Screens/Details/ActionsTab.cs` (K2).
- S5: `ACHIEVEMENTS`, `VICTORY_CONDITIONS`, `STATS` (`ColonySummaryHandler.cs`).

### `STRINGS.ONIACCESS.STATES` (22, line 338)

- K1, control states used across the mod: `SELECTED`, `ON`, `OFF`, `MIXED`, `ENABLED`, `DISABLED`, `NONE`, `CONDITION_MET`, `CONDITION_NOT_MET`, `INPUT_FIELD`, `SLIDER`, `AVAILABLE`, `LOCKED`, `ASSIGNED`, `UNASSIGNED`, `QUEUED`.
- S4: `GUARANTEED`, `FORBIDDEN` (`ColonySetupHandler.cs`), `ANY` (`MinionSelectHandler.cs`).
- S5: `CONDITION_MET_OTHER`, `CONDITION_FAILED` (`ColonySummaryHandler.cs`).
- K3: `READY_TO_SHEAR` (`Handlers/Tiles/Sections/EntitySection.cs`).

### `STRINGS.ONIACCESS.FABRICATOR` (4, line 385)

- S2: `QUEUED`, `CONTINUOUS`, `NOT_QUEUED` (`Widgets/SideScreenOverrides.cs`, `WalkComplexFabricator`).
- K1: `UNAVAILABLE` ("unavailable"). Its comment says it is for recipes, but it is also the disabled-control word in `Widgets/WidgetOps.cs`, `Handlers/Screens/BaseWidgetHandler.cs`, `DetailsScreenHandler.cs` and the outfit designers.

### `STRINGS.ONIACCESS.BUTTONS` (6, line 400)

- S7: `ACCEPT` (`KleiItemDropHandler.cs`).
- S4: `MANAGE`, `TOGGLE_ALL` (`ModsHandler.cs`).
- S5: `VIEW_OTHER_COLONIES` (`ColonySummaryHandler.cs`).
- S3: `MOVE_UP`, `MOVE_DOWN` (`Widgets/SideScreenOverrides.cs`, `WalkRocketModule`).

### `STRINGS.ONIACCESS.INFO` (14, line 417)

- K2: `CRITTER_DESCRIPTION` (`Handlers/Screens/Details/PropertiesTab.cs`).
- S4: the other 13 (`Widgets/CharacterWidgetBuilder.cs`, `ColonySetupHandler.cs`, `MinionSelectHandler.cs`, `ImmigrantScreenHandler.cs`). `DUPE_DESCRIPTION` is shared with `Handlers/Screens/Details/PersonalityTab.cs` (K2). `STORY_TRAITS` and `TRAIT` are unused.

### `STRINGS.ONIACCESS.TILE_CURSOR` (10 directly, line 513)

- M4: `SELECT_OBJECT` (`Handlers/Tiles/EntityPickerHandler.cs`).
- K3: the other 9 (`Handlers/Tiles/TileCursor.cs`, `TileCursorHandler.cs`, `Util/GridCoordinates.cs`, `Handlers/Tiles/Overlays/OverlayProfileRegistry.cs`). Shared: `UNEXPLORED` with the tools, build and sandbox handlers and `HexAnnouncer.cs` (S7); `COORD_OFF`, `COORD_APPEND`, `COORD_PREPEND` with `Handlers/ConfigHandler.cs` (X1); `NOTHING_TO_SELECT` with `ClusterMapHandler.cs` (S7).

### `STRINGS.ONIACCESS.GAME_STATE` (15, line 891)

`Handlers/Tiles/GameStateMonitor.cs` does two jobs: it announces changes by itself each tick, and it answers the colony status keys.

- E1, spoken by the monitor or a patch without a key press: `UNPAUSED`, `CYCLE`, `RED_ALERT_OFF`, `YELLOW_ALERT_OFF` (`GameStateMonitor.cs`), `SAVED` (`Patches/GameLifecyclePatches.cs`).
- M4, colony status readouts on keys: `CYCLE_STATUS`, `READ_CYCLE_STATUS`, `READ_TIME_PLAYED`, `TOGGLE_RED_ALERT`, `READ_COLONY_STATUS`, `DUPES_CLUSTER`, `SICK`, `RATIONS`, `STRESS`, `ELECTROBANKS`.

### `STRINGS.ONIACCESS.DEMOLIOR` (5, line 917)

- E1: `DISCOVERED`, `IMPACTED`, `DESTROYED`, `HEALTH` (`Patches/LargeImpactorPatches.cs`).
- M4: `STATUS` (the colony status readout in `GameStateMonitor.cs`).

### `STRINGS.ONIACCESS.TOOLTIP` (4, line 939)

- K3: `NO_TOOLTIP` (`TileCursorHandler.cs`).
- F1: `CLOSED`, spoken when a menu closes, used by 15 handlers.
- S4: `CANNOT_CONTINUE`, `CONTINUING` (`ErrorScreenHandler.cs`).

### `STRINGS.ONIACCESS.GLANCE` (99, line 1069)

- M4, sweeper activity: `ARM_OFF`, `ARM_IDLE`, `ARM_HOLDING`, `ARM_DELIVERING`, `ARM_COLLECTING` (`Handlers/Tiles/SweeperActivity.cs`).
- M4, conduit flow: `FLOW_EMPTY`, `FLOW_NOT_FLOWING`, `FLOW_DIRECTION_PERCENT`, `FLOW_ELEMENT_DIRECTIONS` (`Conduit/FlowSpeech.cs`), `FLOW_WILL_FLOW`, `FLOW_DIRECTION_AND` (`Conduit/FlowRouting.cs`).
- M1, tool profile sections: `CONDUIT_LIQUID`, `CONDUIT_GAS`, `CONDUIT_SOLID`, `WIRE` (`Handlers/Tiles/ToolProfiles/Sections/DisconnectToolSection.cs`), `UNKNOWN_ELEMENT` (`DisconnectToolSection.cs`, `EmptyPipeToolSection.cs`).
- K3: the other 83, the tile readout (`Handlers/Tiles/Sections/BuildingSection.cs`, `ConduitSection.cs`, `OrderSection.cs`, `AutomationSection.cs`, `DecorSection.cs`, `DiseaseSection.cs`, `Handlers/Tiles/BuildingSettings.cs`, `TileCursor.cs`, `TileDetailsComposer.cs`, `Util/DebrisNameHelper.cs`). Shared: `ORDER_*` with the scanner's `Handlers/Tiles/Scanner/Routing/OrderRouter.cs` (M3); `WIRE_LOAD_PERCENT` with `Scanner/Backends/WarningBackend.cs` (M3); `POWER_*`, `RADBOLT_*`, `NUMBERED_PORT` with `Handlers/Build/BuildToolHandler.cs` (M2); `UNDER_CONSTRUCTION`, `MARKED_DECONSTRUCTION`, `ORDER_PRIORITY` with the tool profile sections (M1); `UNDER_CONSTRUCTION` with `Handlers/Screens/Details/SweeperRangeSection.cs` (K2).

### `STRINGS.ONIACCESS.SCANNER` (34 directly, line 1261)

- K3, directions and names the tile readout uses: `DIRECTION_UP`, `DIRECTION_DOWN`, `DIRECTION_LEFT`, `DIRECTION_RIGHT`, `DIRECTION_UP_LEFT`, `DIRECTION_UP_RIGHT`, `DIRECTION_DOWN_LEFT`, `DIRECTION_DOWN_RIGHT` (`BuildingSection.cs`, `ConduitSection.cs`), `BACKWALL_NAME` (`Handlers/Tiles/Sections/ElementSection.cs`), `BOTTLE_NAME`, `LOOSE_NAME` (`Util/DebrisNameHelper.cs`). The directions are shared with `AnnouncementFormatter.cs` (M3), `Conduit/FlowSpeech.cs` and `PathabilityChecker.cs` (M4), the critter sensor side screen (`WalkCritterSensor`) and `Handlers/Screens/Details/ActionsTab.cs` (K2).
- M3: the other 23 (`Handlers/Tiles/Scanner/AnnouncementFormatter.cs`, `ScannerNavigator.cs`, the backends, `GridScanner.cs`, `Routing/BiomeNameResolver.cs`). Shared: `REFRESHED`, `EMPTY`, `INSTANCE_WITH_DISTANCE`, `INSTANCE_OF`, `AUTO_MOVE_ON`, `AUTO_MOVE_OFF`, `ORIENT` with `ClusterScanNavigator.cs` (S7); `HERE` with `BuildToolHandler.cs` (M2), `HexCoordinates.cs` (S7) and `PathabilityChecker.cs` (M4); `INVALID` with `CustomCategoryEditorHandler.cs`, the same thread.

### `STRINGS.ONIACCESS.PIXEL_PACK` (8, line 1518)

- K3: `ACTIVE`, `STANDBY` (`Handlers/Tiles/Sections/BuildingSection.cs`).
- S3: `PALETTE`, `ACTIVE_COLORS`, `STANDBY_COLORS`, `PIXEL_SLOT`, `IN_USE`, `PALETTE_COUNT` (`Widgets/SideScreenOverrides.cs`, `WalkPixelPack`).

### `STRINGS.ONIACCESS.DETAILS` (35 directly, line 1554)

- M4: `SWEEPER_PICKED_UP`, `SWEEPER_DROPPED` (`Patches/SweeperActivityPatches.cs`).
- K2: the other 33 (`Handlers/Screens/DetailsScreenHandler.cs`, `Details/PropertiesTab.cs`, `ActionsTab.cs`, `SweeperRangeSection.cs`, `SupportBuildingRangeSection.cs`, `ErrandsSideTab.cs`, `BlueprintTab.cs`, `ChoresTab.cs`).

### `STRINGS.ONIACCESS.NOTIFICATIONS` (13, line 1959)

- S5: `ACHIEVEMENT_EARNED` (`ColonySummaryHandler.cs`).
- E1: the other 12 (`Handlers/Notifications/NotificationMenuHandler.cs`, `NotificationSubmenuHandler.cs`, `NotificationAnnouncer.cs`, `MessageDialogFrameHandler.cs`). Shared: `EMPTY` and `OPEN_MENU_HELP` with `TileCursorHandler.cs` (K3).

### `STRINGS.ONIACCESS.DIAGNOSTICS` (16, line 2218)

- M4, the map's diagnostics readout: `NO_ALERTS`, `OPINION_CRITICAL`, `OPINION_BAD`, `OPINION_WARNING`, `OPINION_CONCERN`, `OPINION_SUGGESTION`, `OPINION_NORMAL`, `OPINION_GOOD`, `HELP_READ`, `HELP_OPEN_BROWSER` (`TileCursorHandler.cs`).
- S5, the diagnostics browser: `PIN_ALWAYS`, `PIN_ALERT_ONLY`, `PIN_NEVER`, `PIN_TUTORIAL_DISABLED`, `HELP_TOGGLE_PIN`, `HELP_TOGGLE_CRITERION` (`DiagnosticBrowserHandler.cs`).

### `STRINGS.ONIACCESS.WORLD_SELECTOR` (4, line 2241)

- E1: `DISCOVERED` (`Patches/WorldPatches.cs`).
- K3: `ACTIVE_LABEL`, `OPEN`, `ROCKET` (`Handlers/Tiles/WorldSelectorHandler.cs`, `TileCursorHandler.cs`).

### `STRINGS.ONIACCESS.RESOURCES` (19, line 2363)

- E1: `DISCOVERED` (`Patches/ResourcePatches.cs`).
- S5: the other 18 (`Handlers/Resources/ResourceBrowserHandler.cs`, `ResourceHelper.cs`, `ResourceInstanceHandler.cs`, `TileCursorHandler.cs`). Shared: `RISING` and `FALLING` with `GameStateMonitor.cs` (M4).

### `STRINGS.ONIACCESS.SIDESCREENS` (3, line 2393)

- S3: `COPILOT_ROBO` (`WalkAssignPilotAndCrew`).
- S2: `SELECT_SPICE` (`WalkConfigureConsumer`), `STORING` (`WalkSingleItemSelection`).

## Shared strings

Classes or members used by several areas, with the one owner proposed. The other areas read them from the owner's file; partial classes keep the keys the same wherever they live.

- Generic help lines (`HELP` members listed under F1) and `TOOLTIP.CLOSED`: F1. Used by nearly every screen.
- `SEARCH`: F1. Also the scanners.
- `TABLE`, `VERBOSE`: F1. Also S5 and S6 screens.
- `STATES` control states and `FABRICATOR.UNAVAILABLE`: K1, which owns the node factories that speak control states. F1 is the alternative if the graph announcer speaks them.
- `SCANNER.DIRECTION_*`: K3. Also M3, M4, K2 and the critter sensor side screen.
- `GLANCE` (K3 part): K3. Also M1, M2, M3, K2.
- `TILE_CURSOR` (K3 part): K3. Also M1, M2, S7, X1.
- `COLORS`: K3. Also the Pixel Pack side screen.
- `DUPE_DESCRIPTIONS` and `INFO.DUPE_DESCRIPTION`: `DUPE_DESCRIPTIONS` to K2; `INFO.DUPE_DESCRIPTION` stays in S4's `INFO`. Both serve K2's personality tab, S4's duplicant cards and S7's duplicant browser.
- `PANELS.RENAME`, `PANELS.SHUFFLE_NAME`: S4. Also K2's actions tab.
- `TOOLS`: M1. Also M2, K2.
- `HELP.TOOLS_HELP`: M1. Also M2.
- `BUILD_MENU`: M2. Also K3, M1, S2, S3, S7.
- `SCANNER` (M3 part), `SCANNER.CATEGORIES`, `SCANNER.HELP`: M3. Also S7's cluster map scanner, M2, M4.
- `SKILLS`: S6. One string each in S3 and S5.
- `CODEX`: S6. Two strings in E1's message dialog.
- `RESOURCES.RISING`, `RESOURCES.FALLING`: S5. Also M4.
- `NOTIFICATIONS.EMPTY`, `NOTIFICATIONS.OPEN_MENU_HELP`: E1. Also K3's map keys.

## Run-time key lookups

Two classes are read by building the key as text at run time, so a missing string is not a build error and the strings test's "nothing uses this key" check must know about them:

- `DUPE_DESCRIPTIONS`: `"STRINGS.ONIACCESS.DUPE_DESCRIPTIONS." + ...` in `legacy/OniAccess/Handlers/Screens/Details/PersonalityTab.cs:69`, `legacy/OniAccess/Handlers/Screens/Outfits/MinionDupeListTab.cs:113`, `legacy/OniAccess/Widgets/CharacterWidgetBuilder.cs:205`.
- `CRITTER_DESCRIPTIONS`: `"STRINGS.ONIACCESS.CRITTER_DESCRIPTIONS." + id` in `legacy/OniAccess/Handlers/Screens/Details/PropertiesTab.cs:161` and `:164`.

## Strings nothing in legacy uses

Ten, each checked by searching for its bare name as well as its full path:

- `STRINGS.ONIACCESS.INVENTORY.FACADE_FOR` (line 170).
- `STRINGS.ONIACCESS.INVENTORY.CONFIRM_BUY` (line 177).
- `STRINGS.ONIACCESS.INVENTORY.CONFIRM_SELL` (line 178).
- `STRINGS.ONIACCESS.WARDROBE.NO_OUTFITS` (line 197).
- `STRINGS.ONIACCESS.HELP.CYCLE_COORD_MODE` (line 231).
- `STRINGS.ONIACCESS.HELP.OPEN_FILTER` (line 242). The tools use `HELP.TOOLS_HELP.OPEN_FILTER` (line 259) instead.
- `STRINGS.ONIACCESS.INFO.STORY_TRAITS` (line 419). Colony setup uses the game's `STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.STORY_TRAITS_HEADER` (`legacy/OniAccess/Handlers/Screens/ColonySetupHandler.cs:197`).
- `STRINGS.ONIACCESS.INFO.TRAIT` (line 426).
- `STRINGS.ONIACCESS.RESEARCH.JUMP_TO_TREE_HELP` (line 1806). The skills screen's `SKILLS.JUMP_TO_TREE_HELP` is used.
- `STRINGS.ONIACCESS.FAST_TRAVEL.EMPTY` (line 2035).

No string is used only by the tests.

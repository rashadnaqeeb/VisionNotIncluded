# Review R2: rules audit

The whole of `OniAccess/` and `OniAccess.Module/` at the head of `rewrite` (5440fc16; the code is the same as d5ce2fdf), checked against `CLAUDE.md`, the end state, the framework guide and `rulings.md` with the `audit` skill. What `rulings.md` decides and what the plan's Status section already lists is left out. Every finding was checked in the code; file and line are given for each.

Counts:

- Breaks a rule and a player can notice: 7
- Breaks a rule: 12
- Health: 15

`./test.sh`: 1241 passed, 0 failed. That includes the strings key test (no key renamed, no English changed without an entry), the side screen registration test and the key clash test.

## Kept everywhere

- Pressing controls: apart from findings 8 and 15, every state change goes through `Press`, `Set`, `TextEdit` or the node factories. Nothing calls `SignalClick`, a screen's `OnClick...` method or a delegate taken from `onClick`. The allowed direct calls carry a comment naming the game method, except `SandboxSampleTool.Sample` (finding 8). No section of the details screen calls a side screen's handler or a target's setter.
- Reflection: none against the game outside the loader, the host's crash reader (typed through `nameof`), the commented `TMP_InputField.KeyPressed` patch and the commented `Traverse` on `onSchedulesChanged` (`Screens/Management/SchedulesScreen.cs:270`). The one exception is finding 18.
- Cached state: no field keeps game text, rows or counts between renders; no `LocString` is kept; identities come from the thing, except finding 4.
- Hardcoded English: none reaches speech, a label, a help line or a setting. No em dash in mod text.
- Catches: every catch logs. No `Debug.Log`.
- Reload: every hook made in `ModuleMain.Load` and in each area's `Start` is undone in `Dispose`. 52 Harmony patches, all attribute-declared and named `GameType_MethodName_Patch`; the three applied by hand (the host's crash dialog reader, and two in DEBUG) are by design. Exceptions: findings 11 and 26.
- Keys: every registration has a help line. The key clash test passes on Windows and Mac chords. No `UnityEngine.Input` poll outside `Input/`, `Dev/`, the speech layer's Control poll and the host's crash dialog reader, except finding 12.
- Speech: of 173 `KeyAnswer` and `RaiseAsAnswer` calls, all answer a key, except finding 7. Nothing calls a speech backend except through `Tts.Speak`.
- `UI/Graph` uses only the base class library. Dev code is inside `#if DEBUG`.
- Every registered event has a raise site and every registered setting is read.
- No mod string is looked up by key at run time. The run-time key lookups in the code are all of the game's own data keys (codex, biomes, build categories, story traits), which is how the game stores them.

## Breaks a rule and a player can notice

1. Choosing a building does not say its name.
   - Rule: one frame's speech is one utterance, and a `KeyAnswer` clears the frame's earlier lines (`Speech/SpeechBatch.cs:19-25`).
   - File: `OniAccess/Map/Building/Placement.cs:129-130`, also reached from `ActionMenu.cs:259` through `Placement.Restart`.
   - What: `Tts.Speak(name, KeyAnswer)` and then `Tts.Speak(BuildMenu.MaterialSummary(), KeyAnswer)` in the same frame. The second clears the first.
   - Cost: the player hears the material and its mass, but not which building or which way it faces. Only when the colony has the materials: with resources missing, the one prebuild line is spoken.
   - Fix: speak one `KeyAnswer` that joins the name and the summary in one `LocString`.
   - T1 (5440fc16, fixture-midgame): `/speech` showed "Ladder" and "Sandstone, 100 kg" in the same frame. That does not clear it: `/speech` records each line in `SpeechManager.Output` before the frame's batch (`Speech/SpeechManager.cs:436-440`), and the batch then drops the first on the second key answer, as `SpeechManagerTests.AFrameIsOneUtteranceAndAKeyAnswerDropsWhatItHadBefore` asserts. Under the dev server speech is muted, so T1 cannot hear the utterance; the owner, or a check of the utterance sent to the backend, can.

2. The build info panel is the mod's own copy of the game's panel, and has drifted.
   - Rule: press and read the game's screen; no own-built copy of a panel.
   - File: `OniAccess/Map/Building/BuildInfoScreen.cs:26-37` and `72-163`.
   - What: rebuilds `ProductInfoScreen`'s text from the building def. Its hidden room tags list `Refrigerator` where the game hides `KitchenRefrigerator` (`ProductInfoScreen.cs:48` in the game). Requirements use `CollectRequirementDescriptors` where the game uses `PartitionBuildingDescriptors` and `BuildPartitionedRequirements`, which add converter inputs.
   - Cost: the fridge's room category is not said, the kitchen fridge's is; converter requirements can differ from what the game shows.
   - Fix: read the game panel's own labels and descriptor rows.
   - Needs T1: no.

3. The in-game colony summary rebuilds the colony's whole record on every render.
   - Rule: per-frame cost; a screen reads the game's live screen, not a recomputed copy.
   - File: `OniAccess/Screens/Management/ColonySummaryScreen.cs:66` (`DetailData`), called from `Detail` at `:121`; the list copied and sorted again at `:140`.
   - What: `RetireColonyUtility.GetCurrentColonyRetiredColonyData()` runs twice a second while idle and on every key. It copies every completed building, builds per-prefab and per-duplicant dictionaries, and about 17 arrays as long as the cycle count. The game calls it once, when the screen opens.
   - Cost: stutter growing with colony size and age. The plan lists the render cost as untested; this is where it comes from.
   - Fix: read what the game's screen shows, or take the data once per opening and per key, not on idle renders.
   - T1 (5440fc16, `fixture-scanner-stress`, paused, idle 10 s): the colony summary made 19.4 and 21.0 MB of garbage per 10 s against the map's 1.2 to 2.4 MB, and averaged 24.4 ms a frame against the map's 20.8. In one of two runs 35 frames went over 40 ms (about 50 ms each); in the other none did.

4. Three side screen sections pair the game's rows by position with a list they recompute.
   - Rule: focus and state follow the thing, not its position.
   - Files: `OniAccess/Screens/Details/SideScreens/Sections/GeneticAnalysisStationSection.cs:22-27`, `GeoTunerSection.cs:25-30`, `RemoteWorkTerminalSection.cs:26`.
   - What: each render recomputes the seeds, geysers or docks and pairs item `i` with the game's row `i`. The game refills its rows only on `SetTarget`, `OnShow` or a refresh event.
   - Cost: when a seed is found, a geyser analysed or a dock built while the screen is open, a line reads one row's name with another item's state and identity.
   - Fix: take each row's item from the row itself (as `RocketSections.MatchByName` does).
   - Needs T1: no. Medium confidence that the game's rows and the recomputed list can differ in order.

5. Two strings name rebindable keys.
   - Rule: never name a key in a string; keys in speech come from `InputManager.KeyOf`.
   - Files: `OniAccess/Strings/FrontEndStrings.cs:5` (`COLONY_SETUP.CLUSTER_SELECTOR_HINT`, "left and right to switch, enter for details", used at `Screens/FrontEnd/DestinationScreen.cs:109`); `OniAccess/Strings/SpaceCosmeticsStrings.cs:131` (`CLUSTER_MAP.SET_START_FIRST`, "set start with space", used at `Screens/SpaceCosmetics/ClusterMap/ClusterMapView.cs:164`).
   - Cost: after a rebind the line names the wrong key. The first is also a navigation hint on an ordinary picker.
   - Fix: drop the cluster hint; give the refusal a `{0}` filled from `InputManager.KeyOf("cluster_map.path_start")`, with a line in `strings-removed.txt`.
   - Needs T1: no.

6. A barter's result is a mod paraphrase; the game's result text is not spoken.
   - Rule: game text first; prefer the game's strings.
   - File: `OniAccess/Screens/SpaceCosmetics/Closet/BarterScreen.cs:51-57`, with the quiet focus move at `:45`.
   - What: after the server answers, the mod speaks `TRANSACTION_SUCCESS` or `TRANSACTION_FAILED`, then moves focus quietly to `mainResultLabel`. The game's header and its explanation ("Whoops! Something's gone wrong.") are not read.
   - Cost: on a failure the player misses the game's reason.
   - Fix: queue the game's result label (and its header) instead of the mod strings.
   - Needs T1: yes, but barter is never confirmed on the owner's account; not requested.

7. A text edit the game ends speaks as a key answer.
   - Rule: one speech rule: only an answer to a key interrupts.
   - File: `OniAccess/UI/Controls/TextEdit.cs:101-104`.
   - What: when the game destroys the field under an edit, "Cancelled" is spoken as `KeyAnswer`.
   - Cost: cuts off whatever was being spoken, for something the game did.
   - Fix: `SpeechKind.LiveChange`.
   - Needs T1: no.

## Breaks a rule

8. Direct calls that are not on the allowed list, or lack their comment.
   - Rule: press the game's controls.
   - `OniAccess/Screens/Management/ColonyMapKeys.cs:71` and `:82`: `AllDiagnosticsScreen.Instance.Show(true)` and `AllResourcesScreen.Instance.Show(true)` when the sidebar's see-all toggle is hidden. They stand for `ColonyDiagnosticScreen.seeAllButton` and `PinnedResourcesPanel.seeAllButton`. Commented, but not ruled on.
   - `OniAccess/Map/Tools/SandboxParameters.cs:98-119`: `SliderValue.SetValue` and the mod's own boundary sounds. The game's menu applies a value from `slider.onMove` (`SandboxToolParameterMenu.cs:947`, `SetVal`), which `Set.SliderStep` already fires; `SetValue` also clamps where `SetVal` does not. The comment's reason no longer holds.
   - `OniAccess/Map/Tools/SandboxMode.cs:212-221`: `SandboxSampleTool.Sample(cell)` stands for the game's `SandboxCopyElement` key (Ctrl and left click in `SandboxBrushTool.OnKeyDown`). No comment names it, and it works in tools where the game does not sample (heat, stress).
   - Fix: rule on the two browser openings or refuse the key; use `Set.SliderStep` and read the game's `inputField` for the sandbox sliders; comment the sample call and limit it to the game's three tools.
   - Needs T1: no.

9. The tool readouts detect orders themselves.
    - Rule: one order-detection table in `Game/`; `Game/Orders.cs:44-48` says no tool readout tests a layer or a component itself.
    - Files: `OniAccess/Map/Tools/Sections/CancelToolSection.cs:31-51`, `PrioritizeToolSection.cs:48-61`, `DeconstructToolSection.cs:32-33`, `DigToolSection.cs:16-17`, `MopToolSection.cs:9-10`, `SweepToolSection.cs:20`, `DisinfectToolSection.cs:26`, `AttackToolSection.cs:21`, `CaptureToolSection.cs:19`.
    - Cost: the tool readout and the tile readout and scanner can disagree once one copy is fixed.
    - Fix: ask `Orders.Find` or `Orders.Collect` per kind; keep only the filter test in the sections.

10. A second utility network table.
    - Rule: one utility network table in `Game/`.
    - Files: `OniAccess/Map/Tools/Sections/DisconnectToolSection.cs:10-34`, `EmptyPipeToolSection.cs:11-29`.
    - What: map `ConduitType` to the line layer and flow manager by hand, with their own workaround for rails. `UtilityNetworks.Conduits` has `LineLayer`, `FluidFlow` and `SolidFlow`.
    - Fix: iterate `UtilityNetworks.Conduits`.

11. Listeners added to a game control from screens.
    - Rule: a screen presses and reads; it does not hook.
    - Files: `OniAccess/Screens/FrontEnd/OfferControls.cs:163-173` (`bar.OnStartedEditing += started`), `OniAccess/Screens/Details/Tabs/ActionsTab.cs:332-333` (`+= TitleEditStarted`, removed in `Reset`).
    - What: one-shot handlers on the game's `EditableTitleBar` that remove themselves only when an edit starts. The front end's has no undo in `Dispose`.
    - Cost: if the press does not start an edit, the handler stays on the game object; after a reload the old generation's `TextEdit.Begin` runs on the next rename.
    - Fix: after the press, watch for the field to become active from the screen's `OnUpdate` instead of subscribing.

12. A key polled in a screen.
    - Rule: never poll a key in a screen.
    - File: `OniAccess/Screens/ModMenu/KeyBindingRows.cs:197-206`.
    - What: `KeyCaptureScreen.OnUpdate` loops `UnityEngine.Input.GetKeyDown` over every bindable key. The comment explains why a registered key cannot stand for "any key".
    - Fix: move "capture the next chord" into `OniAccess/Input` (for example `InputManager.CaptureNext(callback)`) and call it from the screen.

13. The schedule screen gives plain Home and End a meaning of its own.
    - Rule: the menu keys mean the same in every menu unless `rulings.md` lists the exception.
    - File: `OniAccess/Screens/Management/SchedulesScreen.cs:63-64`, `:83`, `:117-125`.
    - What: Home and End are registered in the schedule category for the row's first and last block. Since the category covers the whole screen, the core keys no longer reach the duplicant list, and `EdgeOfList` rewrites first and last line by hand.
    - Fix: get a ruling, and scope the keys to the grid so the list keeps the core keys.

14. Warnings that should be errors.
    - Rule: anything that costs the player speech or a feature is `Log.Error`.
    - `OniAccess/Map/Building/BuildMenu.cs:181,185,190,198`: the plan screen did not take a listed building; the player is then told "not buildable".
    - `OniAccess/Map/Tools/ArmedToolMode.cs:199`: the place tool accepted a cell and placed nothing; the player hears "invalid".
    - `OniAccess/Map/Tools/ToolModes.cs:218` (`ToolSounds.Drag`), `OniAccess/Screens/Management/ScheduleHelper.cs:70-93` (paint sounds, with a catch-all), `OniAccess/Audio/Sonifier.cs:84`, `Sequencer.cs:135`, `FootstepPlayer.cs:52`: a missing or failed sound. A1's ruling is that a missing audio file is an error.
    - `OniAccess/Screens/Details/Tabs/ActionsTab.cs:276`: the priority matches no button and the step starts from 5.
    - `OniAccess/Screens/Details/Tabs/PropertiesTab.cs:113`: an unknown navigation grid; the player hears its internal name.
    - `OniAccess/Screens/FrontEnd/MainMenuScreen.cs:68`: a DLC with no logo is left out of the list; the game makes a logo for every non-cosmetic pack.
    - `OniAccess/Screens/ScreenManager.cs:303-306`: a modal game screen no mod screen covers is silent and the mod's keys stand aside. The framework guide describes this warning; under `CLAUDE.md` it is lost speech. Either `Log.Error`, or a declared list of modals left unread on purpose.
    - Not a finding: `AppearanceDescriptions.cs:209-211` warns for a missing description, on the same reasoning the end state gives for the scanner's catch-all (Workshop mods).

15. Press results ignored.
    - Rule: no silent failures.
    - Files: `OniAccess/Map/Extras/Tracking/Following.cs:49`; `OniAccess/Map/Extras/Colony/GameStateMonitor.cs:60` and `:66`.
    - What: `Press.Click(...)` returns false for a control that is not shown; the result is dropped, and `StartFollow` still says "following X".
    - Fix: check the result and `Log.Error`, as `DragToolMode.SetPriority` does.

16. Sentences glued from separate strings.
    - Rule: a sentence is one string with `{0}`; a translation cannot reorder pieces.
    - Map: `Map/Cursor/Readout/Sections/DebrisSection.cs:37,40`; `Game/BuildingSettings.cs:228`; `Map/Extras/AreaScan/RoomsAreaScanner.cs:39`; `Map/Extras/Tracking/PathCheck.cs:80,84`; `Tracking/TrackedLines.cs:45,70` (the second is `(int)(done*100) + "%"` where the game has `GetFormattedPercent`); `Map/Extras/Colony/ColonyStatus.cs:55`; `Map/Tools/SandboxParameters.cs:104`; `Map/Extras/DisinfectPanel.cs:73`; `Map/Extras/Sweeper/SweeperActivity.cs:116,138`.
    - Screens: `Screens/FrontEnd/ClusterReadout.cs:42,44`; `Screens/SpaceCosmetics/Starmap/StarmapHelper.cs:110,147,332-333` ("remaining" and "complete" as bare words); `Screens/Details/SideScreens/Sections/AccessControlSection.cs:74-75` (a real sentence from `PASS_LEFT` and `ALLOWED`); `Screens/Details/Tabs/ActionsTab.cs:215`; `Sections/HarvestModuleSection.cs:14`; `Sections/CounterSection.cs:22`; `Screens/Knowledge/CodexWidgetText.cs:166-191,424-425`; `Knowledge/CodexArticle.cs:280`; `Screens/Management/ResourceHelper.cs:56-62`; `Management/ColonySummaryScreen.cs:169-170`; `Knowledge/ResearchTreeScreen.cs:127`; `Knowledge/ResearchHelper.cs:112,173`.
    - Fix: one `LocString` with `{0}` and `{1}` per sentence; the existing keys that change go in `strings-removed.txt`.

17. Game text trimmed or reshaped outside `TextFilter`.
    - Rule: game text is never changed.
    - `OniAccess/Game/BiomeNameResolver.cs:51-63`, used on a step into a biome (`Map/Cursor/Readout/TileReadout.cs:152`): cuts " Biome" off the game's name; the A key and the scanner say it whole. K3's ruling asked for the game's name unchanged where that keeps the scanner keys.
    - `OniAccess/Screens/FrontEnd/PauseMenuScreen.cs:48`: the seed copy button's label is the first line of `WORLD_SEED_COPY_TOOLTIP`.
    - `OniAccess/Screens/Details/SideScreens/Sections/ReceptacleLines.cs:103-107`: keeps only `parts[1]` of a split on blank lines, so a description with a blank line of its own is cut.
    - `Sections/AccessControlSection.cs:60-63` (last paragraph only), `Tabs/BlueprintTab.cs:66-74` (bullets stripped and rejoined), `Tabs/ErrandsTab.cs:106` (null characters removed here only).
    - `OniAccess/Screens/Knowledge/CodexWidgetText.cs:53-75` (`MergeSubBullets`) and `:521-525` (`IsSuppressedRow`): bullets stripped, lines joined, some game rows replaced by a mod summary.
    - `Map/Extras/Tracking/TrackedLines.cs:179`, `Map/Building/BuildInfoScreen.cs:110`: `.Trim()`.
    - Fix: speak the game's text whole and leave markup and breaks to `TextFilter`; move the null-character removal into `Spoken.Text`; for the codex either a ruling that keeps 1.8.2's shape or a splitter in the speech layer.

18. A Harmony patch names game members by string.
    - Rule: typed access.
    - File: `OniAccess/UI/Controls/HoverSoundPatches.cs:10-35`.
    - What: `[HarmonyPatch(typeof(KToggle), "OnPointerEnter", ...)]` and `___soundPlayer` injection, where `KToggle.OnPointerEnter` and `soundPlayer` are public.
    - Fix: `nameof(KToggle.OnPointerEnter)` and `__instance.soundPlayer`.

19. A warning written on every render.
    - Rule: a per-frame path logs once.
    - File: `OniAccess/Screens/Knowledge/CodexArticle.cs:200-203`.
    - What: `Log.Warn("Codex: the reference link to ... is not a codex entry")` inside `Lines()`, which runs on every render.
    - Fix: warn once per page id.

## Health

20. Where the scanner's garbage comes from (the 4.7 MB per Solids step).
    - The flood-fill arrays are reused; the garbage is about 390 bytes made per entry on each key press, over about 12,000 entries. Estimates for 64-bit Mono:
      - The entry's key string, about 1.5 MB: `"element:" + run.Key + ":" + run.Start` at `Map/Scanner/Sources/ElementSource.cs:70`, the same at `:89`, `Sources/TileSource.cs:53`, `Sources/OrderSource.cs:100,147,221`, `Sources/BiomeSource.cs:26`. It is used only to find the entry again (`Core/ScanNav.cs:285`, stored at `:315`).
      - The item key, about 1 MB: `string itemKey = entry.Subcategory + Sep + entry.ItemName;` at `Map/Scanner/Core/ScanSnapshot.cs:92` for every entry, though needed once per item; the same at `:195` and `:229`.
      - The `ScanEntry` object, about 1 MB; the `Cluster` per run (`ElementSource.cs:105`), about 0.4 MB; the list wrapper per thing (`ScanSnapshot.cs:224`), about 0.4 MB; list growth and the stable sort's copy (`ScanNav.cs:220`, `ScanSnapshot.cs:282`), about 0.45 MB.
    - Zones (1.1 MB): the same keys, plus `string.Format` for every order run's name at `OrderSource.cs:230`.
    - Fix: key items by the (subcategory, name) pair and build the joined key only for a new item; make an entry's identity a number and turn it into a string only for the entry the scanner lands on; keep run masses in a reused array. The two key fixes should halve it.
    - Needs T1: a new measure on `fixture-scanner-stress` after the fix.

21. The hover card is joined into strings every frame.
    - File: `OniAccess/Map/Cursor/Tooltip/TooltipCapture.cs:34-81`, fed by `HoverTextDrawerPatches.cs`.
    - What: on every frame the game redraws its hover card, `_currentLine += text`, a new list per block and two `string.Join`s, read only when the player presses the tooltip key.
    - Fix: record pieces into reused buffers; join in `GetTooltipText` and `GetTooltipLines`.

22. The scanner's timing runs in Release.
    - File: `OniAccess/Map/Scanner/TileScanner.cs:30,119-132`.
    - What: `Measure` builds `LastTiming` through a list and joins on every scanner key; only `/eval` reads it.
    - Fix: `#if DEBUG`, as `Profile` is.

23. Other per-render and per-frame work.
    - `Screens/Knowledge/CodexDatabaseScreen.cs:190,324`, `CodexHelper.cs:135-145`, `CodexWidgetText.cs:390-395,496-499`: a new `CodexTree` over all of `CodexCache.entries`, and a walk of every `BuildingDef` with `ToUpperInvariant`, on each render. T1 measured 6.8 MB of garbage per 10 s idle on the Storage Bin article against the map's 1.2 to 2.4 MB, with no frame spikes.
    - `Screens/Management/ResourcesScreen.cs:100-105,162`: every resource row scanned per category and sorted with an allocating key; the places list walks every pickupable of the tag.
    - `Screens/Management/SchedulesScreen.cs:176-185` with `ScheduleHelper.cs:43-60`: the focused block's live value builds a dictionary, a list and strings every frame.
    - `Screens/Details/SideScreens/Sections/TreeFilterableSection.cs:73-81`: every element of closed categories declared, twice per render (a storage bin lists every discovered solid). Skip them while closed unless type-ahead into closed categories is kept on purpose; then say so in a comment.
    - `Screens/SpaceCosmetics/Starmap/BaseStarmapScreen.cs:92-105`: every rocket's sections built whether open or closed.
    - `Map/Building/Readout/SupportBuildingSection.cs:60` (`SupportBuildingRange.MaxReach()` walks every `BuildingDef` per cursor step), `Map/Extras/DisinfectPanel.cs:27-28,52` (`GetComponentInChildren` in `IsActive`), `Map/Tools/ToolCounts.cs:91-98,174-192` (whole component lists per cell of a rectangle), `Map/Extras/Sweeper/SweeperRangeSection.cs:199-215,467-477` (every fetch chore, twice per render and again per label).
    - Fix: for each, the cheap source named in the sub-audits: the prefab lookup, children in sibling order, a non-live warnings part, `b.IsExpanded`, `MaxReach` computed once, one pass over the rectangle.

24. The colony summary's achievements change the game from a label.
    - File: `OniAccess/Screens/Management/ColonySummaryScreen.cs:239-245`, `:254-275`.
    - What: `victory.Description()` is called on the main menu and its `NullReferenceException` caught and warned each time; `Progress` sets the game's progress object active and calls `Canvas.ForceUpdateCanvases()` inside a label, and type-ahead reads that label for every achievement on each letter.
    - Fix: use `victory.Name()` outside the game; give the nodes a search text of the name.

25. The host's tick can log every frame.
    - File: `OniAccess/Mod.cs:182-193`.
    - What: `CrashDialogReader.Tick()` and `DevServer.Pump()` each catch and `Log.Warn` on every throw, without the once-only guard `ModuleLoader.Tick` has.
    - Fix: deduplicate by message.

26. A static left set after `Dispose`.
    - File: `OniAccess/Screens/Details/EntityDetailsScreen.cs:45-49`; not cleared in `DetailsRegistration.cs:60-66`.
    - What: `EntityDetailsScreen.Instance`, read by `DetailsReturn.Tick` and `SecondaryScreen.OnUpdate`.
    - Fix: set it to null in `Dispose`.

27. `BuildRectangles` beside `RectangleSelection`, exactly.
    - `Map/Building/BuildRectangles.cs` against `Map/Tools/RectangleSelection.cs`: state (12, 15 against 15, 17); `HasSelection` (17 against 19, identical); `SetCorner` (23-32 against 32-44; one returns a nullable rectangle, the other an enum and sets `LastDragCell`); `IsSelected` (36-40 against `IsCellSelected` 61-67); `IsWithinBounds` (44-48 against `IsCellWithinBounds` 129-135, used only by tests); `ClearAt` (53-60 against `ClearRectAtCursor` 114-122, identical to the comment); `Clear` (62-65 against `ClearAll` 137-141); `Rectangles` (19 against `GetRectangles` 143). Only Building has `SelectedCells` (69-82) and uses hollow rectangles; only Tools has `LastDragCell`, `AddRectangle`, `AutoSelectSingle`, `ExcludeCell`. The comment at `RectangleSelection.cs:9-10` says building placement uses it; it does not.
    - The walk over a rectangle's cells is written four times: `BuildRectangles.cs:72-80` (knows hollow), `Game/RectangleGeometry.cs:96-100`, `Map/Tools/DragToolMode.cs:261-270` (ignores hollow and calls `Grid.IsVisible`, not `Fog.IsRevealed`), `Map/Tools/SandboxMode.cs:155-162`.
    - The corner key is written three times (`Placement.cs:448-464`, `DragToolMode.cs:161-168`, `SandboxMode.cs:115-121`), the drag sound on a move three times (`Placement.cs:584-586` without the last-cell check, `DragToolMode.cs:131-136`, `SandboxMode.cs:86-91`), the clear twice (`Placement.cs:233-248`, `SandboxMode.cs:125-130`).
    - One form: in `Game/`, beside `RectangleGeometry`: the pending corner, last drag cell and list; `SetCorner(cell, hollow)` returning the finished rectangle or null; `AddRectangle`, `IsSelected`, `IsWithinBounds`, `ClearAt`, `ExcludeCell`, `Clear`; one `Cells(usable)` that yields each selected cell once and knows hollow rectangles, used by the summary, the drag confirm, the sandbox confirm and placement; plus a small corner-key helper taking a sound callback. `BuildRectangles` then goes.

28. The world selector's row is clicked in two files.
    - `OniAccess/Map/Cursor/WorldListScreen.cs:105-112` and `OniAccess/Events/History/EventHistoryPart.cs:69-71`: the same three steps (`ScreenManager.PromiseAnswer()`, `Press.Click(WorldSelector.Instance.worldRows[id])`, `Log.Error` on failure).
    - The cluster map does not click a row: `Screens/SpaceCosmetics/ClusterMap/ClusterMapView.cs:205-228` double-clicks the game's `ClusterMapHex` (a real control) and repeats `TryGoTo`'s "exactly one visible world" count to refuse first. `GameUtil.FocusCameraOnWorld` at `Events/Notifications/NotificationActivator.cs:64` and `EventHistoryPart.cs:79` go to a cell, where no control exists (commented).
    - Fix: one `WorldList.SwitchTo(worldId)` in `Map/Cursor` that both call.

29. Private key-registration helpers.
    - `Screens/SpaceCosmetics/ClusterMap/ClusterMapView.cs:131` (`Bind`) and `Map/Scanner/ScannerRegistration.cs:50` (`Key`) are the bare "register in this category" shape; `Map/Building/PlacementScreen.cs:84` (`BuildKey`, with a guard), `Screens/Management/SchedulesScreen.cs:77` (`LineKey`, through `RunKey`) and `Map/Cursor/CursorRegistration.cs:75-85` add behaviour of their own. No screen still hides `Screen.Key`; the scanner's `Key` would if it moved into a screen.
    - The digit priority keys are registered three times: `Map/Tools/ToolsRegistration.cs:42-47`, `Map/Building/PlacementScreen.cs:74-79`, `Screens/Management/PrioritiesScreen.cs:53-55`; the two map ones give the same digits different help lines.
    - `ClusterMapView.cs:100-102` types ten key ids a second time to call `.Repeating()`.
    - Fix: a category-bound overload (`category.Register(id, label, handler)`) in `Input`, one digit-priority registrar for the map, and `Bind` returning the action.

30. Second copies of shared helpers.
    - Priority words: `Map/Tools/ToolsRegistration.cs:69-71`, `DragToolMode.cs:274-280`, `Map/Building/Placement.cs:493-496` beside `Game/PriorityFormat.FormatPriority`.
    - Offsets and mass: `Map/Extras/Tracking/PathCheck.cs:77-88` and `Map/Building/Footprint.cs:83-93` (horizontal first) beside `Game/GridDistance.FormatDistance` (vertical first); `Map/Extras/AreaScan/AreaScanUtil.cs:37-43` beside `Game/ElementFormat.FormatGlanceMass` (other thresholds). The player hears one offset in two orders.
    - The vertical rotation test three times: `Map/Cursor/Skip/UtilitySkipStrategy.cs:159-163`, `Game/Bridges.cs:127`, `Game/BuildingOrientation.cs:11`.
    - Sounds: `Map/Cursor/MapInput.cs:48-54` repeats `Press.Sound` and `Press.Refused` without their checks; `Map/Building/Placement.cs:590-599` beside `ToolSounds.Drag`; `Map/Extras/Bookmarks/Ruler.cs:107-111` beside `ScheduleHelper`'s.
    - Select from a mod list three times: `Map/Extras/Tracking/Tracking.cs:143-149`, `Map/Building/SupportBuildingRangeSection.cs:63-66`, `Map/Extras/Sweeper/SweeperRangeSection.cs:481-486`; only the first deselects first, so the others do not reopen details on a thing already selected.
    - "The control's text, else its tooltip, else a fallback" about fourteen times: `Screens/FrontEnd/OfferControls.cs:27`, `MessageScreens.cs:34`, `DestinationScreen.cs:129`, `VideoPlayerScreen.cs:86`, `ModsMenuScreen.cs:58`, `SaveLoadScreen.cs:284`, `Screens/Common/Options/CreditsReader.cs:28-31`, `Screens/SpaceCosmetics/Closet/ClosetControls.cs:55`, `Screens/Details/Tabs/ActionsTab.cs:301-304`, `Tabs/BlueprintTab.cs:93-96` (identical to the private `ControlNodes.NameOf`), `Sections/RocketSections.cs:15`, `Sections/CritterSensorSection.cs:26`. Fix in K1: a public `ControlNodes.NameOf(control, fallback)` or a `fallback` on `b.Button`.
    - `LiveLabel` copied at `Screens/Details/Tabs/StatusPanelRows.cs:90-93` and `Sections/SuitLockerSection.cs:40-42`.
    - `Screens/Details/Tabs/MaterialTab.cs:93-143` reads `MaterialSelectionPanel` itself, though its own comment says K1's reader replaces it and `b.MaterialSlot` exists (needs one T1 run of a reconstruct order).
    - `Screens/Common/Options/OptionsControls.cs:15` copies `Set`'s private step table.
    - The cluster scanner copies the tile scanner's `ToggleAutoMove`, `Speak(ScanAnswer)` and `OpenSearch` (`Screens/SpaceCosmetics/ClusterMap/ClusterScanner.cs:158-180` against `Map/Scanner/TileScanner.cs:102-115,180-187`).
    - "Select the thing again when the screen closes" twice: `ClusterMapView.cs:332-400` and `Screens/SpaceCosmetics/Printerceptor/PrinterceptorReturn.cs:11-43`; one `DetailsReturn.ReselectWhen(stillOpen)` would hold it.
    - The link list screen twice: `Screens/Knowledge/TierGrid.cs:204-236` and `CodexLinkMenu.cs:12-42`. The codex category order is typed by hand (`CodexHelper.cs:15-19`) where `View.categoryHeaders` holds it.

31. Dead code.
    - `Map/Scanner/Sources/TileScan.cs:38-42` (`TileScan.Distance`); `Map/Tools/RectangleSelection.cs:25,129` (`RectangleCount`, `IsCellWithinBounds`, tests only); `Screens/Management/ResourceHelper.cs:159` (`GetPinnedResources`); `Screens/Management/DupeTables.cs:84` (`DupeRow.IsStored`).
    - From WOTR: `UI/Graph/GraphTypes.cs:134-155` (`OnSecondary`, `SecondaryText`, `SecondaryRepeats`, `OnTooltip`, `OnDrag`, `OnDelete`, never set by a screen; `GraphSheet.cs:209,236` only copies `OnSecondary`); `UI/Graph/KeyGraph.cs:696-730` (`Secondary`, `Tooltip`, `Delete`, `Drag`); `UI/GraphNavigator.cs:478-482` (a `ui.delete` case for a key nobody registers); `KeyGraph.FocusAtColumn` (`:281`); `TextFilter.RegisterSprite` (`Speech/TextFilter.cs:96`); `InputManager.KeysOf` (`Input/InputManager.cs:86`); `SpeechBatch.IsEmpty` (`:16`); `Sonifier.Playing` (`Audio/Sonifier.cs:32`); `EventDispatcher.Hush` (`:135`, tests only).
    - `InventoryPage.cs:93-94` has one comment line twice.

32. Mod strings no code refers to, for D1. 52 beyond those the Status section already lists. Found by matching every `LocString` key to its uses, through `using` aliases (`DUPE_DESCRIPTIONS`, `CRITTER_DESCRIPTIONS` and `DETAILS.PATHING_DESC` are read through aliases and are used):
    - `CommonStrings.cs`: `SPEECH.HANDLER_FAILED`; `HANDLERS.LOADING`, `PAUSE_MENU`, `ENTITY_PICKER`, `ERROR_SCREEN`; `HELP.CYCLE_COORD_MODE`, `OPEN_FILTER`, `TREE_UP_DOWN`, `TREE_LEFT_RIGHT`; `HELP.TOOLS_HELP.SELECT_CELL`, `APPLY_AND_EXIT`, `CANCEL_TOOL`; `STATES.INPUT_FIELD`, `SLIDER`, `AVAILABLE`; `BUTTONS.ACCEPT`, `TOGGLE_ALL`; `TABLE.NAVIGATE_TABLE`, `JUMP_FIRST_LAST`, `SORT_COLUMN`; `VERBOSE.GRID`.
    - `DetailsStrings.cs`: `TELEPAD.NEW_ACHIEVEMENTS`, `SKILL_POINTS`; `DETAILS.PARENT_ITEM`, `HEADER_ITEM`.
    - `FrontEndStrings.cs`: `PANELS.BUTTONS`; `INFO.STORY_TRAITS`, `INFO.TRAIT`.
    - `KnowledgeStrings.cs`: `RESEARCH.JUMP_TO_TREE_HELP`, `QUEUE_CANCEL_HELP`, `CANCEL_HELP`; `SKILLS.HAT_QUEUED`, `HAT_SELECTED`, `JUMP_TO_TREE_HELP`, `LEARN_HELP`; `CODEX.FOLLOW_LINK_HELP`.
    - `ManagementStrings.cs`: `VITALS_SCREEN.FOCUS_DUPLICANT`; `CONSUMABLES_SCREEN.TOGGLE_ALL`, `TOGGLE_PERMISSION`; `SCHEDULE.SCHEDULE_ROW`, `HELP_NAVIGATE_BLOCKS`, `HELP_OPTIONS`, `HELP_CHANGE_SCHEDULE`; `DIAGNOSTICS.HELP_TOGGLE_CRITERION`; `RESOURCES.HELP_JUMP`.
    - `MapCursorStrings.cs`: `TILE_CURSOR.COORD_OFF`, `COORD_APPEND`, `COORD_PREPEND`, `KEY_PERIOD`.
    - `MapExtrasStrings.cs`: `DUPES.KEY_BRACKETS`, `BOTS.KEY_SHIFT_BRACKETS` (both name keys by hand), `FAST_TRAVEL.EMPTY`.
    - `ScannerStrings.cs`: `CUSTOM_CATEGORY.HELP_EDIT`, `HELP_TOGGLE`.

33. A comment names a rebindable game hotkey as a letter.
    - File: `OniAccess/Input/ModInputRouter.cs:46` ("Move To / Relocate To on bare Q").
    - Fix: name the action (`Action.MoveRelocateTo`).

34. Check box filters of the drag tools: a missing brace.
    - File: `OniAccess/Map/Tools/FilterMenu.cs:89-96`.
    - What: the `else` has no braces, so `node.StateText = TakeAnswer;` runs for check boxes too, not only for the radio options it was written for.
    - T1 (5440fc16, fixture-midgame): Enter on the dig tool's "Natural Backwall" says "on" after 0.25 s, then "off"; the navigator's answer from the changed line covers it. The deconstruct and cancel filters are radio options.
    - Cost: none heard today; the code does not do what its layout says.
    - Fix: brace the `else`.

## A note for the orchestrator, not a finding

The booster `Unassign` direct call is allowed because the game's decrement button is broken. The game has another control that does the same: each booster slot icon's `MultiToggle` (`SkillsScreen.cs:679-686` in the game) runs `GetAssignableSlotInstance().Unassign()` and `RefreshBoosters()`, which is what `Screens/Knowledge/SkillsTreeScreen.cs:245-250` does by hand. Pressing `boosterSlotIcons[slot]` could replace the direct call, if those icons are active while the panel shows.

## Asked of T1

One batched request, answered on 5440fc16 and folded into findings 1, 3, 23 and 34. Nothing is owed. Finding 1 stays open for the owner's ears, since the dev server mutes speech.

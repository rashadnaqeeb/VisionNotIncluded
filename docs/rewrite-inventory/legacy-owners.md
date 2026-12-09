# Legacy owners

Every file under `legacy/`, with the thread that owns it, or "dropped" with the reason. 386 files: 375 under `legacy/OniAccess/`, 11 under `legacy/OniAccess.Tests/`.

- "carry": most of the file survives. The owner moves it back with `git mv` and changes it.
- "reference": the owner reads it for its game knowledge, rebuilds on the new spine, and the file is deleted at the end. The line names the parts worth keeping.
- "dropped": nothing in it is needed beyond what the end state already replaces. The reason is given.
- "split": parts go to different owners, named per part. The first owner to need the file moves it back; the other takes its part from there.
- Lines starting "Also noted by" come from a second reader who met the same file from another area.

The end state's "Deleted" list was the start. Every file here was read by one of F2's area readers, and each owner was checked against the plan's thread list.

## Decisions on shared and disputed files

Where readers disagreed or left a file between two threads, F2 settles it here. The orchestrator can overrule any of these; each is also in `plan-questions.md`.

- `Widgets/SideScreenOverrides.cs`: dropped (end state "Deleted"). S1, S2 and S3 read it by method; `side-screens.md` gives each class's method and line.
- `Widgets/SideScreenWalker.cs`: dropped (end state "Deleted"). K2 keeps its general knowledge (lazy screens, inactive rows, the slider label a frame late); S3 uses it as the reference for the generic Workshop side screen reader.
- `Patches/SideScreenPatches.cs`: split. S1 moves it back and keeps the `PlayerControlledToggleSideScreen` double-toggle fix; S2 then moves its two search-field patches into its own area.
- `Patches/SecondarySideScreenPatches.cs`: K2 (the secondary screens' open and return), reference for S2 and S3.
- `Patches/ScreenLifecyclePatches.cs`: dropped (end state "Deleted"); F1's screen manager takes the knowledge, listed in `parity-F1.md`. Its hooks that are not lifecycle get their own owners: the `KModalButtonMenu.Unhide` crash guard to E1 (the plan gives E1 the game-fix patches), the cluster map destination-mode hook to S7, the codex article hook to S6, the barter and item drop hooks to S7, the main menu spawn guard and the duplicant selection, pause, video and immigrant hooks to F1.
- `Input/MousePointerSync.cs`: F1, reference. It is not the map's mouse lock (that is `TileCursor.LockMouseToCell`, K3); it makes the pointer follow menu focus for a sighted observer. F1 decides whether the graph navigator keeps that, and checks that `Patches/HoverSoundPatches.cs` still silences menus either way.
- `Input/TextEditHelper.cs` and `Patches/TextFieldPatches.cs`: K1 (text entry), although the first sits in F1's folder.
- `Config/ConfigItem.cs`: X1 (it is the settings menu's row model), although it sits in F1's folder.
- `ModToggle.cs`: split. F1 takes the mechanics (speech, router, screen manager); X1 the key and the feature. The toggle is the player's only escape, so F1 must have it working before X1 starts.
- `Util/GameEventSubscription.cs`: K3, carry, since K3 (wave 2) needs it first; M1, M2 and M4 use it after.
- `Util/DiagnosticText.cs`: S5, carry, shared with M4's D key.
- `Widgets/ColorNameUtil.cs`: S3 (it owns `PixelPackSideScreen`), shared with K3's tile readout.
- `Handlers/Tiles/SearchInputHandler.cs`: dropped. The prompt is K1's text entry; M3 keeps its rule that an empty query does nothing.
- `Handlers/Screens/Details/SweeperRangeSection.cs` and `SupportBuildingRangeSection.cs`: M4, through a Properties-tab hook K2 provides. `Handlers/Tiles/SupportBuildingRange.cs` is M2's (placement readout), used by M4's section.
- `Handlers/Tiles/GameStateMonitor.cs`: split. M4 takes the colony status readouts; E1 takes the polled announcements (pause, speed, cycle, alerts) as events.
- `Handlers/Tiles/DisinfectSettingsHandler.cs`: M1, reference. It is the germ overlay's legend panel, not a tool; the plan names no owner for it.
- `Handlers/Screens/PauseMenuHandler.cs`: F1 (a proof screen). `Handlers/Screens/MainMenuHandler.cs`: F1 for the proof, with the DLC and News parts passing to S4 if F1's proof covers only the buttons.
- `Handlers/Tiles/TileCursorHandler.cs`: K3, reference. Every key in it is listed in `parity-K3.md` with the thread whose feature it opens.
- `OniAccessStrings.cs`: F1 splits it; `strings.md` names the owner of every class.

## legacy/OniAccess

- `legacy/OniAccess/ConfigManager.cs`: F1, reference. Keep `EmitDefaults` knowledge (Save:38-45) for the one-time import reader; the file is read once and never written in the end state.
- `legacy/OniAccess/ModConfig.cs`: F1, reference. The defaults (all properties) feed the new settings layer and the import; the voice-by-identifier, name and language comment (9-16) is knowledge to keep. Replaced by WOTR's settings layer.
  - Also noted by the M3 reader: X1 for the menu, M3 for the settings' meaning.
- `legacy/OniAccess/ModToggle.cs`: split. Mechanics (speak before disabling speech, flag order, rebuild on) are F1's since they touch speech, the router and the screen manager; the feature and its key are X1's. Reference.
- `legacy/OniAccess/ModuleMain.cs`: F1, reference. Keep the knowledge: per-generation Harmony id (Load:37), the Reattach list of one-shot work redone on reload (107-115), the Dispose order (120-133), removing the old assembly from `Localization.translatable_assemblies` (145-153), update check only in generation 1 (70-75). The handler-stack push, `ContextDetector.RegisterMenuHandlers`, `SideScreenOverrides.RegisterAll` and the `KeyPoller` object go. Registration moves to each area's registration file.
- `legacy/OniAccess/OniAccessStrings.cs`: F1, carry. F1 splits it mechanically into one `partial` file per area with no key or English changed; `strings.md` names the area file for every class and for each member of a split class.
- `legacy/OniAccess/TranslationLoader.cs`: F1, carry or reference depending on whether the game loads `.po` itself as the end state says ("Strings"); the `_klei` suffix fallback (14-20) must survive either way.
- `legacy/OniAccess/Verbosity.cs`: F1, carry. `WithKindSuffix` and `SpeakTabPosition` move behind the graph announcer.

## legacy/OniAccess.Tests

- `legacy/OniAccess.Tests/BuildingSettingsStringTests.cs`: K3, carry.
- `legacy/OniAccess.Tests/DevServerTests.cs`: F1, carry. Tests host code that never moved (`OniAccess/Dev/`).
- `legacy/OniAccess.Tests/HelpEntryTests.cs`: F1, reference. HelpEntry is deleted; the Mac key-name cases are rewritten against the input manager's key names.
- `legacy/OniAccess.Tests/LineReviewTests.cs`: F1, carry. Only the speech sink in `Arm()` and the restore at the end of `All()` change.
- `legacy/OniAccess.Tests/NavTreeTests.cs`: F1, reference. The eight search-scope tests are rewritten against the graph's search scopes; the 27 movement, drill, confinement and clamp tests are dropped with NavTree.
- `legacy/OniAccess.Tests/PrismMarshalTests.cs`: F1, carry.
- `legacy/OniAccess.Tests/Program.cs`: F1, carry (split). F1 moves it back to `OniAccess.Tests/Program.cs` and keeps the runner: `Main`, `RunTests`'s registration list, `ReportResults`, the `Assert` helper, `SetupGrid`, `LogCapture`, the `ONI_MANAGED` resolver. F1 also keeps the TypeAheadSearch, TextFilter, Log and SpeechPipeline groups (TypeAheadSearch and SpeechPipeline rewritten against WOTR's classes). The other groups move into their owners' test files: TooltipCapture, GlanceComposer, StatusFilterTests, ColorNameUtil to K3; CleanTooltip and AppendTooltip to K1; RectangleSelection to M1; the CursorRuler tests, DigitKey and FlowTracker/FlowSpeech/FlowRouting to M4; orientation to M2; ScannerSearch, UnionFind, ScannerSnapshot, custom categories, CustomCategoryStore, WrapSkipEmpty, ScannerTaxonomy, ValidateCluster, AnnouncementFormatter to M3; NotificationAnnouncer and LoadGate to E1; ClusterScanSnapshot, ClusterMapTaxonomy, HexCoordinates, HexPathfinder.FormatResult to S7. Dropped with the old framework: HandlerStack, CollectHelpEntries, HandlerStack diagnostics, `TestHandler`, `ThrowingHandler` (no owner), SectionMerger (K2's area), NavigableGraph (S6's area). Full list in `docs/rewrite-inventory/tests.md`.
- `legacy/OniAccess.Tests/SpeechOutputTests.cs`: F1, carry. The ten `SpeechSamples` checks are dropped if F1 drops ONI's gapless Mac voice in favour of Loadstar.
- `legacy/OniAccess.Tests/UpdateCheckTests.cs`: X1, carry.
- `legacy/OniAccess.Tests/UtilityPieceTests.cs`: K3, carry.
- `legacy/OniAccess.Tests/VerboseSpeechTests.cs`: F1, reference. Widgets are deleted; the spoken orders are rewritten against the graph announcer's verbose output.

## legacy/OniAccess/Audio

- `legacy/OniAccess/Audio/AudioLibrary.cs`: A1, carry.
- `legacy/OniAccess/Audio/DirectionTones.cs`: A1, carry.
- `legacy/OniAccess/Audio/EarconScheduler.cs`: A1, carry. `PlayForCell` is called from the "moved" event instead of three call sites; `ResetTransitionState` driven by the move cause.
- `legacy/OniAccess/Audio/EarconSet.cs`: A1, carry.
- `legacy/OniAccess/Audio/FollowMovementEarcon.cs`: A1, carry. Change: per-frame poll becomes the "moved" event with a camera-sync cause.
- `legacy/OniAccess/Audio/FootstepPlayer.cs`: A1, carry. Change: the reflection on `Substance.GetOreBumpSound` becomes typed.
- `legacy/OniAccess/Audio/PassabilityEarconSet.cs`: A1, carry.
- `legacy/OniAccess/Audio/ScannerDirectionEarcon.cs`: A1, carry. Called by M3's scanner.
  - Also noted by the M3 reader: A1. Triggered from M3 (`ScannerNavigator.cs:353-358`).
- `legacy/OniAccess/Audio/ShapeEarconPlayer.cs`: A1, carry. Depends on K3's `ConduitSection.IsBridgeEndpoint`, `GetBridgeDirection`, `FindJointPlateConnections` (the one utility-network table in K3).
- `legacy/OniAccess/Audio/Sonifier.cs`: A1, carry. Drop `UpdateDiagnostics` (temporary, commit 5ff9e83).
- `legacy/OniAccess/Audio/SonifierController.cs`: A1, carry. Driven by the "moved" event and overlay change; needs a stop on mod toggle and colony teardown (see probes).
- `legacy/OniAccess/Audio/SoundBatch.cs`: A1, carry.
- `legacy/OniAccess/Audio/SoundSpec.cs`: A1, carry.
- `legacy/OniAccess/Audio/SweeperPickupEarcon.cs`: A1, carry. Called by M4's pickup prefix.
- `legacy/OniAccess/Audio/TemperatureBandEarconSet.cs`: A1, carry. Depends on K3's `Handlers/Tiles/Skip/TemperatureBand.cs`.
- `legacy/OniAccess/Audio/ToneGenerator.cs`: A1, carry and tidy (the two builders share their create, lock, copy, unlock steps).
- `legacy/OniAccess/Audio/UtilityPresenceEarconSet.cs`: A1, carry.

## legacy/OniAccess/Conduit

- `legacy/OniAccess/Conduit/BridgeFlowCapture.cs`: M4, carry. Consumers `FlowTracker` and A1's `SonifierController`. Change: clear the endpoint map on save load and bridge removal.
- `legacy/OniAccess/Conduit/FlowRouting.cs`: M4, carry. Consumers K3's conduit section and M3's `Scanner/Backends/WarningBackend.cs`.
- `legacy/OniAccess/Conduit/FlowSpeech.cs`: M4, carry. Consumer K3's conduit section.
- `legacy/OniAccess/Conduit/FlowTracker.cs`: M4, carry. Consumers: K3 (`Handlers/Tiles/GlanceComposer.cs`, `Sections/ConduitSection.cs`).

## legacy/OniAccess/Config

- `legacy/OniAccess/Config/ConfigItem.cs`: X1, reference. It is the settings menu's row model (on and off, choice, number, action rows, visibility predicates, the step rules), not storage. The plan gives all of `Config/` to F1; see contradictions.

## legacy/OniAccess/Dev

- `legacy/OniAccess/Dev/DevApi.cs`: F1, carry. `Screen()` must read the screen manager instead of the handler stack.
- `legacy/OniAccess/Dev/DevInput.cs`: F1, carry. Key injection patches and the action dispatch are independent of the handler stack.
- `legacy/OniAccess/Dev/DevModuleRoutes.cs`: F1, carry. `/input`, `/loadsave`, the speech tap and mute wiring stay; `/gui` changes to the graph dump.
- `legacy/OniAccess/Dev/GuiInspector.cs`: F1, reference. Handler-stack dump becomes ATS's graph dump; the `KScreenManager.screenStack` part (29-40) stays as knowledge, without `Traverse`.

## legacy/OniAccess/Handlers

- `legacy/OniAccess/Handlers/BaselineHandler.cs`: dropped: handler stack. Its "Loading" line is knowledge for F1.
- `legacy/OniAccess/Handlers/BaseMenuHandler.cs`: dropped: deleted by the end state. Knowledge for F1: wrap sounds (169-204), search routing (250-279), search suppression on open (285-291), IME handling (296-332), Escape clears search (395-403).
- `legacy/OniAccess/Handlers/BaseScreenHandler.cs`: dropped: handler-stack base (not named in the end state's Deleted list, but goes with the stack). Knowledge: `TryLineReview` (117-129, F1), `PlaySound` through `KFMOD.PlayUISound` (144-150, F1).
- `legacy/OniAccess/Handlers/BaseTableHandler.cs`: dropped (end state "Deleted" names `BaseTableHandler`). Its behaviour is recorded in `docs/rewrite-inventory/parity-S5.md` "Shared table behaviour". Knowledge worth keeping goes to the graph's table (`GraphSheet`, F1/K1) or an S5 helper: `GetLiveMinionsForWorld`, `GetStoredMinions`, the stored group's world id and "Stored" name (`GetWorldName`), the world filter cycle (`RebuildFilteredWorldIds`, `ApplyWorldFilter`, `CycleWorldFilter`), `FindInitialRow`, the row and column dedupe of `BuildCellParts`, `CellMeta`'s verbose counts, `CycleSort`'s three-step cycle. Goes: the row-kind list, index cursor, `Tick` key polling, help entries, `HUD_*` sound calls per move.
- `legacy/OniAccess/Handlers/ConfigHandler.cs`: X1, reference. The full settings list (163-462) and key behaviour.
- `legacy/OniAccess/Handlers/ConsumedKey.cs`: dropped: deleted by the end state.
- `legacy/OniAccess/Handlers/ContextDetector.cs`: dropped: deleted by the end state. Knowledge for F1's screen manager: the registry of screens (135-344), one handler per screen instance (89-97), rebuild order on toggle (353-417).
- `legacy/OniAccess/Handlers/HandlerStack.cs`: dropped: deleted by the end state. Knowledge: stale sweep rules (233-262), help collection walk (264-284, X1).
- `legacy/OniAccess/Handlers/HelpEntry.cs`: dropped: deleted by the end state. Knowledge: Mac key-name rewriting and Mac-unavailable entries (17-42) for whichever thread renders key names (see contradictions).
- `legacy/OniAccess/Handlers/HelpHandler.cs`: X1, reference.
- `legacy/OniAccess/Handlers/IAccessHandler.cs`: dropped: handler stack.
- `legacy/OniAccess/Handlers/ISearchable.cs`: dropped: replaced by the graph's type-ahead.
- `legacy/OniAccess/Handlers/NavigableGraph.cs`: dropped: deleted by the end state (research and skills become tables).
- `legacy/OniAccess/Handlers/NavTreeHandler.cs`: dropped: deleted by the end state. Knowledge for F1: drill and back speech (135-168), ancestor context prefix (250-321), review focus key as path (276-283).
- `legacy/OniAccess/Handlers/RectangleSelection.cs`: M1, carry. Pure state (corners, rectangles, exclusion, hollow, summaries, drag sound). Also used by M2's build rectangle mode and by K3's tile cursor (`FormatDimensions` for the rectangle size setting). Its tests are in `legacy/OniAccess.Tests/Program.cs`.
- `legacy/OniAccess/Handlers/TextPromptHandler.cs`: K1, reference. The synthetic field cloned from the `FileNameDialog` prefab (81-111) is knowledge for a text prompt node; M3 and M4 call it.
- `legacy/OniAccess/Handlers/TypeAheadSearch.cs`: F1, carry the matching core (`MatchTier` 454-500, `MatchWordPrefixTokens` 510-548, `SortByLength` 417-439, the tier merge in `Search` 250-321, `CycleStartsWithResults` 347-363) if WOTR's copy is not changed back to ONI's ranking; drop `HandleKey` and `HandleChar`.
- `legacy/OniAccess/Handlers/VoicePickerHandler.cs`: X1, reference.

## legacy/OniAccess/Handlers/Build

- `legacy/OniAccess/Handlers/Build/ActionMenuHandler.cs`: M2, reference (the screen mixes M1's tools and sandbox tools with M2's categories; see contradictions). Keep: the root order, `ActivateBuilding` ordering (mode in place and tool events muted before `SelectBuilding`), `MoveToCategory` fallback, `FindDefPath`, `GetSandboxToolInfos` (Sample excluded). Goes: the `NavTreeHandler` structure.
- `legacy/OniAccess/Handlers/Build/BuildInfoHandler.cs`: M2, carry. Keep the row builders `AddDescriptionItem`, `AddBaseAttributeItem`, `AddMaterialEffectsItem`, `AddFacadeItem`, `AddDescriptorItems`, `AddMergedDescriptorItem`, `AddRoomTypeItem`, `AddMaterialItems`, `BuildMaterialLabel`, `_hiddenRoomTags`. Goes: the `BaseMenuHandler` list and index focus.
- `legacy/OniAccess/Handlers/Build/BuildMenuData.cs`: M2, carry. Keep: `GetVisibleCategories`, `GetGroupedBuildings`, `GetFullBuildTree`, `HasAnyResearchedBuilding`, `GetSubcategoryDisplayName`, `GetCategoryDisplayName`, `BuildLabel`, `FormatCost`, `FormatMissingMaterials`, `FormatIngredientList`, `SelectBuilding`, `IsUtilityBuilding`, both `GetOrientationName`, `InputEndOffset`, `IsHorizontalFlowBuilding`, `IsVerticalFlowBuilding`, `IsFlowBuilding`, `FlowInputOffset`, `GetMaterialSelector`, `GetMaterialSummary`, `GetIngredientCategoryName`, `BuildNameAnnouncement`, `GetCurrentOrientation`, `DefaultFacadeId`. Goes: the reflection fields `_selectedBuildingGameObject` and `_materialSelectors` (typed access), the static `_selectBuildingInProgress` flag if the redirect is redesigned. The orientation and flow helpers are also called by `Handlers/Tiles/Sections/ConduitSection.cs` (K3) and `Handlers/Screens/Details/BlueprintTab.cs` (K2), and `DefaultFacadeId` by `Handlers/Screens/SelectModuleHandler.cs`.
- `legacy/OniAccess/Handlers/Build/BuildToolHandler.cs`: M2, carry. Keep: `BottomLeftToOriginOffset`, `InputEndToOriginOffset`, `GetOriginCell`, `AnnounceInitialState`, `GetPrebuildError`, `HandlePrebuildError`, `PlaceRegular`, `UtilityPlacement`, `UtilityPlaceAndExit`, `BuildLinePath`, `IsUtilityLineValid`, `ValidateUtilityPath`, `SimulateUtilityDrag`, `GetActiveUtilityTool`, `GetUtilityToolType`, `Rotate`, `RotateReverse`, `AnnounceRotation`, `BuildExtentText`, the rectangle methods (`ToggleRectMode`, `RectSetCorner`, `RectShiftSpace`, `RectConfirm`, `SubmitBuildRectangles`, `CountValidPlacements`, `ReadBuildPriority`), `QuickCancel`, `FindMatchingConstruction`, the port layout (`AnnouncePortLayout`, `CollectConduitPorts`, `CollectSecondaryConduitPorts`, `CountGenericSecondary`, `CollectPowerPorts`, `CollectLogicPorts`, `CollectLogicGatePorts`, `CollectRadboltPorts`, `FormatPort`, `FormatOffset`, `ConduitTypeToGroup`), `SetPriority`, `OnActiveToolChanged`'s cases. Replace: `HasSufficientMaterials` (stop calling `GetSelectedElementAsList`; count sandbox mode as the game does), `IsValidUtilityCell` (call the game's `CheckValidPathPiece`), the reflection fields `_buildToolLastDragCell` and `_onDragTool` (typed). Goes: lifecycle, `Tick` polling, consumed keys, help lists, `Instance`, `QueueOverlayAndPop`, `PushToolHandlerFor` (the general dispatcher replaces it).
- `legacy/OniAccess/Handlers/Build/FacadePickerHandler.cs`: M2, reference. Keep `RebuildList` (default first, unlocked permits only, name and description) and the selected mark.
- `legacy/OniAccess/Handlers/Build/MaterialPickerHandler.cs`: M2, reference. Keep: `RebuildList` (active toggles, sufficient first, descriptors, selected mark), `PositionOnSelected`, the refusal of insufficient materials. Replace `SelectMaterial` with pressing the toggle.

## legacy/OniAccess/Handlers/Notifications

- `legacy/OniAccess/Handlers/Notifications/MessageDialogFrameHandler.cs`: E1, reference (see contradictions: S4 owns "story, event and error messages", this is the notification message dialog). Keep: which `MessageDialogFrame` members are read (title, body texts, video button, close, next message, don't show again), the inverted don't-show-again state, inline codex links and the link chooser. Goes: `BaseWidgetHandler`, discovery, `Traverse`, the nested `MessageLinkMenuHandler` as a handler.
- `legacy/OniAccess/Handlers/Notifications/NotificationActivator.cs`: E1, carry. Keep `Activate` (the allowed bypass "opening one notification out of a group"), the Demolior camera focus, cursor jump with `SetPendingJump` for another world, `ShowMessage`, `DismissGroup`, `PendingAchievementIds`. The `Traverse` reads of `dialogPrefabs` and `messageDialog` become typed member access. Name the game method it stands in for: `NotificationScreen.OnClick` and `NotificationScreen.ShowMessage`.
- `legacy/OniAccess/Handlers/Notifications/NotificationAnnouncer.cs`: E1, reference. Keep the rules: quiet-window batching that restarts on each arrival, the per-title count delta (speak only groups whose count rose), removals silent, title-plus-count format. Goes: its own load phase (folds into the one load gate), the `Tick` driven by `TileCursorHandler`, the first-group interrupt (end state: game events queue).
- `legacy/OniAccess/Handlers/Notifications/NotificationMenuHandler.cs`: E1, reference. Keep labels, Delete to dismiss with the refusal, empty line, sounds. Goes: `BaseMenuHandler`, `HelpEntry` list, key polling of Delete, Escape and Enter in `Tick`, index clamping.
- `legacy/OniAccess/Handlers/Notifications/NotificationSubmenuHandler.cs`: E1, reference. Keep the member label rules (message title, bullet strip, coordinates, numbered fallback, own tooltip). Goes: `BaseMenuHandler`, auto-pop in `Tick`, double `HandlerStack.Pop`. Becomes a submenu on the graph.
- `legacy/OniAccess/Handlers/Notifications/NotificationTracker.cs`: E1, carry. Keep the subscription to `NotificationManager.notificationAdded` and `notificationRemoved`, the seeding from the manager's private `notifications` list (becomes a typed read), the (Type, Idx) sort and grouping by `titleText`, and `NotificationGroup.GetMemberTooltipText` (one member evaluated alone). Goes: the cached `_notifications` and `_groups` lists if the new menu can read the manager's live list on each render; the `OnChanged` event plumbing becomes the dispatcher's.

## legacy/OniAccess/Handlers/Resources

- `legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs`: S5, reference. Keep: the tree shape (synthetic pinned category first, `contextLabel`, search filter excluding pinned copies), the pin and clear-all speech and sounds, `OpenInstance`'s refusal. Goes: `PinnedOffset` cursor fix-ups (focus by identity), direct `pinnedResources` writes (press `PinToggle`; clear-all through the pinned panel's `clearAllButton` or a stated bypass), `Traverse` on `searchInputField`, `ConsumedKeys`, `Tick`, `HandlerStack.Push`.
- `legacy/OniAccess/Handlers/Resources/ResourceHelper.cs`: S5, carry. All of it is live data queries: `GetCategories`, `GetResources`, `GetPrimaryMeasure`, `BuildCategoryLabel`, `BuildResourceLabel`, `FormatAmount`, `GetTrendWord`, `GetMeasure`, `GetPinnedResources`, `GetInstances`. `BuildPinnedSpeech` is used only by the map's Shift+P (`TileCursorHandler.ReadPinnedResources`), so it is shared with the thread that owns that key (M4 or K3; see contradictions). The doc comment on `GetInstances` says "sorted by cell" but it sorts by amount.
- `legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs`: S5, reference. Keep: `BuildInstanceLabel`, the close-then-jump order in `ActivateCurrentItem`. Goes: `HandlerStack` push and pop, the four direct audio calls (the cursor's "moved" event does that).

## legacy/OniAccess/Handlers/Sandbox

- `legacy/OniAccess/Handlers/Sandbox/SandboxParamMenuHandler.cs`: M1, reference. Keep: the row order in `DiscoverWidgets`, `ReadSelectorValue`, `ReadSliderValue`, `FormatSliderRaw`, `ReadTargetLayer`, `IsTargetingBackground` (the game has `IsTargetingBackwall`), the step rules in `AdjustCurrentItem`. Goes: `BaseWidgetHandler`, `_widgets` discovery, `OnRefreshDisplay` rediscovery.
- `legacy/OniAccess/Handlers/Sandbox/SandboxSelectorHandler.cs`: M1, reference. Keep `BuildOptionLists` (filter conditions per category, flat lists) and the option names. Goes: `NavTreeHandler` structure.
- `legacy/OniAccess/Handlers/Sandbox/SandboxToolHandler.cs`: M1, carry. Keep: `RectangleToolTypes`, `SingleCellToolTypes`, `AllSandboxToolTypes`, `IsSandboxTool`, `AllowsUnexplored`, `SetCorner`, `ClearRectAtCursor`, `SubmitRectangleTool`, `SubmitSingleCellTool`, `PlaceAtCursor`, `ApplySingleCell`, `SubmitBrushCells` (reflection becomes typed), `SampleAtCursor`, `GetToolLabel`, the flood profile in `OnActivate`. Goes: lifecycle, `Tick` polling, consumed keys, help, `Instance`, `DeactivateToolAndPop`'s stack walk.

## legacy/OniAccess/Handlers/Screens

- `legacy/OniAccess/Handlers/Screens/AssignmentGroupControllerHandler.cs`: S3, reference. Keep: `GetAllRows` split into same-world and off-world groups, `BuildRowLabel` (name, pilot designation except off-world, assigned state), `ToggleRow` feedback ("assigned" or "unassigned", "N total" from `GetMembers().Count`), the opening line (title, "N assigned"). Goes: reflection fields, row capture by index, designation-text comparison for off-world (use the game's same-world test or the designation reference live), direct `onClick` invoke, handler-stack Escape.
- `legacy/OniAccess/Handlers/Screens/BaseWidgetHandler.cs`: dropped: deleted by the end state. Knowledge for K1: activate dispatch (220-253), slider adjust and sounds (260-279), disabled press (225-230), tooltip composition (301-303).
- `legacy/OniAccess/Handlers/Screens/ColonySetupHandler.cs`: S4. Reference; it becomes three screens (`ModeSelectScreen`, `ClusterCategorySelectionScreen`, `ColonyDestinationSelectScreen`). Keep: `BuildClusterSelectorLabel`, `GetBelt`, `BuildWorldTraitLabels`, `BuildShuffleTraitsSpeech`, `DiscoverClusterInfoWidgets` (the nearby and distant split), the game-mode titles from STRINGS in `DiscoverGameModeWidgets` and `DiscoverModeSelectWidgets`, the story state and description rules in `BuildStoryTraitSpeech`, the section and row rules of `DiscoverMixingWidgets` (title fallbacks, `LabelNoOptions`, `OverlayDisabled`, Checkbox and Cycler children), the label fallbacks in `DiscoverSettingsWidgets`, the `Refresh` then `ValueToolTip` read in `CycleDropdown`, the coordinate-field deactivation in `OnActivate`, the tab-1 reset in `HandleKeyDown`. Goes: `_inCustomize`, `_inInfoSubmenu`, `_pending*` flags, `Tick` key polling, `SyncGameTab` and every reflection call to `CustomizeClicked`, `CustomizeClose`, `RefreshMenuTabs`, `OnAsteroidClicked`.
- `legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs`: S5, reference (the main menu entry to this screen is S4's; see contradictions). Keep: `FormatColonyEntry`, `FormatDuplicant`, `FormatBuilding`, `FormatStat`, `BuildBuildingItems`'s copy, sort and skip, `BuildAchievementItems`'s filters, `AppendVictoryRequirements`, `GetAchievementStatus`, `IsAchievedByAnyColony`, `GetInGameAchievementStatus`, `ReadWidgetProgress`, `AnnounceAchievements`' timing, the in-game test in `OnActivate`. Goes: `CacheButtons`/`LoadColonyData`/`BuildAchievementSpeechLive` `Traverse` reads (typed fields), the item list and section index, `ClickExplorerButton`'s index matching (focus by colony identity).
- `legacy/OniAccess/Handlers/Screens/ConfirmDialogHandler.cs`: K1, reference.
  - Also noted by the S4 reader: K1; the save screen and load screen depend on them.
- `legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs`: S5, reference. Keep: `BuildColumnList` (mirrors the game's column set), `GetColumnStatus`, `GetQoLValue`, `GetConsumableValue` (the morale calculation), `GetDefaultValue`. Goes: rows, `Tick`, and the direct writes in `ToggleMinionPermission`, `ToggleDefaultPermission`, `ToggleColumn` (press the game's checkbox widgets).
- `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs`: K2, reference. Structure goes: the NavTree handler base, `RefreshSections` and the merge, the pending-speech flags, key polling in `Tick` (Backslash, Ctrl+Tab), `HelpEntries`, the static `SuppressNextActivation` and `PreserveNavigationOnReactivate` flags, `Traverse` on `tabHeader`, `tabs` and `TabTitle`. Knowledge to keep: `DisplayName` and `GetInfoSubtitle` (title line, hat lookup, which targets have no subtitle), `RebuildActiveTabs` and `GetTabSectionKind` (tab availability from the game's own toggles and `SidescreenTab.IsVisible`, the three groups), `SpeakFirstSection` (first line rules and the three empty-tab lines), `AdjustSlider` (the `onMove` invoke and boundary sounds), `FindActiveRadioIndex` (the alarm's `notificationType` match), `ActivateCopySettings` (the no-copyable-settings refusal), the Escape-to-`DeselectAndClose` rule, and the deferral of speech until the game has refreshed the target.
- `legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs`: S5, reference. Keep: `GetDiagnosticIds` (filter and sort), `BuildDiagnosticLabel`, `BuildCriterionLabel`, `GetPinStateLabel`. Goes: `TogglePin`/`ToggleCriterion` direct writes (press the row's and criterion's `PinToggle`), `Traverse` on `searchInputField`, `Tick`, `ConsumedKeys`, `CloseScreen`.
- `legacy/OniAccess/Handlers/Screens/ErrorScreenHandler.cs`: S4, with F1 for detecting a non-`KScreen` and for key routing while `KScreenManager` input is off. Reference. Keep: the opening line, Continue only when shown, "continuing" and "cannot continue", repeat on any key. Goes: Unity key polling, `IAccessHandler`. See contradictions on whether this belongs in the host.
- `legacy/OniAccess/Handlers/Screens/EventInfoHandler.cs`: S4. Reference. Keep: the line order header, description, location, time with the shown checks, the header as screen name, buttons under `buttonsGroup`. Goes: deferral and retries.
- `legacy/OniAccess/Handlers/Screens/FileNameDialogHandler.cs`: K1, reference.
  - Also noted by the S4 reader: K1; the save screen and load screen depend on them.
- `legacy/OniAccess/Handlers/Screens/ImmigrantScreenHandler.cs`: S4. Reference. Keep: care package reads through the container's `GetSpawnable*` and `GetCurrentQuantity` methods with `carePackageInstanceData` as the ready test (`DiscoverCarePackageWidgets`), the reject dialog labels from game strings (`DiscoverRejectionDialogWidgets`), Print as select then proceed (`ActivateChoose`, `Tick`), Escape pressing `closeButton` or `cancelRejectionBtn` (`HandleKeyDown`). Goes: slot state, dialog-state polling, direct `SelectDeliverable`.
- `legacy/OniAccess/Handlers/Screens/IReviewableTab.cs`: dropped: handler stack.
- `legacy/OniAccess/Handlers/Screens/IScreenTab.cs`: dropped: handler stack.
- `legacy/OniAccess/Handlers/Screens/KeyBindingsHandler.cs`: K1, reference. The one-frame delayed click (221-237) and the `waitingForKeyPress` watch (160-200) are must-keep knowledge.
  - Also noted by the S4 reader: K1; two lines in must-not-lose's front end section are theirs.
- `legacy/OniAccess/Handlers/Screens/KleiItemDropHandler.cs`: S7, reference. Keep `BuildItemAnnouncement` (carry that method), the reveal-on-server-confirmation timing and the stage rules; the static pending fields, `MaxDiscoveryRetries`, per-frame `DiscoverWidgets` and `Traverse` go.
- `legacy/OniAccess/Handlers/Screens/LockerMenuHandler.cs`: S7, reference. Keep button set, claim-state label and descriptions, offline line, the game's typo field name `buttonOutfitBroswer`; `BaseWidgetHandler` and `Traverse` go.
- `legacy/OniAccess/Handlers/Screens/MainMenuHandler.cs`: F1 (wave 1 step 11 proof screen). Reference. If F1's proof covers only the button list, the DLC and News parts pass to S4 (see contradictions). Keep: the Resume button lookup, the `logoDLC1` plus `logoGroup` pairing with `reverseDlcLogoOrder` (`DiscoverDLCWidgets`, `AddDLCWidget`), the DLC status rule (`GetDlcStatus`), MOTD header and body via `GetParsedText` (`DiscoverNewsWidgets`), the news box's `urlOpener.triggerButton` press (`ActivateCurrentItem`). Goes: section index, discovery, `Traverse` reads.
- `legacy/OniAccess/Handlers/Screens/MinionSelectHandler.cs`: S4. Reference. Keep: the top-level item set (`DiscoverTopLevelWidgets`), the empty colony name follow-up (`Tick`), the slot order (`DiscoverSlotWidgets`), filter labels (`GetInterestFilterLabel`, `GetModelFilterLabel`), the post-change announcements (`AnnounceAfterReroll`, `AnnounceAfterFilterChange`, `AnnounceAfterModelChange`, `AnnounceAfterColonyShuffle`, `QueueNameAndInterests`), tooltip suppression list (`GetTooltipText`). Goes: dupe-mode state, slot index, retries, reflection into `onEntrySelectedAction`, `FindWidgetByTag`.
- `legacy/OniAccess/Handlers/Screens/ModsHandler.cs`: S4. Reference. Keep: entry references `Title`, `EnabledToggle`, `ManageButton`, and the live Toggle all label. Goes: label-match focus restore (replaced by identity), `GetButtonFieldName`.
- `legacy/OniAccess/Handlers/Screens/OptionsMenuHandler.cs`: K1, reference (options is redesigned).
  - Also noted by the S4 reader: K1; two lines in must-not-lose's front end section are theirs.
- `legacy/OniAccess/Handlers/Screens/OwnablesSecondHandler.cs`: S2, reference. Keep: the label in `GetItemLabel` (None row, item name, `InfoDescription`, assigned status, coordinates, selected prefix), the opening line in `Tick`, the close path in `CloseScreen` (clear the parent's selected slot rather than only clearing the secondary screen). Goes: the `BaseMenuHandler` base, the `FieldInfo` fields, `FindParentScreen` (reads `DetailsScreen.sideScreens` by reflection), index clamping, activation by invoking `OnRowClicked` and `noneRow.onClick`.
- `legacy/OniAccess/Handlers/Screens/PauseMenuHandler.cs`: F1 (proof screen per the plan; it is not front end, it is in game). Reference. Keep: the coordinate line from `CustomGameSettings.GetSettingsCoordinate` (`OnActivate`), the `clipboard.button` copy button and its label from the tooltip's first line (`AddWorldSeedCopyButton`), `ButtonInfo.text` paired with `buttonObjects` (`DiscoverWidgets`). Goes: everything else.
- `legacy/OniAccess/Handlers/Screens/PrinterceptorCatalogTab.cs`: S7, reference. The catalog is rebuilt by the mod from `EggCrackerConfig` and seed tags; the rewrite should read the game's `optionButtons` instead. Keep the creature-name-for-egg and plant-name-for-seed naming rule (`GetCritterDisplayName`).
- `legacy/OniAccess/Handlers/Screens/PrinterceptorDetailsTab.cs`: S7, reference. Keep line order and cost/wallet formulas (`GetCurrentCost`, `GetCurrentWallet`); `ActivatePrint`'s direct `selectedEntityTag` set is replaced by pressing the entry toggle.
- `legacy/OniAccess/Handlers/Screens/PrinterceptorScreenHandler.cs`: S7, reference (tab shell goes; Tab-on-entry opens details is the knowledge).
- `legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs`: S5, reference. Keep: column set (`OnTableActivate`), cell text (`GetCellValue`, `GetPriorityName`, `GetDisablingTraitName`), the sort comparison in `BuildRowList`, and the edit rules with their refusals (`SetCellPriority`, `AdjustCell`, `AdjustRow`, `SetColumnPriority`, `AdjustColumn`). Goes: `BuildRowList`'s row list, `Tick`, `ActivateReset`'s `Traverse` call (press `resetSettingsButton`), `ActivateToolbarItem`'s direct write (press `toggleAdvancedModeButton`).
- `legacy/OniAccess/Handlers/Screens/RecipeQueueHandler.cs`: S2, reference. Keep the knowledge: the label builders `BuildRecipeInfoLabel`, `BuildSlotLabel`, `BuildQueueLabel`, `BuildInfiniteLabel`, `GetMaterialLabel`, `BuildDurationText`, `FormatSeconds`, the material order in `GetMaterialTagsForSlot`, the selected-recipe match in `GetSelectedRecipe`, the step sizes and wrap sounds in `AdjustQueueCount`, the single-recipe guard in `CycleRecipe`. Goes: the `NavTreeHandler` base, `BuildRoots`/`BuildMaterials` tree building, the reflection `FieldInfo` fields and their static checks (all become typed member reads), `_pendingActivation`/`Tick`, `HandleKeyDown` for Escape, `ResetOwnerToggleState` (writes private fields; replaced by pressing the recipe's toggle), `ClickMaterial`/`AdjustQueueCount`/`CycleRecipe` as written (they invoke `onClick` or call `CycleRecipe`; replaced by real clicks on the screen's own controls).
- `legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs`: S5, carry. Keep: `BuildSections`, `GetVisibleTypes`, `CollectNotes`, `GetCycleTitle`, `FormatValue`, `BuildStatLabel` (with the game's denominators), `BuildContextLabel`, `BuildNoteLabel`, the three-level shape of `BuildRoots`/`BuildStats`/`BuildLevel2`. Goes: `NavTreeHandler` base, `_currentDay` (press `prevButton`/`nextButton` and read the screen's `currentReport`), `ActivateColonySummary`'s direct call (press `summaryButton`).
- `legacy/OniAccess/Handlers/Screens/ResearchScreenHandler.cs`: S6, reference. Keep the knowledge that the banked points line is spoken on open (`OnActivate`). Tab handling and `JumpToTreeTab` go (`TabbedScreenHandler` is deleted, the tree tab is replaced by a table).
- `legacy/OniAccess/Handlers/Screens/SaveLoadHandler.cs`: S4. Reference; redesigned (end state "Screens"). Keep: migration panel first (`IsMigrationPanelActive`, `DiscoverMigration`, `AfterMigrationAction`), the colony and save line parts (`BuildColonyEntryLabel`, `BuildSaveEntryLabel`, `IsLabelActive`), untyped `GetReference` then `LocText` (`GetReferenceText`), the detail field list and AutoInfo (`DiscoverSaveDetail`), the row click that fills details (`TransitionToSaveDetail`), the view's Back reference (`TransitionToColonyList`). Goes: `ViewLevel`, `_pendingViewTransition`, the fallbacks, cursor index save and restore, stale-object polling.
- `legacy/OniAccess/Handlers/Screens/SaveScreenHandler.cs`: S4. Reference. Keep: `activeSelf` for clones and "title, date" (`DiscoverWidgets`, `BuildSaveEntryLabel`). Goes: the rest.
- `legacy/OniAccess/Handlers/Screens/ScheduleScreenHandler.cs`: dropped. A `TabbedScreenHandler` wrapper (deleted structure); its only knowledge is that the screen opens on the Schedules tab with the grid suffix, recorded in parity.
- `legacy/OniAccess/Handlers/Screens/SelectModuleHandler.cs`: S3, reference. Keep the knowledge: `GetVisibleModules` (game `moduleButtonSortOrder`, only active buttons), `GetModuleLabel` (name, not buildable plus reasons, selected, `Desc`, `Effect`), `GetModuleErrorTooltip` (the game's private `GetErrorTooltips`), `GetMaterialSlotLabel` (private `activeIngredient` mass and tag), `GetMaterialItemLabel` (active world inventory including related worlds), `SelectMaterialAtIndex` (game refusal detected by `CurrentSelectedElement` not changing, "Negative" sound, repeat the material), `GetFacadeKeys` (default facade first), `ClickBuild` (disabled path: "Slider_Boundary_Low" sound and reasons), `GetVisibleSections` (materials only with a selected module, skin only with facade toggles). Goes: `NavTreeHandler` base, `HelpEntries`, `Tick` pending-activation speech, the static `FieldInfo`/`MethodInfo` reflection, index-based node building, direct calls to `SelectModule`, `TrySelectMaterial` and `SelectedFacade` (end state presses the toggles), `CloseScreen`'s handler-stack pop.
- `legacy/OniAccess/Handlers/Screens/SkillsScreenHandler.cs`: S6, reference. Knowledge: initial duplicant from `CurrentlySelectedMinion` or the first live one, and that `SetSelectedDupe` writes the game screen's `CurrentlySelectedMinion`. Tab handling goes.
- `legacy/OniAccess/Handlers/Screens/StarmapScreenHandler.cs`: S7, reference. Keep the opening-context knowledge (`DetectPreSelectedRocket`, `DetectTelescopeTarget`, which tab opens first). The `TabbedScreenHandler` shell, shared-state fields and `JumpToDetailsTab` go.
- `legacy/OniAccess/Handlers/Screens/StoryMessageHandler.cs`: S4. Reference. Keep: "title. body" and the button with "OK" fallback. Goes: retry count and deferral (the graph renders live).
- `legacy/OniAccess/Handlers/Screens/TabbedScreenHandler.cs`: dropped: deleted by the end state. Knowledge for F1: tab wrap sounds and verbose tab position (138-146, 75-82).
- `legacy/OniAccess/Handlers/Screens/TranslationHandler.cs`: S4. Reference. Keep: the private `buttons` list, the "Title" placeholder fallback to the object name, and `GetSelectedButtonName`. Goes: the rest.
- `legacy/OniAccess/Handlers/Screens/VideoDescriptions.cs`: S4. Carry. Pure data; the `LocString` keys must not change.
- `legacy/OniAccess/Handlers/Screens/VideoScreenHandler.cs`: S4. Reference. Keep: "Video playing", the 0.3 volume on `audioHandle`, the time cursor per clip (`Tick`), `closeButton.activeSelf` as the sign the buttons are live, the overlay text (`DiscoverWidgets`). Goes: phase flags and per-frame rediscovery.
- `legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs`: S5, carry. Most of the file is the column definitions and value builders, which survive: `OnTableActivate`'s column list with sort keys, `FormatAmountBreakdown`, `GetStressValue`, `GetMoraleValue`, `GetPowerBanksValue`, `GetFullnessValue`, `GetHealthValue`, `GetSicknessValue`, `GetSicknessLabel`, `GetSicknessDetail`. Goes: `BuildRowList`, `GetColumnName`, `GetRowLabel`, `OnEnterPressed`'s direct `SelectAndFocus` and cursor jump (press the name column's focus action).
- `legacy/OniAccess/Handlers/Screens/WattsonMessageHandler.cs`: S4. Reference. Keep: `ReadWelcomeText` (layout `welcomeMessage`, then the Spaced Out or base body). Goes: the rest.
- `legacy/OniAccess/Handlers/Screens/WorldGenHandler.cs`: S4. Reference. Keep: the 25 percent steps with completion checked first (`Tick`), `offlineWorldGen.currentPercent` (`GetCurrentPercent`). Goes: the 2 second poll timer, the `percentText` parse fallback (typed access makes it unneeded).

## legacy/OniAccess/Handlers/Screens/ClusterMap

- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterEntityPickerHandler.cs`: S7, reference. Becomes a plain graph list; the pop-before-select ordering is a handler-stack artefact and goes.
- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterMapHandler.cs`: S7, reference. Keep `FindStartLocation`, `FindHomeLocation`, `HandleEnter`'s selectable filter and "Select_empty" sound, `SwitchToWorld`, the destination-mode Escape logic in `HandleKeyDown` (m_closeOnSelect branch); `ConfirmDestination` is replaced by the game's `SelectHex`. The key polling in `Tick`, `_consumedKeys`, `_helpEntries` and the `Traverse`/`AccessTools` reads of `m_closeOnSelect`, `m_destinationSelector` and `SetMode` go (typed access).
- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterMapTaxonomy.cs`: S7, carry (category keys and order; offline tests use it).
- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanEntry.cs`: S7, carry.
- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanNavigator.cs`: S7, carry with changes. Keep `ScanGrid`, `LayerToCategory`, `FormatCurrentItem`, `OrientItem`, `Teleport`/`TeleportBack`, `SearchRefresh`, wrap sound. The snapshot lifetime (`EnsureSnapshot`, `Refresh` as the only rebuild) changes if the always-current scanner rule is applied; the empty `AutoMoveIfEnabled` stub goes.
- `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanSnapshot.cs`: S7, carry (pure grouping and sorting, covered by offline tests). `RemoveInstance` and `PruneEmptyItem` are not called by any cluster code (unused in play).
- `legacy/OniAccess/Handlers/Screens/ClusterMap/HexAnnouncer.cs`: S7, carry. Remove the private extension `GetHiddenEntitiesOfLayerAtCell(this ClusterGrid, AxialI)`, which shadows nothing (the game's method takes a layer argument) but reads `cellContents` directly; keep its rule.
- `legacy/OniAccess/Handlers/Screens/ClusterMap/HexCoordinates.cs`: S7, carry (pure, tested).
- `legacy/OniAccess/Handlers/Screens/ClusterMap/HexCursor.cs`: S7, carry (pure apart from `IsValidCell`). The end state also lists "the hex cursor" under foundation work; see contradictions.
- `legacy/OniAccess/Handlers/Screens/ClusterMap/HexPathfinder.cs`: S7, carry (BFS and result formatting).

## legacy/OniAccess/Handlers/Screens/Codex

- `legacy/OniAccess/Handlers/Screens/Codex/CategoriesTab.cs`: S6, reference. Knowledge: drill rules (category drills on Enter, entry opens, Right into sub-entries), `BuildSearchableEntries` and `PathFor` (search frontier over entries, sub-entries and categories, articles first, rebuilt per keystroke), `NavigateToEntry`. The `NavTreeHandler` subclass goes; search scopes come from the foundation's graph.
- `legacy/OniAccess/Handlers/Screens/Codex/CodexHelper.cs`: S6, carry. All of it is game knowledge: `GetTopCategories`, `IsTopCategoryVisible`, `IsCategory`, `GetEntriesInCategory`, `GetEntriesForYAMLCategory`, `IsEntryVisible`, `HasUnlockedContent`, `CategoryOrder`, `ResolveCategoryName`, `GetCategoryDisplayName`, `GetEntryName`, the container, widget and sub-entry visibility tests, `GetVisibleSubEntries`, `GetSubEntryName`, `ExtractTextLinks`. `ExtractTextLinks` is also used by `Handlers/Notifications/MessageDialogFrameHandler.cs` (see contradictions).
- `legacy/OniAccess/Handlers/Screens/Codex/CodexScreenHandler.cs`: S6, reference. Knowledge: deactivate the game's `searchInputField` on open; Tab and Escape from Content return to Categories on the current article; any `ChangeArticle` switches to Content. The `Traverse` read of `searchInputField` becomes typed; the tab handler goes.
- `legacy/OniAccess/Handlers/Screens/Codex/ContentTab.cs`: S6, carry for the article builder, reference for the rest. Keep `RebuildWidgetList`, `AddPreTitleLinkItems`, `AddElementCategoryItems`, `GetNextBodyText`, `TryAddSubEntriesItem`, `IsSubEntryOfArticle`, `SeekToSubEntry`, `ApplyPendingSubEntry`, `FollowLink`. Rework: `NavigateHistory` (`Traverse` on private history methods; press `backButtonButton` and `fwdButtonButton`), `PlayVideo` (the game's `VideoWidget.button`). Goes: `BaseMenuHandler` subclassing, `HandleInput`, `JumpNextGroup` and `JumpPrevGroup` (engine), `HandleLeftRight`.
- `legacy/OniAccess/Handlers/Screens/Codex/LinkMenuHandler.cs`: S6, reference. Becomes a graph submenu; knowledge is only "{N} links" and Escape closes.
- `legacy/OniAccess/Handlers/Screens/Codex/WidgetTextExtractor.cs`: S6, carry. All speech per widget type, `MergeSubBullets`, `GetConverterSummary`, `BuildSuppressedRows`, `IsSuppressedRow`, link extraction. The `Traverse` reads of private panel fields (`complexRecipe`, `recipe`, `useFabricatorForTitle`, `title`, `ins`, `outs`, `Converter`, `sourceElement`, `transitionType`, `data`, `label`) become typed access. `AddTagLink` and `AddNameLink` need checking against the game's `UI.ExtractLinkID` (see probes).

## legacy/OniAccess/Handlers/Screens/Details

- `legacy/OniAccess/Handlers/Screens/Details/ActionsTab.cs`: K2, carry. Keep `AddUserMenuButtons` (the `selected == target` guard, tooltip appended), `GetDirectionPrefix`, the order of the section, the title bar buttons. Goes: `Traverse` on `selected`, `buttonInfos`, `TabTitle`; `UserMenuButtonWidget` calling `onClick` (press `buttonGo`'s `KButton`); `WidgetDiscoveryUtil.TryAddButtonField`.
- `legacy/OniAccess/Handlers/Screens/Details/BlueprintTab.cs`: K2, carry. Keep building, duplicant and vista layouts, `ReadItemList`, `ReadToggleName` (first tooltip line, read raw), `AddRotateButton` (orientation from `BuildMenuData.GetOrientationName`, owned by M2), `GetCategoryName`. Goes: `Traverse`. S7 owns the outfit screens the Edit button opens.
- `legacy/OniAccess/Handlers/Screens/Details/ChoresTab.cs`: K2, carry. Keep `GetChoreHeader`, `GetRecipeName`, `CollectChores` and the reading of active entries by `activeSelf`. Goes: the `Traverse` call to `Refresh` (check by probe whether it is needed), positional section keys (use the chore).
- `legacy/OniAccess/Handlers/Screens/Details/CollapsiblePanelReader.cs`: K2, carry. `FoldIndentedItems` (lines starting with a space fold into the line before) survives as a helper; the `LabelWidget` output goes.
- `legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs`: K2, reference. Keep `GetFallbackTitle` (the "MISSING" title fallback) and the rule that a section with nothing in it is left out. Goes: `Traverse` on `sideScreens`, the walker call, list-order iteration (use the game's sorted order).
- `legacy/OniAccess/Handlers/Screens/Details/DetailSection.cs`: dropped: widget-list container of the old structure.
- `legacy/OniAccess/Handlers/Screens/Details/ErrandsSideTab.cs`: K2, carry. Keep the three-part layout (schedule, current task, priority groups) and `BuildEntrySpeech`. Goes: `Traverse` on `priorityGroups` and `targetChore`. Fix: the English "Total Priority:" match in `GetPriorityTooltip`.
  - Also noted by the S2 reader: K2 (the Errands tab). Listed because it is the only reader of `MinionTodoSideScreen`, a class in S2's family.
- `legacy/OniAccess/Handlers/Screens/Details/IDetailTab.cs`: dropped: framework interface of the old handler; the new tab contract is K2's own.
- `legacy/OniAccess/Handlers/Screens/Details/MaterialTab.cs`: K2, carry. Keep the two sections, the effects-header skip and `BuildToggleSpeech`. M2 owns the build menu's material picker; this tab is the reconstruct order on a built building. Goes: `Traverse`.
- `legacy/OniAccess/Handlers/Screens/Details/PersonalityTab.cs`: K2, carry. Keep the panel list and `AppendAppearanceWidget` (key from personality name). Goes: `Traverse`, `FindPanel` reflection.
- `legacy/OniAccess/Handlers/Screens/Details/PropertiesTab.cs`: K2, carry. Keep the panel list, `NavGridDescriptions`, `FormatRange`, `FormatSkyVisibility`, `FormatPathing`, `AppendDescriptionWidget` (baby fallback), the reach line and their order. Fix: the hard-coded English section headers "Range" and "Details". The two `Append` calls for In Range sections become a registration point that M4 fills.
- `legacy/OniAccess/Handlers/Screens/Details/SectionMerger.cs`: dropped: named in the end state's Deleted list; identity comes from `ControlId`. Its tests in `legacy/OniAccess.Tests/Program.cs` (around lines 394 and 4327) go with it.
- `legacy/OniAccess/Handlers/Screens/Details/StatusTab.cs`: K2, carry. Keep the section order, the panel field list (now typed access on `SimpleInfoScreen`), `AddBiomeSection` (read from `WorldContainer`), `AddStorage` and `AddStorageGroup` (`ManualTriggerOnExpanded`, sibling rows skipped), `AddProcessConditions` (header rows have no "Box"), `AddVitals` (checkbox lines from "Check" and `label_text_func`), `AddHexCellInventory`, `AddWorldRow`. Goes: `Traverse` reads, `FindPanel` reflection, widget construction.
- `legacy/OniAccess/Handlers/Screens/Details/StubTab.cs`: dropped: unused placeholder, referenced nowhere.
- `legacy/OniAccess/Handlers/Screens/Details/SupportBuildingRangeSection.cs`: M4, carry. It depends on `legacy/OniAccess/Handlers/Tiles/SupportBuildingRange.cs`, which M2's placement readout also uses; M4 takes the section through K2's Properties-tab hook. If the orchestrator prefers fewer owners for the range test, M2 is the alternative owner; K2 should not own it.
- `legacy/OniAccess/Handlers/Screens/Details/SweeperRangeSection.cs`: M4, carry. All of it is Auto-Sweeper game knowledge (membership, drop cells, reach), next to M4's sweeper activity. K2 provides the Properties-tab hook it registers into. `SelectBuilding` (select tool select) is generic and may move to K2's helpers.

## legacy/OniAccess/Handlers/Screens/Inventory

- `legacy/OniAccess/Handlers/Screens/Inventory/BarterConfirmationHandler.cs`: S7, reference. Keep the open line (header, item, description, cost) and result lines; `Traverse` field reads go.
- `legacy/OniAccess/Handlers/Screens/Inventory/DetailTab.cs`: S7, reference. Line order kept; `TriggerBarter` (instantiating the barter prefab) is dropped in favour of pressing the game's barter buttons.
- `legacy/OniAccess/Handlers/Screens/Inventory/GalleryTab.cs`: S7, reference. Filter semantics (ownership all/owned/doubles, DLC) are the knowledge; the mod-side filter state should become the game screen's own where it has one.
- `legacy/OniAccess/Handlers/Screens/Inventory/InventoryHelper.cs`: S7, carry in part. Keep category order, permit label, filter test, filtered counts. `GetBuyLabel`, `GetSellLabel`, `CanBuy`, `CanSell` re-derive the game's `PermitPrintabilityState`; reference only, replaced by the game's button state and tooltips.
- `legacy/OniAccess/Handlers/Screens/Inventory/InventoryScreenHandler.cs`: S7, reference (search-field deactivation, `InventoryOrganization.Initialize`, Escape through `LockerNavigator.PopScreen`).

## legacy/OniAccess/Handlers/Screens/Outfits

- `legacy/OniAccess/Handlers/Screens/Outfits/JoyResponseDesignerHandler.cs`: S7, reference. Keep label composition and initial-item landing; `Traverse` of `selectedGalleryItem`/`primaryButton` goes.
- `legacy/OniAccess/Handlers/Screens/Outfits/MinionBrowserHandler.cs`: S7, reference (tab shell goes).
- `legacy/OniAccess/Handlers/Screens/Outfits/MinionDetailTab.cs`: S7, reference. Keep `LoadDupe` calling the game's `SelectMinion`, `HandleLeftRight` through `Cycler.GoTo`, `AddOutfitName`, button rules; `Traverse` calls go.
- `legacy/OniAccess/Handlers/Screens/Outfits/MinionDupeListTab.cs`: S7, reference. Keep `GetDupeLabel` (renamed form, appearance description, personality description).
- `legacy/OniAccess/Handlers/Screens/Outfits/OutfitBrowserHandler.cs`: S7, reference. Keep the search-field deactivation, the onlyShowOutfitType start, `state.SelectedOutfitOpt` on select, the add-outfit button path, the guarded `LockerNavigator.PopScreen`. The `Traverse` of `categoriesAndSearchBar` and the hierarchy path `InventoryColumn/AddOutfitButtonGridItem` must be replaced by typed members if the game has them.
- `legacy/OniAccess/Handlers/Screens/Outfits/OutfitDesignerHandler.cs`: S7, reference. Keep `SlotLabel`, `ItemLabel`, `ClearSlot`, `SelectItem`, action labels, disabled-button tooltip; `Traverse` of `primaryButton`/`secondaryButton` goes.
- `legacy/OniAccess/Handlers/Screens/Outfits/OutfitDetailTab.cs`: S7, reference. Keep line order and the icon-only rename/delete fallback labels; `Traverse` button reads go; disabled buttons become listed.
- `legacy/OniAccess/Handlers/Screens/Outfits/OutfitGalleryTab.cs`: S7, reference. List order (type row, none row, outfits, new outfit) is the knowledge; index arithmetic goes.
- `legacy/OniAccess/Handlers/Screens/Outfits/OutfitHelper.cs`: S7, carry. Pure data: outfit type orders (`AllOutfitTypes` must match the game enum), `GetOutfitComposition`, `GetItemsForCategory` (visonly_ filter), `GetItemLabel`, `GetJoyResponseComposition`, `GetSlotCategories` fallback.

## legacy/OniAccess/Handlers/Screens/Research

- `legacy/OniAccess/Handlers/Screens/Research/BrowseTab.cs`: S6, reference. Bucket tree and Space jump go. `QueueResearch` is the select and completed-refusal behaviour, to be redone by pressing `ResearchEntry.toggle`.
- `legacy/OniAccess/Handlers/Screens/Research/QueueTab.cs`: S6, reference. Points row first, cancel feedback ("canceled, queue cleared") in `ActivateCurrentItem`; the list and key polling go. Cancel should press the queued entry's toggle.
- `legacy/OniAccess/Handlers/Screens/Research/ResearchHelper.cs`: S6, carry. Keep `BuildTechLabel`, `BuildQueuedTechLabel`, `BuildCostString`, `BuildProgressString`, `BuildPrereqList`, `BuildUnlocksList` (add the save DLC filter), `BuildPointInventoryString`, `BuildSearchLabel`, `HasProgress`, `GetResearchTypeName`, `GetAllTechs`. Goes: `GetTechsInBucket`, `GetBucketName`, `GetRootTechs` (tree and bucket structure, decide against the table), `PlayClickSound`, `PlayRejectSound` (the game's toggle plays its own sound).
- `legacy/OniAccess/Handlers/Screens/Research/TreeTab.cs`: S6, reference, then dropped: tree movement is replaced by the tier table (end state "Screens"). Only the Enter semantics and the "no prerequisites" and "no further techs" boundaries are knowledge.

## legacy/OniAccess/Handlers/Screens/Schedule

- `legacy/OniAccess/Handlers/Screens/Schedule/DupesTab.cs`: S5, reference. Keep: the reassignment cycle in `AdjustCurrentItem` and the label. Goes: the `BaseMenuHandler` list; reassignment should go through the game's `ScheduleMinionWidget` dropdown or its `ChangeAssignment`.
- `legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs`: S5, carry. Keep: `BrushGroupIds`, `BuildDupeLabel`, `GetGroupName`, `BuildCellLabel`, `BuildWarnings`, `GetTimetableCount`, `PlayPaintSound`, `PlayPaintNoneSound`, `PlayShiftSound` (only if the shift is not done by pressing the game's shift buttons, which carry their own sound). Goes: `GetScreenEntry`, `GetEntryInputField` (`Traverse` on private fields; typed now), `PlayClickSound`/`PlayHoverSound`/`PlayWrapSound`.
- `legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs`: S5, reference. Keep: the paint rules (`PaintCurrentCell`, `PaintAndMove` with its drag counter, `PaintRange`), `ReorderSchedule` (an allowed bypass, with its `onSchedulesChanged` raise), `BuildOptionsList`, `BuildFullCellAnnouncement`'s order and dedupe, `OnTabActivated`'s start hour and brush. Goes: the flat row model and index cursor, `HandleGridInput`/`HandleOptionsInput` key polling, the hand-made options submenu (a graph submenu now), and the direct `Schedule`/`ScheduleManager` calls behind Duplicate, Delete, Add row, Delete row, Alarm, Rotate, Shift and Add schedule (press the game's buttons).

## legacy/OniAccess/Handlers/Screens/Skills

- `legacy/OniAccess/Handlers/Screens/Skills/DupeTab.cs`: S6, reference. `GetDupeList` (live plus stored from `sortableRows`, now typed access) is knowledge; the list, select-on-speak and key handling go.
- `legacy/OniAccess/Handlers/Screens/Skills/SkillsHelper.cs`: S6, carry. Keep `ResolveDupe`, `GetResume`, `GetDupeModel`, `IsStored`, `GetSkillsForModel` (add `Game.IsCorrectDlcActiveForCurrentSave`), `ClassifySkill`, `BuildDupeLabel`, `BuildSkillLabel`, `AddStatusDetail`, `GetLockReason`, `GetBlockingTraitName`, `GetMissingPrereqs`, `BuildPerksList`, `CountMasters`, `BuildDupeInfoLabels`, `BuildInterestsLabel`, `BuildModifierBreakdown`, `GetCurrentHatName`, `GetAvailableHats`, `IsBionic`, `BuildSlotSummary`, `GetBoosterEntries`, `BuildBoosterLabel`, `TryUnassignBooster` (the game's decrement button is broken, so this stays a direct call). Rework to press game controls: `TryLearnSkill` (`SkillWidget.OnPointerClick`), `TryAssignBooster` (the row's increment control). Goes: `GetRootSkills`, `GetChildren`, `GetParents` unless the table needs them for links; `BuildPrereqList(Skill)` is already dead code; the sound helpers.
- `legacy/OniAccess/Handlers/Screens/Skills/SkillsTab.cs`: S6, reference. Knowledge: category set and the booster-only-for-bionic rule (`ShowBoosters`), `SelectHat` (mirrors the game's `OnHatDropEntryClick`; becomes a press on the hat dropdown entry), booster assign and unassign feedback lines. Tree construction and +/- key polling go.
- `legacy/OniAccess/Handlers/Screens/Skills/TreeTab.cs`: S6, reference, then dropped: replaced by the tier table. Knowledge: rebuild per duplicant model (`EnsureGraphCurrent`).

## legacy/OniAccess/Handlers/Screens/Starmap

- `legacy/OniAccess/Handlers/Screens/Starmap/DestinationDetailsTab.cs`: S7, reference. Keep the analyse toggle lines (`ActivateAnalyze`); its direct `SetStarmapAnalysisDestinationID` calls are replaced by pressing `StarmapScreen.analyzeButton`.
- `legacy/OniAccess/Handlers/Screens/Starmap/DestinationsTab.cs`: S7, reference. Keep tier grouping, tab name with rocket, assign-if-grounded rule (`ActivateDestination`); structure goes.
- `legacy/OniAccess/Handlers/Screens/Starmap/RocketsTab.cs`: S7, reference. Keep the category order and the Space-launch semantics; the `NavTreeHandler` structure and active-rocket bookkeeping go.
- `legacy/OniAccess/Handlers/Screens/Starmap/StarmapHelper.cs`: S7, carry. Most of it is pure game-data formatting that survives: `GetPopulatedDistanceTiers`, `GetDestinationsAtTier`, `GetTierLabel`, `GetDestinationLabel`, `BuildRocketListLabel`, `BuildRocketCategories`, `BuildDestinationSections`, `GetAnalyzeActionLabel`, `GetCargoCompatibility`, `GetEntityCompatibility`, `DisplayDistance`. `TryLaunch` is rewritten to press the game's launch control and confirm the state change; its failure list is kept as the spoken refusal.

## legacy/OniAccess/Handlers/Tiles

- `legacy/OniAccess/Handlers/Tiles/BotNavigator.cs`: M4, reference, folded into the one class. Keep the knowledge in `GetWorldBots` (Robot-tagged brains plus undocked Remote Workers, sorted by instance id), `GetDisplayName` (numbering same-named bots), the bot `GetStatusChecks` list. The rest duplicates DupeNavigator.
- `legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs`: K3, carry. Consumers: K3's I key, M4's entity picker (`EntityPickerHandler.cs`), K2's details screen (`Handlers/Screens/DetailsScreenHandler.cs`), M1's copy settings (`Handlers/Tools/CopySettingsHandler.cs`).
- `legacy/OniAccess/Handlers/Tiles/CellContext.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/CursorBookmarks.cs`: M4, carry. Keep `Goto`, `Orient`, `OrientToCell`, `Set`, `JumpHome`, `OrientHome`, `FindHomeCell` (rocket control station inside rocket interiors), the two sound helpers. Goes: the reflection on `UserNavigation.hotkeyNavPoints` and `NavPoint` (typed, or call the private `SetHotkeyNavPoint`), `DigitKeyToIndex` (only the tests call it; keys come from registrations in the end state).
- `legacy/OniAccess/Handlers/Tiles/CursorRuler.cs`: M4, carry. `OnCursorMoved` moves from a per-frame poll to the "moved" event; `EntersRulerLine` stays for K3's skip engine.
- `legacy/OniAccess/Handlers/Tiles/DisinfectSettingsHandler.cs`: M1, reference (see contradictions: it is the germ overlay's legend panel, not a tool). Keep: `ResolveComponents` and `EnsureComponents` (timelapse rebuild), `BuildItemSpeech`, `IsItemValid`. Replace the direct write of `SaveGame.minGermCountForDisinfect` with the slider's `onMove`. Goes: `BaseMenuHandler`, `Traverse` reads.
- `legacy/OniAccess/Handlers/Tiles/DupeNavigator.cs`: M4, carry as the base of the one tracking-and-following class. Keep: `GetStatusChecks` and `StatusCheck` (the status list and order), `ResolveStatusItemName`, `BuildTaskPart`, `GetChoreTarget`, `BuildAnnouncement` order, `IsTrapped` (or replace with a call to the game's private `TrappedDuplicantDiagnostic` methods), `AttachFollow`/`StopFollow` (status group delegates, BeginChore and equip subscriptions), `OnEquipped`/`OnUnequipped`. Goes: `_dupeIndex` as a list position (identity instead), the reflection on `Workable.showProgressBar` (typed), direct `SpeechPipeline` calls and `BaseScreenHandler.PlaySound`.
- `legacy/OniAccess/Handlers/Tiles/EntityPickerHandler.cs`: M4, reference. Keep `CollectSelectables` (layer list plus collision query), `EntitySortKey`, `MatchTooltipLabels`/`MatchTooltipLine`, pop-before-select. Goes: `BaseMenuHandler` structure (deleted), the labels captured once at open.
- `legacy/OniAccess/Handlers/Tiles/ExternalFollowListener.cs`: M4, reference, folded into the one class. Keep: attaching to whatever `CameraController.followTarget` the game set when the mod is not following; Main-category filter for duplicants only.
- `legacy/OniAccess/Handlers/Tiles/GameStateMonitor.cs`: split. M4 takes the readouts as reference: `SpeakCycleStatus`, `SpeakTimePlayed`, `SpeakColonyStatus`, `TryAddStatus`, `GetTrend`, `CycleSpeed` and `ToggleRedAlert` (both to press the game's controls), `PlaySpeedChangeSound`, `SpeedName`. The `Tick` announcements (pause, unpause, speed, cycle, red and yellow alert) are events: E1, reference. See contradictions.
- `legacy/OniAccess/Handlers/Tiles/GlanceComposer.cs`: K3, carry. The static section instances and the four `ConduitSection` constructions become rows of the utility-network table.
- `legacy/OniAccess/Handlers/Tiles/ICellSection.cs`: K3, carry. Gains the declared visibility.
- `legacy/OniAccess/Handlers/Tiles/PathabilityChecker.cs`: M4, carry (the Shift+Backslash follower feature). K3 registers nothing for it beyond the key. Uses `TileCursor.IsInWorldBounds`.
- `legacy/OniAccess/Handlers/Tiles/SearchInputHandler.cs`: dropped: an 11-line `TextPromptHandler` subclass (handler-stack structure). The prompt becomes K1's text entry, used by M3 (scanner search) and S7 (cluster map search, `Handlers/Screens/ClusterMap/ClusterMapHandler.cs`). Keep the string `STRINGS.ONIACCESS.SCANNER.SEARCH.PROMPT` and the rule that an empty query does nothing.
  - Also noted by the M3 reader: M3, reference (an 11-line wrapper over K1's text prompt).
- `legacy/OniAccess/Handlers/Tiles/SupportBuildingRange.cs`: M2, carry (not M4). Used by M2's placement section `Handlers/Tiles/ToolProfiles/Sections/SupportBuildingSection.cs` and by the details Properties tab's `Handlers/Screens/Details/SupportBuildingRangeSection.cs` (K2 or the side screen thread that takes the Properties sections). See contradictions.
- `legacy/OniAccess/Handlers/Tiles/SweeperActivity.cs`: M4, carry. Shared by the I-key summary (K3 calls `DescribeAtCell`/`DescribeState`) and the narration patch.
- `legacy/OniAccess/Handlers/Tiles/TileCursor.cs`: K3, carry. Keeps the cell, `Move` for radius 0, `IsInWorldBounds`, `IsAtWorldEdge`, `GetNeighbor`, `LockMouseToCell`, `SnapCameraToCell`, `SyncToCamera`, `CheckWorldSwitch`, `SetPendingJump`, `JumpTo`, `BuildCellReadout` for one cell, `AttachCoordinates`, `PrependRoomName`, `PrependBiomeName`, `ReadTileDetails`, `Destroy`'s unlock. Goes to M4: `RadiusSteps`, `Radius`, `CursorSize`, `IncreaseRadius`, `DecreaseRadius`, `ResetRadius`, `GetAreaCorners`, `CollectVisibleAreaCells`, the big-cursor branches of `Move` and `BuildCellReadout`. Dropped: `CycleMode` (no caller), the static `Instance`, and `PendingRectCorner`, which reaches into three tool handler singletons; `AttachRectDimensions` stays in K3 and asks M1's active tool mode for its pending corner instead.
- `legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs`: reference. The handler, `ConsumedKeys`, `HelpEntries` and the key polls in `Tick` are deleted structure (end state "One registration per key"). Knowledge kept by K3: `OnOverlayChanged` (dedupe, timelapse skip, queued after a tool closes), the deferred overlay subscription, `UpdateAudioForCell` (becomes the "moved" event), `RecordJumpReturn` and Backspace, `SpeakMove`'s blocked-move silencing, `ReadTooltipSummary`, `TeleportCursorTo`. Goes elsewhere: `OpenEntityPicker` to M4; `ReadDiagnostics` to M4 (readout) and `OpinionWord` shared with K3's world list; `OpenDiagnosticBrowser` and `OpenResourceBrowser` to S5; `ReadPinnedResources` to S5 or M4; `OpenActionMenu` to M1 and M2; `OnActiveToolChanged` and `PushToolHandler` to M1; notification tracker, announcer, `OpenNotificationMenu` and `LoadGate` calls to E1; `GameStateMonitor` tick and calls to M4; dupe, bot and external follow ticks to M4; `_scanner.CheckWorldSwitch` and scanner keys to M3; `CursorRuler` per-frame update to M4; `OpenDisinfectSettings` unassigned; `OpenFastTravelMenu` to M4.
- `legacy/OniAccess/Handlers/Tiles/TileDetailsComposer.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/TooltipCapture.cs`: K3, carry. `GetTooltipLines` is also used by M4's entity picker.
- `legacy/OniAccess/Handlers/Tiles/WorldSelectorHandler.cs`: K3, reference. Keep `BuildItems`' sort (mirror of the game's `WorldSelector.SortRows`) and `BuildSpeech`'s parts. The `BaseMenuHandler` structure goes; the new screen reads the game's `WorldSelector.worldRows` and presses the row's `MultiToggle`.

## legacy/OniAccess/Handlers/Tiles/AreaScan

- `legacy/OniAccess/Handlers/Tiles/AreaScan/AreaScanUtil.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/CropsAreaScanner.cs`: M4, carry. (The registration of scanners per overlay lives in K3's `Handlers/Tiles/Overlays/OverlayProfileRegistry.cs`.)
- `legacy/OniAccess/Handlers/Tiles/AreaScan/DecorAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/DefaultAreaScanner.cs`: M4, carry. Depends on M3's `OrderRouter.GetSameTypeOrderObject`. `GetBuildingName` is also internal API.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/DiseaseAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/IAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/LightAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/MaterialsAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/OxygenAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/RadiationAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/RoomsAreaScanner.cs`: M4, carry.
- `legacy/OniAccess/Handlers/Tiles/AreaScan/TemperatureAreaScanner.cs`: M4, carry.

## legacy/OniAccess/Handlers/Tiles/FastTravel

- `legacy/OniAccess/Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs`: M4, reference. `NavTreeHandler` is deleted; rebuild as a graph screen with submenus. Keep the row format, search scope, actions, prompts, focus after create and rename.
- `legacy/OniAccess/Handlers/Tiles/FastTravel/FastTravelPoint.cs`: M4, carry unchanged (its property names are the YAML format).
- `legacy/OniAccess/Handlers/Tiles/FastTravel/FastTravelStorage.cs`: M4, carry. Keep file name, colony folder and auto_save rule, serializer settings. Change: load and save failures to `Log.Error`.

## legacy/OniAccess/Handlers/Tiles/Overlays

- `legacy/OniAccess/Handlers/Tiles/Overlays/OverlayProfile.cs`: K3, carry. The `AreaScanner` slot is M4's (big cursor).
- `legacy/OniAccess/Handlers/Tiles/Overlays/OverlayProfileRegistry.cs`: K3, carry. Its overlay list should also name the unprofiled overlays (Harvest, Priorities, HeatFlow, ThermalConductivity, PathProber, Sound), which today are spoken as "default view".

## legacy/OniAccess/Handlers/Tiles/Scanner

- `legacy/OniAccess/Handlers/Tiles/Scanner/AnnouncementFormatter.cs`: M3, carry. `FormatDistance` is also used by M4 (`Handlers/Tiles/CursorBookmarks.cs:66`, `DupeNavigator.cs:232`, `BotNavigator.cs:224`) and E1 (`Patches/MinnowPatches.cs:108`); see contradictions (better owned by K3 "coordinates").
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryEditorHandler.cs`: M3, reference. Same: keep rows (keywords, add keyword, taxonomy categories with All and subcategory toggles, Rename, Delete), strings, sounds and the false-outcome guards; the handler class goes.
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryManagerHandler.cs`: M3, reference. `NavTreeHandler` and `HandlerStack` are deleted; keep the rows, strings, sounds, "Custom category N" naming (`NextDefaultName`), focus on the new category after create, and the delete confirmation spoken on return.
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryStore.cs`: M3, carry. Keep the pure rules (`IsAllSelected`, `IsSubSelected`, `ApplyAll`, `ApplySub`, keyword add/remove rules, `GetAll` alphabetical order). Persistence (`All` getter on `ConfigManager.Config`, every `ConfigManager.Save()` call) moves to WOTR's settings layer.
- `legacy/OniAccess/Handlers/Tiles/Scanner/CustomScannerCategory.cs`: M3, carry. Its YAML shape (`Id`, `Name`, `Selectors` of `Category`/`Subcategory`, `Keywords`, under `CustomScannerCategories`) is what F1's import reads in wave 1; see contradictions.
- `legacy/OniAccess/Handlers/Tiles/Scanner/GridScanner.cs`: M3, reference. Keep the detection rules per domain (`ProcessElement`, `ProcessBackwall`, `ProcessTiles`, `ProcessNetwork`, `ProcessBridges`, `ProcessBoxOrders`, `TrySameTypeOrder`, `ProcessPickupableOrders`, `ProcessEmptyPipeOrders`, `ProcessBiome`), cluster extraction keys (`ExtractNetwork`'s network id plus prefab key, `ExtractSameTypeOrder`'s per-object dedup, `ResolveBoxOrderTarget`'s mixed rule) and the per-network cell lists the warnings need (`_networkCells`). Goes: the single full-world pass that computes every domain on every rescan (end state: per category, walking the game's layer lists).
- `legacy/OniAccess/Handlers/Tiles/Scanner/GridUtil.cs`: M3, carry (`CellDistance`, `ValidateCluster`).
- `legacy/OniAccess/Handlers/Tiles/Scanner/IScannerBackend.cs`: M3, reference. `Scan`, `ValidateEntry`, `FormatName` and the `IDetailBackend` mass hook carry their meaning into the "sources as a table" design; `IGridConsumerBackend` (whole-grid hand-off) goes, since grid clusters become per category.
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScanEntry.cs`: M3, reference. Replaced by an entry with a stable key (ATS `ScanTypes`). `BackendData` as an untyped object goes.
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerNavigator.cs`: M3, reference. Keep the behaviour: four-level cycling with wrap sound (`Wrap`, `WrapSkipEmpty`, `PlayWrapCheck`), validate-then-announce with silent prune (`ValidateAndAnnounce`, `RemoveCurrentAndAdvance`), `ReferenceCell` for auto-move, `OrientItem`, `Teleport`, `ToggleAutoMove`, the earcon call (`PlayDirectionEarcon`), the "scan failed" path, the LocString name maps (`BuildCategoryNames`, `BuildSubcategoryNames`) as taxonomy data. Goes: index-based position state, the cached `_snapshot`, `EnsureSnapshot`, `Refresh` as a separate key path (end state), `CheckWorldSwitch` polled per tick, the `Instance` singleton, `AutoMoveIfEnabled`'s direct earcon and sonifier calls (become the "moved" event).
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerSearch.cs`: M3, carry. `NameMatcher` is shared with S7 (`Handlers/Screens/ClusterMap/ClusterScanNavigator.cs:52`). `Filter`'s "Search" category built from a translated string becomes a key.
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerSnapshot.cs`: M3, reference. Keep: grouping and sort rules in `Build` and `CompareItems`, the duplicant exclusion, all of the custom category synthesis (`BuildCustomCategories`, `ItemPool`, `ItemKey`, `BuildSelectorSub`, `BuildKeywordSub`, `BuildPlainNames`, `OrderedSelectors`). Goes: the frozen snapshot and `PruneEmptyItem`/`RemoveInstance` (the end state rebuilds per key press and keeps focus by key).
- `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerTaxonomy.cs`: M3, carry. The category and subcategory keys must stay byte-identical (players' custom categories refer to them). `CategoryOrder`, `SubcategoryOrder`, `NamedSubcategories` survive; the sort-index helpers may fold into the taxonomy-as-data table.
- `legacy/OniAccess/Handlers/Tiles/Scanner/UnionFind.cs`: M3, carry if element and tile clustering stay union-find; otherwise reference.

## legacy/OniAccess/Handlers/Tiles/Scanner/Backends

- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/BiomeBackend.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/ElementClusterBackend.cs`: M3, carry. Mass must be read live (today summed at scan time).
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/EntityBackend.cs`: M3, carry, split into rows of the sources table (buildings, Gravitas props, Minnow POIs, debris, duplicants, robots, critters, plants). The silent skip of an unrouted building (line 67) becomes the catch-all group.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/GeyserBackend.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/NetworkSegmentBackend.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/OrderBackend.cs`: M3, carry. Order type identity by enum, not by comparing translated labels.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/RoomBackend.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/TileClusterBackend.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Backends/WarningBackend.cs`: M3, carry. Depends on `legacy/OniAccess/Conduit/FlowRouting.cs` (`IsFlowConflict`) and on per-network visible cell lists from the grid scan.

## legacy/OniAccess/Handlers/Tiles/Scanner/Routing

- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/BiomeNameResolver.cs`: K3, carry (or reference). Used by `Handlers/Tiles/TileCursor.cs:34` (biome change announcements) and `TileDetailsComposer.cs:11` before the scanner; K3 is wave 2. M3 should speak the game's `STRINGS.SUBWORLDS.<KEY>.NAME` directly.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/BuildingRouter.cs`: M3, carry. Tables are data; the unmapped warning moves to the catch-all.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/DebrisRouter.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/ElementRouter.cs`: M3, carry. The reflection on `GasLiquidExposureMonitor.InitializeCustomRates` and `customExposureRates` becomes typed access under the publicized reference.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/LifeRouter.cs`: M3, carry.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/NetworkLayerConfig.cs`: reference; the rows should come from K3's "one utility-network table" (plan, K3). If K3's table does not carry the scanner's category and subcategory, M3 maps them on top.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/OrderRouter.cs`: M3, carry. `GetSameTypeOrderObject` is also used by M4's area scan (`Handlers/Tiles/AreaScan/DefaultAreaScanner.cs:157-161`), and its detection mirrors K3's `Sections/OrderSection.cs`; see contradictions.
- `legacy/OniAccess/Handlers/Tiles/Scanner/Routing/TileRouter.cs`: dropped: a one-line function that always returns Solids > Tiles; fold into the tile source.

## legacy/OniAccess/Handlers/Tiles/Sections

- `legacy/OniAccess/Handlers/Tiles/Sections/AutomationSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/BuildingSection.cs`: K3, carry. `EightDirectionToString` is also used by `BuildingSettings` and should move to a shared direction helper.
- `legacy/OniAccess/Handlers/Tiles/Sections/ConduitSection.cs`: K3, carry. The flow lines (`FlowSpeech.Format`, `FlowRouting.FormatWillFlow`, the "will flow" rule, wire load percent) are M4's conduit flow feature printed from inside this section; the hook stays here, the code is M4's.
- `legacy/OniAccess/Handlers/Tiles/Sections/DebrisSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/DecorSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/DiseaseSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/ElementSection.cs`: K3, carry. `FormatGlanceMass` and `FormatBackwallName` are also used by M3 (`Scanner/GridScanner.cs`, `Scanner/Backends/ElementClusterBackend.cs`, `Scanner/Routing/OrderRouter.cs`) and M1 (`ToolProfiles/Sections/EmptyPipeToolSection.cs`).
- `legacy/OniAccess/Handlers/Tiles/Sections/EntitySection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/LightSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/OrderSection.cs`: K3, carry. Depends on `Widgets/PriorityWidget.FormatPriority`, whose folder is deleted; the priority wording needs a new home (K1 or K2).
- `legacy/OniAccess/Handlers/Tiles/Sections/RadiationSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/StatusFilter.cs`: K3, carry. Replace the id strings with typed `Db` status item references; fix `TrapNeedsArming`. `Initialize` is called from `ModuleMain.cs`.
- `legacy/OniAccess/Handlers/Tiles/Sections/TemperatureSection.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Sections/TemperatureWarnings.cs`: K3, carry.

## legacy/OniAccess/Handlers/Tiles/Skip

- `legacy/OniAccess/Handlers/Tiles/Skip/DefaultSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/CoarseSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/GasSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/RoomSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/DiseaseSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/LightSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/RadiationSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/DecorSkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/TemperatureSkipStrategy.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Skip/ISkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/ILineSkipStrategy.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Skip/SkipEngine.cs`: K3, carry. Depends on M4's `CursorRuler.EntersRulerLine`.
- `legacy/OniAccess/Handlers/Tiles/Skip/SkipGrid.cs`: K3, carry.
- `legacy/OniAccess/Handlers/Tiles/Skip/SkipStrategyRegistry.cs`: K3, carry; its utility rows come from the utility-network table.
- `legacy/OniAccess/Handlers/Tiles/Skip/TemperatureBand.cs`: K3, carry. Also used by A1 (`Audio/EarconScheduler.cs`, `Audio/TemperatureBandEarconSet.cs`) and the settings screen.
- `legacy/OniAccess/Handlers/Tiles/Skip/UtilitySkipStrategy.cs`, `legacy/OniAccess/Handlers/Tiles/Skip/UtilityPiece.cs`: K3, carry. `UtilityPiece` has offline tests (`legacy/OniAccess.Tests/UtilityPieceTests.cs`).

## legacy/OniAccess/Handlers/Tiles/ToolProfiles

- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/ToolProfile.cs`: K3, carry. The profile mechanism (prepend, append, override) belongs to the composer, which the end state keeps as "tool profiles".
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/ToolProfileRegistry.cs`: K3, carry for the registry mechanism and `Selection`. The registrations split: the twelve drag-tool profiles (`MakeProfile`) go to M1; the `BuildTool`, `UtilityBuildTool` and `WireBuildTool` composers go to M2.

## legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections

- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/AttackToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/BuildExtentSection.cs`: M2, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/BuildToolSection.cs`: M2, carry. Holds three sections: `BuildToolSection` (line status), `UtilityLayerSection`, `BuildPrioritySection`.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/CancelToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/CaptureToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/DeconstructToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/DigToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/DisconnectToolSection.cs`: M1, carry (`ConduitName` is also used by the empty pipe section).
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/DisinfectToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/EmptyPipeToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/FloodFillSection.cs`: M1, carry (sandbox Fill extent; `FillCount` also used by the sandbox mode).
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/HarvestToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/MopToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/PrioritizeToolSection.cs`: M1, carry.
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/SelectionSection.cs`: M1, carry (also reads M2's rectangle mode).
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/SupportBuildingSection.cs`: M2, carry. Depends on `Handlers/Tiles/SupportBuildingRange.cs` and `ConduitSection.ConstructionName` (not in this assignment).
- `legacy/OniAccess/Handlers/Tiles/ToolProfiles/Sections/SweepToolSection.cs`: M1, carry.

## legacy/OniAccess/Handlers/Tools

- `legacy/OniAccess/Handlers/Tools/CopySettingsHandler.cs`: M1, reference. Keep: `TryApply` checks (Unity-null source, target not the source), `FarmCopyFailed`, `GetEffectiveSeedTag`, `BuildActivationName`, the exit that tells the details screen to stay silent.
- `legacy/OniAccess/Handlers/Tools/MoveToLocationHandler.cs`: M1, reference. Keep: `TryConfirm` order (target gone, then unreachable), `GetTargetGO`, `BuildActivationName`, the details-screen silence on exit.
- `legacy/OniAccess/Handlers/Tools/PlaceToolHandler.cs`: M1, reference. Keep: `TryConfirm` (game's reason from `IsValidPlaceLocation`, close the mode before clicking), `BuildActivationName`.
- `legacy/OniAccess/Handlers/Tools/ToolFilterHandler.cs`: M1, reference. Keep: `ItemSpeech`, `RoleForItem`, `ReadPendingToolToggles` (harvest options before activation), the order of operations in `ActivateCurrentItem` (resolve the choice before activating, clear the selection, stay open for checkboxes). Goes: the `BaseMenuHandler` structure and the reflection call of `OnChange` (press the toggle or use `ToolParameterMenu.TryClickToggle`).
- `legacy/OniAccess/Handlers/Tools/ToolHandler.cs`: M1, carry. Keep: the tool table `BuildAllTools` and `SourceArmedTools`, `BuildConfirmSummary`, `GetConfirmString`, `FormatUprootCount`, every `Count*` validator (`CountUprootTargets`, `CountDigTargets`, `CountMopTargets`, `CountSweepTargets`, `CountDisinfectTargets`, `CountHarvestTargets`, `CountDeconstructTargets`, `CountCancelTargets`, `CountPrioritizeTargets`, `CountEmptyPipeTargets`, `CountDisconnectTargets`, `CountAttackTargets`, `CountCaptureTargets`, `CountPasteBlueprintTargets`), `SubmitRectangles`, `CancelEntireMap`, the line-mode adjacency check in `SetCorner` and `ConfirmOrCancel`, `BuildActivationAnnouncement`, `ReadActiveFilterName`, `FilterKeyForOverlay`, `SetPriority`. Goes: the handler lifecycle, `Tick` key polling, `_consumedKeys`, help lists, `HandlerStack` calls, `Instance`, and the filter helpers `ReadFilterTargets`, `IsFilterLayerActive`, `IsObjectLayerActive`, `GetFilterLayer`, `GetPrioritizeFilterLayer`, `FilterKeyFromObjectLayer`, `ObjectLayerFromFilterKey` (hand copies of the game's public `FilteredDragTool.IsActiveLayer` and `GetFilterLayerFromGameObject`). The `Traverse` reads of `currentTogglesData`, `currentFilters` and `sourceGameObject` become typed.
- `legacy/OniAccess/Handlers/Tools/ToolInfo.cs`: M1, carry. `ModToolInfo` survives as the tool descriptor; `DragSound` and `ConfirmSound` can go (the game's `GetDragSound` and `GetConfirmSound`; `ConfirmSound` is never read).
- `legacy/OniAccess/Handlers/Tools/ToolPickerHandler.cs`: M1, reference. Keep the knowledge in `ActivateTool`, `ActivateSandboxTool`, `ChooseToolViaReflection` (the tool menu's `ChooseCollection` and `ChooseTool`, and the fallback to `PlayerController.tools`). The menu itself is dropped: nothing ever opens it; the action menu's Tools category is the picker. `ModalMenuHelp` goes (generated help).

## legacy/OniAccess/Input

- `legacy/OniAccess/Input/InputUtil.cs`: F1, carry. Mac modifier mapping (5-58), digit keys (63-70), the four step sizes (72-100). The polling style goes with the input manager.
- `legacy/OniAccess/Input/KeyPoller.cs`: dropped: deleted by the end state ("Deleted"). Knowledge to rehome: Ctrl+Shift+F12 checked even while off (24-33), F12 and Shift+/ global keys (66-83), Control silences the system voice (35-43, F1), main menu found on the first frame (45-58, F1 screen manager), stale-handler sweep (60-64).
- `legacy/OniAccess/Input/ModInputRouter.cs`: F1, carry (end state "Kept from ONI"). `IsConsumedKey` (136-149) and the stack walks change to ask the input manager.
- `legacy/OniAccess/Input/MousePointerSync.cs`: not the cursor's mouse lock, which is `TileCursor.LockMouseToCell`. It moves the OS pointer to the focused menu widget and saves and restores the lock around each `BaseWidgetHandler` (`Handlers/Screens/BaseWidgetHandler.cs:122, 142, 165, 176, 338, 351`). Dropped for K3. `Push` and `Pop` are handler-stack structure and go. `SyncToWidget` and `ScrollIntoView` (pointer follows focus, changes.md 1.3.9) are F1's or K1's to keep or drop with the graph navigator; see contradictions.
- `legacy/OniAccess/Input/TextEditHelper.cs`: K1, carry (text editing is kept; end state "Kept from ONI"). It sits in F1's folder; see contradictions.

## legacy/OniAccess/Navigation

- `legacy/OniAccess/Navigation/NavMove.cs`: F1, reference (the graph navigator's move result replaces it).
- `legacy/OniAccess/Navigation/NavTree.cs`: F1, reference. Search scopes (Leaves 506-518, CurrentLevel, Roots, fixed depth, search filter, grouping 464-472) and crossing scope (34-55, 194-216) must be rebuilt on the graph; its tests in `legacy/OniAccess.Tests/NavTreeTests.cs` are specifications.

## legacy/OniAccess/Patches

- `legacy/OniAccess/Patches/AudioMixerPatches.cs`: E1, carry unchanged (pause muffling fix).
- `legacy/OniAccess/Patches/BuildMenuPatches.cs`: M2, carry. Two patches: `PlanScreen_OpenCategoryByName_Patch` (redirect the game's category open to the action menu) and `PlanScreen_CopyBuildingOrder_Patch` (enter placement after the copy-building hotkey). Each needs its undo step on module dispose. The `Traverse` read of `tagCategoryMap` becomes typed.
- `legacy/OniAccess/Patches/ConduitFlowPatches.cs`: M4, carry. Change: `Traverse` reads of `elapsedTime`, `inputCell`, `outputCell` become typed; the `Game.OnPrefabInit` attach and the reload reattach go into M4's registration file with their undo step.
- `legacy/OniAccess/Patches/DiagnosticPatches.cs`: E1, carry. Keep the postfix and its text; `TargetMethod` by name becomes a typed target on the publicized private `DiagnosticRow`; the `Traverse` read of `diagnostic` becomes a plain field read (the field is public on a private class).
- `legacy/OniAccess/Patches/DragToolPatches.cs`: M1, carry (confirm sound suppression for all but the last rectangle).
- `legacy/OniAccess/Patches/GameLifecyclePatches.cs`: split. `SaveLoader_Save_Patch` ("Saved"): E1, carry. `InputInit_Awake_Patch` (registers `ModInputRouter`, warns on an untested game build): F1, input foundation. The class comment about never patching `Game.OnDestroy` goes with whichever keeps lifecycle hooks (E1 or F1).
- `legacy/OniAccess/Patches/HoverSoundPatches.cs`: E1, carry unchanged.
- `legacy/OniAccess/Patches/HoverTextDrawerPatches.cs`: K3, carry (the tooltip capture patches named in the end state's kept patches).
- `legacy/OniAccess/Patches/LargeImpactorPatches.cs`: E1, carry. `TargetMethod` by name becomes typed targets; the static `_lastAnnouncedPercent` should be reset per load.
- `legacy/OniAccess/Patches/LocalizationPatches.cs`: F1, carry (translation load, LocString key refresh, startup line).
- `legacy/OniAccess/Patches/MinnowPatches.cs`: E1, carry. Depends on `DebrisNameHelper` (M3 scanner) and `AnnouncementFormatter.FormatDistance` and `TileCursor` (K3).
- `legacy/OniAccess/Patches/ResourcePatches.cs`: E1, carry.
- `legacy/OniAccess/Patches/SandboxPatches.cs`: split. `Game_SandboxModeActive_Patch` (sandbox on and off announcement): E1, carry as an event. `SandboxToolParameterMenu_RefreshDisplay_Patch`: dropped, it only triggers widget rediscovery, which the end state removes (a screen is declared fresh on every render).
- `legacy/OniAccess/Patches/ScreenLifecyclePatches.cs`: dropped: deleted by the end state ("Deleted"). Lifecycle knowledge for F1 is listed in parity-F1.md. Non-lifecycle hooks inside it need owners: `KModalButtonMenu_Unhide_Patch` (91-111, a game fix: F1 or E1), `ClusterMapScreen_ShowInSelectDestinationMode_Patch` (432-464, S7), `CodexScreen_ChangeArticle_Patch` (380-391, S6), `BarterConfirmationScreen_ShowResultPanel_Patch` and the three `KleiItemDropScreen` patches (170-222, S7), `MainMenu_OnSpawn_Patch` with its `LoadScreen` guard (41-57, F1 screen manager).
  - Also noted by the S4 reader: `MainMenuSpawnGuard` and `MainMenu_OnSpawn_Patch` (LoadScreen activated during main menu spawn), `MinionSelectScreen_OnSpawn_Patch`, `PauseScreen_OnShow_Patch`, `VideoScreen_OnShow_Patch`, `ImmigrantScreen_OnShow_Patch`, `ReportErrorDialog_Start_Patch` and `_OnDestroy_Patch`. F1 (screen manager) for the detection rules; the file itself is on the Deleted list.
  - Also noted by the S4 reader: a game fix (null `panelRoot` when a child screen closes after its parent is gone). Not on the end state's list of kept game-fix patches; needs an owner (F1 or E1).
- `legacy/OniAccess/Patches/SecondarySideScreenPatches.cs`: K2, reference (K2 owns the secondary screens' open and return). Keep the knowledge: `DetailsScreen.SetSecondarySideScreen` calls `ClearSecondarySideScreen` first, so a recipe cycle looks like a close followed by an open and must replace, not stack; `ClearSecondarySideScreen` also fires while the details screen itself is tearing down. Goes: the handler stack push, replace and pop, `SuppressClearPop`. The type dispatch it holds is split: `SelectedRecipeQueueScreen` and `OwnablesSecondSideScreen` are S2's screens; `AssignmentGroupControllerSideScreen` (rocket crew, opened by `AssignPilotAndCrewSideScreen`) and `SelectModuleSideScreen` (rocket modules) are S3's.
  - Also noted by the S3 reader: not S3's; K2 (secondary screens' open and return). Mixed: the Replace-not-Push rule for `SelectModuleSideScreen` and `SelectedRecipeQueueScreen` is knowledge to keep; the handler-stack push and pop and `SuppressClearPop` go.
- `legacy/OniAccess/Patches/SideScreenPatches.cs`: carry, split between two owners. `PlayerControlledToggleSideScreen_RenderEveryTick_Patch` (lines 4 to 16) is S1's: it is the end state's kept "side-screen Enter double toggle" patch; keep the `ModToggle.IsEnabled` check and register its undo in S1's registration file. `TreeFilterableSideScreen_OnSpawn_Patch` (lines 18 to 40) and `SearchBar_OnSpawn_Patch` (lines 42 to 65) are S2's (storage filters, `FilterSideScreen`, `SingleItemSelectionSideScreen`); both read the private `inputField` with `Traverse`, which becomes a typed read. Suggested: S1 moves the file back with `git mv` and keeps only its patch; S2 re-adds its two patches in its own area. The plan gives "the game-fix patches carried" to E1, so the orchestrator should confirm (see contradictions-s1.md).
  - Also noted by the S2 reader: split. `TreeFilterableSideScreen_OnSpawn_Patch` and `SearchBar_OnSpawn_Patch`: S2, carry (they fix the search fields of S2's screens; change the `Traverse` field reads to typed reads and keep the warn-on-failure). `PlayerControlledToggleSideScreen_RenderEveryTick_Patch`: S1, carry (its screen is in S1's family; the end state keeps "the side-screen Enter double toggle" patch).
- `legacy/OniAccess/Patches/SweeperActivityPatches.cs`: M4, carry. The two prefixes stay; the narration lines become an event (E1's dispatcher) and the pickup prefix keeps calling A1's pickup earcon. See contradictions.
- `legacy/OniAccess/Patches/TextFieldPatches.cs`: K1, carry (end state "Kept from ONI": Mac text keys).
- `legacy/OniAccess/Patches/TrappedDuplicantAlertPatch.cs`: E1, carry. Static per-world dictionaries should be cleared per load. Plays sounds through `BaseScreenHandler.PlaySound`, which is deleted; needs the new sound helper.
- `legacy/OniAccess/Patches/WorldPatches.cs`: E1, carry. Three events: world switch name, off-world diagnostic, world discovered. `TargetMethods` by name for `ActiveWorldStarWipe` becomes typed. Uses `TileCursorHandler.OpinionWord`, which must move somewhere shared (it lives in a deleted handler).

## legacy/OniAccess/Speech

- `legacy/OniAccess/Speech/ISpeechBackend.cs`: F1, carry (the direct-Prism fallback path needs it) or dropped if Loadstar's interface replaces it.
- `legacy/OniAccess/Speech/IVoiceControl.cs`: F1, carry where the Mac voice or Prism voice control survives the Loadstar comparison.
- `legacy/OniAccess/Speech/LineReview.cs`: F1, carry (end state "Kept from ONI").
- `legacy/OniAccess/Speech/MacSpeechStream.cs`: F1, carry only if Loadstar is not as gapless (end state asks F1 to check and report).
- `legacy/OniAccess/Speech/MacSpokenContent.cs`: F1, carry if Loadstar does not already follow the Spoken Content voice and rate.
- `legacy/OniAccess/Speech/MacSystemVoiceBackend.cs`: F1, same rule as the stream.
- `legacy/OniAccess/Speech/ObjC.cs`: F1, carry with whichever Mac pieces survive.
- `legacy/OniAccess/Speech/PrismBackend.cs`: F1, carry (the direct Prism backend stays as the fallback under Loadstar).
- `legacy/OniAccess/Speech/SpeechEngine.cs`: F1, reference; replaced by WOTR's `SpeechManager` and `Tts` facade.
- `legacy/OniAccess/Speech/SpeechOutputSelector.cs`: F1, carry the voice-matching logic (`FindVoice`, `VoicesForLanguage`, `PrimaryLanguage`, `ApplySettings`' Spoken Content rules, `ToUnit`, `ToPercent`); `Start` is rewritten for Loadstar.
- `legacy/OniAccess/Speech/SpeechPipeline.cs`: F1, reference. The 50 ms interrupt dedup (17-19, 87-91), the mod-off gate and the dev tap and mute hooks (33-52) are knowledge; the caller-chosen interrupt and queue API goes.
- `legacy/OniAccess/Speech/SpeechSamples.cs`: F1, carry with the Mac stream (it is its pure, tested core).
- `legacy/OniAccess/Speech/SpeechTicker.cs`: F1, reference; the per-frame `LateUpdate` tick moves to the host's tick or the speech manager.
- `legacy/OniAccess/Speech/TextFilter.cs`: F1, carry (end state "Kept from ONI", with its 25 tests).
- `legacy/OniAccess/Speech/TolkBackend.cs`: F1, carry if Loadstar does not cover the Tolk override (end state asks F1 to check).

## legacy/OniAccess/Updates

- `legacy/OniAccess/Updates/UpdateAnnouncer.cs`: X1, reference. Its trigger, "the main menu handler first becomes active" (17-21), must become a main menu screen check from the screen manager.
  - Also noted by the S4 reader: X1, but it keys off the main menu being active (line 19).
- `legacy/OniAccess/Updates/UpdateCheck.cs`: X1, carry (pure, tested; end state keeps the update check). The call site in boot is F1's.

## legacy/OniAccess/Util

- `legacy/OniAccess/Util/DebrisNameHelper.cs`: K3, carry. Also used by M3 (`Scanner/Backends/EntityBackend.cs`), M4 (`EntityPickerHandler.cs`), K2 (`DetailsScreenHandler.cs`) and E1 (`Patches/MinnowPatches.cs`).
- `legacy/OniAccess/Util/DiagnosticText.cs`: not an event. Used by the map's D key (`TileCursorHandler.cs:861`, M4 colony status readouts) and the diagnostics browser (`DiagnosticBrowserHandler.cs:127`, S5). Carry; owner S5, shared with M4 (see contradictions).
- `legacy/OniAccess/Util/GameEventSubscription.cs`: not an event announcement. A holder for one `KMonoBehaviour.Subscribe` handle, used by tools (M1), build (M2), sandbox (M1), the dupe, bot and external follow listeners (M4) and the tile cursor (K3). Carry; it is needed in wave 2 by K3, before E1 starts, so F1 or K3 should own it (see contradictions).
- `legacy/OniAccess/Util/GridCoordinates.cs`: K3, carry. Used by K2, E1, S5, M4 as well.
- `legacy/OniAccess/Util/LoadGate.cs`: E1, carry. The one load gate. Today it is reset and ticked from `TileCursorHandler` (`TileCursorHandler.cs:241`, `:338`); the new owner of that call is E1's registration or the dispatcher.
- `legacy/OniAccess/Util/SkyVisibility.cs`: K2 (or the thread that owns the details Properties tab), carry. Only `Handlers/Screens/Details/PropertiesTab.cs:89, 202-248` uses it; nothing on the map does.
- `legacy/OniAccess/Util/StringUtil.cs`: F1, carry. Shared: type-ahead and the scanner search (`Handlers/Tiles/Scanner/ScannerSearch.cs`, M3) both call `RemoveDiacritics`.
- `legacy/OniAccess/Util/WornSuit.cs`: K3, carry. Also used by M4's `DupeNavigator.cs`.

## legacy/OniAccess/Widgets

- `legacy/OniAccess/Widgets/ButtonWidget.cs`: K1, reference. The `KButton`, `KToggle`, `MultiToggle` press dispatch (25-42) and interactable reads (9-18) go into the press helpers; the class goes (end state "Deleted": the `Widget` classes).
- `legacy/OniAccess/Widgets/CharacterWidgetBuilder.cs`: S4. Reference; becomes one character-container section shared by the duplicant selection and printing pod screens. Keep: line order and formats in all six `Add*` methods, the trait-0 skip, bionic prefixes, tooltip flattening. Goes: `Widget` types, `Traverse`, per-caller log names. The `DUPE_DESCRIPTIONS` lookup in `AddDescriptionWidgets` is also used by K2 (`Handlers/Screens/Details/PersonalityTab.cs:69`) and S7 (`Handlers/Screens/Outfits/MinionDupeListTab.cs:113`); one owner should provide it (see contradictions).
- `legacy/OniAccess/Widgets/ColorNameUtil.cs`: carry, shared. Used by S3's pixel pack section and by the tile readout's pixel pack line (`legacy/OniAccess/Handlers/Tiles/Sections/BuildingSection.cs`). Needs one owner; see contradictions.
  - Also noted by the S6/S7 reader: not S7. No S7 screen uses it. Callers are the PixelPack side screen override (`Widgets/SideScreenOverrides.cs:64, 71, 145`) and the tile readout's PixelPack section (`Handlers/Tiles/Sections/BuildingSection.cs:942`). Owner should be the side screen thread that takes PixelPackSideScreen (S1, S2 or S3), shared with K3 for the readout; carry (pure colour table, 52 entries). See contradictions.
- `legacy/OniAccess/Widgets/DropdownWidget.cs`: dropped: `Widget` class, deleted; nothing in it.
- `legacy/OniAccess/Widgets/HierRefToggleWidget.cs`: K1, reference. The checkmark-state read (31-49) is knowledge for the options redesign.
- `legacy/OniAccess/Widgets/LabelItem.cs`: dropped: `Widget`-family row type, replaced by graph nodes.
- `legacy/OniAccess/Widgets/LabelWidget.cs`: dropped: `Widget` class.
- `legacy/OniAccess/Widgets/MenuNode.cs`: dropped: replaced by graph nodes.
- `legacy/OniAccess/Widgets/NavItem.cs`: dropped: replaced by graph nodes; its `SearchText` and `ContextLabel` channels (28-41) are knowledge for F1's node API.
- `legacy/OniAccess/Widgets/NavPosition.cs`: F1, reference (the verbose position rule).
- `legacy/OniAccess/Widgets/NavRoles.cs`: F1, reference (role keys feed verbose role words).
- `legacy/OniAccess/Widgets/PriorityWidget.cs`: K2, reference. Keep the step list (1 to 9, then emergency) and the refusal to wrap. `FormatPriority` is used by the tile readout's order section, six tool profile sections and the sweeper In Range list (K3, M1, M4); it moves to a shared formatter, owner K3 (map readouts) unless the orchestrator assigns it to K2. The `Adjust` path goes: priority is set by pressing the user menu's `PriorityScreen` buttons.
- `legacy/OniAccess/Widgets/SideScreenOverrides.cs`: dropped (rewrite-end-state.md "Deleted": `SideScreenOverrides`); reference only. S1's parts are the registrations at lines 13, 14, 23, 24, 27, 32, 33, 36, 37, 47, 48, 49, 50 and these methods: `WalkAlarm` (189) with `CollapseAlarmTypeButtons` (194 to 265); `WalkFewOption` (267) with `CollapseFewOptionRows` (626 to 706); `WalkCritterSensor` (1244 to 1275); `HEPDirLabels` (1277 to 1287) and `WalkHEPDirection` (1289 to 1309); `WalkCheckboxListGroup` (1684 to 1778); `WalkCounter` (1940 to 1964); `WalkCometDetector` (2196 to 2239); `WalkNToggle` (2241 to 2294); `WalkLogicBitSelector` (2296 to 2341); `WalkSingleSlider` (2748 to 2779); `WalkProgressBar` (2781 to 2789); `WalkConfigureConsumer` (2790 to 2849); `WalkValve` (2850 to 2891). What to keep from them is the game knowledge listed in `sidescreens-s1.md`: which fields hold the truth, the inverted MultiToggle states, the labels the game lacks. The `RadioMember`, `Widget` and `Traverse` structure goes.
  - Also noted by the S2 reader: dropped (end state "Deleted": `SideScreenOverrides`), read as reference by S1, S2 and S3. S2's methods: `WalkTreeFilter`, `AddTreeFilterRow`, `RowStateToString` (lines 274-473), `WalkComplexFabricator` (475-624), `WalkAccessControl`, `AddAccessSection`, `AddAccessRow`, `GetRowEntityName` (708-924), `WalkOwnables` (926-966), `WalkAssignable`, `AddAssignableRow` (968-1047), `WalkBionic` (1049-1080), `AddOwnableItemRow` (1082-1099), `WalkDispenser` (1848-1904), `WalkIncubator` (1906-1938), `WalkLure` (2146-2194), `WalkFilterSideScreen` (2387-2477), `WalkSingleItemSelection` (2479-2611), `WalkPlanter` (2657-2747). Not S2's although it sits among them: `CollapseFewOptionRows` (626-706, FewOptionSideScreen).
  - Also noted by the S3 reader: dropped: on the end state's "Deleted" list. Reference for S1, S2 and S3 by method. S3's methods: `WalkPixelPack` (:53) with `AddColorSlotGroup` (:129), `WalkCommandModule` (:162), `WalkConditionList` (:185), `WalkArtableSelection` (:1101), `WalkMonument` (:1183), `WalkTelepad` (:1311), `WalkClusterDestination` (:1459), `WalkModuleFlightUtility` (:1535), `WalkRocketModule` (:1779), `WalkRemoteWorkTerminal` (:1966), `WalkGeneticAnalysis` (:1999), `WalkRelatedEntities` (:2064), `WalkGeoTuner` (:2104), `WalkBaseGameImpactorImperative` (:2343), `WalkAssignPilotAndCrew` (:2613), `WalkRocketRestriction` (:2633). Registration lines 10, 11, 12, 21, 22, 25, 26, 28, 29, 34, 38, 39, 40, 41, 44, 45 of `RegisterAll`. The rest of the file is S1's and S2's.
- `legacy/OniAccess/Widgets/SideScreenWalker.cs`: dropped as structure (Deleted list); reference for K2's generic Workshop reader and for the S threads. Generic knowledge to keep: `HasVisibleContent` (TextMeshPro zero-width characters), `IsSkipped` and `IsChrome` (mouse-only and chrome names), the `ContentContainer` root rule and outside-container pickup in `WalkDefault`, `IsToggleActive` (`ImageToggleState` first), the `ForceMeshUpdate` slider label fix, `IsRedundantMultiToggle`, the label search order in `FindChildLocText`, `FindSiblingLocText`, `FindFollowingSiblingLocText` (for the Workshop reader only), `TryAddCategoryCore` forcing collapsed containers active, `GetButtonLabel` falling back to the screen title, `CollapseRadioToggles` and `FindOrphanDescription`. Class-specific parts (`ReceptacleToggle`, `SingleItemSelectionRow`, `PlayerControlledToggleSideScreen`, `TryAddConditionRow` for the command module, `GetReceptacleDescription`) are references for S1 to S3. The override registry (`RegisterOverride`, `_overrides`) becomes K2's typed section registry.
  - Also noted by the S2 reader: dropped (end state "Deleted": `SideScreenWalker`). S2 reads as reference the receptacle and selection parts: the `ReceptacleToggle` branch (125-164), the `SingleItemSelectionRow` branch (166-200), `TryAddCategoryContainer`, `TryAddSelectionCategoryContainer`, `TryAddCategoryCore` (448-529), `GetReceptacleDescription` (531-552). The Workshop generic reader (S3) is the only part of the walker idea that survives.
  - Also noted by the S3 reader: dropped: on the "Deleted" list. Reference for S3's generic Workshop side screen reader (the branch order in `TryAddWidget` and the label search are the starting point for an "unverified" reader), and for every side screen thread's knowledge of `IsToggleActive` (`ImageToggleState` over `KToggle.isOn`), `HasVisibleContent` (TMP null bytes and format characters), and the slider label `ForceMeshUpdate`.
- `legacy/OniAccess/Widgets/SliderWidget.cs`: K1, reference. Step math (33-51) and the boundary sounds (57-66) go into the slider helper.
- `legacy/OniAccess/Widgets/TextInputWidget.cs`: K1, reference. The text-field resolution through `KNumberInputField.field` and `KInputField.field` (21-32) goes into the text helper.
- `legacy/OniAccess/Widgets/ToggleWidget.cs`: K1, reference (state speech 19-36, press 48-65).
- `legacy/OniAccess/Widgets/UserMenuButtonWidget.cs`: dropped: a `Widget` class (Deleted list). Its one fact worth keeping, that a user menu click is a call through `ButtonInfo.onClick` which the game wraps to refresh the menu, is in the parity file.
- `legacy/OniAccess/Widgets/VerboseMeta.cs`: F1, reference (role words and counts; the graph announcer owns them).
- `legacy/OniAccess/Widgets/Widget.cs`: dropped: deleted by the end state.
- `legacy/OniAccess/Widgets/WidgetDiscoveryUtil.cs`: dropped: deleted by the end state ("Deleted").
- `legacy/OniAccess/Widgets/WidgetOps.cs`: K1, carry most of it: `ClickButton`, `ClickMultiToggle`, tooltip reading (`GetTooltipText`, `GetEnabledTooltip`, `ReadAllTooltipText`, `AppendTooltip`, `CleanTooltipEntry`), `GetMultiToggleState`, `FormatSliderValue`, `GetButtonLabel`. Drop `IsValid` and the `SideScreenWalker` radio-member branch (34-47), which goes with the walker.
- `legacy/OniAccess/Widgets/WidgetSpeech.cs`: F1, reference. The composition order (body, role, submenu, tooltip, counts; 7-43) and the review variant must be reproduced by the graph announcer.

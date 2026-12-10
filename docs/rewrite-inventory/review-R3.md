# Review R3: every place a line is withheld, merged, capped or delayed

The owner's ruling, 2026-12-10: "dedupes, random limits on what can be said, all are wrong. if someone moves 5 blocks of wood, I should know this".

This review lists every place in the new code (`OniAccess/`; `OniAccess.Module/` holds only the project file) where a line that would be spoken is withheld, merged, shortened in number, delayed or limited. It does not judge whether a limit is reasonable. Each entry gives the place, what the player does not hear and when, what 1.8.2 did, and a reading:

- "loses": the player cannot know it happened, or cannot know which.
- "counts": the player hears a number or a summary instead of each one.
- "delays": the player hears it, later.

1.8.2 means the released tag `v1.8.2`; its paths are written `v1.8.2:OniAccess/...` (read with `git show v1.8.2:<path>`). Most of them are also under `legacy/` at the same relative path.

Where the dropped text repeats words already in the same spoken line, the entry says so; the owner decides whether that is a dedupe to remove.

Three lists follow: new and loses information (58 entries); new but only counts or delays (14); the same as 1.8.2 (119). A last section lists what was checked and found to withhold nothing.

## The shared core, in brief

These sit under everything else; each appears again in the lists below.

- `Events/EventPipeline.cs`: every event line waits 0.2 s from the first in a batch (line 22, `BatchSeconds`); identical lines of one event in a batch become one line with "x3" (lines 87-102, `Collapse`); a line of an event with a repeat time is dropped if the same text at the same place was spoken within that time (lines 104-112, `TooSoon`).
- `Events/EventDispatcher.cs`: an event raised while `Loading` (a scene loading, the mod off, or the crash dialog up) is dropped (line 60); while `Settling` (from a load until the game has run unpaused for one second) it is dropped unless its event is held (line 61; held ones wait at line 94); `Hush` (lines 135-139) drops pending lines and silences for a time, but nothing calls it.
- `Speech/SpeechBatch.cs:23-29`: the first interrupting line of a frame drops the lines said earlier in that frame.
- `Speech/SpeechManager.cs:432`: nothing is spoken while the mod is off.

## List 1: new in the rewrite, loses information

### Events and speech core

1. `Events/EventPipeline.cs:104-112` with `Map/Extras/ExtrasEvents.cs:26`: the follow status repeat window.
   - `repeatSeconds: 10` on the follow "status" event. The key is the event, the text and the place, and the follow passes no place, so the same status text from the followed thing within 10 seconds of the last time it was spoken is dropped. This applies both to "X" and to "X ended".
   - Example: "Holding breath" (spoken), "Holding breath ended" (spoken), "Holding breath" again 4 seconds later (dropped), its end 3 seconds after that (dropped). The player's last word is "ended" while the duplicant is holding its breath.
   - 1.8.2 spoke every status gained and lost: `v1.8.2:OniAccess/Handlers/Tiles/DupeNavigator.cs:166-185`, `BotNavigator.cs:161-177`, through `SpeakQueued`, which never deduplicates (`v1.8.2:OniAccess/Speech/SpeechPipeline.cs:102-109`).
   - Rulings line 121 already says M4 removes it. It is still in the code at this commit.
   - Only the follow status event has a repeat time; no other `EventDef` sets `repeatSeconds`.

2. `Events/EventDispatcher.cs:61` with `Events/EventsCore.cs:28` and `Util/LoadGate.cs:57-81`: the settling gate covers every event.
   - Until the game has run unpaused for one second after a load, after the mod is switched on or after the module starts, every event not marked held is dropped. Only notifications and "trapped" are held.
   - In 1.8.2 the gate (`v1.8.2:OniAccess/Util/LoadGate.cs`) applied only to resource discovered, trapped, world discovered, world diagnostics, colony diagnostics and sweepers (`v1.8.2:OniAccess/Patches/ResourcePatches.cs:24`, `TrappedDuplicantAlertPatch.cs:24`, `WorldPatches.cs:56,87`, `DiagnosticPatches.cs:29`, `SweeperActivityPatches.cs:39`).
   - Newly gated in the rewrite: "Saved", new cycle, red and yellow alert, alert on arrival at a world, paused, unpaused and speed when not answering a key, the follow status, errand and suit lines, overlay changed (when not a key answer), sandbox toggled (when not a key answer), world switched (when the game switched by itself), the Demolior lines, the Minnow lines, and world generation progress.
   - Example: load a save, stay paused, save from the pause menu: "Saved" is not spoken. 1.8.2 said it (`v1.8.2:OniAccess/Patches/GameLifecyclePatches.cs:17-23`, no gate).
   - Also new: the one-second count starts over each time the game is paused again before it is out (`LoadGate.cs:69-72`); 1.8.2 never restarted it once it had seen the unpause.

3. `Events/EventDispatcher.cs:89-92` with `Events/EventsCore.cs:24`: switching the mod off empties the event history.
   - While the mod is off, `Loading` is true, and each tick calls `Forget`, which resets the history. Switching back on, the history holds nothing from before.
   - 1.8.2 had no history. New with the feature.

4. `Events/EventHistory.cs:13,42`: the history keeps the last 200 lines; older lines are removed.
   - Every line was spoken when it happened; what is lost is going back to it.
   - 1.8.2 had no history. New with the feature.

5. `Events/Notifications/NotificationTracker.cs:200` with `:82-86`: a notification line is dropped if, by the time the dispatcher takes it up (the next frame), no notification of that title stands in the game's panel.
   - Example: a notification that the game adds and removes within that frame and the 0.2 s quiet before it is counted is never heard.
   - 1.8.2 spoke the count at flush with no such check (`v1.8.2:OniAccess/Handlers/Notifications/NotificationAnnouncer.cs:76-110`).

6. `Speech/UtteranceWatch.cs:16,28`: only the last 32 lines handed to Loadstar are watched for being lost; a line lost beyond that is never reported. This affects detection, not what is spoken. New.

### Following

7. `Map/Extras/Tracking/Following.cs:26,85,149-150`: an errand whose text equals the last one said is not spoken.
   - `if (errand == _lastErrand) return;` The last errand is forgotten only when the follow target changes. It is also recorded when the line is then dropped by the settling gate or a switched-off event, so the next identical errand is not spoken either.
   - Example: a duplicant delivering five loads of wood to the same Storage Bin: "Deliver" once; the next four are silent.
   - 1.8.2 spoke each new errand: `v1.8.2:OniAccess/Handlers/Tiles/DupeNavigator.cs:212-216`, `BotNavigator.cs:179-183`, `ExternalFollowListener.cs:94-104`.

8. `Map/Extras/Tracking/Following.cs:146-148`: the errand is spoken without its progress (`progress: false`). The comment gives the reason: so that the same errand begun again compares equal for entry 7.
   - 1.8.2 added the percent (`v1.8.2:OniAccess/Handlers/Tiles/DupeNavigator.cs:292-310`).

9. `Map/Extras/Tracking/Following.cs:143-145`: when the duplicant has no current chore, nothing is said. The comment leaves it to the game's Idle status, but that status is in the Main category, which the follow drops for duplicants (entry 120). The branch may be unreachable, because the game raises `BeginChore` with a chore.
   - 1.8.2 said "idle" there (`v1.8.2:OniAccess/Handlers/Tiles/ExternalFollowListener.cs:100-102`).

### Map: cursor, overlays, alerts

10. `Map/Cursor/MapOverlay.cs:63-66`: an overlay change is not spoken when the old and the new overlay share a readout profile.
    - Every overlay without its own profile falls back to the default one, so a switch between the default view and Heat Flow, or the harvest or priority tools' views, or any other unprofiled overlay, is silent.
    - 1.8.2 spoke every mode change (`v1.8.2:OniAccess/Handlers/Tiles/TileCursorHandler.cs:293-307`).

11. `Map/Extras/Colony/GameStateMonitor.cs:94-100`: arriving on a world with no alert says nothing.
    - Leaving a world under red alert for a calm world: 1.8.2 said "red alert off", because it compared with the last world's state (`v1.8.2:OniAccess/Handlers/Tiles/GameStateMonitor.cs:57-69`). The rewrite says an alert on arrival only.

12. `Map/Cursor/Readout/Sections/BuildingSection.cs:413-421`: a building's status lines with the same text are said once.
    - `if (tokens.IndexOf(name, first) < 0) tokens.Add(name);` Example: a fabricator with three recipes short of the same material says "Insufficient Resources" once.
    - 1.8.2 added every entry (`v1.8.2:OniAccess/Handlers/Tiles/Sections/BuildingSection.cs:486-490`).

13. `Map/Cursor/Readout/Sections/DiseaseSection.cs:29-31` with `Game/GermSources.cs:63-82`: "clean" is not said, and a source's germs are left out, when an earlier section already read that object.
    - 1.8.2 had no such exclusion and always said "clean" (`v1.8.2:OniAccess/Handlers/Tiles/Sections/DiseaseSection.cs:18-19,36`).

### Map: building and tools

14. `Map/Building/PlacementResults.cs:100-112` with `Map/Building/Placement.cs:561-563`: a line drawn over cells that already hold a line counts only cells where a new piece appeared; when there are none it says "nothing placed".
    - Example: redrawing a pipe along an existing pipe to reconnect it: "nothing placed".
    - 1.8.2 said the path length and "placed" (`v1.8.2:OniAccess/Handlers/Build/BuildToolHandler.cs:583-585`).

15. `Map/Tools/ToolModes.cs:130-135`: "canceled" is not said when a menu opened over the tool as it ended (Tab to the action menu).
    - 1.8.2 always said it on the return to the select tool (`v1.8.2:OniAccess/Handlers/Tools/ToolHandler.cs:150-153`).

### Navigation framework (every screen)

16. `UI/Graph/GraphAnnouncer.cs:46-53`: a level whose label equals the next level's label, or the first comma part of it, is not spoken. Example: a "Game difficulty" section around the "Game difficulty" control says the name once. The dropped label repeats the next words. 1.8.2 had no such rule (searched `v1.8.2:OniAccess/Navigation/` and `Handlers/NavTreeHandler.cs`).

17. `UI/Graph/GraphAnnouncer.cs:60-62,282`: a level's hint is dropped when any earlier part of the line contains it, case-insensitive, as a substring. A short hint whose words happen to appear inside a label is lost. New.

18. `UI/Graph/GraphAnnouncer.cs:33-36,164`: hints are never part of `LeafText`, the readout used when going up a level, Home or End at an edge, reading the focused line, after a group opens or closes, and when focus lands back on a screen (`UI/GraphNavigator.cs:411,613,683,809`). Hints did not exist in 1.8.2.

19. `UI/Graph/GraphAnnouncer.cs:40-42`: Tab into a part of the screen whose remembered place is inside an open group says the control without the group names ("Sandstone", not "Raw Minerals, Sandstone"). New.

20. `UI/Graph/GraphAnnouncer.cs:44`: a group passed through on the way in says only its label, not its value, state or tooltip. 1.8.2 said the ancestor's context label (`v1.8.2:OniAccess/Handlers/NavTreeHandler.cs:318`), which was similar.

21. `UI/Graph/LiveWatch.cs:87-89` with `UI/GraphNodes.cs:48,67-70`: only parts marked live are watched while focused. A label that is not marked live and changes under focus ("Sandstone, 5 kg" to "Sandstone, 10 kg") says nothing. 1.8.2 watched nothing under focus; the watch is new, and this is its scope.

22. `UI/Graph/LiveWatch.cs:96`: a live part is spoken only when its text differs from the last value seen; a change and change back between two looks says nothing.

23. `UI/Graph/LiveWatch.cs:98` with `UI/GraphNodes.cs:31-32,43-44`: a live part that goes blank is never spoken. The "unavailable" and "selected" parts are blank in their other state, so a control becoming available again, or losing "selected", under focus is silent; only the opposite direction speaks.

24. `UI/Graph/LiveWatch.cs:23,99`: for 2 seconds after a press, the pressed control's change to or from "unavailable" is not spoken. A button that greys itself out when pressed says nothing.

25. `UI/Graph/LiveWatch.cs:103-104`: a control whose number of parts changed is read again in full only if no press was answered on it in the last 2 seconds and its text changed.

26. `UI/GraphNavigator.cs:390`: a landing is spoken only when the focused control's identity differs from the last one spoken. A row keyed by position that now stands for another object, under the same identity, says nothing beyond any live part that changed (`UI/GraphSheet.cs:94-96` warns of this).

27. `UI/GraphNavigator.cs:57-61,393,411`: on returning to a screen, only the control is read, not its list or group. 1.8.2 spoke the screen's name and went to the first item (`v1.8.2:OniAccess/Handlers/BaseScreenHandler.cs:73-75`, `BaseMenuHandler.cs:296-298`).

28. `UI/GraphNavigator.cs:411`: returning to the control the player pressed leaves out "unavailable" and its reason even if it is unavailable now. New.

29. `UI/GraphNavigator.cs:404-405`: a landing asked for with `quiet: true` is never spoken. Callers: `Screens/Details/EntityDetailsScreen.cs:255,464-468`, `Screens/Details/Tabs/ActionsTab.cs:192`, `Screens/FrontEnd/SaveLoadScreen.cs:225`, `Screens/SpaceCosmetics/Closet/BarterScreen.cs:45`. Entries 41, 44 and 125 give the cases with their 1.8.2 status.

30. `UI/GraphNavigator.cs:135-145,376-379`: after a press whose control vanished, the fallback landing waits 0.1 s for a new screen; if one attaches, the fallback landing is never spoken. New.

31. `UI/GraphNavigator.cs:712-719` (with 615, 817): when a press is answered in words, every other live part of the same control that changed at that moment is taken as heard without being spoken. New.

32. `UI/GraphNavigator.cs:745,761-772`: what a press changed on its own line is spoken only if it changes within 0.5 s. A label that changes later is never spoken (live parts aside). New.

33. `UI/GraphNavigator.cs:776-801`: the answer to a press leaves out the "unavailable" part, parts that went blank, and is nothing at all when every change went blank or the parts changed shape but read the same. New.

34. `UI/GraphNavigator.cs:489,500-501,577-585`: Enter on a plain line, entering an empty group, and Right or Left with nothing that way are silent. `UI/Graph/KeyGraph.cs:509` documents the empty group as "speak 'no details'"; nothing speaks it. New.

35. `UI/GraphNavigator.cs:645`: Tab on a screen with one part is silent. New.

36. `UI/GraphNavigator.cs:1044`: a type-ahead hit that is gone by the time focus lands on it is silent. 1.8.2 spoke the result's name (`v1.8.2:OniAccess/Handlers/TypeAheadSearch.cs:403`).

37. `UI/GraphNodes.cs:266-270`: Enter on a disabled dropdown is silent, with no "unavailable" (buttons, switches and text fields say it). New.

38. `UI/Graph/KeyGraph.Submenus.cs:148`: stepping Up or Down across levels skips, without a word, a group the game fills on opening when it turns out empty. New.

39. `UI/Controls/TextEdit.cs:112-117,234-266`: for 2 frames after any text change, caret and selection moves say nothing, and the select-all when a field takes focus is not read. 1.8.2 had a one-shot suppression only (`v1.8.2:OniAccess/Input/TextEditHelper.cs:160`).

### Screens

40. `Screens/ScreenManager.cs:211,477-490` with `:54-68` and `Screens/Screen.cs:145-152`: when a screen closes, focus is held off the screen under it for 3 ticks; if another screen opens in that time, the one under it is never spoken. The regained screen's name is also not spoken when coming back from a child screen, when uncovered, or when a key answer was spoken while it was covered.
    - Example: the pause menu's name is not said again after its confirm dialog closes; between two screens of the new-game flow the main menu is never heard.
    - 1.8.2 spoke the screen below at once on every reactivation (`v1.8.2:OniAccess/Handlers/HandlerStack.cs:93-97`, `BaseScreenHandler.cs:73-74`).

41. `Screens/Details/Tabs/ActionsTab.cs:169-173,192`: after Enter on a button of the details screen's actions tab, nothing answers the press if the button's label did not change ("Empty Storage" pressed: silence). If the press moved the button, focus follows it silently. 1.8.2 had neither rule (searched `v1.8.2:OniAccess/Handlers/Screens/Details/`).

42. `Screens/Details/Tabs/StatusTab.cs:108`: a rocket checklist whose conditions are all hidden is left out, header and all. The game still makes the header row (`SimpleInfoScreen.cs:1576-1579` in the game source); 1.8.2 read the game's rows and so spoke it.

43. `Screens/Details/SideScreens/Sections/GeneticAnalysisStationSection.cs:29-30`, `GeoTunerSection.cs:34-35`, `RemoteWorkTerminalSection.cs:33-34`: a row whose name matches no current seed, geyser or dock (a row the game has not refreshed yet) is left out though it is on screen. 1.8.2 read every active row (`v1.8.2:OniAccess/Widgets/SideScreenOverrides.cs:1966-1996,2104-2130`).

44. `Screens/Details/EntityDetailsScreen.cs:361,464-468` with `DetailsReturn.cs`: after a tool hands the details screen back quietly, the focused line is not read again even if its value changed. 1.8.2 rebuilt silently in the same case (`v1.8.2:OniAccess/Handlers/Screens/DetailsScreenHandler.cs:395,420-422`), so the silence is the same; listed here because the rewrite keeps the old focus, whose value may have changed.

45. `Screens/Common/FileNameDialogReader.cs:26-27`: the save name field says what it is ("Save name") only while it is empty; with text in it, only the text is said. 1.8.2 always said both (`v1.8.2:OniAccess/Handlers/Screens/FileNameDialogHandler.cs:52`).

46. `Screens/FrontEnd/WorldGenProgress.cs:58,66-70`: world generation's end is spoken only by the scene change and only if the scene is the colony's; a failure (a negative fraction) is never spoken, and completion is silent with the event switched off. 1.8.2 said "complete" from its own tick at 100 percent (`v1.8.2:OniAccess/Handlers/Screens/WorldGenHandler.cs:61-64`).

47. `Screens/FrontEnd/MainMenuScreen.cs:62,68`: a content pack with no matching logo is not listed (one warning in the log). 1.8.2 listed every non-cosmetic pack (`v1.8.2:OniAccess/Handlers/Screens/MainMenuHandler.cs:135-144`).

48. `Screens/Knowledge/CodexDatabaseScreen.cs:93-96`: when the game reopens the article being read (an unlock while the codex is open), nothing is said; content unlocked under the player goes unannounced. 1.8.2 spoke on every article change (`v1.8.2:OniAccess/Handlers/Screens/Codex/ContentTab.cs:90-96`).

49. `Screens/Knowledge/CodexArticle.cs:186-190`: link entries with the same target are listed once in an article's link menu. 1.8.2 kept them (`v1.8.2:OniAccess/Widgets/WidgetTextExtractor.cs:155-176`).

50. `Screens/Knowledge/SkillsTreeScreen.cs:211-213`: assigning a booster that the game did not carry out says nothing. 1.8.2 said "no empty slots" (`v1.8.2:OniAccess/Handlers/Screens/Skills/SkillsTab.cs:311-319`).

51. `Screens/Knowledge/TierGrid.cs:136-150`: the tier and category names are left out when a move stays in the same tier or category. 1.8.2's tree spoke only the tech (`v1.8.2:OniAccess/Handlers/Screens/Research/TreeTab.cs:37-39`); the rule is new with the tier names.

52. `Screens/SpaceCosmetics/Starmap/LaunchWatch.cs:15,25-27,41-44`: a launch's outcome waits 0.5 s; a second launch in that time replaces the watch, so the first launch's answer is never spoken; a refusal with no failing condition is only logged. 1.8.2 answered at once (`v1.8.2:OniAccess/Handlers/Screens/Starmap/StarmapHelper.cs:440-470`).

53. `Screens/SpaceCosmetics/Starmap/StarmapHelper.cs:361,368`: failing launch conditions are listed once per condition object, and warnings are left out. 1.8.2 listed the game's list as it came (`v1.8.2:OniAccess/Handlers/Screens/Starmap/StarmapHelper.cs:451-462`).

54. `Screens/Management/PrioritiesScreen.cs:196-201`: errand names are deduplicated, as the game's own table does (`JobsTableScreen.cs:147-151` in the game source). 1.8.2 did not (`v1.8.2:OniAccess/Handlers/Screens/PriorityScreenHandler.cs:158`).

55. `Screens/ModMenu/KeyRebinding.cs:95-104`: a player's binding that clashes with a mod key is removed at load with only a log line; nothing is spoken. New.

56. `CrashDialog/LineList.cs:79-90` with `CrashDialogReader.cs:92-99`: when several lines appear on the crash dialog in one frame, only the first is spoken; a line whose text changes in place (upload progress) is not spoken again. 1.8.2 read only the name and label (`v1.8.2:OniAccess/Handlers/Screens/ErrorScreenHandler.cs:36`).

57. `CrashDialog/HostSpeech.cs:107-111`: in the first 2 seconds, before Loadstar has voices, an interrupting line replaces the one waiting. New (1.8.2 had no host speech).

58. `Screens/UncoveredModalScreen.cs:21-24,31` with `Screens/ScreenManager.cs:262-269`: the game's loading overlay is never read, and a modal screen with no reader of its own speaks no name. 1.8.2 had no last-resort reader.

## List 2: new in the rewrite, counts or delays only

59. `Events/EventPipeline.cs:22,47-49`: every event line waits 0.2 s from the first line of its batch. Delays. 1.8.2 spoke events at once (notifications had their own 0.2 s quiet, entry 66).

60. `Events/EventPipeline.cs:87-102`: identical lines of one event within a batch become one line with a count ("Saved x2", "Deliver x3" if two loads begin in the same 0.2 s). Counts. In 1.8.2 only notifications were grouped (entry 66).

61. `Events/EventPipeline.cs:57-63`: lines in a batch are ordered by their event's priority, not by when they happened. Reorders; nothing lost.

62. `Map/Extras/Colony/GameStateMonitor.cs:133-136`, `Map/Cursor/MapOverlay.cs:68-73`, `Events/Worlds/WorldPatches.cs:31-32`: these lines interrupt only when they answer a key; otherwise they queue. 1.8.2 interrupted always, cutting off what was being said; the rewrite delays instead.

63. `Screens/ScreenManager.cs:201-203,273-276`: a game screen counts from its second active frame; its name is one frame late. Delays.

64. `UI/GraphNavigator.cs:129,395-401`: the landing back on a pressed control waits 3 frames and reads only the result. Delays.

65. `UI/GraphNavigator.cs:212,325-329`: between keys, changes in structure (rows added or removed) are noticed every 0.5 s. Delays.

66. `Events/Notifications/NotificationTracker.cs:37,143-146`: the mod switched back on announces what stands again, as 1.8.2 did; and on a module reload (`:24-27,148-152`) what stands is counted as heard without a word. Reload exists only in the rewrite; it withholds what was spoken before the reload.

67. `Screens/FrontEnd/CustomizeParts.cs:225`: a check box's state is spoken by the live watch a frame after the press. Delays.

68. `Screens/SpaceCosmetics/Closet/ClosetSpeech.cs:34-37`: a server answer waits for the next tick and queues. Delays.

69. `Screens/Knowledge/CodexDatabaseScreen.cs:176,207`: entries nested deeper than four levels are not listed. 1.8.2 had fixed levels. Cap, new in form.

70. `Map/Tools/ToolModes.cs:137,153,165` and `Map/Building/PlacementResults.cs:133` (`MapOverlay.QueueNext`): the overlay line after a tool ends queues behind the tool's line. Delays.

71. `Screens/Details/EntityDetailsScreen.cs:125-127`: the details screen declares nothing on the frame a tab is pressed or the subject changes. Delays one frame.

72. `Screens/FrontEnd/WorldGenProgress.cs:46`: progress is an event, so it waits 0.2 s and passes the settling gate (entry 2). Delays.

## List 3: the same as 1.8.2

Each of these withholds, merges, caps or delays in the rewrite, and 1.8.2 did the same (the 1.8.2 place is given).

### Speech and events

73. `Speech/SpeechBatch.cs:23-29` and `Speech/SpeechManager.cs:523-535,581-596`: a key answer cuts off what is speaking and what is queued, events included; a line said earlier in the same frame is dropped. 1.8.2: `SpeakInterrupt` stopped speech the same way (`v1.8.2:OniAccess/Speech/SpeechPipeline.cs:81-95`). The rewrite dropped 1.8.2's 50 ms suppression of an identical repeated interrupt (`SpeechPipeline.cs:17-19,88`).

74. `Speech/SpeechManager.cs:506-508`: pressing Control silences a system voice. 1.8.2: `v1.8.2:OniAccess/Input/KeyPoller.cs:39`.

75. `Speech/SpeechManager.cs:432` and `Events/EventsCore.cs:24`: nothing is spoken or raised while the mod is off. 1.8.2: `SpeechPipeline.cs:81,99` and every patch's `ModToggle.IsEnabled` check.

76. `Events/Notifications/NotificationTracker.cs:108-183`: notifications are spoken after a 0.2 s quiet (1 s after a load), one line per title, "title x3" for several; a title is spoken only when its number rose; removals are silent; nothing is counted while a load settles. 1.8.2: `v1.8.2:OniAccess/Handlers/Notifications/NotificationAnnouncer.cs:20-110`. Counts, and loses a title that falls and rises back to the same number within the quiet.

77. `Events/Colony/DiagnosticPatches.cs:12-21`: a worsening colony diagnostic is spoken only when the game flashes its row: rows the sidebar shows, the active world, a worse opinion, at most once per 300 game seconds per row. 1.8.2: `v1.8.2:OniAccess/Patches/DiagnosticPatches.cs`.

78. `Events/Worlds/WorldPatches.cs:43-54`: another world's worsening diagnostic only when the game flashes it (every 4 seconds at most). 1.8.2: `v1.8.2:OniAccess/Patches/WorldPatches.cs:52-70`.

79. `Events/Story/LargeImpactorPatches.cs:40-64`: Demolior's health is spoken only at each 10 percent step down. 1.8.2: `v1.8.2:OniAccess/Patches/LargeImpactorPatches.cs:62-84`.

80. `Events/Story/MinnowPatches.cs:33-53`: rewards of one name are spoken as one item with a count. 1.8.2: `v1.8.2:OniAccess/Patches/MinnowPatches.cs:55-75`. Counts.

81. `Events/Colony/TrappedDuplicantAlertPatch.cs:25-52`: trapped and freed are spoken on the change only. 1.8.2: `v1.8.2:OniAccess/Patches/TrappedDuplicantAlertPatch.cs`.

### Following and tracking

82. `Map/Extras/Tracking/Following.cs:116-118,124,134`: a duplicant's Main-category statuses (Idle and the like) are not spoken. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/DupeNavigator.cs:166-179`.

83. `Map/Extras/Tracking/Following.cs:157-161`: equipment changes other than suits are silent. 1.8.2: `DupeNavigator.cs:188-209`.

84. `Map/Extras/Tracking/Following.cs:69-81` with `ExtrasRegistration.cs:55`: narration only while the camera follows. 1.8.2: `DupeNavigator.cs:104-107`.

85. `Map/Extras/Tracking/TrackedLines.cs:139-172,189-221`: tracking lines say only a fixed list of duplicant and robot statuses. 1.8.2: `DupeNavigator.cs:341ff`, `BotNavigator.cs:297ff`.

86. `Map/Extras/Tracking/TrackedLines.cs:77-80`: only the first delivery destination is named. 1.8.2: `DupeNavigator.cs:319`, `BotNavigator.cs:276`.

87. `Map/Extras/Tracking/PathCheck.cs:13,44`: the nearest reachable cell is searched 20 rings out. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/PathabilityChecker.cs:13`.

88. `Map/Extras/Tracking/Tracking.cs:132-135` and `Map/Cursor/TileCursor.cs:179-180`: a jump outside the active world's bounds fails without a word (also `FastTravelScreen.cs:88-95`, `ReturnPoint.cs:41`). 1.8.2's jump behaved alike; not traced line by line.

### Game state and colony keys

89. `Map/Extras/Colony/GameStateMonitor.cs:102-108`: a pause and a speed change in the same frame say only the pause. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/GameStateMonitor.cs:39-48`. Delays.

90. `GameStateMonitor.cs:116-120`: a yellow alert change in the same frame as a red alert change is not said. 1.8.2: same file, 57-67.

91. `GameStateMonitor.cs:111-114`: several cycles passing in one frame give the last number. 1.8.2: 51-55.

92. `GameStateMonitor.cs:80-89`: a newly loaded game's state is recorded, not spoken. 1.8.2: 29-37.

93. `Map/Extras/Colony/ColonyStatus.cs:50`: the colony status key says nothing if every part is empty. 1.8.2: `GameStateMonitor.cs:201`.

94. `ColonyStatus.cs:134-139`: "rising" or "falling" only past 500 kcal, 1 stress or 10000 J. 1.8.2: `GameStateMonitor.cs:223-232`.

95. `ColonyStatus.cs:94`: no sick count at zero; `:31-32,52-55`: one alert (red over yellow), and the world name only with another world discovered. 1.8.2: same file.

96. `Screens/Management/ColonyMapKeys.cs:37-45`: the diagnostics key reads only the diagnostics the sidebar shows. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/TileCursorHandler.cs:846-856`.

### Sweepers

97. `Map/Extras/Sweeper/SweeperActivityPatches.cs:33-40`: a sweeper's pickups and deliveries are spoken only while it is the open details screen's subject. 1.8.2: `v1.8.2:OniAccess/Patches/SweeperActivityPatches.cs:36-44`.

98. `SweeperActivityPatches.cs:91-96`: no delivery line when there is no delivery, item or destination. 1.8.2: 92-97.

99. `Map/Extras/Sweeper/Sweepers.cs:57-60`: the arm's state leads the I key only in some views. 1.8.2: `TileCursorHandler.cs:987-991`.

100. `Map/Extras/Sweeper/SweeperRangeSection.cs:428-435,467-477`: a chore is named only for a building with no other qualifier, and only the first. 1.8.2: `v1.8.2:OniAccess/Handlers/Screens/Details/SweeperRangeSection.cs:441-478`.

### Tile readout

101. `Map/Cursor/Readout/TileReadout.cs:140-149`: the room name is said only when it differs from the last room said. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/TileCursor.cs:487-496`.

102. `TileReadout.cs:151-156`: the biome name only on arrow steps, and only when it changed. 1.8.2: `TileCursor.cs:504-513`.

103. `Map/Cursor/Readout/CellSection.cs:67-72`: an object one section read is skipped by every later section. 1.8.2: `ctx.Claimed`.

104. `Map/Cursor/TileCursor.cs:206-221`: cells passed while the camera follows or pans are not spoken, and a player's move cancels a pending pan or arrival readout. 1.8.2: `TileCursor.cs:268-285`.

105. `TileCursor.cs:314-323` and `MapOverlay.cs:57,60`: nothing during a timelapse screenshot; no line for a change to the same overlay. 1.8.2: same.

106. `Readout/Sections/EntitySection.cs:18-21` and `Map/Extras/AreaScan/DefaultAreaScanner.cs:121-126`: one duplicant per cell is read and counted; a second on the same cell is not. 1.8.2: `EntitySection.cs:18-24`, `AreaScan/DefaultAreaScanner.cs:130`.

107. `Readout/Sections/DebrisSection.cs:6-7,29`: loose items are said by name with no mass ("Wood" five times, not "5 kg"). 1.8.2: `DebrisSection.cs:7`.

108. `DebrisSection.cs:36` and `BuildingSection.cs:98-104`: an item's or building's temperature only when it is at least 1 degree off the cell's. 1.8.2: same.

109. `Readout/Sections/TemperatureSection.cs:12,18-21` with `Game/TemperatureWarnings.cs:13-32`: nothing for vacuum; freezing, boiling and overheat warnings only within 5 percent. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/Sections/TemperatureWarnings.cs`.

110. `Readout/Sections/ElementSection.cs:40-45`: no element under a solid tile, or gas behind a building. 1.8.2: 24-32.

111. `Readout/Sections/BuildingSection.cs:52-61,70-73,85-88`: backwall buildings in focused overlays, buried objects, and everything but the name on an extension cell are left out. 1.8.2: same.

112. `Readout/Sections/OrderSection.cs:48-61`: one blocker per order. 1.8.2 used the same order of checks.

113. `Readout/Sections/ConduitSection.cs:31-74`, `AutomationSection.cs:24,44-45`: claimed lines skipped; shape left out while pipe shape earcons are on (`Audio/AudioRegistration.cs:47`); flow and load only with their setting and overlay. 1.8.2: `ConduitSection.cs:82`, `AutomationSection.cs:48`.

114. `Map/Cursor/Readout/TileDetails.cs:42-57`: room, germs, radiation and light are left out when there are none. 1.8.2: `TileDetailsComposer.cs:26-29,54-55`.

115. `Game/StatusFilter.cs:150-168`: statuses are spoken by overlay; "Not Enough Power" only in the power overlay, and so on. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/Sections/StatusFilter.cs:116-142`.

116. `Game/BuildingSettings.cs:119,124-126,172-176,223-224,375-378`: a filter where the game shows it, "no filter" on element sensors, a slider with no title, unlimited fuel, an empty receptacle, and storage capacity and filter lists are not read. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/BuildingSettings.cs`.

117. `Game/GermSources.cs:31-40`: germs on one cell are summed per germ type. 1.8.2: `DiseaseSection.cs:36`. Counts.

118. `Game/Orders.cs:146-150,167-169,212-228`: one sweep order, and one build, replace or deconstruct order, per cell. 1.8.2: `OrderSection.cs:77-86`, `AreaScan/DefaultAreaScanner.cs:157-162`. Counts.

119. `Map/Cursor/Tooltip/TooltipCapture.cs:159-208,236-287`: the I key speaks one block of the hover card (overlay, conduit, building, or first other); wire and pipe blocks outside utility overlays are skipped; the name segment is stripped. 1.8.2: `v1.8.2:OniAccess/Handlers/Tiles/TooltipCapture.cs:103-151`.

120. `Map/Cursor/Conduit/FlowTracker.cs:15,98-106` and `FlowSpeech.cs:41`: flow is a share of the last 20 steps, forgotten when the conduits rebuild, and silent until samples arrive. 1.8.2: `Conduit/FlowTracker.cs:10,193`, `FlowSpeech.cs:18`. Counts and delays.

121. `Map/Cursor/Skip/*`: a skip stops where its rule's signature changes; cells passed over are not spoken (all gases one zone, vacuum in the coldest band, debris and creatures not in any signature). 1.8.2: the same strategies.

122. `Map/Extras/AreaScan/*`: plants, buried objects and loose items not counted (`DefaultAreaScanner.cs:99-101`); decor capped per cell (`DecorAreaScanner.cs:18`); shares rounded with a 1 percent floor (`AreaScanUtil.cs:24-27`); only oxygen and polluted oxygen in the oxygen scan (`OxygenAreaScanner.cs:23-26`). 1.8.2: same files.

123. `Map/Cursor/WorldListScreen.cs:141-148`: a world row carries the worst diagnostic only. 1.8.2: `WorldSelectorHandler.cs:125-127`.

### Tools and building

124. `Map/Tools/ToolCounts.cs:66-171` with `DragToolMode.cs:267`: sweep, disinfect, harvest, deconstruct, cancel, prioritize, empty pipe and disconnect count one per cell. Five pieces of debris on one cell: "marked 1 for sweeping". 1.8.2: `v1.8.2:OniAccess/Handlers/Tools/ToolHandler.cs:879-990`. Counts, wrongly. This is the owner's "5 blocks of wood" case on the tool side.

125. `Map/Tools/ArmedToolMode.cs:219`: copy settings and move-to return to the details screen quietly. 1.8.2: `CopySettingsHandler.cs:128`, `MoveToLocationHandler.cs:106`.

126. `Map/Tools/DragToolMode.cs:122`: a filter the overlay set is spoken as "filtered" without its name. 1.8.2: `ToolHandler.cs:176-179`.

127. `DragToolMode.cs:147-151`: single-cell selection says "cell selected", no count. 1.8.2: `ToolHandler.cs:492`.

128. `DragToolMode.cs:281`: a confirm that only uproots leaves out the priority. 1.8.2: `ToolHandler.cs:603-612`.

129. `DragToolMode.cs:305-306`: cancelling across the whole map gives no number. 1.8.2: `ToolHandler.cs:449`.

130. `Map/Tools/ToolModes.cs:112-116` with `FilterMenu.cs:77,122`: harvest from the action menu opens the filter menu first; Escape there leaves without naming the tool. 1.8.2: `ActionMenuHandler.cs:159` replaced the menu with the filter menu the same way.

131. `Map/Tools/ToolModes.cs:148-166`: the mode leaving on its own says nothing after its last line; `:206` the tool line is not repeated on first focus. 1.8.2: same.

132. `Map/Tools/SandboxMode.cs:169`: the applied count is the selected cells, though paint skips some. 1.8.2: `Sandbox/SandboxToolHandler.cs:359`.

133. `Map/Tools/SandboxParameters.cs:36-37,56,211`: brush size and shape are not offered; picking an option says "selected", not the option. 1.8.2: `SandboxParamMenuHandler.cs:55`, `SandboxSelectorHandler.cs:81`.

134. `Map/Tools/FilterMenu.cs:83`: filters the game disabled are not listed. 1.8.2: `ToolFilterHandler.cs:119`.

135. `Map/Tools/Sections/DisinfectToolSection.cs:26-29`: once marked, only "marked for disinfect", not name and germs. 1.8.2: same section, 50-54.

136. `Map/Tools/Sections/*` (`ctx.Claim` in attack, cancel, capture, deconstruct, dig, disinfect, mop, prioritize, sweep) and the kind skips in sweep, attack and prioritize sections: an object a tool section read is not read by the building or entity sections. 1.8.2: the same claim mechanism.

137. `Map/Building/Placement.cs:484-489`: a rectangle confirm says "placed N"; skipped cells are not counted, and a one-per-world building ending the tool cuts the rest silently. 1.8.2: `Build/BuildToolHandler.cs:955-981`.

138. `Map/Building/Placement.cs:103-108,125-128`: a reset of rotation when the game restarts the build tool is not said; entering in prebuild gives no materials. 1.8.2: `BuildToolHandler.cs:197-205,243-245`.

139. `Map/Building/BuildMenu.cs:38,79-83,124-127`: unresearched buildings and hidden categories are not listed; the cost moves into the "missing" part. 1.8.2: `Build/BuildMenuData.cs:96,406-407`.

140. `Map/Building/BuildInfoScreen.cs:26-37,158`: ten room-constraint labels are hidden. 1.8.2: `Build/BuildInfoHandler.cs:28-29`.

141. `Map/Building/Readout/SupportBuildingSection.cs:41`: a building already boosted by a non-stacking boost is not named. 1.8.2: `SupportBuildingSection.cs:53-55`.

142. `Map/Building/Readout/LineSections.cs:80,85`: one construction priority per cell. 1.8.2: `BuildToolSection.cs` around 144-160.

143. `Map/Building/BuildingRegistration.cs:36-44`: with a building tool on, the cell readout is replaced by the tool's sections. 1.8.2: `ToolProfileRegistry.cs:52-67`.

### Scanner

144. `Map/Scanner/TileScanner.cs:62-63`: auto-move jumps the cursor silently; only the scanner line speaks. 1.8.2: `ScannerNavigator.cs:360-364`.

145. `Map/Scanner/ScannerTaxonomy.cs:167-169` with `Core/ScanSnapshot.cs:76,86`: duplicants are hidden from browsing. 1.8.2: `ScannerSnapshot.cs:75-79`.

146. `Core/ScanSnapshot.cs:93-99`, `Core/ScanNav.cs:497`: things of one name are one item, "1 of n". 1.8.2: same grouping. Counts.

147. `Sources/TileScan.cs:243,258-264`, `NetworkSource.cs:93-113`, `OrderSource.cs:150`: contiguous cells are one entry with a count ("12 Sandstone"). 1.8.2: `GridScanner.cs`. Counts.

148. `Sources/OrderSource.cs:116,128-140,160`: mixed dig or mop targets say "mixed"; only the first order type on a cell is listed. 1.8.2: `GridScanner.cs:386-402,700-713`.

149. `Sources/ElementSource.cs:60,79,135-141`: no elements under tiles or backwall behind solids; mass left out with its setting off, for vacuum, and only the average for a gas. 1.8.2: `GridScanner.cs:299,310`, `ElementClusterBackend.cs:51-62`.

150. `Sources/TileSource.cs:38`, `RoomSource.cs:24-25`, `GeyserSource.cs:39,69-70`, `EntitySources.cs:44,72-73,127-129`, `DebrisRouter.cs:21-34`: a tile wins over a ladder, miscellaneous rooms left out, buried geysers hidden, skins not named, debris scope limits, fogged cells dropped. 1.8.2: the matching backends.

151. `Sources/WarningSource.cs:60-103,120-142,171,259-273,322-323,337-365`: only listed statuses are warnings; the same status on one object once; line pieces grouped per network; "no intake" only when not isolated; charged batteries never dead. 1.8.2: `WarningBackend.cs:142-159,193,354,368,417`. Counts.

152. `Core/ScanNav.cs:298`: no distance when the entry is under the cursor. 1.8.2: `INSTANCE_NO_DISTANCE`.

### Navigation framework

153. `UI/Graph/GraphAnnouncer.cs:25-28`: a list or group already around the old focus is not said again. 1.8.2: `v1.8.2:OniAccess/Navigation/NavTree.cs:284,294`.

154. `UI/Graph/GraphAnnouncer.cs:130-131,191-193` with `UI/Announcements/AnnouncementRegistry.cs:15-19` and `UI/GraphNavigator.cs:659-660`: role words, "n of m" and "tab n of m" only with the verbose setting. 1.8.2: `Widgets/WidgetSpeech.cs:29,38`, `VerboseMeta.cs:34`, `Verbosity.cs:41-44`.

155. `UI/Graph/GraphAnnouncer.cs:168-171,250-271`: a tooltip equal to the control's text is dropped, and each tooltip sentence equal to the text or one of its comma parts. 1.8.2: `v1.8.2:OniAccess/Widgets/WidgetOps.cs:99-122`.

156. `UI/GraphSheet.cs:259-260,327-330`: in a table, the row name only when the row changed, the column name only when the column changed. 1.8.2: `v1.8.2:OniAccess/Handlers/BaseTableHandler.cs:289-290,322-331`.

157. `UI/Controls/Spoken.cs:120-132`: only the first enabled tooltip of a control is read. 1.8.2: `WidgetOps.cs:58-71`.

158. `UI/Controls/TextEdit.cs:222,286-293`: typing is silent; only deletions are spoken. 1.8.2: `TextEditHelper.cs:182`.

159. `Input/GameKeyHint.cs:36,55,59` with `Speech/TextFilter.cs:208-222`: the game's key hint at the end of a tooltip line is dropped when the key does not reach the game. 1.8.2 dropped every one (`v1.8.2:OniAccess/Speech/TextFilter.cs:35-37`); the rewrite drops fewer.

### Details screen

160. `Screens/Details/EntityDetailsScreen.cs:255` and `TabWriter.cs:102-104`: a tab's first line or a section heading equal to the tab's name is not spoken. 1.8.2: `DetailsScreenHandler.cs:784-808`.

161. `EntityDetailsScreen.cs:389-393`: the screen name is not spoken when it returns for the same subject. 1.8.2: `DetailsScreenHandler.cs:413-430`.

162. `IndentFold.cs:15-41`, `PanelLines.cs:58-76`, `StatusPanelRows.cs:37-50`: indented rows merged into the row above; stored items read inside their group. 1.8.2: `CollapsiblePanelReader.cs:15-48`, `Details/StatusTab.cs:135-150`.

163. `Tabs/StatusTab.cs:102-107`: one condition per condition class per rocket checklist, as the game shows (`SimpleInfoScreen.cs:1583`). 1.8.2 read the game's rows.

164. `Tabs/ErrandsTab.cs:51-53`: the current errand is not watched while focused. 1.8.2: `ErrandsSideTab.cs:59-77`.

165. `Tabs/ErrandsTab.cs:97,115-130` with `ErrandsBreakdown.cs:21-31`: the errand's target dropped when the label ends with it; only the tooltip from the total priority on. 1.8.2: `ErrandsSideTab.cs:139,153-163`.

166. `Tabs/MaterialTab.cs:43`: the "Effects:" header line is dropped. 1.8.2: `Details/MaterialTab.cs:110-111`.

167. `SideScreens/Workshop/WorkshopWalk.cs:52-100,175-180`: texts that name a control not read again; scrollbars, chrome and named "Header"/"Title" objects skipped; a multi-toggle beside a toggle swallowed; a control's inner texts not separate lines. 1.8.2: `Widgets/SideScreenWalker.cs:55,254-255,769-791`.

168. `Sections/AccessControlSection.cs:30-33`, `TreeFilterableSection.cs:82-83`: tooltips left out. 1.8.2: `SuppressTooltip` (`SideScreenOverrides.cs:432,793-904`).

169. `Sections/ClusterDestinationSection.cs:16-28`, `HighEnergyParticleDirectionSection.cs:17-19`, `CrewAssignmentScreen.cs:76-78`, `ReceptacleLines.cs:88-110`: a value or line dropped because another part of the line says it. 1.8.2: `SideScreenOverrides.cs:1289-1308,1463-1525`, `AssignmentGroupControllerHandler.cs:58-73`, `SideScreenWalker.cs:532-552`.

170. `Screens/Common/EndOfColonyScreens.cs:48`: text equal to the screen's name not read again. 1.8.2: `ConfirmDialogHandler.cs:49-55`.

171. `Screens/Common/Options/GraphicsOptionsReader.cs:33`: Apply not listed while disabled. 1.8.2: `OptionsMenuHandler.cs:107-119`.

172. `Screens/Details/Secondary/SecondaryScreen.cs:105-116`: a secondary screen that changes subject in place says only its top line, not its name (the crew screen's name carries "N assigned"). 1.8.2's recipe queue had no name at all (`RecipeQueueHandler.cs:64`).

### Other screens

173. `Screens/FrontEnd/WorldGenProgress.cs:83,93-99`: progress only at 25, 50 and 75 percent, and only the latest when several pass at once. 1.8.2: `WorldGenHandler.cs:19-21,53,61-70` (also polled every 2 seconds).

174. `Screens/FrontEnd/ClusterReadout.cs:34-46,133-140`: the cluster line says "3 World Traits, 2 Planetoids", not names. 1.8.2: `ColonySetupHandler.cs:435-454,661-675`. Counts.

175. `Screens/FrontEnd/CustomizeParts.cs:117-142`: hidden, folded and locked rows are skipped. 1.8.2: `ColonySetupHandler.cs:889-1001`.

176. `Screens/FrontEnd/MainMenuScreen.cs:97`: a news box with a blank header is dropped with its body. 1.8.2: `MainMenuHandler.cs:197`.

177. `Screens/FrontEnd/VideoPlayerScreen.cs:43-58`: descriptions wait while something covers the video, a looping clip's lines are spoken once, and a key answer in the same frame drops them. 1.8.2: `VideoScreenHandler.cs:107-118`.

178. `Screens/Knowledge/CodexArticle.cs:67-79,90-96,200-204,256-289` and `CodexWidgetText.cs:53-75,181-188,236-252,406-468`: locked runs merged, converter rows suppressed, sub-entries in one line, sub-bullets merged, "Made in" and panel titles dropped when repeated, the byproduct with the first group only. 1.8.2: `ContentTab.cs:303-489`, `CodexWidgetText` at the lines given by the same names.

179. `Screens/Knowledge/CodexDatabaseScreen.cs:217`: sub-entries listed only when there are two or more. 1.8.2: `CodexHelper.cs:255`.

180. `Screens/Knowledge/ResearchTreeScreen.cs:52-55,113-118`: banked points only on a fresh open and only above 0; queue progress not watched. 1.8.2: `ResearchScreenHandler.cs:44-46`.

181. `Screens/Knowledge/SkillsHelper.cs:188-201,260-278,393`: only the first lock reason; morale need left out when mastered or zero; "mastered by N"; zero morale modifiers skipped. 1.8.2: `SkillsHelper.cs:211,249-266,393`.

182. `Screens/Management/AchievementsEarned` in `ColonySummaryScreen.cs:305-335`: achievements spoken 1.5 s after opening and then one every 2 s; those not yet spoken when the summary closes are never spoken. 1.8.2: `ColonySummaryHandler.cs:140-186`.

183. `Screens/Management/ResourceHelper.cs:55,94-108,127-189`: no trend below the threshold; locations merged by cell; no reserve or trend on the pinned key. 1.8.2: `ResourceHelper.cs:214-216,281-310`.

184. `Screens/Management/PrioritiesScreen.cs:296-338`: a row or column change says "row increased", not the values. 1.8.2: same string (`:405`).

185. `Screens/ModMenu/UpdateAnnouncer.cs:35`: the update line waits 3 seconds and is held while the mod is off. 1.8.2: `UpdateAnnouncer.cs:24`.

186. `Screens/ModMenu/VoicePickerScreen.cs:33`: only voices of the game's language. 1.8.2: `VoicePickerHandler.cs:34`.

187. `Screens/SpaceCosmetics/ClusterMap/HexAnnouncer.cs:51-86`: invisible entities omitted, a peeked object not named, the I key gives status names only. 1.8.2: `HexAnnouncer.cs:56-58`.

188. `Screens/SpaceCosmetics/ClusterMap/ClusterScanner.cs:80-89`: a peeked hex is one "Unknown" entry; layers with no category skipped. 1.8.2: `ClusterScanNavigator.cs:185-215`.

189. `Screens/SpaceCosmetics/ClusterMap/HexPathfinder.cs:47-57`: the path through fog is mentioned only when shorter. 1.8.2: `:44`.

190. `Screens/SpaceCosmetics/Starmap/StarmapHelper.cs:116-125,164-209`: the tooltip replaces the condition's message; passengers as a count; empty parts omitted. 1.8.2: `StarmapHelper.cs:139-150,244-252`.

191. `Screens/SpaceCosmetics/Closet/*`: empty categories, "n/a" descriptions, the result text after a barter. 1.8.2: `GalleryTab.cs:110`, `DetailTab.cs:70-71`, `OutfitHelper.cs:187,247`, `BarterConfirmationHandler.cs:94-102`.

## Checked and found not to withhold, or not compared

- Blank text skipped everywhere (`Spoken.IsBlank`, empty strings in `Tts.Speak`): nothing to say.
- `live: false` values in the management, codex, closet and side screen sections (`ReceptacleLines.cs:40`, `PixelPackSection.cs:28`, `LogicBitSelectorSection.cs:18-33`, `ConsumablesScreen.cs:104-106`, `VitalsScreen.cs:92-93`, `ResourcesScreen.cs:99,126`, `SchedulesScreen.cs:183-185`, `SkillsTreeScreen.cs:205`, `DuplicantSelectionScreen.cs:90,97`, `SaveGameScreen.cs:33`): a value that changes while focused is not spoken; it is heard on the next visit. 1.8.2 watched nothing under focus, so these are the same as 1.8.2.
- `.WithoutTooltip()` in the front end and closet screens (`MessageDialogScreen.cs:46-53`, `DuplicantSelectionScreen.cs:61`, `OfferReaders.cs:77`, `PrintingPodScreen.cs:76,117-118`, `InventoryPage.cs:46,85`, `WardrobePage.cs:63,87`, `DesignerPage.cs:46,89`, `JoyResponsePage.cs:27`, `DailyReportScreen.cs:117`): the game's tooltip on these controls is not read. 1.8.2 suppressed some of them (`MessageDialogFrameHandler.cs:94-98`); the rest were not compared one by one.
- `Screens/Details/SideScreens/Sections/CometDetectorSection.cs:26,35` and `MonumentSection.cs:19`: rows capped at the shorter of two lists; equal in practice.
- `Screens/Details/Tabs/ConfigTab.cs:41-86`: a side screen whose section is pending or throws gives its title only; the throw is an error in the log.
- `Speech/MacSpeechStream.cs:197-210,386-390`: a stalled render is ended or abandoned, with a log line. Same as 1.8.2 (`MacSpeechStream.cs:197-208`).
- The dev server's mute (`Dev/DevAudioMute.cs`, `SpeechManager.cs:800`) applies only in the test rig.
- `Events/EventDispatcher.cs:135-139` (`Hush`) and `Speech/Tts.cs:40` (`Stop`) are never called.

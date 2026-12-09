# Old tests sorted

Every test in `legacy/OniAccess.Tests/`, sorted by the thread that owns it in the rewrite, with what it checks, the old code it exercises, and what becomes of it.

The three outcomes:

- Moves: moves across unchanged. The code under test is standalone logic that survives. The test moves with it, needing at most a changed seam (a speech sink, a namespace).
- Spec: rewritten as a specification of the new code. The behaviour survives, the code under test is replaced, so the test is rewritten against the new code and keeps its expected values.
- Goes: goes with the old framework. The code under test is on the end state's Deleted list, or is replaced by a WOTR or ATS piece that has its own tests.

A "check" below is one result entry, which is one PASS or FAIL line from the runner. That is how the runner itself counts (see "How I counted" at the end).

## The harness

How the old tests run, and what of it F1 needs.

- The test program is a plain console program, not a test framework. `Main` (`legacy/OniAccess.Tests/Program.cs:23`) checks its arguments, requires `ONI_MANAGED`, installs an `AssemblyResolve` hook that loads game assemblies from that folder (`Program.cs:39`), then calls `RunTests`.
- `RunTests` (`Program.cs:50`) is one long hand-written list of `results.Add(TestMethod())` calls, plus `foreach` loops over each side file's `All()` iterator (`Program.cs:423` to `Program.cs:461`). A test not on that list never runs.
- Every test returns a tuple `(string name, bool passed, string detail)`. Each file has its own two-line `Assert` or `Check` helper that builds it (`Program.cs:542`).
- `ReportResults` (`Program.cs:465`) prints `PASS name` or `FAIL name: detail`, then "N passed, N failed, N total", and returns exit code 1 on any failure.
- Arguments: `--exclude-evaluator` and `--evaluator-only` (`Program.cs:24`). `windows/test.ps1` runs the program twice: on .NET 8 with `--exclude-evaluator`, because the U60 game assemblies use Span APIs that .NET Framework lacks, and on .NET Framework with `--evaluator-only`, because the vendored Mono.CSharp evaluator needs `AppDomain.DefineDynamicAssembly` (`windows/test.ps1`; `legacy/OniAccess.Tests/DevServerTests.cs:28`).
- `test.sh` runs it once under Mono. Mono resolves Unity types in the test program's fields before `Main` runs, so `test.sh` puts the game's own assemblies on `MONO_PATH` through a folder of symlinks that leaves out the game's copies of `mscorlib`, `System*`, `netstandard`, `Mono.*` and `Microsoft.*` (`test.sh`).
- `StatusFilterTests` is a nested class (`Program.cs:4185`) so that `HashedString` and `StatusItem` load only after the resolver is installed.
- The project (`OniAccess.Tests/OniAccess.Tests.csproj`) is SDK style, `net48`, `OutputType Exe`. It references the module project with `OniModuleName=OniAccess.Module` pinned so the reference resolves despite the timestamped module name, `vendor/Mono.CSharp.dll` for the evaluator tests, and `Assembly-CSharp`, `Assembly-CSharp-firstpass`, `Newtonsoft.Json` and `UnityEngine.CoreModule` from `$(ONI_MANAGED)`.
- The project globs `*.cs` under `OniAccess.Tests/`, which now holds only the `.csproj` (wave 0 moved every source file to `legacy/`). Until F1 moves `Program.cs` back, the project has no `Main`.

Seams the tests replace, all static delegates on the code under test:

- `SpeechPipeline.TimeSource` and `SpeechPipeline.SpeakAction` (`Program.cs:52`), so speech is captured, not spoken.
- `HandlerStack.FrameSource` (`Program.cs:54`).
- `HelpEntry.IsMacSource` (`Program.cs:55`; `HelpEntryTests.cs:12`).
- `NotificationAnnouncer.TimeSource` and `NotificationAnnouncer.IsPaused` (`Program.cs:3194`).
- `LoadGate.TimeSource` and `LoadGate.IsPaused` (`Program.cs:3502`).
- `Log.LogFn`, `Log.WarnFn` and `Log.ErrorFn` in the host (`OniAccess/Util/LogHelper.cs:11`), swapped by the `LogCapture` helper (`Program.cs:1536`).
- `TextFilter.RegisterSprite` for "warning", "logic_signal_green" and "logic_signal_red", and `TextFilter.SetOriginalMutationLabel("Original")`, called by the runner before the TextFilter tests (`Program.cs:129`, `Program.cs:156`). In the game these come from the mod's and the game's strings at load.

Game types the tests use with no game running:

- `Grid.WidthInCells` is set directly (`SetupGrid`, `Program.cs:2746`), after which `Grid.XYToCell` and cell arithmetic work. Used by the scanner, rectangle, ruler and formatter tests.
- `StatusItem` is made with `FormatterServices.GetUninitializedObject` and its `Id` and `notificationType` set (`Program.cs:4231`).
- `Notification` is constructed for real (`Program.cs:3166`).
- Plain value types: `HashedString`, `Tag`, `AxialI`, `KeyCode`, `Color`, `Orientation`, `PermittedRotations`, `NotificationType`. `FlowSpeechNamesFlowingContent` calls `TagManager.GetProperName` (`Program.cs:4777`).
- `STRINGS.ONIACCESS.*` `LocString`s are cast to `string` to get the English text, so the tests compare against the real strings.

Reflection by name into the mod's own private members, which the new rules allow only as a last resort:

- `ScannerNavigator.WrapSkipEmpty`, private static generic (`Program.cs:2548`).
- `NotificationTracker.OnNotificationAdded` and `OnNotificationRemoved` (`Program.cs:3159`).
- `StatusFilter` private static fields `overlayItems`, `allOverlayItems`, `alwaysNeutrals`, `sharedWithDefault`, `cropOverlay` (`Program.cs:4196`).
- `FlowTracker` private fields `_conduitCount`, `_samplesRecorded`, `_writePos`, `_buffer`, `_contentBuffer` (`Program.cs:4544`).
- `ConfigManager.Config`'s private setter (`VerboseSpeechTests.cs:38`).

`InternalsVisibleTo("OniAccess.Tests")`:

- The host declares it in `OniAccess/Mod.cs:10`, which is still in place.
- The module's copy is declared in `legacy/OniAccess/Handlers/TypeAheadSearch.cs:7`. That file is replaced by WOTR's type-ahead, so the attribute must be declared again in the module, or the `internal` members the tests call (for example `GridUtil.ValidateCluster`, `ScannerSearch.MatchSortKey`) become unreachable.

What F1 needs from this:

- The console runner pattern, or a decision to move to xunit as WOTR (`wotr-access/tests/WrathAccess.Tests.csproj`) and ATS (`ats-accessibility-mod/tests/ATSAccessibility.Tests.csproj`) do. Those run on net8.0, which may not allow the private access the publicized reference relies on; the old runner runs under Mono on the Mac.
- The `ONI_MANAGED` resolver and the `MONO_PATH` symlink folder, or the tests that touch game types stop loading.
- The split Windows run (game tests on .NET 8, evaluator tests on .NET Framework), or a decision to drop it.
- The pinned `OniModuleName` on the module reference.
- The module's `InternalsVisibleTo`.
- Typed `internal` access in place of the five reflection-by-name uses above, which the publicized-reference rule makes the right fix.
- Ordering hazards: tests share static state. `LineReviewTests.All` restores the speech sinks at its end (`LineReviewTests.cs:186`), `VerboseSpeechTests.All` leaves verbose off (`VerboseSpeechTests.cs:219`), and the runner calls `HandlerStack.Clear()` and `TooltipCapture.Reset()` between groups (`Program.cs:80`, `Program.cs:174`). A framework that runs tests in parallel or in another order breaks these.

## F1 Foundation

207 checks: 76 move, 83 spec, 48 go.

### HandlerStack core (11 checks, goes)

Old code: `legacy/OniAccess/Handlers/HandlerStack.cs`, with the `TestHandler` and `ThrowingHandler` doubles (`Program.cs:487`, `Program.cs:513`). Replaced by WOTR's screen manager over the game's screen stack.

- `PopExposesLowerHandler`: popping the top handler leaves the lower one active and the count at 1. (`Program.cs:557`)
- `PushCallsOnActivate`: push calls `OnActivate` once. (`Program.cs:570`)
- `PopCallsOnDeactivate`: pop calls `OnDeactivate` once. (`Program.cs:580`)
- `PopReactivatesExposedHandler`: the exposed handler gets `OnActivate` again after a pop. (`Program.cs:591`)
- `ReplaceSwapsHandlers`: replace deactivates the old, activates the new, count stays 1. (`Program.cs:604`)
- `DeactivateAllCallsOnDeactivate`: every handler is deactivated and the stack emptied. (`Program.cs:622`)
- `ReplaceOnEmptyStack`: replace on an empty stack pushes and activates. (`Program.cs:643`)
- `PopOnEmptyStack`: pop on an empty stack does not throw. (`Program.cs:653`)
- `RapidPushPopSequence`: activate and deactivate counts stay right through push, pop, push, pop, pop. (`Program.cs:665`)
- `ExceptionInOnActivateDoesNotCorruptStack`: a throwing `OnActivate` leaves the stack usable. (`Program.cs:690`)
- `ExceptionInOnDeactivateDoesNotCorruptStack`: a throwing `OnDeactivate` leaves the stack usable. (`Program.cs:711`)

### CollectHelpEntries (6 checks, goes)

Old code: `HandlerStack.CollectHelpEntries` and `HelpEntry` (`legacy/OniAccess/Handlers/HelpEntry.cs`). Replaced by help generated from key registrations.

- `CollectHelpEntriesEmptyStack`: no handlers, no entries. (`Program.cs:742`)
- `CollectHelpEntriesSingleHandler`: one handler's entries come back in order. (`Program.cs:750`)
- `CollectHelpEntriesTwoNonCapturing`: two non-capturing handlers list top first, then bottom. (`Program.cs:761`)
- `CollectHelpEntriesBarrierStopsWalk`: a handler that captures all input stops the walk, its own entries included. (`Program.cs:775`)
- `CollectHelpEntriesKeyDedup`: the same key in two handlers is listed once, the top one's. (`Program.cs:788`)
- `CollectHelpEntriesBarrierInclusive`: entries above and at the barrier are listed, below it not. (`Program.cs:805`)

### HandlerStack diagnostics (4 checks, goes)

Old code: `HandlerStack` logging through `Log` (host). ATS's GraphErrors and its own tests take this job.

- `PushFailureLogsHandlerNameAndException`: a throwing push logs an error naming the handler and the exception text. (`Program.cs:1607`)
- `PushNullLogsWarning`: pushing null logs a warning mentioning null. (`Program.cs:1621`)
- `PopOnEmptyLogsWarning`: pop on an empty stack logs a warning. (`Program.cs:1633`)
- `ReplaceFailureLogsHandlerNameAndException`: a throwing replace logs an error naming the handler and exception. (`Program.cs:1643`)

### TypeAheadSearch (32 checks, spec)

Old code: `legacy/OniAccess/Handlers/TypeAheadSearch.cs`. The end state takes type-ahead from WOTR (`wotr-access/src/UI/TypeAheadSearch.cs`), which is a port of this class. Its header says one deliberate change: within a tier, results keep list order instead of shortest name first, and a repeated letter cycles all its matches including weaker tiers. Five tests below pin the old ordering and fail against WOTR's class as written; they are marked "conflicts". The owner decides which ordering ONI keeps (see contradictions).

The fixture list is "Apple", "Apricot", "Banana", "Blue Cheese", "Cherry", null, "" (`Program.cs:547`).

- `SearchWordStartMatch`: "a" finds three results, Apple first. (`Program.cs:827`)
- `SearchMultiWordMatch`: "c" finds Blue Cheese by its mid-string word. (`Program.cs:838`)
- `SearchCaseInsensitive`: uppercase "B" matches Banana and Blue Cheese. (`Program.cs:856`)
- `SearchMultiCharNarrowing`: "a", "ap", "apr" narrow 3, 2, 1, landing on Apricot. (`Program.cs:868`)
- `SearchRepeatLetterCycles`: "b" then "b" again moves from Banana to Blue Cheese, buffer stays "b". (`Program.cs:890`)
- `SearchRepeatLetterSkipsSubstring`: repeated "a" cycles Apple, Apricot, Apple and never reaches Banana, a substring match. Conflicts: WOTR cycles every match. (`Program.cs:906`)
- `SearchBackspace`: backspace from "ap" to "a" restores three results. (`Program.cs:927`)
- `SearchNavigateWraps`: stepping past the last result wraps to the first. (`Program.cs:945`)
- `SearchJumpFirstLast`: jump to last then first result. (`Program.cs:960`)
- `SearchNoMatch`: "z" gives no results but search stays active. (`Program.cs:977`)
- `MatchTierStartWholeWord`: "wood" in "wood club" is tier 0 at 0. (`Program.cs:987`)
- `MatchTierStartPrefix`: "wood" in "wooden club" is tier 1. (`Program.cs:994`)
- `MatchTierMidWholeWord`: "wood" in "pine wood" is tier 2 at 5. (`Program.cs:1001`)
- `MatchTierMidPrefix`: "wood" in "a wooden thing" is tier 3 at 2. (`Program.cs:1008`)
- `MatchTierSubstring`: "wood" in "plywood" is tier 4 at 3. (`Program.cs:1015`)
- `MatchTierNoMatch`: no match gives tier -1, position -1. (`Program.cs:1022`)
- `MatchTierAccentInsensitive`: "def" matches "défaut". (`Program.cs:1028`)
- `MatchTierAccentedQuery`: "déf" matches "défaut". (`Program.cs:1035`)
- `MatchTierLigatureOe`: "oeuf" matches "œuf". (`Program.cs:1042`)
- `SearchTierOrdering`: five items, one per tier, come back in tier order. (`Program.cs:1049`)
- `SearchTierPositionSorting`: within the substring tier, "Washroom" ranks before "Fried Mushroom". Conflicts: WOTR keeps list order. (`Program.cs:1080`)
- `SearchSpaceMultiWord`: "blue c" matches only Blue Cheese. (`Program.cs:1102`)
- `SearchTrailingSpaceIgnored`: "blue " still matches Blue Cheese. (`Program.cs:1118`)
- `SearchNameLengthTiebreaker`: "w" ranks Wood, Wooden, Wood Club by length. Conflicts: WOTR keeps list order. (`Program.cs:1133`)
- `SearchMultiTokenAbbreviation`: "ga pi" matches Gas Pipe only. (`Program.cs:1157`)
- `MatchTierMultiTokenAbbreviation`: "ga pi" in "gas pipe" is tier 5 at 0. (`Program.cs:1177`)
- `MatchTierMultiTokenOrderRequired`: "pi ga" does not match "gas pipe". (`Program.cs:1183`)
- `SearchSortsByNameLengthNotFullLabel`: length ranking uses the name before the first comma, so "Gas Pipe" beats "Gas Pipe Element Sensor". Conflicts: WOTR keeps list order. (`Program.cs:1190`)
- `MatchTierMultiTokenCrossSegment`: a tier 5 match inside the description segment reports a position past the first comma. (`Program.cs:1214`)
- `SearchNameMatchBeatsDescriptionMatch`: a match in the name ranks before one in the description. (`Program.cs:1225`)
- `SearchMultiTokenNameBeatsDescription`: the same for an abbreviation match. (`Program.cs:1247`)
- `SearchLengthBeatsPosition`: within a tier, the shorter name ranks first even with a later match position. Conflicts: WOTR keeps list order. (`Program.cs:1269`)

### TextFilter (25 checks, moves)

Old code: `legacy/OniAccess/Speech/TextFilter.cs`, `FilterForSpeech`. The end state keeps TextFilter and its tests.

- `TextFilterStripsBold`: removes `<b>`. (`Program.cs:1377`)
- `TextFilterStripsColor`: removes `<color>`. (`Program.cs:1383`)
- `TextFilterStripsNested`: removes nested tags. (`Program.cs:1389`)
- `TextFilterConvertsSpriteToText`: a registered sprite becomes its text ("warning:"). (`Program.cs:1395`)
- `TextFilterStripsUnregisteredSprite`: an unknown sprite is dropped. (`Program.cs:1401`)
- `TextFilterStripsTmpBracketSprites`: `[icon_name]` is dropped. (`Program.cs:1407`)
- `TextFilterHandlesLinkTags`: link tags go, link text stays. (`Program.cs:1413`)
- `TextFilterNormalizesWhitespace`: runs of spaces and newlines become one space. (`Program.cs:1419`)
- `TextFilterHandlesEmptyAndNull`: null and "" give "". (`Program.cs:1425`)
- `TextFilterPreservesPlainText`: plain text with a degree sign survives, unit letter dropped. (`Program.cs:1434`)
- `TextFilterStripsHotkey`: `{Hotkey}` is dropped. (`Program.cs:1441`)
- `TextFilterStripsSizeStyle`: `<size>` and `<style>` are dropped. (`Program.cs:1447`)
- `TextFilterUnclosedTag`: an unclosed tag is dropped, its text kept. (`Program.cs:1453`)
- `TextFilterMismatchedTags`: mismatched tags are dropped. (`Program.cs:1459`)
- `TextFilterSpriteNameCaseInsensitive`: sprite names match in any case. (`Program.cs:1465`)
- `TextFilterReplacesMasculineOrdinalDegree`: "º" becomes "°". (`Program.cs:1471`)
- `TextFilterStripsTempUnitCelsius`: "°C" becomes "°". (`Program.cs:1477`)
- `TextFilterStripsTempUnitFahrenheit`: "°F" becomes "°". (`Program.cs:1483`)
- `TextFilterPreservesKelvin`: "294.3 K" is kept. (`Program.cs:1489`)
- `TextFilterStripsBullet`: a leading bullet is dropped. (`Program.cs:1495`)
- `TextFilterPreservesNumericBrackets`: "[45%]" becomes "45%". (`Program.cs:1501`)
- `TextFilterStripsControlChars`: a null character is removed. (`Program.cs:1507`)
- `TextFilterCombinedMarkup`: sprite, tags, brackets and hotkey together. (`Program.cs:1513`)
- `TextFilterStripsOriginalMutation`: "Mealwood (Original)" becomes "Mealwood". (`Program.cs:1520`)
- `TextFilterPreservesMutatedPlant`: a real mutation list in brackets is kept. (`Program.cs:1526`)

### Log (3 checks, moves)

Old code: the host's `Log` (`OniAccess/Util/LogHelper.cs`), which never moved to `legacy/`.

- `LogWarnRoutesToWarnFn`: `Log.Warn` goes to the warn sink only. (`Program.cs:1565`)
- `LogErrorRoutesToErrorFn`: `Log.Error` goes to the error sink only. (`Program.cs:1575`)
- `LogBackendSwapWorks`: swapping the sinks sends later lines to the new sink only. (`Program.cs:1585`)

### SpeechPipeline (12 checks, spec)

Old code: `legacy/OniAccess/Speech/SpeechPipeline.cs`. Replaced by WOTR's speech manager, which decides interrupt or queue by line kind. The filtering, dedup window and queued-is-never-deduped behaviours are the specification for it.

- `PipelineDisabledSkipsSpeech`: nothing is spoken while speech is disabled. (`Program.cs:1881`)
- `PipelineEnabledSpeaks`: an interrupt line reaches the sink. (`Program.cs:1896`)
- `PipelineFiltersBeforeSpeaking`: text goes through TextFilter first. (`Program.cs:1909`)
- `PipelineDeduplicatesSameText`: the same interrupt text twice at once speaks once. (`Program.cs:1922`)
- `PipelineDuplicateSuppressedWithinWindow`: a repeat 0.04 s later is dropped (window 0.05 s). (`Program.cs:1935`)
- `PipelineAllowsSameTextAfterWindow`: a repeat 0.3 s later is spoken. (`Program.cs:1949`)
- `PipelineAllowsDifferentTextImmediately`: different text is spoken at once. (`Program.cs:1963`)
- `PipelineNullAndEmptySkipped`: null and "" speak nothing. (`Program.cs:2588`)
- `PipelineInterruptFlagIsTrue`: interrupt lines carry the interrupt flag. (`Program.cs:2601`)
- `PipelineQueuedSpeaksWithoutInterrupt`: queued lines do not interrupt. (`Program.cs:2614`)
- `PipelineQueuedNotDeduplicated`: the same queued text twice speaks twice. (`Program.cs:2627`)
- `PipelineInterruptDedupeDoesNotAffectQueued`: an interrupt then a queued copy of the same text both speak. (`Program.cs:2640`)

### LineReview (14 checks, moves)

Old code: `legacy/OniAccess/Speech/LineReview.cs` (`Segment`, `Step`), which speaks through `SpeechPipeline.SpeakInterrupt` (`LineReview.cs:65`). The end state keeps line review; the tests' speech sink changes to the new speech manager's.

- `SegmentSplitsOnSentence`: ". " separated parts become lines. (`LineReviewTests.cs:40`)
- `SegmentSplitsOnRawNewline`: newlines split before TextFilter would collapse them. (`LineReviewTests.cs:50`)
- `SegmentFiltersEachLine`: each line is filtered. (`LineReviewTests.cs:61`)
- `SegmentDropsEmptyLines`: a fragment that filters to nothing is not a line. (`LineReviewTests.cs:69`)
- `SegmentEmptyInputYieldsNoLines`: null and "" give no lines. (`LineReviewTests.cs:78`)
- `ForwardThenClamps`: forward steps A, B, C, then stay on C. (`LineReviewTests.cs:88`)
- `FreshUpEntersFirstLine`: the first press, even backward, speaks line one. (`LineReviewTests.cs:98`)
- `BackwardThenClamps`: backward steps stop on the first line. (`LineReviewTests.cs:105`)
- `SameFocusContinues`: the same focus key keeps advancing. (`LineReviewTests.cs:115`)
- `NewFocusRewinds`: a new focus key starts at its first line. (`LineReviewTests.cs:123`)
- `LiveValueDoesNotRewind`: a value that changes under the same focus does not reset the position. (`LineReviewTests.cs:131`)
- `IdenticalContentNewFocusRewinds`: identical text under a new focus key still rewinds. (`LineReviewTests.cs:142`)
- `EmptyContentSaysNothing`: empty content speaks `HELP.NOTHING_TO_REVIEW`. (`LineReviewTests.cs:152`)
- `AllMarkupContentSaysNothing`: content that filters to nothing speaks the same line. (`LineReviewTests.cs:161`)

### PrismBackend marshaling (8 checks, moves)

Old code: `legacy/OniAccess/Speech/PrismBackend.cs` (`ToUtf8`, `PrismConfig`, `MacawPluginPath`). The end state keeps the direct Prism backend as the fallback under Loadstar.

- `AsciiRoundTrips`: ASCII becomes its bytes plus a null. (`PrismMarshalTests.cs:62`)
- `AccentedIsValidMultiByteUtf8`: "é" becomes C3 A9. (`PrismMarshalTests.cs:70`)
- `NotAnsiCodePage`: no bare E9 byte, the old CP1252 bug. (`PrismMarshalTests.cs:78`)
- `NullTerminated`: one null, at the end. (`PrismMarshalTests.cs:90`)
- `MultiByteGlyphEncoded`: "≈" becomes E2 89 88 and decodes back. (`PrismMarshalTests.cs:100`)
- `EmptyStringIsJustTerminator`: "" becomes one null byte. (`PrismMarshalTests.cs:114`)
- `ConfigMatchesPrismHeaderLayout`: `PrismConfig` is 48 bytes with the registry pointer at 8 and the flag at 44, matching prism.h 0.18. (`PrismMarshalTests.cs:32`)
- `MacawPluginPathIsUnderHome`: the Macaw plugin path is under the user's home and ends in `libMacawPrismPlugin.dylib`. (`PrismMarshalTests.cs:42`)

### Speech output and the Mac voice (20 checks, moves)

Old code: `legacy/OniAccess/Speech/SpeechOutputSelector.cs` (`ToUnit`, `ToPercent`, `PrimaryLanguage`), `legacy/OniAccess/Speech/MacSpokenContent.cs` (`ParseRate`), `PrismBackend.PtrToUtf8`, and `legacy/OniAccess/Speech/SpeechSamples.cs` (`Trim`, `Normalize`, `Limit`, `FadeEdges`). F1 decides whether ONI's gapless Mac voice survives over Loadstar; the ten `SpeechSamples` checks go if it does not. `ToUnit`, `ToPercent` and `PrimaryLanguage` also serve the settings import (F1) and the voice picker (X1).

- `UnitEndpoints`: 0, 50, 100 map to 0, 0.5, 1. (`SpeechOutputTests.cs:54`)
- `UnitClampsOutOfRangeConfig`: 150 and -5 clamp to 1 and 0. (`SpeechOutputTests.cs:62`)
- `PercentRoundsFloat`: 0.9 reads 90, not 89. (`SpeechOutputTests.cs:70`)
- `PercentOfFailedReadIsZero`: a failed read of -1 reads 0. (`SpeechOutputTests.cs:79`)
- `RateParsesWithPeriodUnderCommaLocale`: "0.9" parses under de-DE. (`SpeechOutputTests.cs:85`)
- `RateRejectsOutOfRange`: "1.5", "abc", null give -1. (`SpeechOutputTests.cs:96`)
- `Utf8NameDecodes`: Chinese and accented voice names decode intact. (`SpeechOutputTests.cs:116`)
- `NullNameIsNull`: a null pointer gives null. (`SpeechOutputTests.cs:124`)
- `PrimaryLanguageSplitsRegionAndSuffix`: "en-GB", "ru_klei", "zh", "EN-us", "yue-HK" give their primary subtag. (`SpeechOutputTests.cs:129`)
- `PrimaryLanguageOfEmptyIsEmpty`: null and "" give "". (`SpeechOutputTests.cs:275`)
- `TrimOfSilenceIsEmpty`: a silent render trims to nothing. (`SpeechOutputTests.cs:143`)
- `TrimKeepsEdgesAndStopsAtCount`: trimming keeps 5 samples of edge at 1000 Hz and ignores the buffer past the render count. (`SpeechOutputTests.cs:151`)
- `TrimClampsEdgesAtArrayEnds`: the kept edge stops at the array ends. (`SpeechOutputTests.cs:162`)
- `TrimThresholdIsInclusive`: exactly the threshold is silence, just above is speech. (`SpeechOutputTests.cs:172`)
- `NormalizeReachesTargetUnderCeiling`: a quiet sine reaches the target loudness under the ceiling. (`SpeechOutputTests.cs:195`)
- `LimiterHoldsCeilingThroughSpike`: a spike stays under the ceiling and the rest keeps its gain. (`SpeechOutputTests.cs:207`)
- `LimiterGainIsDownBeforeThePeak`: the gain ramps down over the look-ahead window before the peak. (`SpeechOutputTests.cs:218`)
- `NormalizeLeavesSilenceAlone`: near-silence gets at most the gain cap; silence stays silent. (`SpeechOutputTests.cs:231`)
- `FadeEdgesStartsAndEndsAtZero`: fades start and end at zero and leave the middle alone. (`SpeechOutputTests.cs:242`)
- `FadeEdgesFitsAShortLine`: a line shorter than both ramps still fades cleanly. (`SpeechOutputTests.cs:261`)

### Verbose UI composer (20 checks, spec)

Old code: `legacy/OniAccess/Widgets/WidgetSpeech.cs` (`Compose`, `ComposeReview`, `ComposeListItem`), `legacy/OniAccess/Widgets/VerboseMeta.cs`, `legacy/OniAccess/Verbosity.cs` (`WithKindSuffix`), `NavRoles`. The widgets go; the end state keeps role words and positions behind the verbosity setting with today's default, so the spoken orders here specify the graph announcer.

- `VerboseOffIsUndecorated`: verbose off gives the bare label. (`VerboseSpeechTests.cs:50`)
- `RoleThenPosition`: "Label, button, 2 of 5". (`VerboseSpeechTests.cs:57`)
- `ButtonRoleGatedOnActivatable`: no "button" when the item cannot be activated. (`VerboseSpeechTests.cs:64`)
- `DropdownIsPickerWithSubmenu`: "Label, picker, submenu, 1 of 3". (`VerboseSpeechTests.cs:71`)
- `ToggleRoleSpokenAsToggle`: "Label, toggle, 1 of 2". (`VerboseSpeechTests.cs:79`)
- `PositionSuppressedWhenInvalid`: no position when it is -1. (`VerboseSpeechTests.cs:86`)
- `PositionIsLastAfterTooltip`: order is label, role, tooltip, position. (`VerboseSpeechTests.cs:93`)
- `ReviewJoinsTooltipFieldsWithPeriods`: the review form joins tooltip fields and position with ". " so line review can split them. (`VerboseSpeechTests.cs:104`)
- `ListItemPositionOnly`: "Item, 3 of 7". (`VerboseSpeechTests.cs:121`)
- `ListItemSuppressedWhenZero`: no position at 0. (`VerboseSpeechTests.cs:127`)
- `ListItemSuppressedWhenSingle`: no position for a list of one. (`VerboseSpeechTests.cs:133`)
- `DataCellRowThenColumn`: "Cell, row 2 of 5, column 3 of 6". (`VerboseSpeechTests.cs:143`)
- `DataCellRowCountOnlyWhenColumnUnchanged`: only the row when the column did not change. (`VerboseSpeechTests.cs:149`)
- `DataCellColumnCountOnlyWhenRowUnchanged`: only the column when the row did not change. (`VerboseSpeechTests.cs:155`)
- `HeaderCellSortable`: "Name, sort button, column 1 of 4". (`VerboseSpeechTests.cs:161`)
- `HeaderCellNotSortableHasNoAffordance`: no "sort button" when not sortable. (`VerboseSpeechTests.cs:167`)
- `TableCellUndecoratedWhenOff`: verbose off gives the bare cell. (`VerboseSpeechTests.cs:173`)
- `KindSuffixAppended`: "Schedules, grid". (`VerboseSpeechTests.cs:179`)
- `KindSuffixNotDoubledWhenBakedIn`: "Priorities table" gets no second "table". (`VerboseSpeechTests.cs:185`)
- `KindSuffixUnchangedWhenOff`: no suffix with verbose off. (`VerboseSpeechTests.cs:191`)

### Mac key names (11 checks, spec)

Old code: `legacy/OniAccess/Handlers/HelpEntry.cs` (`KeyName`, `Available`, `IsMacSource`). HelpEntry is deleted; the Mac renaming of key names and the Mac-only entry flag must survive in the input manager's key names and the registration, which F1 builds and X1's generated help reads.

- `MacKeyNameArrowCtrlIsOption`: "Ctrl+Shift+Left/Right" reads "Option+Shift+Left/Right" on Mac. (`HelpEntryTests.cs:34`)
- `MacKeyNameArrowKeysCtrlIsOption`: "Ctrl+Arrow keys" reads "Option+Arrow keys". (`HelpEntryTests.cs:35`)
- `MacKeyNameSpaceCtrlIsOption`: "Ctrl+Space" reads "Option+Space". (`HelpEntryTests.cs:36`)
- `MacKeyNamePageUpCtrlStays`: "Ctrl+PageUp/Down" stays. (`HelpEntryTests.cs:38`)
- `MacKeyNameOtherCtrlStays`: "Ctrl+Tab" stays. (`HelpEntryTests.cs:39`)
- `MacKeyNameFindIsCommand`: "Ctrl+F" reads "Command+F". (`HelpEntryTests.cs:40`)
- `MacKeyNameF12CtrlStays`: "Ctrl+Shift+F12" stays. (`HelpEntryTests.cs:42`)
- `MacKeyNameAltIsCommand`: "Alt+Up/Down" reads "Command+Up/Down". (`HelpEntryTests.cs:43`)
- `WindowsKeyNameUnchanged`: Windows names are unchanged. (`HelpEntryTests.cs:44`)
- `MacOnlyEntryHiddenOnMac`: an entry marked not for Mac is unavailable on Mac. (`HelpEntryTests.cs:45`)
- `MacOnlyEntryShownOnWindows`: the same entry is available on Windows. (`HelpEntryTests.cs:46`)

### Dev server (6 checks, moves)

Old code: the host's `OniAccess/Dev/SpeechLog.cs`, `OniAccess/Dev/DevHttpServer.cs` and `OniAccess/Dev/CSharpEvaluator.cs`, which never moved to `legacy/`.

- `SpeechLogCursorReturnsOnlyNewLines`: a cursor returns only lines after it. (`DevServerTests.cs:38`)
- `SpeechLogEvictionKeepsIndicesStable`: after the ring evicts, indices stay global and out-of-range cursors clamp. (`DevServerTests.cs:56`)
- `HttpServerParsesPostBodyAndAnswers`: a POST whose body arrives in a second packet is read by byte length and answered with the right Content-Length. (`DevServerTests.cs:71`)
- `EvaluatorKeepsStateAcrossCalls`: a variable from one eval is visible in the next. Evaluator group. (`DevServerTests.cs:115`)
- `EvaluatorCapturesConsoleOutput`: `Console.WriteLine` output lands in the response. Evaluator group. (`DevServerTests.cs:127`)
- `EvaluatorReportsCompileErrors`: a compile error comes back as "[compile] ... CS0029". Evaluator group. (`DevServerTests.cs:135`)

### NavTree (35 checks: 8 spec, 27 go)

Old code: `legacy/OniAccess/Navigation/NavTree.cs` and `legacy/OniAccess/Widgets/MenuNode.cs`. The engine is replaced by WOTR's graph with ATS's submenus, but the plan gives F1 "the `NavTree` search scopes, and their tests" (`docs/rewrite-plan.md`, Wave 1, step 8), so the search tests become the specification for those scopes. The movement, drill and clamp tests go with NavTree.

Spec (search scopes):

- `SearchLeavesSpansAllDepths`: leaf search covers leaves at depth 1 and 2, skipping a non-navigable empty branch. (`NavTreeTests.cs:308`)
- `SearchLeafMoveChangesDepth`: moving to a leaf result moves the cursor to that leaf's depth. (`NavTreeTests.cs:317`)
- `SearchCurrentLevelUsesDepth`: current-level search covers the nodes at the cursor's depth. (`NavTreeTests.cs:332`)
- `SearchFilterExcludesNodes`: a search filter removes nodes from the results. (`NavTreeTests.cs:343`)
- `SearchActivatableLeavesExcludesEmptyBranch`: the action menu's "activatable leaves only" search leaves out an empty subcategory. (`NavTreeTests.cs:352`)
- `SearchTextChannelDiffersFromLabel`: a node can be searched by different text than it speaks. (`NavTreeTests.cs:381`)
- `SearchFixedDepthIgnoresCursorDepth`: a fixed-depth search ignores where the cursor is. (`NavTreeTests.cs:399`)
- `ConfineSearchScopedToBranch`: current-level search with confinement covers only the current branch. (`NavTreeTests.cs:447`)

Goes (movement, drill, clamp):

- `NextWithinParentNoContext`: Next moves to the next sibling. (`NavTreeTests.cs:76`)
- `NextCrossesParentBoundary`: Next crosses into the next subcategory at the same depth. (`NavTreeTests.cs:86`)
- `NextCrossesGrandparentBoundary`: Next crosses category and subcategory. (`NavTreeTests.cs:97`)
- `NextWrapsAtEnd`: Next wraps from the last leaf to the first. (`NavTreeTests.cs:109`)
- `NextSkipsEmptyBranch`: Next skips a branch with no nodes at that depth. (`NavTreeTests.cs:118`)
- `NextSingleItemIsNoOp`: Next with one item does not move. (`NavTreeTests.cs:128`)
- `NextFromNonNavigableCurrent`: Next from a node that became non-navigable lands on the next leaf. (`NavTreeTests.cs:138`)
- `PrevCrossesBoundaryBackward`: Prev crosses back into the previous subcategory. (`NavTreeTests.cs:152`)
- `PrevWrapsAtStart`: Prev wraps from the first leaf to the last. (`NavTreeTests.cs:163`)
- `FirstStaysWithinParent`: Home goes to the first child of the current parent. (`NavTreeTests.cs:176`)
- `LastStaysWithinParent`: End goes to the last child of the current parent. (`NavTreeTests.cs:184`)
- `JumpNextToNextGroup`: Ctrl+Down goes to the next group's first child. (`NavTreeTests.cs:196`)
- `JumpNextCrossesCategory`: the same across categories. (`NavTreeTests.cs:207`)
- `JumpNextWrapsToFirstGroup`: the same, wrapping. (`NavTreeTests.cs:217`)
- `JumpPrevToPrevGroup`: Ctrl+Up goes to the previous group. (`NavTreeTests.cs:226`)
- `JumpAtRootActsLikeStep`: at the root a jump is a step. (`NavTreeTests.cs:237`)
- `DrillEntersFirstChild`: Drill enters the first child. (`NavTreeTests.cs:249`)
- `DrillLeafIsNoOp`: Drill on a leaf does nothing. (`NavTreeTests.cs:257`)
- `DrillSkipsToFirstNavigableChild`: Drill skips a non-navigable first child. (`NavTreeTests.cs:265`)
- `BackPopsLevel`: Back goes up one level. (`NavTreeTests.cs:277`)
- `BackAtRootIsNoOp`: Back at the root does nothing. (`NavTreeTests.cs:286`)
- `CanDrillReflectsChildren`: CanDrill is true for a branch, false for a leaf. (`NavTreeTests.cs:294`)
- `ConfineNextStaysInBranch`: with confinement, Next wraps within the category. (`NavTreeTests.cs:418`)
- `ConfineDepthOneStaysGlobal`: confinement at depth 1 is global. (`NavTreeTests.cs:428`)
- `ConfineJumpStaysInBranch`: with confinement, a jump wraps within the category. (`NavTreeTests.cs:437`)
- `SetPathClampsOutOfRange`: an out-of-range path is clamped and truncated. (`NavTreeTests.cs:462`)
- `ClampSurvivesTreeShrink`: after the tree shrinks, the path clamps to a valid node. (`NavTreeTests.cs:471`)

## K1 Controls

18 checks, all move.

### Tooltip text cleaning (18 checks, moves)

Old code: `legacy/OniAccess/Widgets/WidgetOps.cs` (`CleanTooltipEntry`, `AppendTooltip`). The Widgets folder goes, but the end state keeps "tooltip text cleaning". Besides the widget composer, these two are called by the codex (`Handlers/Screens/Codex/ContentTab.cs:438`, `WidgetTextExtractor.cs:38`), notifications (`Handlers/Notifications/NotificationTracker.cs:134`) and side screens (`Widgets/SideScreenOverrides.cs:2846`), so they belong in a shared place.

- `CleanTooltipSingleNewline`: a newline becomes ". ". (`Program.cs:2884`)
- `CleanTooltipTripleNewlineCollapses`: several newlines become one ". ". (`Program.cs:2890`)
- `CleanTooltipBulletWithSpace`: a leading bullet is dropped. (`Program.cs:2896`)
- `CleanTooltipBulletWithSurroundingSpaces`: a mid-text bullet becomes ". ". (`Program.cs:2902`)
- `CleanTooltipLeadingWhitespaceTrimmed`: leading spaces go. (`Program.cs:2908`)
- `CleanTooltipDoubledPeriodCollapsed`: "a.\nb" gives "a. b", not "a.. b". (`Program.cs:2914`)
- `CleanTooltipIndentedBulletAfterNewline`: an indented bullet after a newline still collapses. (`Program.cs:2922`)
- `CleanTooltipColonNewlineDropsPeriod`: after filtering, ":." becomes ":". (`Program.cs:2930`)
- `CleanTooltipNullAndEmptyPassthrough`: null stays null, "" stays "". (`Program.cs:2939`)
- `CleanTooltipStripsReplacementChar`: U+FFFC and U+E00F are removed. (`Program.cs:2947`)
- `AppendTooltipNullReturnsSpeech`: no tooltip leaves the speech. (`Program.cs:2961`)
- `AppendTooltipEmptySpeechReturnsTooltip`: no speech gives the tooltip. (`Program.cs:2967`)
- `AppendTooltipDuplicateSegmentSuppressed`: a tooltip equal to a spoken segment is not repeated. (`Program.cs:2975`)
- `AppendTooltipNonMatchingAppends`: a new tooltip is appended with ", ". (`Program.cs:2981`)
- `AppendTooltipSubstringNotSuppressed`: a substring of a segment is not a duplicate. (`Program.cs:2987`)
- `AppendTooltipSingleSegmentDuplicate`: identical speech and tooltip speak once. (`Program.cs:2993`)
- `AppendTooltipSentenceDedup`: the tooltip's first sentence is dropped when it repeats the name, the rest is filtered and appended. (`Program.cs:2999`)
- `AppendTooltipAllSentencesDuplicate`: a tooltip whose sentences are all spoken adds nothing. (`Program.cs:3009`)

## K2 Details framework

10 checks, all go.

### SectionMerger (10 checks, goes)

Old code: `legacy/OniAccess/Handlers/Screens/Details/SectionMerger.cs`, `DetailSection`, `LabelWidget`. SectionMerger is on the Deleted list; focus by identity replaces it.

- `MergerMatchedItemsPreserveOrder`: matched items keep their order. (`Program.cs:4350`)
- `MergerItemRemoved`: a removed item drops out. (`Program.cs:4365`)
- `MergerItemAdded`: an added item appears. (`Program.cs:4380`)
- `MergerSectionRemoved`: a removed section drops out. (`Program.cs:4396`)
- `MergerSectionAdded`: an added section appears. (`Program.cs:4414`)
- `MergerJitterPreservesOrder`: the same items reordered keep the old order. (`Program.cs:4433`)
- `MergerChildrenMerged`: child items merge too. (`Program.cs:4453`)
- `MergerMissingKeyFallback`: items without keys fall back to a positional merge. (`Program.cs:4490`)
- `MergerTypeMismatchReplaces`: a different widget type under the same key replaces the old one. (`Program.cs:4506`)
- `MergerUpdateFromCopiesFields`: a matched item takes the fresh item's fields. (`Program.cs:4523`)

## K3 Map core

39 checks, all move.

### TooltipCapture (9 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/TooltipCapture.cs`, fed by `legacy/OniAccess/Patches/HoverTextDrawerPatches.cs` and read by `TileCursorHandler`. The end state keeps tooltip capture.

- `TooltipCaptureEmptyFrameReturnsNull`: an empty frame gives null. (`Program.cs:1661`)
- `TooltipCaptureTextOutsideBlockDiscarded`: text before any block is dropped. (`Program.cs:1670`)
- `TooltipCaptureSingleBlock`: one block gives its text. (`Program.cs:1680`)
- `TooltipCaptureTwoBlocks`: two blocks are joined. (`Program.cs:1691`)
- `TooltipCaptureMultipleTokensInBlock`: tokens in one block join without separators ("1657.3 g"). (`Program.cs:1704`)
- `TooltipCaptureNewLineSeparatesLines`: a new line inside a block becomes ", ". (`Program.cs:1717`)
- `TooltipCaptureEmptyTextSkipped`: null, empty and blank tokens are skipped. (`Program.cs:1734`)
- `TooltipCaptureResetClearsState`: Reset clears a frame in progress. (`Program.cs:1748`)
- `TooltipCaptureGetLinesGroupsByBlock`: `GetTooltipLines` gives one line per block. (`Program.cs:1758`)

### GlanceComposer (2 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/GlanceComposer.cs`, `ICellSection.cs`. The end state keeps one composer.

- `ComposerThrowingSectionDoesNotAbortOthers`: a throwing section is skipped and the others still speak. (`Program.cs:2717`)
- `ComposerAllEmptyReturnsNull`: all-empty sections give null. (`Program.cs:2730`)

### StatusFilter (9 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Sections/StatusFilter.cs` (`ShouldSpeak`), used by `ConduitSection`, `BuildingSection` and `Details/BlueprintTab`. The test seeds private statics by reflection; give it typed access.

- `OverlayMatchingItem`: a power status speaks in the power overlay. (`Program.cs:4238`)
- `OverlayNonMatchingItem`: a power status is silent in the gas overlay. (`Program.cs:4247`)
- `FarmingNeutralPlant`: a neutral plant status speaks in the farming overlay. (`Program.cs:4257`)
- `FarmingNeutralNonPlant`: a neutral non-plant status is silent there. (`Program.cs:4266`)
- `DefaultAlwaysNeutral`: an always-spoken neutral status speaks in the default view. (`Program.cs:4276`)
- `DefaultOtherNeutralSuppressed`: other neutral statuses are silent in the default view. (`Program.cs:4285`)
- `DefaultBadNotOverlay`: a bad status no overlay claims speaks in the default view. (`Program.cs:4296`)
- `DefaultBadClaimedByOverlay`: a bad status an overlay claims is silent in the default view. (`Program.cs:4305`)
- `DefaultBadSharedWithOverlay`: a bad status shared with the default view speaks there. (`Program.cs:4315`)

### Utility skip step rule (14 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Skip/UtilityPiece.cs` (`Continues`), used by `UtilitySkipStrategy.cs`.

- `StraightLineContinues`: a straight run continues. (`UtilityPieceTests.cs:40`)
- `PerpendicularStepStops`: stepping across the run stops. (`UtilityPieceTests.cs:44`)
- `UnjoinedNeighborStops`: a neighbouring pipe that does not connect stops. (`UtilityPieceTests.cs:48`)
- `EnteringJunctionStops`: the skip stops on a junction. (`UtilityPieceTests.cs:51`)
- `LeavingJunctionContinues`: leaving a junction continues. (`UtilityPieceTests.cs:55`)
- `EnteringCornerStops`: the skip stops on a corner. (`UtilityPieceTests.cs:60`)
- `EnteringEndStops`: the skip stops on an end. (`UtilityPieceTests.cs:64`)
- `LeavingCornerContinues`: leaving a corner continues. (`UtilityPieceTests.cs:67`)
- `LineIntoEmptyStops`: the skip stops where the line ends. (`UtilityPieceTests.cs:71`)
- `EmptyIntoEmptyContinues`: empty into empty continues. (`UtilityPieceTests.cs:74`)
- `BuiltIntoBlueprintStops`: built into planned stops. (`UtilityPieceTests.cs:77`)
- `BlueprintPrefabChangeStops`: a planned pipe of another kind stops. (`UtilityPieceTests.cs:80`)
- `BlueprintIntoBlueprintBridgeContinues`: a planned bridge middle with no prefab continues. (`UtilityPieceTests.cs:84`)
- `ReplacementEdgeStops`: a piece marked for replacement stops. (`UtilityPieceTests.cs:89`)

### Building settings strings (2 checks, moves)

Old code: the `STRINGS.ONIACCESS.GLANCE.SETTING_*` strings that `legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs` formats.

- `SettingPlaceholderArityMatchesCallSites`: each format string takes exactly the argument count its call site passes. (`BuildingSettingsStringTests.cs:54`)
- `SettingLiteralsHaveNoPlaceholders`: the verbatim strings are non-empty and have no placeholder. (`BuildingSettingsStringTests.cs:82`)

### ColorNameUtil (3 checks, moves)

Old code: `legacy/OniAccess/Widgets/ColorNameUtil.cs`, the Pixel Pack palette names. Used by the tile readout (`Handlers/Tiles/Sections/BuildingSection.cs:942`) and the Pixel Pack side screen (`Widgets/SideScreenOverrides.cs:64`), so it is shared between K3 and the side screen family that takes `PixelPackSideScreen`.

- `ColorNameUtilAllPaletteColorsMapped`: every palette colour has a name. (`Program.cs:2033`)
- `ColorNameUtilNoDuplicateNames`: no two different colours share a name. (`Program.cs:2043`)
- `ColorNameUtilUnknownColorReturnsNull`: an unknown colour gives null. (`Program.cs:2059`)

## M1 Tools

19 checks, all move.

### RectangleSelection (19 checks, moves)

Old code: `legacy/OniAccess/Handlers/RectangleSelection.cs`. Used by `Handlers/Tools/ToolHandler.cs`, `Handlers/Build/BuildToolHandler.cs`, `Handlers/Sandbox/SandboxToolHandler.cs` and `Handlers/Tiles/TileCursor.cs:463` (`FormatDimensions`), so M2 and K3 also call it.

- `RectSelectionFirstCornerSet`: the first corner is pending, no rectangle yet. (`Program.cs:3840`)
- `RectSelectionSecondCornerCompletesRect`: the second corner completes a rectangle. (`Program.cs:3852`)
- `RectSelectionClearRectRemovesContainingRect`: clearing inside a rectangle removes it. (`Program.cs:3867`)
- `RectSelectionClearRectReturnsFalseWhenEmpty`: clearing with nothing there returns false. (`Program.cs:3878`)
- `RectSelectionMultiRectAccumulation`: rectangles accumulate. (`Program.cs:3887`)
- `RectSelectionIsCellSelectedInRect`: inside and corner cells are selected. (`Program.cs:3897`)
- `RectSelectionIsCellSelectedOutsideRect`: outside cells are not. (`Program.cs:3907`)
- `RectSelectionClearAllResetsState`: ClearAll empties everything. (`Program.cs:3916`)
- `RectSelectionAutoSelectSingle`: a single cell becomes a 1 by 1 rectangle. (`Program.cs:3929`)
- `RectSelectionAddRectangleDirect`: adding a rectangle clears a pending corner. (`Program.cs:3982`)
- `RectSelectionComputeArea`: 4 by 4 gives 16. (`Program.cs:3994`)
- `RectSelectionTileCountBetween`: width plus height minus 1. (`Program.cs:4004`)
- `RectSelectionFormatDimensions`: "4x7" either corner order, "1x1" for one cell. (`Program.cs:4014`)
- `RectSelectionComputePerimeter`: 12 by 4 gives 28. (`Program.cs:4029`)
- `RectSelectionComputePerimeterThinRect`: a 1-wide rectangle counts every cell once. (`Program.cs:4039`)
- `RectSelectionHollowEdgesSelectedInteriorNot`: a hollow rectangle selects edges only. (`Program.cs:4049`)
- `RectSelectionHollowClearInteriorNoOp`: clearing in a hollow interior does nothing; on the edge it clears. (`Program.cs:4064`)
- `RectSelectionFilledInsideHollowClearsInnerOnly`: clearing a filled rectangle inside a hollow one leaves the frame. (`Program.cs:4078`)
- `RectSelectionIsCellWithinBounds`: the hollow interior is within bounds, outside is not. (`Program.cs:4094`)

## M2 Building

3 checks, all move.

### Orientation names (3 checks, moves)

Old code: `legacy/OniAccess/Handlers/Build/BuildMenuData.cs` (`GetOrientationName`).

- `OrientationNameCoversAllKnownValues`: each orientation under R360, R90, FlipH and FlipV gives the right `BUILD_MENU.ORIENT_*` word. (`Program.cs:2810`)
- `OrientationNameDefaultReturnsUp`: an unknown orientation reads "up". (`Program.cs:2853`)
- `OrientationNameHorizontalFlowShiftsCW`: with horizontal flow, each name shifts a quarter turn clockwise. (`Program.cs:2862`)

## M3 Scanner

60 checks: 30 move, 30 spec. The end state keeps the backends, clustering, the warnings backend and custom categories, and replaces the snapshot and its navigator with ATS's pure core with stable keys, rebuilt on each key press. Tests of the snapshot's shape become the specification for the core; tests of stale-entry pruning may have nothing left to test if nothing goes stale between rebuilds.

### ScannerSearch (10 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerSearch.cs` (`MatchSortKey`, `Filter`, `NameMatcher`).

- `ScannerSearchPrefixMatch`: a prefix match ranks 0. (`Program.cs:1296`)
- `ScannerSearchWholeWordMatch`: a later whole word ranks 1. (`Program.cs:1302`)
- `ScannerSearchWordStartMatch`: a later word start ranks 2. (`Program.cs:1308`)
- `ScannerSearchNoMatch`: no match gives -1. (`Program.cs:1314`)
- `ScannerSearchCaseInsensitive`: case does not matter. (`Program.cs:1320`)
- `ScannerSearchFilterRemapsCategory`: results go under the search category with the original category as subcategory. (`Program.cs:1326`)
- `ScannerSearchBestMatchAcrossPositions`: the best rank over all positions wins. (`Program.cs:1341`)
- `ScannerSearchAccentInsensitive`: "categ" matches "Catégorie". (`Program.cs:1349`)
- `ScannerSearchKoreanQuery`: Hangul survives diacritic removal. (`Program.cs:1356`)
- `ScannerSearchMatcherStripsLinkFormatting`: link markup is stripped before matching. (`Program.cs:1364`)

### UnionFind (8 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/UnionFind.cs`, used by clustering.

- `UnionFindSameSetAfterUnion`: (`Program.cs:1780`)
- `UnionFindDisjointSetsDistinct`: (`Program.cs:1788`)
- `UnionFindTransitiveUnion`: (`Program.cs:1797`)
- `UnionFindSelfUnionNoOp`: (`Program.cs:1806`)
- `UnionFindDuplicateUnionNoOp`: (`Program.cs:1816`)
- `UnionFindResetReinitializes`: Reset makes every element its own root. (`Program.cs:1828`)
- `UnionFindResetReallocatesOnSizeChange`: Reset to a larger size works. (`Program.cs:1840`)
- `UnionFindLargeChainMerge`: 1000 chained unions share one root. (`Program.cs:1852`)

### ScannerSnapshot pruning (4 checks, spec)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerSnapshot.cs` (`RemoveInstance`).

- `RemoveInstanceKeepsStructure`: removing one of two instances keeps the item and both subcategories. (`Program.cs:2085`)
- `RemoveLastInstancePrunesBothSubcategories`: removing the last instance prunes the item from "all" and its subcategory, and the category. (`Program.cs:2096`)
- `PruneEmptySubcategory`: an emptied subcategory goes, the others stay. (`Program.cs:2105`)
- `FullCascadePrunesCategory`: an emptied category goes. (`Program.cs:2131`)

### Custom category synthesis (18 checks, spec)

Old code: `ScannerSnapshot`'s constructor with `CustomScannerCategory` definitions (`legacy/OniAccess/Handlers/Tiles/Scanner/CustomScannerCategory.cs`). Custom categories are imported from old settings, so these behaviours must hold in the new core.

- `CustomCategorySortsToFront`: custom categories come first, keyed by id with their display name. (`Program.cs:2182`)
- `CustomAllSelectorGathersAcrossSubs`: an "all" selector gathers every subcategory. (`Program.cs:2196`)
- `CustomNamedSelectorFiltersToSub`: a named selector takes only that subcategory. (`Program.cs:2209`)
- `CustomItemsDistinctFromReal`: custom items are separate objects from the real ones. (`Program.cs:2225`)
- `CustomAllSharesRefWithinCustom`: inside a custom category, "all" shares items with its subcategories. (`Program.cs:2239`)
- `CustomEmptyCategorySkipped`: a custom category with no matches or no selectors does not appear. (`Program.cs:2253`)
- `CustomPruneDoesNotAffectReal`: pruning a custom item leaves the real one. (`Program.cs:2272`)
- `CustomKeywordGathersMatches`: a keyword gathers matching items from any category. (`Program.cs:2299`)
- `CustomKeywordSortsBeforeSelectors`: keyword subcategories come before selector subcategories. (`Program.cs:2313`)
- `CustomKeywordRanksByMatchQuality`: a prefix match ranks above a word match. (`Program.cs:2329`)
- `CustomKeywordSelectorOverlapDedupsAll`: an item matched by both is listed once in "all". (`Program.cs:2345`)
- `CustomKeywordPrunePropagates`: pruning the shared item empties the custom category, not the real one. (`Program.cs:2364`)
- `CustomSameNameDistinctSubcategoriesNotMerged`: the same name under two subcategories stays two items. (`Program.cs:2381`)
- `CustomKeywordCrossCategoryNotMerged`: a selector does not inherit another category's instance through a keyword. (`Program.cs:2408`)
- `DuplicantsHiddenFromBuiltInHierarchy`: duplicants are not in the built-in Life category. (`Program.cs:2430`)
- `CustomDuplicantSelectorSurfacesDupes`: an explicit Duplicants selector shows them. (`Program.cs:2445`)
- `CustomLifeAllSelectorIncludesDupes`: a Life "all" selector includes duplicants, as the editor says. (`Program.cs:2461`)
- `CustomKeywordMatchesDuplicantName`: a keyword finds a duplicant by name. (`Program.cs:2483`)

### CustomCategoryStore (4 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/CustomCategoryStore.cs` (`ApplyAll`, `ApplySub`, `IsAllSelected`, `IsSubSelected`).

- `StoreSetAllSupersedesSubs`: "all" on selects every subcategory with one selector. (`Program.cs:2501`)
- `StoreToggleSubWhileAllExpands`: turning one subcategory off under "all" expands to the others. (`Program.cs:2511`)
- `StoreToggleSubIndividual`: a single subcategory toggles on and off. (`Program.cs:2521`)
- `StoreSetAllOffClears`: "all" off clears the selectors. (`Program.cs:2534`)

### WrapSkipEmpty (4 checks, spec)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerNavigator.cs:486`, private, reached by reflection.

- `WrapSkipEmptyForwardWrap`: forward skips empties and wraps. (`Program.cs:2557`)
- `WrapSkipEmptyBackwardWrap`: backward skips empties and wraps. (`Program.cs:2564`)
- `WrapSkipEmptyAllEmptyReturnsCurrent`: all empty stays put. (`Program.cs:2571`)
- `WrapSkipEmptySingleNonEmpty`: one non-empty entry is found from either side. (`Program.cs:2578`)

### ScannerTaxonomy (2 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/ScannerTaxonomy.cs`, already data (`CategoryOrder`, `SubcategoryOrder`). Its keys must not change, since players' custom categories refer to them.

- `TaxonomyAllCategoriesHaveSubcategories`: every category has a subcategory list and every list has a category. (`Program.cs:2660`)
- `TaxonomySortIndicesRoundTrip`: sort indices match list positions; unknown gives `int.MaxValue`. (`Program.cs:2677`)

### GridUtil.ValidateCluster (4 checks, spec)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/GridUtil.cs:17`, which drops stale cluster cells and moves the entry to the nearest live one.

- `ValidateClusterAllPrunedReturnsFalse`: all cells stale gives false and an empty list. (`Program.cs:3400`)
- `ValidateClusterClosestCellSelected`: the entry moves to the closest cell. (`Program.cs:3410`)
- `ValidateClusterStaleCellsRemoved`: stale cells are removed, the closest live one chosen. (`Program.cs:3423`)
- `ValidateClusterSingleSurvivor`: a single far survivor is chosen. (`Program.cs:3437`)

### AnnouncementFormatter (6 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/Scanner/AnnouncementFormatter.cs`.

- `FormatDistanceSameCellReturnsEmpty`: no distance on the same cell. (`Program.cs:2750`)
- `FormatDistanceVerticalOnly`: "3 up" only. (`Program.cs:2757`)
- `FormatDistanceHorizontalOnly`: "3 left" only. (`Program.cs:2766`)
- `FormatDistanceBothAxes`: both axes. (`Program.cs:2775`)
- `FormatClusterSingleDelegatesToEntity`: a cluster of one reads like an entity. (`Program.cs:2784`)
- `FormatClusterMultiIncludesCount`: a cluster of several includes its count. (`Program.cs:2795`)

## M4 Map extras

22 checks: 17 move, 5 spec.

### Bookmark digit keys (5 checks, spec)

Old code: `legacy/OniAccess/Handlers/Tiles/CursorBookmarks.cs:102` (`DigitKeyToIndex`). With one registration per key and every key rebindable, the ten bookmark keys become ten registrations; the mapping (1 to 9 are slots 0 to 8, 0 is slot 9, keypad as top row) is the specification.

- `DigitKeyAlpha1Through9`: top-row 1 to 9 give 0 to 8. (`Program.cs:3454`)
- `DigitKeyAlpha0MapsToNine`: top-row 0 gives 9. (`Program.cs:3467`)
- `DigitKeyKeypad1Through9`: keypad 1 to 9 give 0 to 8. (`Program.cs:3473`)
- `DigitKeyKeypad0MapsToNine`: keypad 0 gives 9. (`Program.cs:3486`)
- `DigitKeyNonDigitReturnsNegativeOne`: other keys give -1. (`Program.cs:3492`)

### CursorRuler (3 checks, moves)

Old code: `legacy/OniAccess/Handlers/Tiles/CursorRuler.cs` (`EntersRulerLine`), which the skip uses to stop on the ruler's lines.

- `RulerSkipEntersLineFromOffAxis`: stepping onto the ruler's row or column counts. (`Program.cs:3943`)
- `RulerSkipAlongAxisStopsAtCenter`: moving along a ruler line stops at the centre. (`Program.cs:3956`)
- `RulerSkipAlongAxisIgnoresOwnLine`: moving along the line elsewhere, or leaving the centre, does not count. (`Program.cs:3969`)

### Conduit flow (14 checks, moves)

Old code: `legacy/OniAccess/Conduit/FlowTracker.cs`, `FlowSpeech.cs`, `FlowRouting.cs`. The test seeds `FlowTracker`'s private fields by reflection; give it typed access.

- `FlowTrackerGetDirectionCountsUninitialized`: an empty tracker gives no samples. (`Program.cs:4563`)
- `FlowTrackerGetDirectionCountsOutOfRange`: an out-of-range conduit gives no samples. (`Program.cs:4574`)
- `FlowTrackerGetDirectionCountsSingleSample`: one sample is counted. (`Program.cs:4586`)
- `FlowTrackerGetDirectionCountsPartialBuffer`: an unfilled ring counts what it has. (`Program.cs:4601`)
- `FlowTrackerGetDirectionCountsWrappedBuffer`: a wrapped ring counts all 20 slots from the oldest. (`Program.cs:4627`)
- `FlowTrackerGetDirectionCountsMultiConduit`: per-conduit indexing is right. (`Program.cs:4649`)
- `FlowTrackerGetContentCountsSkipsDirNone`: content counts skip no-movement samples. (`Program.cs:4683`)
- `FlowTrackerGetContentCountsGroupsByContent`: counts group by element. (`Program.cs:4708`)
- `FlowTrackerGetContentCountsWrapped`: content counts read the whole wrapped ring. (`Program.cs:4735`)
- `FlowTrackerClearResetsState`: Clear empties the tracker. (`Program.cs:4844`)
- `FlowSpeechNamesFlowingContent`: a single content is named before its direction share. (`Program.cs:4764`)
- `FlowSpeechUnnamedContentKeepsDirection`: an unidentified content still reports direction. (`Program.cs:4785`)
- `FlowSpeechIdleConduitNotMoved`: a full pipe with no movement reads "not flowing" and reports no movement. (`Program.cs:4804`)
- `FlowRoutingFormatsDirectionList`: routed directions read in fixed order with "and" before the last; none gives null. (`Program.cs:4820`)

## S6 Trees and knowledge

10 checks, all go.

### NavigableGraph (10 checks, goes)

Old code: `legacy/OniAccess/Handlers/NavigableGraph.cs`, used by the research and skills tree tabs (`Handlers/Screens/Research/TreeTab.cs`, `Handlers/Screens/Skills/TreeTab.cs`). NavigableGraph is on the Deleted list, and the end state turns both trees into tables by tier.

- `GraphNavigateDownSetsSiblingContext`: going down sets siblings for cycling. (`Program.cs:3042`)
- `GraphNavigateUpAtRootEstablishesRootContext`: up at a root cycles among roots. (`Program.cs:3052`)
- `GraphNavigateUpToRootUsesRoots`: arriving at a root cycles among roots. (`Program.cs:3063`)
- `GraphCycleSiblingWrapForward`: forward cycling wraps and says so. (`Program.cs:3075`)
- `GraphCycleSiblingWrapBackward`: backward cycling wraps and says so. (`Program.cs:3086`)
- `GraphCycleSiblingNoWrap`: a normal step reports no wrap. (`Program.cs:3096`)
- `GraphMoveToClearsSiblingContext`: a jump clears the siblings. (`Program.cs:3106`)
- `GraphMoveToWithSiblingsPreservesContext`: a jump with siblings keeps them. (`Program.cs:3117`)
- `GraphIndexOfFallbackReturnsZero`: a node missing from its sibling list counts as index 0. (`Program.cs:3127`)
- `GraphSingleSiblingReturnsNull`: a lone child has nothing to cycle to. (`Program.cs:3137`)

## S7 Space and cosmetics

14 checks: 8 move, 6 spec.

### ClusterScanSnapshot (6 checks, spec)

Old code: `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanSnapshot.cs`, `ClusterScanEntry.cs`. Same pattern as the map scanner's snapshot; if the cluster scanner moves to the same pure core, these become its specification.

- `ClusterSnapshotCategoryOrder`: All, then Asteroids, Rockets, POIs, Meteors. (`Program.cs:3636`)
- `ClusterSnapshotAllSharesReferences`: "All" shares item objects with the named category. (`Program.cs:3661`)
- `ClusterSnapshotItemSortBySortKeyThenDistance`: sort key first, distance breaks ties. (`Program.cs:3678`)
- `ClusterSnapshotSkipAllCategory`: the "All" category can be left out. (`Program.cs:3706`)
- `ClusterSnapshotRemovePrunesFromAllAndNamed`: removing one instance keeps the item in both. (`Program.cs:3724`)
- `ClusterSnapshotRemoveLastPrunesCategory`: removing the last instance prunes both categories. (`Program.cs:3751`)

### Cluster taxonomy and hex math (8 checks, moves)

Old code: `legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterMapTaxonomy.cs`, `HexCoordinates.cs`, `HexPathfinder.cs` (`FormatResult`). The end state keeps hex math and S7 keeps the pathfinder.

- `ClusterTaxonomySortIndicesRoundTrip`: category sort indices match their order; unknown sorts last. (`Program.cs:3774`)
- `HexCompassAllOctants`: eight hex targets give the eight compass words. (`Program.cs:3802`)
- `HexFormatSameHexReturnsHere`: the same hex reads `SCANNER.HERE`. (`Program.cs:3827`)
- `FormatResultNoPath`: no path reads `CLUSTER_MAP.NO_PATH`. (`Program.cs:4110`)
- `FormatResultVisibleOnly`: a visible path reads `PATH_RESULT` with its length. (`Program.cs:4119`)
- `FormatResultFogOnly`: a fog path reads `PATH_THROUGH_FOG` with length and fog count. (`Program.cs:4132`)
- `FormatResultBothFogShorter`: a shorter fog path reads `PATH_FOG_WITH_ALT` with the visible length too. (`Program.cs:4146`)
- `FormatResultBothVisibleShorter`: a shorter visible path reads only `PATH_RESULT`. (`Program.cs:4163`)

## E1 Events

13 checks: 6 move, 7 spec.

### NotificationAnnouncer (7 checks, spec)

Old code: `legacy/OniAccess/Handlers/Notifications/NotificationAnnouncer.cs` over `NotificationTracker.cs`, with real `Notification` objects. E1 moves notifications onto the event dispatcher, and the speech rule changes (see contradictions for `AnnouncerFirstGroupInterruptsRestQueue`).

- `AnnouncerLoadPhaseHoldsUntilUnpause`: nothing is spoken while paused after load; after unpause the first batch speaks once its window passes. (`Program.cs:3209`)
- `AnnouncerFirstFlushUsesLongWindow`: the first batch waits 1.0 s. (`Program.cs:3232`)
- `AnnouncerSubsequentFlushUsesShortWindow`: later batches wait 0.2 s. (`Program.cs:3254`)
- `AnnouncerCountDeltaOnlyAnnouncesIncreases`: "Stress x2" is spoken with `GROUP_COUNT`; a drop to one is not announced. (`Program.cs:3280`)
- `AnnouncerStaleKeyCleanupAllowsReannouncement`: a notification that went away is announced again when it returns. (`Program.cs:3312`)
- `AnnouncerFirstGroupInterruptsRestQueue`: the first group in a batch interrupts, the rest queue. (`Program.cs:3346`)
- `AnnouncerBatchWindowResetsOnNewArrival`: a new arrival restarts the 0.2 s window. (`Program.cs:3364`)

### LoadGate (6 checks, moves)

Old code: `legacy/OniAccess/Util/LoadGate.cs`. E1 owns "the load gate in one place".

- `LoadGateStartsNotReady`: (`Program.cs:3514`)
- `LoadGateStaysGatedWhilePaused`: stays closed while paused, however long. (`Program.cs:3521`)
- `LoadGateNotReadyAtPointNineSeconds`: still closed 0.9 s after unpause. (`Program.cs:3534`)
- `LoadGateReadyAt1Second`: open 1 s after unpause. (`Program.cs:3552`)
- `LoadGateResetRequiresFullCycle`: after Reset it needs a fresh unpause and 1 s. (`Program.cs:3570`)
- `LoadGateStartingUnpausedStillWaits`: starting unpaused still waits 1 s. (`Program.cs:3601`)

## X1 Mod menu

20 checks, all move.

### Update check (20 checks, moves)

Old code: `legacy/OniAccess/Updates/UpdateCheck.cs` (`ParseTagName`, `IsNewer`).

- `UpdateTagFromRelease`: the top-level `tag_name` is read from a real release body. (`UpdateCheckTests.cs:41`)
- `UpdateTagOnlyTopLevel`: a nested `tag_name` is ignored. (`UpdateCheckTests.cs:45`)
- `UpdateTagMissingInErrorBody`: an error body gives null. (`UpdateCheckTests.cs:48`)
- `UpdateTagNotAString`: a null tag gives null. (`UpdateCheckTests.cs:50`)
- `UpdateTagHtmlThrows`: HTML throws a JsonException. (`UpdateCheckTests.cs:51`)
- `UpdateTagTruncatedThrows`: truncated JSON throws. (`UpdateCheckTests.cs:52`)
- `UpdateTagArrayThrows`: an array throws. (`UpdateCheckTests.cs:53`)
- `UpdateNewerPatch`: 1.8.0.0 against v1.8.1 is newer. (`UpdateCheckTests.cs:56`)
- `UpdateNewerMinorNumeric`: 1.9 against 1.10 is newer. (`UpdateCheckTests.cs:57`)
- `UpdateNewerMajor`: 2.0.0 is newer. (`UpdateCheckTests.cs:58`)
- `UpdateSameVersionAcrossFormats`: 1.8.0.0 equals v1.8.0. (`UpdateCheckTests.cs:59`)
- `UpdateOlderNumericNotLexical`: 1.10 is not older than 1.9. (`UpdateCheckTests.cs:60`)
- `UpdateDevBuildAheadQuiet`: a build ahead of the release says nothing. (`UpdateCheckTests.cs:62`)
- `UpdateReleaseBeatsItsPreRelease`: 1.9.0 beats 1.9.0-beta.2. (`UpdateCheckTests.cs:64`)
- `UpdatePreReleaseBelowRunningRelease`: an rc of the running release is not newer. (`UpdateCheckTests.cs:65`)
- `UpdatePreReleaseNumericIds`: beta.10 beats beta.2. (`UpdateCheckTests.cs:66`)
- `UpdateBuildMetadataIgnored`: "+abc" is ignored. (`UpdateCheckTests.cs:67`)
- `UpdateUnparseableTagQuiet`: an unparseable tag says nothing. (`UpdateCheckTests.cs:69`)
- `UpdateTooManyPartsQuiet`: five parts say nothing. (`UpdateCheckTests.cs:70`)
- `UpdateUnparseableCurrentQuiet`: an unparseable running version says nothing. (`UpdateCheckTests.cs:71`)

## Threads with no old tests

K1 apart from tooltip cleaning, S1, S2, S3, S4, S5, A1. Their areas had no offline tests.

## Counts

Total: 435 checks (285 in `Program.cs`, 150 in the ten side files).

By outcome:

- Moves: 236.
- Spec: 131.
- Goes: 68.

By thread:

- F1: 207 (76 move, 83 spec, 48 go).
- K1: 18 (18 move).
- K2: 10 (10 go).
- K3: 39 (39 move).
- M1: 19 (19 move).
- M2: 3 (3 move).
- M3: 60 (30 move, 30 spec).
- M4: 22 (17 move, 5 spec).
- S6: 10 (10 go).
- S7: 14 (8 move, 6 spec).
- E1: 13 (6 move, 7 spec).
- X1: 20 (20 move).

Against the end state's claim ("About 275 of today's roughly 520 test checks cover standalone logic and move across. About 185 test the old framework"):

- The total is 435, not about 520. 435 is also the figure in the plan's Status ("435 tests pass").
- Standalone logic that moves unchanged is 236, against "about 275".
- Tests of the old framework that simply go are 68, against "about 185".
- The gap is the 131 spec checks. If every check whose code under test is replaced counts as "old framework", that is 68 plus 131, 199, close to 185; then "move across" is 236, not 275. If instead spec checks count as moving because their behaviour survives, 367 move and 68 go. Neither reading gives 275 and 185 from 520.
- I could not reproduce 520 by any count of these files. Assertion call sites (every `return Assert(`, `return Check(` and the like, including early failure returns inside a test) number 440. Counting each `&&` term inside a test's condition would give a larger number, but none of the tests treats those as separate checks.

How I counted:

- `Program.cs`: the `results.Add(...)` calls in `RunTests` (`Program.cs:60` to `Program.cs:420`), excluding the ten `results.Add(r)` lines that add the side files' results: 285.
- Side files: the `yield return TestName(...)` lines in each `All()`, plus `DevServerTests.EvaluatorOnly()`: BuildingSettingsString 2, HelpEntry 11, LineReview 14, NavTree 35, PrismMarshal 8, SpeechOutput 20, UpdateCheck 20, UtilityPiece 14, VerboseSpeech 20, DevServer 6. Total 150.
- Each such entry produces exactly one PASS or FAIL line from `ReportResults`.

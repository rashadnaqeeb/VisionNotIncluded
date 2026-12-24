using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using OniAccess.ConduitTracking;
using OniAccess.Handlers;
using OniAccess.Handlers.Build;
using OniAccess.Handlers.Screens.Details;
using RectangleSelection = OniAccess.Handlers.RectangleSelection;
using OniAccess.Handlers.Notifications;
using OniAccess.Handlers.Screens.ClusterMap;
using OniAccess.Handlers.Tiles;
using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Sections;
using OniAccess.Speech;
using OniAccess.Util;
using OniAccess.Widgets;
using UnityEngine;

namespace OniAccess.Tests {
	class Program {
		static int Main(string[] args) {
			bool excludeEvaluator = args.Length == 1 && args[0] == "--exclude-evaluator";
			bool evaluatorOnly = args.Length == 1 && args[0] == "--evaluator-only";
			if (args.Length > 0 && !excludeEvaluator && !evaluatorOnly) {
				Console.Error.WriteLine("Usage: OniAccess.Tests.exe [--exclude-evaluator | --evaluator-only]");
				return 2;
			}

			// Resolve game assemblies at runtime from ONI_MANAGED (test.sh and
			// windows/test.ps1 set it).
			var managed = Environment.GetEnvironmentVariable("ONI_MANAGED");
			if (string.IsNullOrEmpty(managed) || !Directory.Exists(managed)) {
				Console.Error.WriteLine("ONI_MANAGED must point at the game's Managed directory.");
				return 2;
			}

			AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
				var name = new AssemblyName(e.Name).Name;
				var path = Path.Combine(managed, name + ".dll");
				return File.Exists(path) ? Assembly.LoadFrom(path) : null;
			};

			return evaluatorOnly
				? ReportResults(DevServerTests.EvaluatorOnly())
				: RunTests(includeEvaluator: !excludeEvaluator);
		}

		static int RunTests(bool includeEvaluator) {
			// Replace Unity time/frame sources to avoid native calls in tests
			SpeechPipeline.TimeSource = () => 0f;
			SpeechPipeline.SpeakAction = (text, intr) => { };
			HandlerStack.FrameSource = () => 0;
			HelpEntry.IsMacSource = () => false;

			var results = new List<(string name, bool passed, string detail)>();

			// --- HandlerStack ---
			results.Add(PopExposesLowerHandler());
			results.Add(PushCallsOnActivate());
			results.Add(PopCallsOnDeactivate());
			results.Add(PopReactivatesExposedHandler());
			results.Add(ReplaceSwapsHandlers());
			results.Add(DeactivateAllCallsOnDeactivate());
			results.Add(ReplaceOnEmptyStack());
			results.Add(PopOnEmptyStack());
			results.Add(RapidPushPopSequence());
			results.Add(ExceptionInOnActivateDoesNotCorruptStack());
			results.Add(ExceptionInOnDeactivateDoesNotCorruptStack());

			// --- CollectHelpEntries ---
			results.Add(CollectHelpEntriesEmptyStack());
			results.Add(CollectHelpEntriesSingleHandler());
			results.Add(CollectHelpEntriesTwoNonCapturing());
			results.Add(CollectHelpEntriesBarrierStopsWalk());
			results.Add(CollectHelpEntriesKeyDedup());
			results.Add(CollectHelpEntriesBarrierInclusive());

			HandlerStack.Clear();

			// --- TypeAheadSearch ---
			results.Add(SearchWordStartMatch());
			results.Add(SearchMultiWordMatch());
			results.Add(SearchCaseInsensitive());
			results.Add(SearchMultiCharNarrowing());
			results.Add(SearchRepeatLetterCycles());
			results.Add(SearchRepeatLetterSkipsSubstring());
			results.Add(SearchBackspace());
			results.Add(SearchNavigateWraps());
			results.Add(SearchJumpFirstLast());
			results.Add(SearchNoMatch());
			results.Add(MatchTierStartWholeWord());
			results.Add(MatchTierStartPrefix());
			results.Add(MatchTierMidWholeWord());
			results.Add(MatchTierMidPrefix());
			results.Add(MatchTierSubstring());
			results.Add(MatchTierNoMatch());
			results.Add(SearchTierOrdering());
			results.Add(SearchTierPositionSorting());
			results.Add(SearchSpaceMultiWord());
			results.Add(SearchTrailingSpaceIgnored());
			results.Add(SearchNameLengthTiebreaker());
			results.Add(SearchLengthBeatsPosition());
			results.Add(SearchMultiTokenAbbreviation());
			results.Add(MatchTierMultiTokenAbbreviation());
			results.Add(MatchTierMultiTokenOrderRequired());
			results.Add(MatchTierMultiTokenCrossSegment());
			results.Add(SearchNameMatchBeatsDescriptionMatch());
			results.Add(SearchMultiTokenNameBeatsDescription());
			results.Add(SearchSortsByNameLengthNotFullLabel());
			results.Add(MatchTierAccentInsensitive());
			results.Add(MatchTierAccentedQuery());
			results.Add(MatchTierLigatureOe());

			// --- TextFilter ---
			TextFilter.RegisterSprite("warning", "warning:");
			TextFilter.RegisterSprite("logic_signal_green", "green signal");
			TextFilter.RegisterSprite("logic_signal_red", "red signal");

			results.Add(TextFilterStripsBold());
			results.Add(TextFilterStripsColor());
			results.Add(TextFilterStripsNested());
			results.Add(TextFilterConvertsSpriteToText());
			results.Add(TextFilterStripsUnregisteredSprite());
			results.Add(TextFilterStripsTmpBracketSprites());
			results.Add(TextFilterHandlesLinkTags());
			results.Add(TextFilterNormalizesWhitespace());
			results.Add(TextFilterHandlesEmptyAndNull());
			results.Add(TextFilterPreservesPlainText());
			results.Add(TextFilterStripsHotkey());
			results.Add(TextFilterStripsSizeStyle());
			results.Add(TextFilterUnclosedTag());
			results.Add(TextFilterMismatchedTags());
			results.Add(TextFilterSpriteNameCaseInsensitive());
			results.Add(TextFilterReplacesMasculineOrdinalDegree());
			results.Add(TextFilterStripsTempUnitCelsius());
			results.Add(TextFilterStripsTempUnitFahrenheit());
			results.Add(TextFilterPreservesKelvin());
			results.Add(TextFilterStripsBullet());
			results.Add(TextFilterPreservesNumericBrackets());
			results.Add(TextFilterStripsControlChars());
			results.Add(TextFilterCombinedMarkup());
			TextFilter.SetOriginalMutationLabel("Original");
			results.Add(TextFilterStripsOriginalMutation());
			results.Add(TextFilterPreservesMutatedPlant());

			// --- Log class ---
			results.Add(LogWarnRoutesToWarnFn());
			results.Add(LogErrorRoutesToErrorFn());
			results.Add(LogBackendSwapWorks());

			// --- HandlerStack diagnostic quality ---
			results.Add(PushFailureLogsHandlerNameAndException());
			results.Add(PushNullLogsWarning());
			results.Add(PopOnEmptyLogsWarning());
			results.Add(ReplaceFailureLogsHandlerNameAndException());

			HandlerStack.Clear();

			// --- TooltipCapture ---
			TooltipCapture.Reset();
			results.Add(TooltipCaptureEmptyFrameReturnsNull());
			results.Add(TooltipCaptureTextOutsideBlockDiscarded());
			results.Add(TooltipCaptureSingleBlock());
			results.Add(TooltipCaptureTwoBlocks());
			results.Add(TooltipCaptureMultipleTokensInBlock());
			results.Add(TooltipCaptureNewLineSeparatesLines());
			results.Add(TooltipCaptureEmptyTextSkipped());
			results.Add(TooltipCaptureResetClearsState());
			results.Add(TooltipCaptureGetLinesGroupsByBlock());
			TooltipCapture.Reset();

			// --- SpeechPipeline ---
			results.Add(PipelineDisabledSkipsSpeech());
			results.Add(PipelineEnabledSpeaks());
			results.Add(PipelineFiltersBeforeSpeaking());
			results.Add(PipelineDeduplicatesSameText());
			results.Add(PipelineDuplicateSuppressedWithinWindow());
			results.Add(PipelineAllowsSameTextAfterWindow());
			results.Add(PipelineAllowsDifferentTextImmediately());
			results.Add(PipelineNullAndEmptySkipped());
			results.Add(PipelineInterruptFlagIsTrue());
			results.Add(PipelineQueuedSpeaksWithoutInterrupt());
			results.Add(PipelineQueuedNotDeduplicated());
			results.Add(PipelineInterruptDedupeDoesNotAffectQueued());

			// --- ColorNameUtil ---
			results.Add(ColorNameUtilAllPaletteColorsMapped());
			results.Add(ColorNameUtilNoDuplicateNames());
			results.Add(ColorNameUtilUnknownColorReturnsNull());

			// --- GlanceComposer ---
			results.Add(ComposerThrowingSectionDoesNotAbortOthers());
			results.Add(ComposerAllEmptyReturnsNull());

			// --- GridDistance ---
			results.Add(FormatDistanceSameCellReturnsEmpty());
			results.Add(FormatDistanceVerticalOnly());
			results.Add(FormatDistanceHorizontalOnly());
			results.Add(FormatDistanceBothAxes());

			// --- BuildMenuData ---
			results.Add(OrientationNameCoversAllKnownValues());
			results.Add(OrientationNameDefaultReturnsUp());
			results.Add(OrientationNameHorizontalFlowShiftsCW());

			// --- CleanTooltipEntry ---
			results.Add(CleanTooltipSingleNewline());
			results.Add(CleanTooltipTripleNewlineCollapses());
			results.Add(CleanTooltipBulletWithSpace());
			results.Add(CleanTooltipBulletWithSurroundingSpaces());
			results.Add(CleanTooltipLeadingWhitespaceTrimmed());
			results.Add(CleanTooltipDoubledPeriodCollapsed());
			results.Add(CleanTooltipIndentedBulletAfterNewline());
			results.Add(CleanTooltipColonNewlineDropsPeriod());
			results.Add(CleanTooltipNullAndEmptyPassthrough());
			results.Add(CleanTooltipStripsReplacementChar());

			// --- AppendTooltip ---
			results.Add(AppendTooltipNullReturnsSpeech());
			results.Add(AppendTooltipEmptySpeechReturnsTooltip());
			results.Add(AppendTooltipDuplicateSegmentSuppressed());
			results.Add(AppendTooltipNonMatchingAppends());
			results.Add(AppendTooltipSubstringNotSuppressed());
			results.Add(AppendTooltipSingleSegmentDuplicate());
			results.Add(AppendTooltipSentenceDedup());
			results.Add(AppendTooltipAllSentencesDuplicate());

			// --- NavigableGraph ---
			results.Add(GraphNavigateDownSetsSiblingContext());
			results.Add(GraphNavigateUpAtRootEstablishesRootContext());
			results.Add(GraphNavigateUpToRootUsesRoots());
			results.Add(GraphCycleSiblingWrapForward());
			results.Add(GraphCycleSiblingWrapBackward());
			results.Add(GraphCycleSiblingNoWrap());
			results.Add(GraphMoveToClearsSiblingContext());
			results.Add(GraphMoveToWithSiblingsPreservesContext());
			results.Add(GraphIndexOfFallbackReturnsZero());
			results.Add(GraphSingleSiblingReturnsNull());

			// --- NotificationAnnouncer ---
			results.Add(AnnouncerLoadPhaseHoldsUntilUnpause());
			results.Add(AnnouncerFirstFlushUsesLongWindow());
			results.Add(AnnouncerSubsequentFlushUsesShortWindow());
			results.Add(AnnouncerCountDeltaOnlyAnnouncesIncreases());
			results.Add(AnnouncerSpeaksAnAlertThatEndedAndCameBack());
			results.Add(AnnouncerFirstGroupInterruptsRestQueue());
			results.Add(AnnouncerBatchWindowResetsOnNewArrival());

			// --- LoadGate ---
			results.Add(LoadGateStartsNotReady());
			results.Add(LoadGateStaysGatedWhilePaused());
			results.Add(LoadGateNotReadyAtPointNineSeconds());
			results.Add(LoadGateReadyAt1Second());
			results.Add(LoadGateResetRequiresFullCycle());
			results.Add(LoadGateStartingUnpausedStillWaits());

			// --- HexCoordinates ---
			results.Add(HexCompassAllOctants());
			results.Add(HexFormatSameHexReturnsHere());

			// --- HexPathfinder.FormatResult ---
			results.Add(FormatResultNoPath());
			results.Add(FormatResultVisibleOnly());
			results.Add(FormatResultFogOnly());
			results.Add(FormatResultBothFogShorter());
			results.Add(FormatResultBothVisibleShorter());

			// --- StatusFilter.ShouldSpeak ---
			StatusFilterTests.Initialize();
			results.Add(StatusFilterTests.OverlayMatchingItem());
			results.Add(StatusFilterTests.OverlayNonMatchingItem());
			results.Add(StatusFilterTests.FarmingNeutralPlant());
			results.Add(StatusFilterTests.FarmingNeutralNonPlant());
			results.Add(StatusFilterTests.DefaultAlwaysNeutral());
			results.Add(StatusFilterTests.DefaultOtherNeutralSuppressed());
			results.Add(StatusFilterTests.DefaultBadNotOverlay());
			results.Add(StatusFilterTests.DefaultBadClaimedByOverlay());
			results.Add(StatusFilterTests.DefaultBadSharedWithOverlay());

			// --- RectangleSelection ---
			results.Add(RectSelectionFirstCornerSet());
			results.Add(RectSelectionSecondCornerCompletesRect());
			results.Add(RectSelectionClearRectRemovesContainingRect());
			results.Add(RectSelectionClearRectReturnsFalseWhenEmpty());
			results.Add(RectSelectionMultiRectAccumulation());
			results.Add(RectSelectionIsCellSelectedInRect());
			results.Add(RectSelectionIsCellSelectedOutsideRect());
			results.Add(RectSelectionClearAllResetsState());
			results.Add(RectSelectionAutoSelectSingle());
			results.Add(RectSelectionAddRectangleDirect());
			results.Add(RectSelectionComputeArea());
			results.Add(RectSelectionTileCountBetween());
			results.Add(RectSelectionFormatDimensions());
			results.Add(RectSelectionComputePerimeter());
			results.Add(RectSelectionComputePerimeterThinRect());
			results.Add(RectSelectionHollowEdgesSelectedInteriorNot());
			results.Add(RectSelectionHollowClearInteriorNoOp());
			results.Add(RulerSkipEntersLineFromOffAxis());
			results.Add(RulerSkipAlongAxisStopsAtCenter());
			results.Add(RulerSkipAlongAxisIgnoresOwnLine());
			results.Add(RectSelectionFilledInsideHollowClearsInnerOnly());
			results.Add(RectSelectionIsCellWithinBounds());

			// --- CursorBookmarks.DigitKeyToIndex ---
			results.Add(DigitKeyAlpha1Through9());
			results.Add(DigitKeyAlpha0MapsToNine());
			results.Add(DigitKeyKeypad1Through9());
			results.Add(DigitKeyKeypad0MapsToNine());
			results.Add(DigitKeyNonDigitReturnsNegativeOne());

			// --- SectionMerger ---
			results.Add(MergerMatchedItemsPreserveOrder());
			results.Add(MergerItemRemoved());
			results.Add(MergerItemAdded());
			results.Add(MergerSectionRemoved());
			results.Add(MergerSectionAdded());
			results.Add(MergerJitterPreservesOrder());
			results.Add(MergerChildrenMerged());
			results.Add(MergerMissingKeyFallback());
			results.Add(MergerTypeMismatchReplaces());
			results.Add(MergerUpdateFromCopiesFields());

			// --- FlowTracker ---
			results.Add(FlowTrackerGetDirectionCountsUninitialized());
			results.Add(FlowTrackerGetDirectionCountsOutOfRange());
			results.Add(FlowTrackerGetDirectionCountsSingleSample());
			results.Add(FlowTrackerGetDirectionCountsPartialBuffer());
			results.Add(FlowTrackerGetDirectionCountsWrappedBuffer());
			results.Add(FlowTrackerGetDirectionCountsMultiConduit());
			results.Add(FlowTrackerGetContentCountsSkipsDirNone());
			results.Add(FlowTrackerGetContentCountsGroupsByContent());
			results.Add(FlowTrackerGetContentCountsWrapped());
			results.Add(FlowTrackerClearResetsState());
			results.Add(FlowSpeechNamesFlowingContent());
			results.Add(FlowSpeechUnnamedContentKeepsDirection());
			results.Add(FlowSpeechIdleConduitNotMoved());
			results.Add(FlowRoutingFormatsDirectionList());

			// --- NavTree (lazy-children navigation engine) ---
			foreach (var r in NavTreeTests.All())
				results.Add(r);

			// --- Verbose-UI composer (WidgetSpeech + VerboseMeta) ---
			foreach (var r in VerboseSpeechTests.All())
				results.Add(r);

			// --- LineReview (Alt+Up/Down line stepping) ---
			foreach (var r in LineReviewTests.All())
				results.Add(r);

			// --- PrismBackend UTF-8 marshaling ---
			foreach (var r in PrismMarshalTests.All())
				results.Add(r);

			// --- Building settings readout strings ---
			foreach (var r in BuildingSettingsStringTests.All())
				results.Add(r);

			// --- Help key names on macOS ---
			foreach (var r in HelpEntryTests.All())
				results.Add(r);

			// --- Voice settings to Prism boundaries ---
			foreach (var r in SpeechOutputTests.All())
				results.Add(r);

			// --- Dev server: speech log, loopback HTTP, evaluator ---
			foreach (var r in DevServerTests.All(includeEvaluator))
				results.Add(r);

			// --- Utility skip step rule ---
			foreach (var r in UtilityPieceTests.All())
				results.Add(r);

			// --- Launch update check: release parsing and version compare ---
			foreach (var r in UpdateCheckTests.All())
				results.Add(r);

			// --- Every [Fact] and [Theory] method in the assembly ---
			foreach (var r in FactRunner.All())
				results.Add(r);

			return ReportResults(results);
		}

		static int ReportResults(IEnumerable<(string name, bool passed, string detail)> results) {
			int passed = 0, failed = 0;
			foreach (var (name, ok, detail) in results) {
				if (ok) {
					Console.WriteLine($"  PASS  {name}");
					passed++;
				} else {
					Console.ForegroundColor = ConsoleColor.Red;
					Console.WriteLine($"  FAIL  {name}: {detail}");
					Console.ResetColor();
					failed++;
				}
			}

			Console.WriteLine();
			Console.WriteLine($"{passed} passed, {failed} failed, {passed + failed} total");

			return failed > 0 ? 1 : 0;
		}

		// --- Test handler ---

		private class TestHandler: IAccessHandler {
			public string DisplayName { get; }
			public bool CapturesAllInput { get; }
			public IReadOnlyList<HelpEntry> HelpEntries { get; }
			public IReadOnlyList<ConsumedKey> ConsumedKeys { get; }
				= Array.Empty<ConsumedKey>();

			public int ActivateCount { get; private set; }
			public int DeactivateCount { get; private set; }
			public int TickCount { get; private set; }
			public bool ConsumeKeyDown { get; set; }
			public int HandleKeyDownCount { get; private set; }

			public TestHandler(string name, bool capturesAll = false,
				IReadOnlyList<HelpEntry> helpEntries = null) {
				DisplayName = name;
				CapturesAllInput = capturesAll;
				HelpEntries = helpEntries ?? new List<HelpEntry>().AsReadOnly();
			}

			public bool Tick() { TickCount++; return false; }
			public bool HandleKeyDown(KButtonEvent e) { HandleKeyDownCount++; return ConsumeKeyDown; }
			public void OnActivate() => ActivateCount++;
			public void OnDeactivate() => DeactivateCount++;
		}

		private class ThrowingHandler: IAccessHandler {
			public string DisplayName => "Thrower";
			public bool CapturesAllInput => false;
			public IReadOnlyList<HelpEntry> HelpEntries { get; }
				= new List<HelpEntry>().AsReadOnly();
			public IReadOnlyList<ConsumedKey> ConsumedKeys { get; }
				= Array.Empty<ConsumedKey>();

			public bool ThrowOnActivate { get; set; }
			public bool ThrowOnDeactivate { get; set; }

			public bool Tick() => false;
			public bool HandleKeyDown(KButtonEvent e) => false;

			public void OnActivate() {
				if (ThrowOnActivate)
					throw new InvalidOperationException("OnActivate exploded");
			}

			public void OnDeactivate() {
				if (ThrowOnDeactivate)
					throw new InvalidOperationException("OnDeactivate exploded");
			}
		}

		// --- Helpers ---

		private static void Reset() => HandlerStack.Clear();

		private static (string, bool, string) Assert(string name, bool ok, string detail)
			=> (name, ok, ok ? "OK" : detail);

		// --- Mock data for TypeAheadSearch ---

		private static readonly string[] SearchItems =
			{ "Apple", "Apricot", "Banana", "Blue Cheese", "Cherry", null, "" };

		private static string NameByIndex(int i) =>
			i >= 0 && i < SearchItems.Length ? SearchItems[i] : null;

		// ========================================
		// HandlerStack tests
		// ========================================

		private static (string, bool, string) PopExposesLowerHandler() {
			Reset();
			var bottom = new TestHandler("Bottom");
			var top = new TestHandler("Top");
			HandlerStack.Push(bottom);
			HandlerStack.Push(top);
			HandlerStack.Pop();

			bool ok = HandlerStack.ActiveHandler == bottom && HandlerStack.Count == 1;
			return Assert("PopExposesLowerHandler", ok,
				$"ActiveHandler={HandlerStack.ActiveHandler?.DisplayName ?? "null"}, count={HandlerStack.Count}");
		}

		private static (string, bool, string) PushCallsOnActivate() {
			Reset();
			var handler = new TestHandler("Test");
			HandlerStack.Push(handler);

			bool ok = handler.ActivateCount == 1;
			return Assert("PushCallsOnActivate", ok,
				$"ActivateCount={handler.ActivateCount}");
		}

		private static (string, bool, string) PopCallsOnDeactivate() {
			Reset();
			var handler = new TestHandler("Test");
			HandlerStack.Push(handler);
			HandlerStack.Pop();

			bool ok = handler.DeactivateCount == 1;
			return Assert("PopCallsOnDeactivate", ok,
				$"DeactivateCount={handler.DeactivateCount}");
		}

		private static (string, bool, string) PopReactivatesExposedHandler() {
			Reset();
			var bottom = new TestHandler("Bottom");
			var top = new TestHandler("Top");
			HandlerStack.Push(bottom); // ActivateCount = 1
			HandlerStack.Push(top);
			HandlerStack.Pop(); // should reactivate bottom

			bool ok = bottom.ActivateCount == 2;
			return Assert("PopReactivatesExposedHandler", ok,
				$"ActivateCount={bottom.ActivateCount}, expected 2");
		}

		private static (string, bool, string) ReplaceSwapsHandlers() {
			Reset();
			var first = new TestHandler("First");
			var second = new TestHandler("Second");
			HandlerStack.Push(first);
			HandlerStack.Replace(second);

			bool ok = HandlerStack.ActiveHandler == second
				   && HandlerStack.Count == 1
				   && first.DeactivateCount == 1
				   && second.ActivateCount == 1;
			return Assert("ReplaceSwapsHandlers", ok,
				$"Active={HandlerStack.ActiveHandler?.DisplayName ?? "null"}, " +
				$"count={HandlerStack.Count}, " +
				$"first.Deactivate={first.DeactivateCount}, " +
				$"second.Activate={second.ActivateCount}");
		}

		private static (string, bool, string) DeactivateAllCallsOnDeactivate() {
			Reset();
			var bottom = new TestHandler("Bottom");
			var top = new TestHandler("Top");
			HandlerStack.Push(bottom);
			HandlerStack.Push(top);
			HandlerStack.DeactivateAll();

			bool ok = top.DeactivateCount == 1
				   && bottom.DeactivateCount == 1
				   && HandlerStack.Count == 0;
			return Assert("DeactivateAllCallsOnDeactivate", ok,
				$"top.Deactivate={top.DeactivateCount}, " +
				$"bottom.Deactivate={bottom.DeactivateCount}, " +
				$"count={HandlerStack.Count}");
		}

		// ========================================
		// HandlerStack edge cases
		// ========================================

		private static (string, bool, string) ReplaceOnEmptyStack() {
			Reset();
			var handler = new TestHandler("Replacement");
			HandlerStack.Replace(handler);

			bool ok = HandlerStack.Count == 1 && handler.ActivateCount == 1;
			return Assert("ReplaceOnEmptyStack", ok,
				$"count={HandlerStack.Count}, ActivateCount={handler.ActivateCount}");
		}

		private static (string, bool, string) PopOnEmptyStack() {
			Reset();
			try {
				HandlerStack.Pop();
			} catch (Exception ex) {
				return Assert("PopOnEmptyStack", false, $"threw {ex.GetType().Name}");
			}

			bool ok = HandlerStack.Count == 0;
			return Assert("PopOnEmptyStack", ok, $"count={HandlerStack.Count}");
		}

		private static (string, bool, string) RapidPushPopSequence() {
			Reset();
			var a = new TestHandler("A");
			var b = new TestHandler("B");
			var c = new TestHandler("C");

			HandlerStack.Push(a);
			HandlerStack.Push(b);
			HandlerStack.Pop();
			HandlerStack.Push(c);
			HandlerStack.Pop();
			HandlerStack.Pop();

			// a: activated on push(1), reactivated after pop(b)(2), reactivated after pop(c)(3)
			// a: deactivated on final pop(1)
			bool ok = HandlerStack.Count == 0
				   && a.ActivateCount == 3
				   && a.DeactivateCount == 1
				   && b.DeactivateCount == 1
				   && c.DeactivateCount == 1;
			return Assert("RapidPushPopSequence", ok,
				$"count={HandlerStack.Count}, a.Act={a.ActivateCount}, a.Deact={a.DeactivateCount}, " +
				$"b.Deact={b.DeactivateCount}, c.Deact={c.DeactivateCount}");
		}

		private static (string, bool, string) ExceptionInOnActivateDoesNotCorruptStack() {
			Reset();
			var good = new TestHandler("Good");
			HandlerStack.Push(good);

			var thrower = new ThrowingHandler { ThrowOnActivate = true };
			bool threw = false;
			try {
				HandlerStack.Push(thrower);
			} catch (InvalidOperationException) {
				threw = true;
			}

			// Push calls OnActivate before adding to stack. If OnActivate throws,
			// Push catches the exception, logs it, and does NOT add the handler.
			// The exception does not propagate. Stack stays clean with only "Good".
			bool ok = !threw && HandlerStack.Count == 1 && HandlerStack.ActiveHandler == good;
			return Assert("ExceptionInOnActivateDoesNotCorruptStack", ok,
				$"threw={threw}, count={HandlerStack.Count}");
		}

		private static (string, bool, string) ExceptionInOnDeactivateDoesNotCorruptStack() {
			Reset();
			var bottom = new TestHandler("Bottom");
			var thrower = new ThrowingHandler { ThrowOnDeactivate = true };
			HandlerStack.Push(bottom);
			HandlerStack.Push(thrower);

			// Pop wraps OnDeactivate in try/catch, so the exception should not propagate.
			HandlerStack.Pop();

			// Thrower is removed, bottom is reactivated despite the throw.
			bool ok = HandlerStack.Count == 1
				   && HandlerStack.ActiveHandler == bottom
				   && bottom.ActivateCount == 2;
			return Assert("ExceptionInOnDeactivateDoesNotCorruptStack", ok,
				$"count={HandlerStack.Count}, " +
				$"active={HandlerStack.ActiveHandler?.DisplayName ?? "null"}, " +
				$"activateCount={bottom.ActivateCount}");
		}

		// ========================================
		// CollectHelpEntries tests
		// ========================================

		private static IReadOnlyList<HelpEntry> MakeEntries(params string[] keys) {
			var list = new List<HelpEntry>();
			foreach (var k in keys)
				list.Add(new HelpEntry(k, $"desc-{k}"));
			return list.AsReadOnly();
		}

		private static (string, bool, string) CollectHelpEntriesEmptyStack() {
			Reset();
			var entries = HandlerStack.CollectHelpEntries();
			bool ok = entries.Count == 0;
			return Assert("CollectHelpEntriesEmptyStack", ok,
				$"count={entries.Count}");
		}

		private static (string, bool, string) CollectHelpEntriesSingleHandler() {
			Reset();
			HandlerStack.Push(new TestHandler("A", helpEntries: MakeEntries("F1", "F2")));
			var entries = HandlerStack.CollectHelpEntries();
			bool ok = entries.Count == 2
				   && entries[0].KeyName == "F1"
				   && entries[1].KeyName == "F2";
			return Assert("CollectHelpEntriesSingleHandler", ok,
				$"count={entries.Count}");
		}

		private static (string, bool, string) CollectHelpEntriesTwoNonCapturing() {
			Reset();
			HandlerStack.Push(new TestHandler("Bottom", capturesAll: false,
				helpEntries: MakeEntries("F1")));
			HandlerStack.Push(new TestHandler("Top", capturesAll: false,
				helpEntries: MakeEntries("F2")));
			var entries = HandlerStack.CollectHelpEntries();
			bool ok = entries.Count == 2
				   && entries[0].KeyName == "F2"
				   && entries[1].KeyName == "F1";
			return Assert("CollectHelpEntriesTwoNonCapturing", ok,
				$"count={entries.Count}, [0]={entries[0]?.KeyName}, [1]={entries[1]?.KeyName}");
		}

		private static (string, bool, string) CollectHelpEntriesBarrierStopsWalk() {
			Reset();
			HandlerStack.Push(new TestHandler("Bottom", capturesAll: false,
				helpEntries: MakeEntries("F1")));
			HandlerStack.Push(new TestHandler("Barrier", capturesAll: true,
				helpEntries: MakeEntries("F2")));
			var entries = HandlerStack.CollectHelpEntries();
			// Barrier is inclusive — its entries included, but bottom excluded
			bool ok = entries.Count == 1 && entries[0].KeyName == "F2";
			return Assert("CollectHelpEntriesBarrierStopsWalk", ok,
				$"count={entries.Count}");
		}

		private static (string, bool, string) CollectHelpEntriesKeyDedup() {
			Reset();
			HandlerStack.Push(new TestHandler("Bottom", capturesAll: false,
				helpEntries: MakeEntries("F1", "F2")));
			HandlerStack.Push(new TestHandler("Top", capturesAll: false,
				helpEntries: MakeEntries("F1", "F3")));
			var entries = HandlerStack.CollectHelpEntries();
			// F1 from Top wins, Bottom's F1 suppressed. F3 from Top + F2 from Bottom.
			bool ok = entries.Count == 3
				   && entries[0].KeyName == "F1"
				   && entries[0].Description == "desc-F1"
				   && entries[1].KeyName == "F3"
				   && entries[2].KeyName == "F2";
			return Assert("CollectHelpEntriesKeyDedup", ok,
				$"count={entries.Count}");
		}

		private static (string, bool, string) CollectHelpEntriesBarrierInclusive() {
			Reset();
			HandlerStack.Push(new TestHandler("Bottom", capturesAll: false,
				helpEntries: MakeEntries("F1")));
			HandlerStack.Push(new TestHandler("Barrier", capturesAll: true,
				helpEntries: MakeEntries("F2", "F3")));
			HandlerStack.Push(new TestHandler("Top", capturesAll: false,
				helpEntries: MakeEntries("F4")));
			var entries = HandlerStack.CollectHelpEntries();
			// Top(F4) + Barrier(F2,F3) — barrier is inclusive, Bottom excluded
			bool ok = entries.Count == 3
				   && entries[0].KeyName == "F4"
				   && entries[1].KeyName == "F2"
				   && entries[2].KeyName == "F3";
			return Assert("CollectHelpEntriesBarrierInclusive", ok,
				$"count={entries.Count}");
		}

		// ========================================
		// TypeAheadSearch tests
		// ========================================

		private static (string, bool, string) SearchWordStartMatch() {
			var search = new TypeAheadSearch();
			search.AddChar('a');
			search.Search(SearchItems.Length, NameByIndex);

			// 'a' matches Apple(0,tier1), Apricot(1,tier1), Banana(2,tier4 substring)
			bool ok = search.ResultCount == 3 && search.SelectedOriginalIndex == 0;
			return Assert("SearchWordStartMatch", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchMultiWordMatch() {
			var search = new TypeAheadSearch();
			search.AddChar('c');
			search.Search(SearchItems.Length, NameByIndex);

			// 'c' matches Cherry(4,tier1), Blue Cheese(3,tier3 mid-word),
			// Apricot(1,tier4 substring). Verify Blue Cheese is in the results
			// to prove mid-word matching works.
			bool foundBlueCheese = false;
			for (int i = 0; i < search.ResultCount; i++) {
				if (search.SelectedOriginalIndex == 3) foundBlueCheese = true;
				if (i < search.ResultCount - 1) search.NavigateResults(1);
			}
			bool ok = search.ResultCount == 3 && foundBlueCheese;
			return Assert("SearchMultiWordMatch", ok,
				$"ResultCount={search.ResultCount}, foundBlueCheese={foundBlueCheese}");
		}

		private static (string, bool, string) SearchCaseInsensitive() {
			var search = new TypeAheadSearch();
			search.AddChar('B'); // uppercase input
			search.Search(SearchItems.Length, NameByIndex);

			// Uppercase 'B' must still match Banana(2), Blue Cheese(3)
			// because Search lowercases the buffer before matching.
			bool ok = search.ResultCount == 2;
			return Assert("SearchCaseInsensitive", ok,
				$"ResultCount={search.ResultCount}");
		}

		private static (string, bool, string) SearchMultiCharNarrowing() {
			var search = new TypeAheadSearch();

			search.AddChar('a');
			search.Search(SearchItems.Length, NameByIndex);
			int afterA = search.ResultCount;

			search.AddChar('p');
			search.Search(SearchItems.Length, NameByIndex);
			int afterAp = search.ResultCount;

			search.AddChar('r');
			search.Search(SearchItems.Length, NameByIndex);
			int afterApr = search.ResultCount;

			// 'a' also matches Banana(substring), 'ap' narrows to Apple+Apricot, 'apr' to Apricot
			bool ok = afterA == 3 && afterAp == 2 && afterApr == 1
				   && search.SelectedOriginalIndex == 1; // Apricot
			return Assert("SearchMultiCharNarrowing", ok,
				$"a={afterA}, ap={afterAp}, apr={afterApr}, idx={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchRepeatLetterCycles() {
			var search = new TypeAheadSearch();
			search.AddChar('b');
			search.Search(SearchItems.Length, NameByIndex);
			int firstIdx = search.SelectedOriginalIndex; // Banana(2)

			search.AddChar('b'); // buffer="bb", triggers cycle
			search.Search(SearchItems.Length, NameByIndex);
			int secondIdx = search.SelectedOriginalIndex; // Blue Cheese(3)

			bool ok = firstIdx == 2 && secondIdx == 3
				   && search.Buffer == "b";
			return Assert("SearchRepeatLetterCycles", ok,
				$"first={firstIdx}, second={secondIdx}, buffer=\"{search.Buffer}\"");
		}

		private static (string, bool, string) SearchRepeatLetterSkipsSubstring() {
			// 'a' matches Apple(0,tier1), Apricot(1,tier1), Banana(2,tier4 substring).
			// Cycling should stay within Apple/Apricot, never reach Banana.
			var search = new TypeAheadSearch();
			search.AddChar('a');
			search.Search(SearchItems.Length, NameByIndex);
			int first = search.SelectedOriginalIndex; // Apple(0)

			search.AddChar('a'); // cycle -> Apricot
			search.Search(SearchItems.Length, NameByIndex);
			int second = search.SelectedOriginalIndex; // Apricot(1)

			search.AddChar('a'); // cycle wraps -> Apple
			search.Search(SearchItems.Length, NameByIndex);
			int third = search.SelectedOriginalIndex; // Apple(0), not Banana

			bool ok = first == 0 && second == 1 && third == 0;
			return Assert("SearchRepeatLetterSkipsSubstring", ok,
				$"first={first}, second={second}, third={third}");
		}

		private static (string, bool, string) SearchBackspace() {
			var search = new TypeAheadSearch();
			search.AddChar('a');
			search.AddChar('p');
			search.Search(SearchItems.Length, NameByIndex);
			int afterAp = search.ResultCount;

			search.RemoveChar(); // buffer="a"
			search.Search(SearchItems.Length, NameByIndex);
			int afterBackspace = search.ResultCount;

			// backspace from 'ap' to 'a' restores Banana as substring match
			bool ok = afterAp == 2 && afterBackspace == 3
				   && search.Buffer == "a";
			return Assert("SearchBackspace", ok,
				$"ap={afterAp}, after backspace={afterBackspace}, buffer=\"{search.Buffer}\"");
		}

		private static (string, bool, string) SearchNavigateWraps() {
			var search = new TypeAheadSearch();
			search.AddChar('a');
			search.Search(SearchItems.Length, NameByIndex);
			// 3 results: Apple(0), Apricot(1), Banana(2). Cursor at 0.

			search.NavigateResults(1); // cursor -> 1
			search.NavigateResults(1); // cursor -> 2
			search.NavigateResults(1); // cursor -> 0 (wrap)

			bool ok = search.SelectedOriginalIndex == 0; // back to Apple
			return Assert("SearchNavigateWraps", ok,
				$"SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchJumpFirstLast() {
			var search = new TypeAheadSearch();
			search.AddChar('a');
			search.Search(SearchItems.Length, NameByIndex);
			// 3 results: Apple(0), Apricot(1), Banana(2)

			search.JumpToLastResult();
			int lastIdx = search.SelectedOriginalIndex; // Banana(2)

			search.JumpToFirstResult();
			int firstIdx = search.SelectedOriginalIndex; // Apple(0)

			bool ok = lastIdx == 2 && firstIdx == 0;
			return Assert("SearchJumpFirstLast", ok,
				$"last={lastIdx}, first={firstIdx}");
		}

		private static (string, bool, string) SearchNoMatch() {
			var search = new TypeAheadSearch();
			search.AddChar('z');
			search.Search(SearchItems.Length, NameByIndex);

			bool ok = search.ResultCount == 0 && search.IsSearchActive;
			return Assert("SearchNoMatch", ok,
				$"ResultCount={search.ResultCount}, IsSearchActive={search.IsSearchActive}");
		}

		private static (string, bool, string) MatchTierStartWholeWord() {
			// "wood" at start of "wood club" = tier 0, position 0
			int tier = TypeAheadSearch.MatchTier("wood club", "wood", out int pos);
			bool ok = tier == 0 && pos == 0;
			return Assert("MatchTierStartWholeWord", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierStartPrefix() {
			// "wood" at start of "wooden club" = tier 1, position 0
			int tier = TypeAheadSearch.MatchTier("wooden club", "wood", out int pos);
			bool ok = tier == 1 && pos == 0;
			return Assert("MatchTierStartPrefix", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierMidWholeWord() {
			// "wood" as whole word mid-string in "pine wood" = tier 2, position 5
			int tier = TypeAheadSearch.MatchTier("pine wood", "wood", out int pos);
			bool ok = tier == 2 && pos == 5;
			return Assert("MatchTierMidWholeWord", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierMidPrefix() {
			// "wood" as prefix of mid-string word in "a wooden thing" = tier 3, position 2
			int tier = TypeAheadSearch.MatchTier("a wooden thing", "wood", out int pos);
			bool ok = tier == 3 && pos == 2;
			return Assert("MatchTierMidPrefix", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierSubstring() {
			// "wood" inside "plywood" = tier 4, position 3
			int tier = TypeAheadSearch.MatchTier("plywood", "wood", out int pos);
			bool ok = tier == 4 && pos == 3;
			return Assert("MatchTierSubstring", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierNoMatch() {
			int tier = TypeAheadSearch.MatchTier("banana", "wood", out int pos);
			bool ok = tier == -1 && pos == -1;
			return Assert("MatchTierNoMatch", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierAccentInsensitive() {
			// ASCII "e" matches accented "é" in "défaut"
			int tier = TypeAheadSearch.MatchTier("défaut", "def");
			bool ok = tier == 1; // start-of-string prefix
			return Assert("MatchTierAccentInsensitive", ok, $"tier={tier}");
		}

		private static (string, bool, string) MatchTierAccentedQuery() {
			// Accented query also matches: "é" matches "é"
			int tier = TypeAheadSearch.MatchTier("défaut", "déf");
			bool ok = tier == 1;
			return Assert("MatchTierAccentedQuery", ok, $"tier={tier}");
		}

		private static (string, bool, string) MatchTierLigatureOe() {
			// "oeuf" matches "œuf" — ligature expanded to "oe"
			int tier = TypeAheadSearch.MatchTier("œuf", "oeuf");
			bool ok = tier == 0; // start-of-string whole word
			return Assert("MatchTierLigatureOe", ok, $"tier={tier}");
		}

		private static (string, bool, string) SearchTierOrdering() {
			// Items designed so each tier is represented:
			// "Wood Club" (tier 0), "Wooden Axe" (tier 1), "Pine Wood" (tier 2),
			// "A Wooden Thing" (tier 3), "Plywood" (tier 4)
			var items = new[] { "Plywood", "A Wooden Thing", "Pine Wood", "Wooden Axe", "Wood Club" };
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('w');
			search.AddChar('o');
			search.AddChar('o');
			search.AddChar('d');
			search.Search(items.Length, nameByIndex);

			// Expected order: Wood Club(4,t0), Wooden Axe(3,t1), Pine Wood(2,t2),
			// A Wooden Thing(1,t3), Plywood(0,t4)
			bool ok = search.ResultCount == 5;
			if (ok) {
				int[] expected = { 4, 3, 2, 1, 0 };
				for (int i = 0; i < 5; i++) {
					if (search.SelectedOriginalIndex != expected[i]) {
						ok = false;
						break;
					}
					if (i < 4) search.NavigateResults(1);
				}
			}
			return Assert("SearchTierOrdering", ok,
				$"ResultCount={search.ResultCount}");
		}

		private static (string, bool, string) SearchTierPositionSorting() {
			// "room" matches "washroom" at position 4 and "fried mushroom" at position 10
			// Both are tier 4 (substring). Washroom should rank first (earlier match position).
			var items = new[] { "Fried Mushroom", "Washroom" };
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('r');
			search.AddChar('o');
			search.AddChar('o');
			search.AddChar('m');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 2 && search.SelectedOriginalIndex == 1;
			if (ok) {
				search.NavigateResults(1);
				ok = search.SelectedOriginalIndex == 0;
			}
			return Assert("SearchTierPositionSorting", ok,
				$"ResultCount={search.ResultCount}, First={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchSpaceMultiWord() {
			// "blue c" should match "Blue Cheese" but not "Banana"
			var search = new TypeAheadSearch();
			search.AddChar('b');
			search.AddChar('l');
			search.AddChar('u');
			search.AddChar('e');
			search.AddChar(' ');
			search.AddChar('c');
			search.Search(SearchItems.Length, NameByIndex);

			bool ok = search.ResultCount == 1 && search.SelectedOriginalIndex == 3;
			return Assert("SearchSpaceMultiWord", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchTrailingSpaceIgnored() {
			// "blue " (trailing space) should still match "Blue Cheese"
			var search = new TypeAheadSearch();
			search.AddChar('b');
			search.AddChar('l');
			search.AddChar('u');
			search.AddChar('e');
			search.AddChar(' ');
			search.Search(SearchItems.Length, NameByIndex);

			bool ok = search.ResultCount == 1 && search.SelectedOriginalIndex == 3;
			return Assert("SearchTrailingSpaceIgnored", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchNameLengthTiebreaker() {
			// In tiers 0-1 (start-of-string), shorter names should rank first
			// when match positions are equal — "wood" is closer to an exact match than "wooden"
			var items = new[] { "Wood Club", "Wooden", "Wood" };
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('w');
			search.Search(items.Length, nameByIndex);

			// Expected order: Wood(2,t1,len=4), Wooden(1,t1,len=6), Wood Club(0,t1,len=9)
			bool ok = search.ResultCount == 3 && search.SelectedOriginalIndex == 2;
			if (ok) {
				search.NavigateResults(1);
				ok = search.SelectedOriginalIndex == 1;
			}
			if (ok) {
				search.NavigateResults(1);
				ok = search.SelectedOriginalIndex == 0;
			}
			return Assert("SearchNameLengthTiebreaker", ok,
				$"ResultCount={search.ResultCount}, First={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchMultiTokenAbbreviation() {
			// "ga pi" should match "Gas Pipe" as a space-delimited word-prefix
			// abbreviation. "Liquid Pipe" and "Gas Reservoir" each satisfy only one
			// token and should be excluded.
			var items = new[] { "Gas Pipe", "Liquid Pipe", "Gas Reservoir" };
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('g');
			search.AddChar('a');
			search.AddChar(' ');
			search.AddChar('p');
			search.AddChar('i');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 1 && search.SelectedOriginalIndex == 0;
			return Assert("SearchMultiTokenAbbreviation", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) MatchTierMultiTokenAbbreviation() {
			int tier = TypeAheadSearch.MatchTier("gas pipe", "ga pi", out int pos);
			bool ok = tier == 5 && pos == 0;
			return Assert("MatchTierMultiTokenAbbreviation", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) MatchTierMultiTokenOrderRequired() {
			// Tokens must be consumed in order — "pi ga" should NOT match "gas pipe"
			int tier = TypeAheadSearch.MatchTier("gas pipe", "pi ga", out int pos);
			bool ok = tier == -1;
			return Assert("MatchTierMultiTokenOrderRequired", ok, $"tier={tier} pos={pos}");
		}

		private static (string, bool, string) SearchSortsByNameLengthNotFullLabel() {
			// Build menu labels concatenate "Name, size, cost, description..." — sorting by the
			// full label length would put an item with a long name but short description before
			// one with a short name and long description. Sort must key on the name (up to the
			// first comma) so "Gas Pipe" ranks above "Gas Pipe Element Sensor" for "ga pi".
			var items = new[] {
				"Gas Pipe Element Sensor, 1x1, short desc",                     // long name,  short label
				"Gas Pipe, 1x1, lots of extra padding description text here",   // short name, long label
			};
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('g');
			search.AddChar('a');
			search.AddChar(' ');
			search.AddChar('p');
			search.AddChar('i');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 2 && search.SelectedOriginalIndex == 1;
			return Assert("SearchSortsByNameLengthNotFullLabel", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) MatchTierMultiTokenCrossSegment() {
			// Tier 5 must match within a single comma-delimited segment so the returned
			// position reliably locates the match. Here "ga pi" matches only in the effect
			// description segment, so tier is 5 and pos is past the first comma.
			string label = "gas vent, 1x1, vents gas from pipes into a room";
			int firstComma = label.IndexOf(',');
			int tier = TypeAheadSearch.MatchTier(label, "ga pi", out int pos);
			bool ok = tier == 5 && pos > firstComma;
			return Assert("MatchTierMultiTokenCrossSegment", ok, $"tier={tier} pos={pos} firstComma={firstComma}");
		}

		private static (string, bool, string) SearchNameMatchBeatsDescriptionMatch() {
			// "pipe" matches "Liquid Pipe" as a whole word in the name segment, and matches
			// "Gas Bridge" as a whole word in the description segment. The name-segment match
			// must rank first even though "gas bridge" is a shorter name than "liquid pipe".
			var items = new[] {
				"Gas Bridge, 1x1, runs one gas pipe section over another",
				"Liquid Pipe, 1x1, transports liquid",
			};
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('p');
			search.AddChar('i');
			search.AddChar('p');
			search.AddChar('e');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 2 && search.SelectedOriginalIndex == 1;
			return Assert("SearchNameMatchBeatsDescriptionMatch", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchMultiTokenNameBeatsDescription() {
			// "ga pi" abbreviation-matches "Gas Pipe" in the name and also matches "Gas Vent"
			// inside its effect description ("vents gas from pipes"). Name match must rank first.
			var items = new[] {
				"Gas Vent, 1x1, vents gas from pipes into a room",
				"Gas Pipe, 1x1, transports gas",
			};
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('g');
			search.AddChar('a');
			search.AddChar(' ');
			search.AddChar('p');
			search.AddChar('i');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 2 && search.SelectedOriginalIndex == 1;
			return Assert("SearchMultiTokenNameBeatsDescription", ok,
				$"ResultCount={search.ResultCount}, SelectedOriginalIndex={search.SelectedOriginalIndex}");
		}

		private static (string, bool, string) SearchLengthBeatsPosition() {
			// Within a tier, shorter names rank first even when a longer name has an
			// earlier match position. "wood" hits Oakwood Shelf at pos 3 and Pinewood
			// at pos 4 — both tier 4 — but Pinewood (len 8) outranks Oakwood Shelf (len 13).
			var items = new[] { "Oakwood Shelf", "Pinewood" };
			string nameByIndex(int i) => i >= 0 && i < items.Length ? items[i] : null;

			var search = new TypeAheadSearch();
			search.AddChar('w');
			search.AddChar('o');
			search.AddChar('o');
			search.AddChar('d');
			search.Search(items.Length, nameByIndex);

			bool ok = search.ResultCount == 2 && search.SelectedOriginalIndex == 1;
			if (ok) {
				search.NavigateResults(1);
				ok = search.SelectedOriginalIndex == 0;
			}
			return Assert("SearchLengthBeatsPosition", ok,
				$"ResultCount={search.ResultCount}, First={search.SelectedOriginalIndex}");
		}

		// ========================================
		// TextFilter tests (ported + new edge cases)
		// ========================================

		private static (string, bool, string) TextFilterStripsBold() {
			string result = TextFilter.FilterForSpeech("<b>Warning</b>");
			bool ok = result == "Warning";
			return Assert("TextFilterStripsBold", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsColor() {
			string result = TextFilter.FilterForSpeech("<color=#FF0000>Hot</color>");
			bool ok = result == "Hot";
			return Assert("TextFilterStripsColor", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsNested() {
			string result = TextFilter.FilterForSpeech("<b><color=red>Alert</color></b>");
			bool ok = result == "Alert";
			return Assert("TextFilterStripsNested", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterConvertsSpriteToText() {
			string result = TextFilter.FilterForSpeech("<sprite name=warning>Pipe broken");
			bool ok = result == "warning: Pipe broken";
			return Assert("TextFilterConvertsSpriteToText", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsUnregisteredSprite() {
			string result = TextFilter.FilterForSpeech("<sprite name=decorative_icon>text");
			bool ok = result == "text";
			return Assert("TextFilterStripsUnregisteredSprite", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsTmpBracketSprites() {
			string result = TextFilter.FilterForSpeech("[icon_name] some text");
			bool ok = result == "some text";
			return Assert("TextFilterStripsTmpBracketSprites", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterHandlesLinkTags() {
			string result = TextFilter.FilterForSpeech("<link=\"LINK_ID\">Click here</link>");
			bool ok = result == "Click here";
			return Assert("TextFilterHandlesLinkTags", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterNormalizesWhitespace() {
			string result = TextFilter.FilterForSpeech("word1   word2\n\nword3");
			bool ok = result == "word1 word2 word3";
			return Assert("TextFilterNormalizesWhitespace", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterHandlesEmptyAndNull() {
			string nullResult = TextFilter.FilterForSpeech(null);
			string emptyResult = TextFilter.FilterForSpeech("");

			bool ok = nullResult == "" && emptyResult == "";
			return Assert("TextFilterHandlesEmptyAndNull", ok,
				$"null->\"{nullResult}\", empty->\"{emptyResult}\"");
		}

		private static (string, bool, string) TextFilterPreservesPlainText() {
			string input = "Copper Ore, 200 kg, 25\u00B0C";
			string result = TextFilter.FilterForSpeech(input);
			bool ok = result == "Copper Ore, 200 kg, 25\u00B0";
			return Assert("TextFilterPreservesPlainText", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsHotkey() {
			string result = TextFilter.FilterForSpeech("Build a Ladder {Hotkey}");
			bool ok = result == "Build a Ladder";
			return Assert("TextFilterStripsHotkey", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsSizeStyle() {
			string result = TextFilter.FilterForSpeech("<size=10><style=\"KKeyword\">text</style></size>");
			bool ok = result == "text";
			return Assert("TextFilterStripsSizeStyle", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterUnclosedTag() {
			string result = TextFilter.FilterForSpeech("<b>Bold text");
			bool ok = result == "Bold text";
			return Assert("TextFilterUnclosedTag", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterMismatchedTags() {
			string result = TextFilter.FilterForSpeech("<b>text</color>");
			bool ok = result == "text";
			return Assert("TextFilterMismatchedTags", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterSpriteNameCaseInsensitive() {
			string result = TextFilter.FilterForSpeech("<sprite name=WARNING>text");
			bool ok = result == "warning: text";
			return Assert("TextFilterSpriteNameCaseInsensitive", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterReplacesMasculineOrdinalDegree() {
			string result = TextFilter.FilterForSpeech("21.9 \u00BAC");
			bool ok = result == "21.9 \u00B0";
			return Assert("TextFilterReplacesMasculineOrdinalDegree", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsTempUnitCelsius() {
			string result = TextFilter.FilterForSpeech("21.9 \u00B0C");
			bool ok = result == "21.9 \u00B0";
			return Assert("TextFilterStripsTempUnitCelsius", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsTempUnitFahrenheit() {
			string result = TextFilter.FilterForSpeech("71.4 \u00B0F");
			bool ok = result == "71.4 \u00B0";
			return Assert("TextFilterStripsTempUnitFahrenheit", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterPreservesKelvin() {
			string result = TextFilter.FilterForSpeech("294.3 K");
			bool ok = result == "294.3 K";
			return Assert("TextFilterPreservesKelvin", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsBullet() {
			string result = TextFilter.FilterForSpeech("\u2022 One or more Duplicants are missing a bed");
			bool ok = result == "One or more Duplicants are missing a bed";
			return Assert("TextFilterStripsBullet", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterPreservesNumericBrackets() {
			string result = TextFilter.FilterForSpeech("Growing [45%]");
			bool ok = result == "Growing 45%";
			return Assert("TextFilterPreservesNumericBrackets", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsControlChars() {
			string result = TextFilter.FilterForSpeech("Hello\x00World");
			bool ok = result == "HelloWorld";
			return Assert("TextFilterStripsControlChars", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterCombinedMarkup() {
			string result = TextFilter.FilterForSpeech(
				"<sprite name=warning><b><color=red>Overheat [45%]</color></b> {Hotkey}Ctrl+X");
			bool ok = result == "warning: Overheat 45%";
			return Assert("TextFilterCombinedMarkup", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterStripsOriginalMutation() {
			string result = TextFilter.FilterForSpeech("Mealwood (Original)");
			bool ok = result == "Mealwood";
			return Assert("TextFilterStripsOriginalMutation", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) TextFilterPreservesMutatedPlant() {
			string result = TextFilter.FilterForSpeech("Mealwood (Squashed, Exuberant)");
			bool ok = result == "Mealwood (Squashed, Exuberant)";
			return Assert("TextFilterPreservesMutatedPlant", ok, $"got \"{result}\"");
		}

		// ========================================
		// LogCapture helper
		// ========================================

		private class LogCapture: IDisposable {
			public List<string> LogMessages = new List<string>();
			public List<string> WarnMessages = new List<string>();
			public List<string> ErrorMessages = new List<string>();

			private readonly Action<string> _origLog;
			private readonly Action<string> _origWarn;
			private readonly Action<string> _origError;

			public LogCapture() {
				_origLog = Log.LogFn;
				_origWarn = Log.WarnFn;
				_origError = Log.ErrorFn;
				Log.LogFn = msg => LogMessages.Add(msg);
				Log.WarnFn = msg => WarnMessages.Add(msg);
				Log.ErrorFn = msg => ErrorMessages.Add(msg);
			}

			public void Dispose() {
				Log.LogFn = _origLog;
				Log.WarnFn = _origWarn;
				Log.ErrorFn = _origError;
			}
		}

		// ========================================
		// Log class tests
		// ========================================

		private static (string, bool, string) LogWarnRoutesToWarnFn() {
			using (var capture = new LogCapture()) {
				Log.Warn("oops");
				bool ok = capture.WarnMessages.Count == 1
					   && capture.LogMessages.Count == 0;
				return Assert("LogWarnRoutesToWarnFn", ok,
					$"warn={capture.WarnMessages.Count}, log={capture.LogMessages.Count}");
			}
		}

		private static (string, bool, string) LogErrorRoutesToErrorFn() {
			using (var capture = new LogCapture()) {
				Log.Error("bad");
				bool ok = capture.ErrorMessages.Count == 1
					   && capture.LogMessages.Count == 0;
				return Assert("LogErrorRoutesToErrorFn", ok,
					$"error={capture.ErrorMessages.Count}, log={capture.LogMessages.Count}");
			}
		}

		private static (string, bool, string) LogBackendSwapWorks() {
			var capture1 = new LogCapture();
			Log.Info("first");
			bool gotFirst = capture1.LogMessages.Count == 1;
			capture1.Dispose();

			var capture2 = new LogCapture();
			Log.Info("second");
			bool gotSecond = capture2.LogMessages.Count == 1
						  && capture1.LogMessages.Count == 1; // original didn't get more
			capture2.Dispose();

			// Verify restore works: log after dispose should go to original backend
			bool ok = gotFirst && gotSecond;
			return Assert("LogBackendSwapWorks", ok,
				$"gotFirst={gotFirst}, gotSecond={gotSecond}");
		}

		// ========================================
		// HandlerStack diagnostic quality tests
		// ========================================

		private static (string, bool, string) PushFailureLogsHandlerNameAndException() {
			Reset();
			using (var capture = new LogCapture()) {
				var thrower = new ThrowingHandler { ThrowOnActivate = true };
				HandlerStack.Push(thrower);
				bool ok = capture.ErrorMessages.Count > 0
					   && capture.ErrorMessages[0].Contains("Thrower")
					   && capture.ErrorMessages[0].Contains("OnActivate exploded");
				return Assert("PushFailureLogsHandlerNameAndException", ok,
					$"errors={capture.ErrorMessages.Count}" +
					(capture.ErrorMessages.Count > 0 ? $", msg=\"{capture.ErrorMessages[0]}\"" : ""));
			}
		}

		private static (string, bool, string) PushNullLogsWarning() {
			Reset();
			using (var capture = new LogCapture()) {
				HandlerStack.Push(null);
				bool ok = capture.WarnMessages.Count > 0
					   && capture.WarnMessages[0].Contains("null");
				return Assert("PushNullLogsWarning", ok,
					$"warns={capture.WarnMessages.Count}" +
					(capture.WarnMessages.Count > 0 ? $", msg=\"{capture.WarnMessages[0]}\"" : ""));
			}
		}

		private static (string, bool, string) PopOnEmptyLogsWarning() {
			Reset();
			using (var capture = new LogCapture()) {
				HandlerStack.Pop();
				bool ok = capture.WarnMessages.Count > 0;
				return Assert("PopOnEmptyLogsWarning", ok,
					$"warns={capture.WarnMessages.Count}");
			}
		}

		private static (string, bool, string) ReplaceFailureLogsHandlerNameAndException() {
			Reset();
			using (var capture = new LogCapture()) {
				var thrower = new ThrowingHandler { ThrowOnActivate = true };
				HandlerStack.Replace(thrower);
				bool ok = capture.ErrorMessages.Count > 0
					   && capture.ErrorMessages[0].Contains("Thrower")
					   && capture.ErrorMessages[0].Contains("OnActivate exploded");
				return Assert("ReplaceFailureLogsHandlerNameAndException", ok,
					$"errors={capture.ErrorMessages.Count}" +
					(capture.ErrorMessages.Count > 0 ? $", msg=\"{capture.ErrorMessages[0]}\"" : ""));
			}
		}

		// ========================================
		// TooltipCapture tests
		// ========================================

		private static (string, bool, string) TooltipCaptureEmptyFrameReturnsNull() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureEmptyFrameReturnsNull", result == null,
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureTextOutsideBlockDiscarded() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.AppendText("orphan");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureTextOutsideBlockDiscarded", result == null,
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureSingleBlock() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Copper Ore");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureSingleBlock", result == "Copper Ore",
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureTwoBlocks() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Copper Ore");
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Hot");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureTwoBlocks", result == "Copper Ore, Hot",
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureMultipleTokensInBlock() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("1657");
			TooltipCapture.AppendText(".3");
			TooltipCapture.AppendText(" g");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureMultipleTokensInBlock", result == "1657.3 g",
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureNewLineSeparatesLines() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("OXYGEN");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("Breathable Gas");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("1657");
			TooltipCapture.AppendText(".3 g");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureNewLineSeparatesLines",
				result == "OXYGEN, Breathable Gas, 1657.3 g",
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureEmptyTextSkipped() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText(null);
			TooltipCapture.AppendText("");
			TooltipCapture.AppendText("   ");
			TooltipCapture.AppendText("real");
			TooltipCapture.EndFrame();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureEmptyTextSkipped", result == "real",
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureResetClearsState() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("should vanish");
			TooltipCapture.Reset();
			string result = TooltipCapture.GetTooltipText();
			return Assert("TooltipCaptureResetClearsState", result == null,
				$"got \"{result}\"");
		}

		private static (string, bool, string) TooltipCaptureGetLinesGroupsByBlock() {
			TooltipCapture.Reset();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("OXYGEN");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("Breathable Gas");
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("21.8 C");
			TooltipCapture.EndFrame();
			var lines = TooltipCapture.GetTooltipLines();
			bool ok = lines != null && lines.Count == 2
				&& lines[0] == "OXYGEN, Breathable Gas"
				&& lines[1] == "21.8 C";
			return Assert("TooltipCaptureGetLinesGroupsByBlock", ok,
				lines == null ? "null" : $"count={lines.Count}: [{string.Join("|", lines)}]");
		}

		// ========================================
		// SpeechPipeline tests
		// ========================================

		private static void ResetPipeline(ref float fakeTime, List<(string text, bool interrupt)> spoken) {
			fakeTime = 0f;
			spoken.Clear();
			SpeechPipeline.Reset();
		}

		private static (string, bool, string) PipelineDisabledSkipsSpeech() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SetEnabled(false);
			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 0;

			SpeechPipeline.SetEnabled(true);
			return Assert("PipelineDisabledSkipsSpeech", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineEnabledSpeaks() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 1 && spoken[0].text == "hello";
			return Assert("PipelineEnabledSpeaks", ok,
				$"spoken={spoken.Count}" + (spoken.Count > 0 ? $", text=\"{spoken[0].text}\"" : ""));
		}

		private static (string, bool, string) PipelineFiltersBeforeSpeaking() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("<b>bold</b>");
			bool ok = spoken.Count == 1 && spoken[0].text == "bold";
			return Assert("PipelineFiltersBeforeSpeaking", ok,
				$"spoken={spoken.Count}" + (spoken.Count > 0 ? $", text=\"{spoken[0].text}\"" : ""));
		}

		private static (string, bool, string) PipelineDeduplicatesSameText() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 1;
			return Assert("PipelineDeduplicatesSameText", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineDuplicateSuppressedWithinWindow() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			fakeTime = 0.04f; // inside the 0.05s deduplication window
			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 1;
			return Assert("PipelineDuplicateSuppressedWithinWindow", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineAllowsSameTextAfterWindow() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			fakeTime = 0.3f;
			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 2;
			return Assert("PipelineAllowsSameTextAfterWindow", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineAllowsDifferentTextImmediately() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			SpeechPipeline.SpeakInterrupt("world");
			bool ok = spoken.Count == 2;
			return Assert("PipelineAllowsDifferentTextImmediately", ok, $"spoken={spoken.Count}");
		}

		private static Color[] _paletteColors;
		private static Color[] PaletteColors => _paletteColors ?? (_paletteColors = new Color[] {
			new Color(0.4862745f, 0.4862745f, 0.4862745f),
			new Color(0f, 0f, 84f / 85f),
			new Color(0f, 0f, 0.7372549f),
			new Color(4f / 15f, 8f / 51f, 0.7372549f),
			new Color(0.5803922f, 0f, 44f / 85f),
			new Color(56f / 85f, 0f, 0.1254902f),
			new Color(56f / 85f, 0.0627451f, 0f),
			new Color(8f / 15f, 4f / 51f, 0f),
			new Color(16f / 51f, 16f / 85f, 0f),
			new Color(0f, 0.47058824f, 0f),
			new Color(0f, 0.40784314f, 0f),
			new Color(0f, 0.34509805f, 0f),
			new Color(0f, 0.2509804f, 0.34509805f),
			new Color(0f, 0f, 0f),
			new Color(0.7372549f, 0.7372549f, 0.7372549f),
			new Color(0f, 0.47058824f, 0.972549f),
			new Color(0f, 0.34509805f, 0.972549f),
			new Color(0.40784314f, 4f / 15f, 84f / 85f),
			new Color(72f / 85f, 0f, 0.8f),
			new Color(76f / 85f, 0f, 0.34509805f),
			new Color(0.972549f, 0.21960784f, 0f),
			new Color(76f / 85f, 0.36078432f, 0.0627451f),
			new Color(0.6745098f, 0.4862745f, 0f),
			new Color(0f, 0.72156864f, 0f),
			new Color(0f, 56f / 85f, 0f),
			new Color(0f, 56f / 85f, 4f / 15f),
			new Color(0f, 8f / 15f, 8f / 15f),
			new Color(0f, 0f, 0f),
			new Color(0.972549f, 0.972549f, 0.972549f),
			new Color(0.23529412f, 0.7372549f, 84f / 85f),
			new Color(0.40784314f, 8f / 15f, 84f / 85f),
			new Color(0.59607846f, 0.47058824f, 0.972549f),
			new Color(0.972549f, 0.47058824f, 0.972549f),
			new Color(0.972549f, 0.34509805f, 0.59607846f),
			new Color(0.972549f, 0.47058824f, 0.34509805f),
			new Color(84f / 85f, 32f / 51f, 4f / 15f),
			new Color(0.972549f, 0.72156864f, 0f),
			new Color(0.72156864f, 0.972549f, 8f / 85f),
			new Color(0.34509805f, 72f / 85f, 28f / 85f),
			new Color(0.34509805f, 0.972549f, 0.59607846f),
			new Color(0f, 0.9098039f, 72f / 85f),
			new Color(0.47058824f, 0.47058824f, 0.47058824f),
			new Color(84f / 85f, 84f / 85f, 84f / 85f),
			new Color(0.6431373f, 76f / 85f, 84f / 85f),
			new Color(0.72156864f, 0.72156864f, 0.972549f),
			new Color(72f / 85f, 0.72156864f, 0.972549f),
			new Color(0.972549f, 0.72156864f, 0.972549f),
			new Color(0.972549f, 0.72156864f, 64f / 85f),
			new Color(0.9411765f, 0.8156863f, 0.6901961f),
			new Color(84f / 85f, 0.8784314f, 56f / 85f),
			new Color(0.972549f, 72f / 85f, 0.47058824f),
			new Color(72f / 85f, 0.972549f, 0.47058824f),
			new Color(0.72156864f, 0.972549f, 0.72156864f),
		});

		private static (string, bool, string) ColorNameUtilAllPaletteColorsMapped() {
			for (int i = 0; i < PaletteColors.Length; i++) {
				string name = ColorNameUtil.GetColorName(PaletteColors[i]);
				if (string.IsNullOrEmpty(name))
					return Assert("ColorNameUtilAllPaletteColorsMapped", false,
						$"index {i} returned null/empty");
			}
			return Assert("ColorNameUtilAllPaletteColorsMapped", true, null);
		}

		private static (string, bool, string) ColorNameUtilNoDuplicateNames() {
			var seen = new Dictionary<string, int>();
			for (int i = 0; i < PaletteColors.Length; i++) {
				string name = ColorNameUtil.GetColorName(PaletteColors[i]);
				if (name == null) continue;
				if (seen.ContainsKey(name)) {
					// Allow duplicate for the two black entries (indices 13 and 27)
					if (PaletteColors[i] == PaletteColors[seen[name]]) continue;
					return Assert("ColorNameUtilNoDuplicateNames", false,
						$"'{name}' at indices {seen[name]} and {i}");
				}
				seen[name] = i;
			}
			return Assert("ColorNameUtilNoDuplicateNames", true, null);
		}

		private static (string, bool, string) ColorNameUtilUnknownColorReturnsNull() {
			string result = ColorNameUtil.GetColorName(new Color(0.123f, 0.456f, 0.789f));
			return Assert("ColorNameUtilUnknownColorReturnsNull", result == null,
				$"expected null, got '{result}'");
		}

		private static (string, bool, string) PipelineNullAndEmptySkipped() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt(null);
			SpeechPipeline.SpeakInterrupt("");
			bool ok = spoken.Count == 0;
			return Assert("PipelineNullAndEmptySkipped", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineInterruptFlagIsTrue() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			bool ok = spoken.Count == 1 && spoken[0].interrupt == true;
			return Assert("PipelineInterruptFlagIsTrue", ok,
				$"spoken={spoken.Count}" + (spoken.Count > 0 ? $", interrupt={spoken[0].interrupt}" : ""));
		}

		private static (string, bool, string) PipelineQueuedSpeaksWithoutInterrupt() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakQueued("hello");
			bool ok = spoken.Count == 1 && spoken[0].text == "hello" && spoken[0].interrupt == false;
			return Assert("PipelineQueuedSpeaksWithoutInterrupt", ok,
				$"spoken={spoken.Count}" + (spoken.Count > 0 ? $", text=\"{spoken[0].text}\", interrupt={spoken[0].interrupt}" : ""));
		}

		private static (string, bool, string) PipelineQueuedNotDeduplicated() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakQueued("hello");
			SpeechPipeline.SpeakQueued("hello");
			bool ok = spoken.Count == 2;
			return Assert("PipelineQueuedNotDeduplicated", ok, $"spoken={spoken.Count}");
		}

		private static (string, bool, string) PipelineInterruptDedupeDoesNotAffectQueued() {
			float fakeTime = 0f;
			var spoken = new List<(string text, bool interrupt)>();
			SpeechPipeline.TimeSource = () => fakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => spoken.Add((text, intr));
			SpeechPipeline.Reset();

			SpeechPipeline.SpeakInterrupt("hello");
			SpeechPipeline.SpeakQueued("hello");
			bool ok = spoken.Count == 2
				&& spoken[0].interrupt == true
				&& spoken[1].interrupt == false;
			return Assert("PipelineInterruptDedupeDoesNotAffectQueued", ok,
				$"spoken={spoken.Count}" + (spoken.Count >= 2 ? $", [0].interrupt={spoken[0].interrupt}, [1].interrupt={spoken[1].interrupt}" : ""));
		}

		// ========================================
		// GlanceComposer tests
		// ========================================

		private class StubSection: ICellSection {
			private readonly string[] _tokens;
			public StubSection(params string[] tokens) { _tokens = tokens; }
			public IEnumerable<string> Read(int cell, CellContext ctx) => _tokens;
		}

		private class ThrowingSection: ICellSection {
			public IEnumerable<string> Read(int cell, CellContext ctx) {
				throw new InvalidOperationException("section exploded");
			}
		}

		private static (string, bool, string) ComposerThrowingSectionDoesNotAbortOthers() {
			var sections = new List<ICellSection> {
				new StubSection("alpha"),
				new ThrowingSection(),
				new StubSection("beta"),
			};
			var composer = new GlanceComposer(sections.AsReadOnly());
			string result = composer.Compose(0);
			bool ok = result == "alpha, beta";
			return Assert("ComposerThrowingSectionDoesNotAbortOthers", ok,
				$"got \"{result}\"");
		}

		private static (string, bool, string) ComposerAllEmptyReturnsNull() {
			var sections = new List<ICellSection> {
				new StubSection("", null),
				new StubSection(),
			};
			var composer = new GlanceComposer(sections.AsReadOnly());
			string result = composer.Compose(0);
			bool ok = result == null;
			return Assert("ComposerAllEmptyReturnsNull", ok,
				$"got {(result == null ? "null" : $"\"{result}\"")}");
		}

		// ========================================
		// GridDistance tests
		// ========================================

		private static void SetupGrid(int width) {
			Grid.WidthInCells = width;
		}

		private static (string, bool, string) FormatDistanceSameCellReturnsEmpty() {
			SetupGrid(100);
			string result = OniAccess.GameHelpers.GridDistance.FormatDistance(505, 505);
			bool ok = result == "";
			return Assert("FormatDistanceSameCellReturnsEmpty", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) FormatDistanceVerticalOnly() {
			SetupGrid(100);
			// cell 505 = row 5, col 5; cell 805 = row 8, col 5 -> 3 up
			string result = OniAccess.GameHelpers.GridDistance.FormatDistance(505, 805);
			bool ok = result.Contains("3") && result.Contains("up")
				&& !result.Contains("left") && !result.Contains("right");
			return Assert("FormatDistanceVerticalOnly", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) FormatDistanceHorizontalOnly() {
			SetupGrid(100);
			// cell 505 = row 5, col 5; cell 502 = row 5, col 2 -> 3 left
			string result = OniAccess.GameHelpers.GridDistance.FormatDistance(505, 502);
			bool ok = result.Contains("3") && result.Contains("left")
				&& !result.Contains("up") && !result.Contains("down");
			return Assert("FormatDistanceHorizontalOnly", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) FormatDistanceBothAxes() {
			SetupGrid(100);
			// cell 505 = row 5, col 5; cell 208 = row 2, col 8 -> 3 down, 3 right
			string result = OniAccess.GameHelpers.GridDistance.FormatDistance(505, 208);
			bool ok = result.Contains("3") && result.Contains("down")
				&& result.Contains("right");
			return Assert("FormatDistanceBothAxes", ok, $"got \"{result}\"");
		}

		// ========================================
		// BuildMenuData.GetOrientationName tests
		// ========================================

		private static (string, bool, string) OrientationNameCoversAllKnownValues() {
			var failures = new List<string>();

			// R360: full directional rotation
			Check(Orientation.Neutral, PermittedRotations.R360,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP, "R360+Neutral");
			Check(Orientation.R90, PermittedRotations.R360,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT, "R360+R90");
			Check(Orientation.R180, PermittedRotations.R360,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN, "R360+R180");
			Check(Orientation.R270, PermittedRotations.R360,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT, "R360+R270");

			// R90: vertical/horizontal toggle
			Check(Orientation.Neutral, PermittedRotations.R90,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL, "R90+Neutral");
			Check(Orientation.R90, PermittedRotations.R90,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL, "R90+R90");

			// FlipH: right/left toggle
			Check(Orientation.Neutral, PermittedRotations.FlipH,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT, "FlipH+Neutral");
			Check(Orientation.FlipH, PermittedRotations.FlipH,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT, "FlipH+FlipH");

			// FlipV: up/down toggle
			Check(Orientation.Neutral, PermittedRotations.FlipV,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP, "FlipV+Neutral");
			Check(Orientation.FlipV, PermittedRotations.FlipV,
				(string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN, "FlipV+FlipV");

			bool ok = failures.Count == 0;
			return Assert("OrientationNameCoversAllKnownValues", ok,
				ok ? "all correct" : string.Join("; ", failures));

			void Check(Orientation o, PermittedRotations p,
					string expected, string label) {
				string actual = BuildMenuData.GetOrientationName(o, p);
				if (actual != expected)
					failures.Add($"{label}=\"{actual}\" expected \"{expected}\"");
			}
		}

		private static (string, bool, string) OrientationNameDefaultReturnsUp() {
			string result = BuildMenuData.GetOrientationName(
				(Orientation)99, PermittedRotations.R360);
			string expected = (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
			bool ok = result == expected;
			return Assert("OrientationNameDefaultReturnsUp", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		private static (string, bool, string) OrientationNameHorizontalFlowShiftsCW() {
			var failures = new List<string>();
			Check(Orientation.Neutral, (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT, "Neutral");
			Check(Orientation.R90, (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN, "R90");
			Check(Orientation.R180, (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT, "R180");
			Check(Orientation.R270, (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP, "R270");
			bool ok = failures.Count == 0;
			return Assert("OrientationNameHorizontalFlowShiftsCW", ok,
				ok ? "all correct" : string.Join("; ", failures));

			void Check(Orientation o, string expected, string label) {
				string actual = BuildMenuData.GetOrientationName(
					o, PermittedRotations.R360, horizontalFlow: true);
				if (actual != expected)
					failures.Add($"{label}=\"{actual}\" expected \"{expected}\"");
			}
		}

		// ========================================
		// CleanTooltipEntry
		// ========================================

		private static (string, bool, string) CleanTooltipSingleNewline() {
			string result = WidgetOps.CleanTooltipEntry("a\nb");
			bool ok = result == "a. b";
			return Assert("CleanTooltipSingleNewline", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipTripleNewlineCollapses() {
			string result = WidgetOps.CleanTooltipEntry("a\n\n\nb");
			bool ok = result == "a. b";
			return Assert("CleanTooltipTripleNewlineCollapses", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipBulletWithSpace() {
			string result = WidgetOps.CleanTooltipEntry("\u2022 text");
			bool ok = result == "text";
			return Assert("CleanTooltipBulletWithSpace", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipBulletWithSurroundingSpaces() {
			string result = WidgetOps.CleanTooltipEntry("x \u2022 y");
			bool ok = result == "x. y";
			return Assert("CleanTooltipBulletWithSurroundingSpaces", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipLeadingWhitespaceTrimmed() {
			string result = WidgetOps.CleanTooltipEntry("  text");
			bool ok = result == "text";
			return Assert("CleanTooltipLeadingWhitespaceTrimmed", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipDoubledPeriodCollapsed() {
			// Period before newline produces ".." after newline→". " replacement:
			// "a.\nb" → "a.. b" → "a. b" after doubled-period collapse.
			string result = WidgetOps.CleanTooltipEntry("a.\nb");
			bool ok = result == "a. b";
			return Assert("CleanTooltipDoubledPeriodCollapsed", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipIndentedBulletAfterNewline() {
			// Game text like "\n<b>Category</b>:\n    • Toilet" — the indent between
			// the colon's newline and the bullet must not prevent period deduplication.
			string result = WidgetOps.CleanTooltipEntry("Label:\n    \u2022 Value");
			bool ok = result == "Label:. Value";
			return Assert("CleanTooltipIndentedBulletAfterNewline", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipColonNewlineDropsPeriod() {
			// Room entry: "<b>Effects:</b>. Morale: +2" — after CleanTooltipEntry converts
			// newlines and FilterForSpeech strips bold tags, ":." must collapse to ":".
			string cleaned = WidgetOps.CleanTooltipEntry("<b>Effects:</b>\nMorale: +2");
			string result = TextFilter.FilterForSpeech(cleaned);
			bool ok = result == "Effects: Morale: +2";
			return Assert("CleanTooltipColonNewlineDropsPeriod", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) CleanTooltipNullAndEmptyPassthrough() {
			string rNull = WidgetOps.CleanTooltipEntry(null);
			string rEmpty = WidgetOps.CleanTooltipEntry("");
			bool ok = rNull == null && rEmpty == "";
			return Assert("CleanTooltipNullAndEmptyPassthrough", ok,
				$"null→\"{rNull}\", empty→\"{rEmpty}\"");
		}

		private static (string, bool, string) CleanTooltipStripsReplacementChar() {
			string r1 = WidgetOps.CleanTooltipEntry("Nutrient Bar \uFFFC");
			string r2 = WidgetOps.CleanTooltipEntry("Nutrient Bar \uE00F");
			string r3 = WidgetOps.CleanTooltipEntry("Nutrient Bar \uE00F, 21.9 °C");
			bool ok = r1 == "Nutrient Bar" && r2 == "Nutrient Bar"
				&& r3 == "Nutrient Bar, 21.9 °C";
			return Assert("CleanTooltipStripsReplacementChar", ok,
				$"fffc=\"{r1}\", pua=\"{r2}\", comma=\"{r3}\"");
		}

		// ========================================
		// AppendTooltip
		// ========================================

		private static (string, bool, string) AppendTooltipNullReturnsSpeech() {
			string result = WidgetOps.AppendTooltip("x", null);
			bool ok = result == "x";
			return Assert("AppendTooltipNullReturnsSpeech", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipEmptySpeechReturnsTooltip() {
			string r1 = WidgetOps.AppendTooltip("", "tip");
			string r2 = WidgetOps.AppendTooltip(null, "tip");
			bool ok = r1 == "tip" && r2 == "tip";
			return Assert("AppendTooltipEmptySpeechReturnsTooltip", ok,
				$"empty→\"{r1}\", null→\"{r2}\"");
		}

		private static (string, bool, string) AppendTooltipDuplicateSegmentSuppressed() {
			string result = WidgetOps.AppendTooltip("a, b", "a");
			bool ok = result == "a, b";
			return Assert("AppendTooltipDuplicateSegmentSuppressed", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipNonMatchingAppends() {
			string result = WidgetOps.AppendTooltip("a, b", "c");
			bool ok = result == "a, b, c";
			return Assert("AppendTooltipNonMatchingAppends", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipSubstringNotSuppressed() {
			string result = WidgetOps.AppendTooltip("ab, c", "a");
			bool ok = result == "ab, c, a";
			return Assert("AppendTooltipSubstringNotSuppressed", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipSingleSegmentDuplicate() {
			string result = WidgetOps.AppendTooltip("hello", "hello");
			bool ok = result == "hello";
			return Assert("AppendTooltipSingleSegmentDuplicate", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipSentenceDedup() {
			// Storage item: tooltip has raw markup that gets filtered, then
			// first sentence (item name) is deduped against speech segments
			string result = WidgetOps.AppendTooltip(
				"Nutrient Bar, 21.9 °C, 12.6 kg",
				"Nutrient Bar. <sprite=\"oni_sprite_assets\" name=\"germs\"> 2,125 germs [<link=\"FP\">Food Poisoning</link>].");
			bool ok = result == "Nutrient Bar, 21.9 °C, 12.6 kg, 2,125 germs";
			return Assert("AppendTooltipSentenceDedup", ok, $"got \"{result}\"");
		}

		private static (string, bool, string) AppendTooltipAllSentencesDuplicate() {
			string result = WidgetOps.AppendTooltip("a, b", "a. b");
			bool ok = result == "a, b";
			return Assert("AppendTooltipAllSentencesDuplicate", ok, $"got \"{result}\"");
		}

		// ========================================
		// NavigableGraph
		// ========================================

		private static NavigableGraph<string> MakeTestGraph(
				out Dictionary<string, List<string>> children,
				out Dictionary<string, List<string>> parents,
				List<string> roots = null) {
			// Default graph:  A -> [B, C],  B -> [D, E]
			var c = new Dictionary<string, List<string>> {
				["A"] = new List<string> { "B", "C" },
				["B"] = new List<string> { "D", "E" },
			};
			var p = new Dictionary<string, List<string>> {
				["B"] = new List<string> { "A" },
				["C"] = new List<string> { "A" },
				["D"] = new List<string> { "B" },
				["E"] = new List<string> { "B" },
			};
			children = c;
			parents = p;
			return new NavigableGraph<string>(
				node => p.TryGetValue(node, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>(),
				node => c.TryGetValue(node, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>(),
				roots != null ? (Func<IReadOnlyList<string>>)(() => roots) : null);
		}

		private static (string, bool, string) GraphNavigateDownSetsSiblingContext() {
			var graph = MakeTestGraph(out _, out _);
			graph.MoveTo("A");
			string down = graph.NavigateDown(); // → B
			string sibling = graph.CycleSibling(1, out _); // → C
			bool ok = down == "B" && sibling == "C";
			return Assert("GraphNavigateDownSetsSiblingContext", ok,
				$"down=\"{down}\", sibling=\"{sibling}\"");
		}

		private static (string, bool, string) GraphNavigateUpAtRootEstablishesRootContext() {
			var roots = new List<string> { "A", "X" };
			var graph = MakeTestGraph(out _, out _, roots);
			graph.MoveTo("A");
			string up = graph.NavigateUp(); // null (already root)
			string sibling = graph.CycleSibling(1, out _); // → X
			bool ok = up == null && sibling == "X";
			return Assert("GraphNavigateUpAtRootEstablishesRootContext", ok,
				$"up=\"{up}\", sibling=\"{sibling}\"");
		}

		private static (string, bool, string) GraphNavigateUpToRootUsesRoots() {
			var roots = new List<string> { "A", "X" };
			var graph = MakeTestGraph(out _, out _, roots);
			graph.MoveTo("B");
			string up = graph.NavigateUp(); // → A (a root node)
											// A is a root, so siblings should be the roots list
			string sibling = graph.CycleSibling(1, out _); // → X
			bool ok = up == "A" && sibling == "X";
			return Assert("GraphNavigateUpToRootUsesRoots", ok,
				$"up=\"{up}\", sibling=\"{sibling}\"");
		}

		private static (string, bool, string) GraphCycleSiblingWrapForward() {
			var graph = MakeTestGraph(out _, out _);
			graph.MoveTo("A");
			graph.NavigateDown(); // → B, siblings = [B, C]
			graph.CycleSibling(1, out _); // → C
			string wrapped = graph.CycleSibling(1, out bool didWrap); // → B (wrap)
			bool ok = wrapped == "B" && didWrap;
			return Assert("GraphCycleSiblingWrapForward", ok,
				$"node=\"{wrapped}\", wrapped={didWrap}");
		}

		private static (string, bool, string) GraphCycleSiblingWrapBackward() {
			var graph = MakeTestGraph(out _, out _);
			graph.MoveTo("A");
			graph.NavigateDown(); // → B, siblings = [B, C]
			string wrapped = graph.CycleSibling(-1, out bool didWrap); // → C (wrap)
			bool ok = wrapped == "C" && didWrap;
			return Assert("GraphCycleSiblingWrapBackward", ok,
				$"node=\"{wrapped}\", wrapped={didWrap}");
		}

		private static (string, bool, string) GraphCycleSiblingNoWrap() {
			var graph = MakeTestGraph(out _, out _);
			graph.MoveTo("A");
			graph.NavigateDown(); // → B, siblings = [B, C]
			string next = graph.CycleSibling(1, out bool didWrap); // → C (no wrap)
			bool ok = next == "C" && !didWrap;
			return Assert("GraphCycleSiblingNoWrap", ok,
				$"node=\"{next}\", wrapped={didWrap}");
		}

		private static (string, bool, string) GraphMoveToClearsSiblingContext() {
			var graph = MakeTestGraph(out _, out _);
			graph.MoveTo("A");
			graph.NavigateDown(); // → B, establishes siblings
			graph.MoveTo("D"); // clears siblings
			string result = graph.CycleSibling(1, out _);
			bool ok = result == null;
			return Assert("GraphMoveToClearsSiblingContext", ok,
				$"CycleSibling returned \"{result}\"");
		}

		private static (string, bool, string) GraphMoveToWithSiblingsPreservesContext() {
			var siblings = new List<string> { "B", "C" };
			var graph = MakeTestGraph(out _, out _);
			graph.MoveToWithSiblings("C", siblings); // index 1
			string prev = graph.CycleSibling(-1, out bool didWrap); // → B (natural backward, no wrap)
			bool ok = prev == "B" && !didWrap;
			return Assert("GraphMoveToWithSiblingsPreservesContext", ok,
				$"node=\"{prev}\", wrapped={didWrap}");
		}

		private static (string, bool, string) GraphIndexOfFallbackReturnsZero() {
			var siblings = new List<string> { "X", "Y" };
			var graph = MakeTestGraph(out _, out _);
			graph.MoveToWithSiblings("Z", siblings); // Z not in list → index 0
			string next = graph.CycleSibling(1, out _); // from index 0 → Y
			bool ok = next == "Y";
			return Assert("GraphIndexOfFallbackReturnsZero", ok,
				$"CycleSibling returned \"{next}\"");
		}

		private static (string, bool, string) GraphSingleSiblingReturnsNull() {
			var c = new Dictionary<string, List<string>> {
				["A"] = new List<string> { "B" },
			};
			var p = new Dictionary<string, List<string>> {
				["B"] = new List<string> { "A" },
			};
			var graph = new NavigableGraph<string>(
				node => p.TryGetValue(node, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>(),
				node => c.TryGetValue(node, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>());
			graph.MoveTo("A");
			graph.NavigateDown(); // → B, siblings = [B] (only child)
			string result = graph.CycleSibling(1, out _);
			bool ok = result == null;
			return Assert("GraphSingleSiblingReturnsNull", ok,
				$"CycleSibling returned \"{result}\"");
		}

		// ========================================
		// NotificationAnnouncer
		// ========================================

		private static readonly MethodInfo _trackerAdd = typeof(NotificationTracker)
			.GetMethod("OnNotificationAdded", BindingFlags.Instance | BindingFlags.NonPublic);
		private static readonly MethodInfo _trackerRemove = typeof(NotificationTracker)
			.GetMethod("OnNotificationRemoved", BindingFlags.Instance | BindingFlags.NonPublic);

		private static void AddNotification(NotificationTracker tracker, string title) {
			_trackerAdd.Invoke(tracker, new object[] {
				new Notification(title, NotificationType.Bad)
			});
		}

		private static void RemoveFirstNotification(NotificationTracker tracker, string title) {
			for (int i = 0; i < tracker.Notifications.Count; i++) {
				if (tracker.Notifications[i].titleText == title) {
					_trackerRemove.Invoke(tracker, new object[] { tracker.Notifications[i] });
					return;
				}
			}
		}

		private class AnnouncerHarness {
			public float FakeTime;
			public bool Paused;
			public List<(string text, bool interrupt)> Spoken;
			public NotificationTracker Tracker;
			public NotificationAnnouncer Announcer;
		}

		private static AnnouncerHarness SetupAnnouncer(bool startPaused = true) {
			var h = new AnnouncerHarness {
				FakeTime = 0f,
				Paused = startPaused,
				Spoken = new List<(string, bool)>(),
				Tracker = new NotificationTracker(),
			};
			NotificationAnnouncer.TimeSource = () => h.FakeTime;
			NotificationAnnouncer.IsPaused = () => h.Paused;
			SpeechPipeline.TimeSource = () => h.FakeTime;
			SpeechPipeline.SpeakAction = (text, intr) => h.Spoken.Add((text, intr));
			SpeechPipeline.Reset();
			h.Announcer = new NotificationAnnouncer(h.Tracker);
			return h;
		}

		private static void CleanupAnnouncer(AnnouncerHarness h) {
			h.Announcer.Detach();
			NotificationAnnouncer.TimeSource = () => 0f;
			NotificationAnnouncer.IsPaused = () => false;
		}

		private static (string, bool, string) AnnouncerLoadPhaseHoldsUntilUnpause() {
			var h = SetupAnnouncer(startPaused: true);
			AddNotification(h.Tracker, "Stress");
			h.FakeTime = 5f;
			h.Announcer.Tick();
			h.Announcer.Tick();
			bool held = h.Spoken.Count == 0;

			// Unpause → load phase ends, batch starts
			h.Paused = false;
			h.Announcer.Tick(); // exits load phase, sets batch pending
			bool stillHeld = h.Spoken.Count == 0; // hasn't flushed yet (window not elapsed)

			h.FakeTime = 6.1f;
			h.Announcer.Tick(); // first-flush window (1.0s) elapsed
			bool spoke = h.Spoken.Count == 1 && h.Spoken[0].text == "Stress";

			CleanupAnnouncer(h);
			bool ok = held && stillHeld && spoke;
			return Assert("AnnouncerLoadPhaseHoldsUntilUnpause", ok,
				$"held={held}, stillHeld={stillHeld}, spoke={spoke}, count={h.Spoken.Count}");
		}

		private static (string, bool, string) AnnouncerFirstFlushUsesLongWindow() {
			var h = SetupAnnouncer(startPaused: false);
			AddNotification(h.Tracker, "Stress");
			h.Announcer.Tick(); // exits load phase, resets batch start to current time (0)
			bool noSpeechYet = h.Spoken.Count == 0;

			// At 0.5s — within 1.0s first-flush window
			h.FakeTime = 0.5f;
			h.Announcer.Tick();
			bool stillWaiting = h.Spoken.Count == 0;

			// At 1.1s — past 1.0s first-flush window
			h.FakeTime = 1.1f;
			h.Announcer.Tick();
			bool spoke = h.Spoken.Count == 1;

			CleanupAnnouncer(h);
			bool ok = noSpeechYet && stillWaiting && spoke;
			return Assert("AnnouncerFirstFlushUsesLongWindow", ok,
				$"noSpeech={noSpeechYet}, stillWaiting={stillWaiting}, spoke={spoke}");
		}

		private static (string, bool, string) AnnouncerSubsequentFlushUsesShortWindow() {
			var h = SetupAnnouncer(startPaused: false);
			AddNotification(h.Tracker, "Stress");
			h.Announcer.Tick(); // exit load phase
			h.FakeTime = 1.1f;
			h.Announcer.Tick(); // first flush (1.0s window)
			h.Spoken.Clear();
			SpeechPipeline.Reset();

			// Add new notification — subsequent flush should use 0.2s window
			h.FakeTime = 2.0f;
			AddNotification(h.Tracker, "Hunger");
			h.FakeTime = 2.1f;
			h.Announcer.Tick();
			bool tooEarly = h.Spoken.Count == 0; // 0.1s < 0.2s window

			h.FakeTime = 2.3f;
			h.Announcer.Tick();
			bool spoke = h.Spoken.Count > 0;

			CleanupAnnouncer(h);
			bool ok = tooEarly && spoke;
			return Assert("AnnouncerSubsequentFlushUsesShortWindow", ok,
				$"tooEarly={tooEarly}, spoke={spoke}, count={h.Spoken.Count}");
		}

		private static (string, bool, string) AnnouncerCountDeltaOnlyAnnouncesIncreases() {
			var h = SetupAnnouncer(startPaused: false);
			AddNotification(h.Tracker, "Stress");
			AddNotification(h.Tracker, "Stress");
			h.Announcer.Tick(); // exit load phase
			h.FakeTime = 1.1f;
			h.Announcer.Tick(); // first flush → speaks "Stress x2", _knownCounts["Stress"]=2

			string format = (string)STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT;
			string expectedX2 = string.Format(format, "Stress", 2);
			bool spokeIncrease = h.Spoken.Count == 1 && h.Spoken[0].text == expectedX2;

			// Remove one "Stress" (count 2→1) and add "Hunger" to trigger a flush.
			// The flush must skip "Stress" (count 1 <= knownCount 2) and only
			// announce "Hunger". This exercises the count-delta skip on line 87.
			h.Spoken.Clear();
			SpeechPipeline.Reset();
			h.FakeTime = 2.0f;
			RemoveFirstNotification(h.Tracker, "Stress");
			AddNotification(h.Tracker, "Hunger");
			h.FakeTime = 2.3f;
			h.Announcer.Tick();

			bool hungerOnly = h.Spoken.Count == 1 && h.Spoken[0].text == "Hunger";

			CleanupAnnouncer(h);
			bool ok = spokeIncrease && hungerOnly;
			return Assert("AnnouncerCountDeltaOnlyAnnouncesIncreases", ok,
				$"spokeIncrease={spokeIncrease}, hungerOnly={hungerOnly}" +
				$", spoken=[{string.Join(", ", h.Spoken.ConvertAll(s => s.text))}]");
		}

		private static (string, bool, string) AnnouncerSpeaksAnAlertThatEndedAndCameBack() {
			var h = SetupAnnouncer(startPaused: false);
			AddNotification(h.Tracker, "Stress");
			AddNotification(h.Tracker, "Stress");
			h.Announcer.Tick(); // exit load phase
			h.FakeTime = 1.1f;
			h.Announcer.Tick(); // first flush speaks "Stress x2"
			h.Spoken.Clear();
			SpeechPipeline.Reset();

			// One of the two ends and comes back. Nothing else is announced between.
			h.FakeTime = 2.0f;
			RemoveFirstNotification(h.Tracker, "Stress");
			h.FakeTime = 2.3f;
			h.Announcer.Tick();
			bool endSilent = h.Spoken.Count == 0;
			AddNotification(h.Tracker, "Stress");
			h.FakeTime = 2.6f;
			h.Announcer.Tick();
			string expectedX2 = string.Format(
				(string)STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT, "Stress", 2);
			bool partial = h.Spoken.Count == 1 && h.Spoken[0].text == expectedX2;
			h.Spoken.Clear();
			SpeechPipeline.Reset();

			// Both end, and one comes back.
			h.FakeTime = 4.0f;
			RemoveFirstNotification(h.Tracker, "Stress");
			RemoveFirstNotification(h.Tracker, "Stress");
			AddNotification(h.Tracker, "Stress");
			h.FakeTime = 4.3f;
			h.Announcer.Tick();
			bool whole = h.Spoken.Count == 1 && h.Spoken[0].text == "Stress";

			CleanupAnnouncer(h);
			return Assert("AnnouncerSpeaksAnAlertThatEndedAndCameBack",
				endSilent && partial && whole,
				$"endSilent={endSilent}, partial={partial}, whole={whole}");
		}

		private static (string, bool, string) AnnouncerFirstGroupInterruptsRestQueue() {
			var h = SetupAnnouncer(startPaused: false);
			AddNotification(h.Tracker, "Stress");
			AddNotification(h.Tracker, "Hunger");
			h.Announcer.Tick(); // exit load phase
			h.FakeTime = 1.1f;
			h.Announcer.Tick(); // first flush

			bool firstInterrupt = h.Spoken.Count >= 1 && h.Spoken[0].interrupt;
			bool secondQueued = h.Spoken.Count >= 2 && !h.Spoken[1].interrupt;
			bool twoTotal = h.Spoken.Count == 2;

			CleanupAnnouncer(h);
			bool ok = firstInterrupt && secondQueued && twoTotal;
			return Assert("AnnouncerFirstGroupInterruptsRestQueue", ok,
				$"count={h.Spoken.Count}, firstInterrupt={firstInterrupt}, secondQueued={secondQueued}");
		}

		private static (string, bool, string) AnnouncerBatchWindowResetsOnNewArrival() {
			var h = SetupAnnouncer(startPaused: false);
			h.Announcer.Tick(); // exit load phase
			h.FakeTime = 1.1f;
			h.Announcer.Tick(); // flush empty first batch
			h.Spoken.Clear();
			SpeechPipeline.Reset();

			// Add notification at t=2.0
			h.FakeTime = 2.0f;
			AddNotification(h.Tracker, "Stress");

			// Add another at t=2.15 — resets the batch timer
			h.FakeTime = 2.15f;
			AddNotification(h.Tracker, "Hunger");

			// At t=2.25: only 0.1s since last arrival (2.15), within 0.2s window
			h.FakeTime = 2.25f;
			h.Announcer.Tick();
			bool tooEarly = h.Spoken.Count == 0;

			// At t=2.4: 0.25s since last arrival (2.15), past 0.2s window
			h.FakeTime = 2.4f;
			h.Announcer.Tick();
			bool spoke = h.Spoken.Count == 2;

			CleanupAnnouncer(h);
			bool ok = tooEarly && spoke;
			return Assert("AnnouncerBatchWindowResetsOnNewArrival", ok,
				$"tooEarly={tooEarly}, spoke={spoke}, count={h.Spoken.Count}");
		}

		// ========================================
		// CursorBookmarks.DigitKeyToIndex
		// ========================================

		private static (string, bool, string) DigitKeyAlpha1Through9() {
			var failures = new List<string>();
			for (int i = 0; i < 9; i++) {
				KeyCode key = KeyCode.Alpha1 + i;
				int result = CursorBookmarks.DigitKeyToIndex(key);
				if (result != i)
					failures.Add($"Alpha{i + 1}→{result} (expected {i})");
			}
			bool ok = failures.Count == 0;
			return Assert("DigitKeyAlpha1Through9", ok,
				ok ? "all correct" : string.Join("; ", failures));
		}

		private static (string, bool, string) DigitKeyAlpha0MapsToNine() {
			int result = CursorBookmarks.DigitKeyToIndex(KeyCode.Alpha0);
			bool ok = result == 9;
			return Assert("DigitKeyAlpha0MapsToNine", ok, $"got {result}");
		}

		private static (string, bool, string) DigitKeyKeypad1Through9() {
			var failures = new List<string>();
			for (int i = 0; i < 9; i++) {
				KeyCode key = KeyCode.Keypad1 + i;
				int result = CursorBookmarks.DigitKeyToIndex(key);
				if (result != i)
					failures.Add($"Keypad{i + 1}→{result} (expected {i})");
			}
			bool ok = failures.Count == 0;
			return Assert("DigitKeyKeypad1Through9", ok,
				ok ? "all correct" : string.Join("; ", failures));
		}

		private static (string, bool, string) DigitKeyKeypad0MapsToNine() {
			int result = CursorBookmarks.DigitKeyToIndex(KeyCode.Keypad0);
			bool ok = result == 9;
			return Assert("DigitKeyKeypad0MapsToNine", ok, $"got {result}");
		}

		private static (string, bool, string) DigitKeyNonDigitReturnsNegativeOne() {
			int result = CursorBookmarks.DigitKeyToIndex(KeyCode.A);
			bool ok = result == -1;
			return Assert("DigitKeyNonDigitReturnsNegativeOne", ok, $"got {result}");
		}

		// ========================================
		// LoadGate
		// ========================================

		private static void SetupLoadGate(float time, bool paused) {
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
		}

		private static void CleanupLoadGate() {
			LoadGate.Reset();
			LoadGate.TimeSource = () => 0f;
			LoadGate.IsPaused = () => false;
		}

		private static (string, bool, string) LoadGateStartsNotReady() {
			SetupLoadGate(0f, true);
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateStartsNotReady", ok, $"IsReady={LoadGate.IsReady}");
		}

		private static (string, bool, string) LoadGateStaysGatedWhilePaused() {
			float time = 0f;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => true;
			time = 100f;
			LoadGate.Tick();
			LoadGate.Tick();
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateStaysGatedWhilePaused", ok, $"IsReady after paused ticks");
		}

		private static (string, bool, string) LoadGateNotReadyAtPointNineSeconds() {
			float time = 0f;
			bool paused = true;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Unpause at time 10
			paused = false;
			time = 10f;
			LoadGate.Tick();
			// Advance to 10.9s (0.9s after unpause)
			time = 10.9f;
			LoadGate.Tick();
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateNotReadyAtPointNineSeconds", ok, $"IsReady={LoadGate.IsReady}");
		}

		private static (string, bool, string) LoadGateReadyAt1Second() {
			float time = 0f;
			bool paused = true;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Unpause at time 10
			paused = false;
			time = 10f;
			LoadGate.Tick();
			// Advance to 11s (1s after unpause)
			time = 11f;
			LoadGate.Tick();
			bool ok = LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateReadyAt1Second", ok, $"IsReady={LoadGate.IsReady}");
		}

		private static (string, bool, string) LoadGateResetRequiresFullCycle() {
			float time = 0f;
			bool paused = false;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Open the gate: first tick records unpause, second tick after 1s opens
			LoadGate.Tick();
			time = 1f;
			LoadGate.Tick();
			bool openedFirst = LoadGate.IsReady;
			// Reset and verify gated again
			LoadGate.Reset();
			bool gatedAfterReset = !LoadGate.IsReady;
			// Tick while paused -- should stay gated
			paused = true;
			LoadGate.Tick();
			bool stillGated = !LoadGate.IsReady;
			// Unpause and wait full 1s
			paused = false;
			time = 10f;
			LoadGate.Tick();
			time = 11f;
			LoadGate.Tick();
			bool reopened = LoadGate.IsReady;
			bool ok = openedFirst && gatedAfterReset && stillGated && reopened;
			CleanupLoadGate();
			return Assert("LoadGateResetRequiresFullCycle", ok,
				$"opened={openedFirst}, gated={gatedAfterReset}, still={stillGated}, reopened={reopened}");
		}

		private static (string, bool, string) LoadGateStartingUnpausedStillWaits() {
			float time = 0f;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => false;
			// First tick at time 0 records unpause
			LoadGate.Tick();
			bool notYet = !LoadGate.IsReady;
			// 0.9s later -- not ready
			time = 0.9f;
			LoadGate.Tick();
			bool still = !LoadGate.IsReady;
			// 1s -- ready
			time = 1f;
			LoadGate.Tick();
			bool ready = LoadGate.IsReady;
			bool ok = notYet && still && ready;
			CleanupLoadGate();
			return Assert("LoadGateStartingUnpausedStillWaits", ok,
				$"notYet={notYet}, still={still}, ready={ready}");
		}
		// ========================================
		// HexCoordinates tests
		// ========================================

		private static (string, bool, string) HexCompassAllOctants() {
			var origin = new AxialI(0, 0);
			// AxialToWorld: x = sqrt(3)*r + sqrt(3)/2*q, y = -1.5*q
			// Pure cardinal axes need r = -q/2 for north/south (x cancels to 0)
			var cases = new (AxialI target, string expected)[] {
				(new AxialI(2, -4), "north"),       // x=0, y=+6
				(new AxialI(4, -2), "northeast"),   // x=+5.2, y=+3
				(new AxialI(4, 0), "east"),          // x=+6.9, y=0
				(new AxialI(2, 4), "southeast"),     // x=+6.9, y=-6
				(new AxialI(-2, 4), "south"),        // x=0, y=-6
				(new AxialI(-4, 2), "southwest"),    // x=-5.2, y=-3
				(new AxialI(-4, 0), "west"),         // x=-6.9, y=0
				(new AxialI(-2, -4), "northwest"),   // x=-6.9, y=+6
			};
			var failures = new List<string>();
			foreach (var (target, expected) in cases) {
				string result = HexCoordinates.GetCompassDirection(origin, target);
				if (result != expected)
					failures.Add($"({target.r},{target.q})→\"{result}\", expected \"{expected}\"");
			}
			bool ok = failures.Count == 0;
			return Assert("HexCompassAllOctants", ok,
				ok ? "all correct" : string.Join("; ", failures));
		}

		private static (string, bool, string) HexFormatSameHexReturnsHere() {
			var loc = new AxialI(3, 5);
			string result = HexCoordinates.Format(loc, loc);
			string expected = (string)STRINGS.ONIACCESS.SCANNER.HERE;
			bool ok = result == expected;
			return Assert("HexFormatSameHexReturnsHere", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		// ========================================
		// RectangleSelection
		// ========================================

		private static (string, bool, string) RectSelectionFirstCornerSet() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			int cell = Grid.XYToCell(5, 5);
			var result = sel.SetCorner(cell, out _);
			bool ok = result == RectangleSelection.SetCornerResult.FirstCornerSet
				&& sel.PendingFirstCorner == cell
				&& sel.RectangleCount == 0;
			return Assert("RectSelectionFirstCornerSet", ok,
				$"result={result}, pending={sel.PendingFirstCorner}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionSecondCornerCompletesRect() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			int c1 = Grid.XYToCell(2, 3);
			int c2 = Grid.XYToCell(5, 7);
			sel.SetCorner(c1, out _);
			var result = sel.SetCorner(c2, out var rect);
			bool ok = result == RectangleSelection.SetCornerResult.RectangleComplete
				&& sel.PendingFirstCorner == Grid.InvalidCell
				&& sel.RectangleCount == 1
				&& rect.Cell1 == c1 && rect.Cell2 == c2;
			return Assert("RectSelectionSecondCornerCompletesRect", ok,
				$"result={result}, pending={sel.PendingFirstCorner}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionClearRectRemovesContainingRect() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.AddRectangle(Grid.XYToCell(0, 0), Grid.XYToCell(4, 4));
			int inside = Grid.XYToCell(2, 2);
			bool removed = sel.ClearRectAtCursor(inside);
			bool ok = removed && sel.RectangleCount == 0;
			return Assert("RectSelectionClearRectRemovesContainingRect", ok,
				$"removed={removed}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionClearRectReturnsFalseWhenEmpty() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			bool removed = sel.ClearRectAtCursor(Grid.XYToCell(5, 5));
			bool ok = !removed;
			return Assert("RectSelectionClearRectReturnsFalseWhenEmpty", ok,
				$"removed={removed}");
		}

		private static (string, bool, string) RectSelectionMultiRectAccumulation() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.AddRectangle(Grid.XYToCell(0, 0), Grid.XYToCell(2, 2));
			sel.AddRectangle(Grid.XYToCell(5, 5), Grid.XYToCell(7, 7));
			bool ok = sel.RectangleCount == 2;
			return Assert("RectSelectionMultiRectAccumulation", ok,
				$"rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionIsCellSelectedInRect() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.AddRectangle(Grid.XYToCell(1, 1), Grid.XYToCell(3, 3));
			bool ok = sel.IsCellSelected(Grid.XYToCell(2, 2))
				&& sel.IsCellSelected(Grid.XYToCell(1, 1))
				&& sel.IsCellSelected(Grid.XYToCell(3, 3));
			return Assert("RectSelectionIsCellSelectedInRect", ok, "cell not selected");
		}

		private static (string, bool, string) RectSelectionIsCellSelectedOutsideRect() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.AddRectangle(Grid.XYToCell(1, 1), Grid.XYToCell(3, 3));
			bool ok = !sel.IsCellSelected(Grid.XYToCell(0, 0))
				&& !sel.IsCellSelected(Grid.XYToCell(4, 4));
			return Assert("RectSelectionIsCellSelectedOutsideRect", ok, "cell was selected");
		}

		private static (string, bool, string) RectSelectionClearAllResetsState() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.SetCorner(Grid.XYToCell(1, 1), out _);
			sel.AddRectangle(Grid.XYToCell(0, 0), Grid.XYToCell(2, 2));
			sel.ClearAll();
			bool ok = sel.RectangleCount == 0
				&& sel.PendingFirstCorner == Grid.InvalidCell
				&& !sel.HasSelection;
			return Assert("RectSelectionClearAllResetsState", ok,
				$"rects={sel.RectangleCount}, pending={sel.PendingFirstCorner}");
		}

		private static (string, bool, string) RectSelectionAutoSelectSingle() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			int cell = Grid.XYToCell(5, 5);
			sel.AutoSelectSingle(cell);
			bool ok = sel.RectangleCount == 1 && sel.IsCellSelected(cell);
			return Assert("RectSelectionAutoSelectSingle", ok,
				$"rects={sel.RectangleCount}");
		}

		// ========================================
		// CursorRuler
		// ========================================

		private static (string, bool, string) RulerSkipEntersLineFromOffAxis() {
			SetupGrid(100);
			var ruler = CursorRuler.Create();
			ruler.PlaceAt(Grid.XYToCell(10, 10));
			bool ontoRow = ruler.EntersRulerLine(Grid.XYToCell(3, 7), Grid.XYToCell(3, 10));
			bool ontoCol = ruler.EntersRulerLine(Grid.XYToCell(7, 3), Grid.XYToCell(10, 3));
			bool crossingNothing = ruler.EntersRulerLine(Grid.XYToCell(3, 7), Grid.XYToCell(3, 8));
			CursorRuler.Destroy();
			bool ok = ontoRow && ontoCol && !crossingNothing;
			return Assert("RulerSkipEntersLineFromOffAxis", ok,
				$"ontoRow={ontoRow}, ontoCol={ontoCol}, crossingNothing={crossingNothing}");
		}

		private static (string, bool, string) RulerSkipAlongAxisStopsAtCenter() {
			SetupGrid(100);
			var ruler = CursorRuler.Create();
			int center = Grid.XYToCell(10, 10);
			ruler.PlaceAt(center);
			bool alongRow = ruler.EntersRulerLine(Grid.XYToCell(4, 10), center);
			bool alongCol = ruler.EntersRulerLine(Grid.XYToCell(10, 4), center);
			CursorRuler.Destroy();
			bool ok = alongRow && alongCol;
			return Assert("RulerSkipAlongAxisStopsAtCenter", ok,
				$"alongRow={alongRow}, alongCol={alongCol}");
		}

		private static (string, bool, string) RulerSkipAlongAxisIgnoresOwnLine() {
			SetupGrid(100);
			var ruler = CursorRuler.Create();
			ruler.PlaceAt(Grid.XYToCell(10, 10));
			bool alongRow = ruler.EntersRulerLine(Grid.XYToCell(4, 10), Grid.XYToCell(5, 10));
			bool alongCol = ruler.EntersRulerLine(Grid.XYToCell(10, 4), Grid.XYToCell(10, 5));
			bool leavingCenter = ruler.EntersRulerLine(Grid.XYToCell(10, 10), Grid.XYToCell(11, 10));
			CursorRuler.Destroy();
			bool ok = !alongRow && !alongCol && !leavingCenter;
			return Assert("RulerSkipAlongAxisIgnoresOwnLine", ok,
				$"alongRow={alongRow}, alongCol={alongCol}, leavingCenter={leavingCenter}");
		}

		private static (string, bool, string) RectSelectionAddRectangleDirect() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			// Set a pending corner first, AddRectangle should clear it
			sel.SetCorner(Grid.XYToCell(9, 9), out _);
			sel.AddRectangle(Grid.XYToCell(0, 0), Grid.XYToCell(1, 1));
			bool ok = sel.PendingFirstCorner == Grid.InvalidCell
				&& sel.RectangleCount == 1;
			return Assert("RectSelectionAddRectangleDirect", ok,
				$"pending={sel.PendingFirstCorner}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionComputeArea() {
			SetupGrid(100);
			int c1 = Grid.XYToCell(2, 3);
			int c2 = Grid.XYToCell(5, 6);
			int area = RectangleSelection.ComputeArea(c1, c2);
			// 4 wide x 4 tall = 16
			bool ok = area == 16;
			return Assert("RectSelectionComputeArea", ok, $"area={area}");
		}

		private static (string, bool, string) RectSelectionTileCountBetween() {
			SetupGrid(100);
			int c1 = Grid.XYToCell(2, 3);
			int c2 = Grid.XYToCell(5, 6);
			int count = RectangleSelection.TileCountBetween(c1, c2);
			// 4 wide + 4 tall - 1 = 7
			bool ok = count == 7;
			return Assert("RectSelectionTileCountBetween", ok, $"count={count}");
		}

		private static (string, bool, string) RectSelectionFormatDimensions() {
			SetupGrid(100);
			// Corner order must not matter: dragging up-left reads the same
			// as dragging down-right
			string forward = RectangleSelection.FormatDimensions(
				Grid.XYToCell(2, 3), Grid.XYToCell(5, 9));
			string reverse = RectangleSelection.FormatDimensions(
				Grid.XYToCell(5, 9), Grid.XYToCell(2, 3));
			string single = RectangleSelection.FormatDimensions(
				Grid.XYToCell(4, 4), Grid.XYToCell(4, 4));
			bool ok = forward == "4x7" && reverse == "4x7" && single == "1x1";
			return Assert("RectSelectionFormatDimensions", ok,
				$"forward=\"{forward}\", reverse=\"{reverse}\", single=\"{single}\"");
		}

		private static (string, bool, string) RectSelectionComputePerimeter() {
			SetupGrid(100);
			int c1 = Grid.XYToCell(0, 0);
			int c2 = Grid.XYToCell(11, 3);
			int count = RectangleSelection.ComputePerimeter(c1, c2);
			// 12 wide x 4 tall: 2*12 + 2*4 - 4 = 28
			bool ok = count == 28;
			return Assert("RectSelectionComputePerimeter", ok, $"count={count}");
		}

		private static (string, bool, string) RectSelectionComputePerimeterThinRect() {
			SetupGrid(100);
			int c1 = Grid.XYToCell(3, 2);
			int c2 = Grid.XYToCell(3, 6);
			int count = RectangleSelection.ComputePerimeter(c1, c2);
			// 1 wide x 5 tall: every cell is an edge
			bool ok = count == 5;
			return Assert("RectSelectionComputePerimeterThinRect", ok, $"count={count}");
		}

		private static (string, bool, string) RectSelectionHollowEdgesSelectedInteriorNot() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.SetCorner(Grid.XYToCell(1, 1), out _, hollow: true);
			sel.SetCorner(Grid.XYToCell(4, 4), out var rect, hollow: true);
			bool ok = rect.Hollow
				&& sel.IsCellSelected(Grid.XYToCell(1, 1))
				&& sel.IsCellSelected(Grid.XYToCell(4, 1))
				&& sel.IsCellSelected(Grid.XYToCell(2, 4))
				&& !sel.IsCellSelected(Grid.XYToCell(2, 2))
				&& !sel.IsCellSelected(Grid.XYToCell(3, 3));
			return Assert("RectSelectionHollowEdgesSelectedInteriorNot", ok,
				$"hollow={rect.Hollow}");
		}

		private static (string, bool, string) RectSelectionHollowClearInteriorNoOp() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.SetCorner(Grid.XYToCell(0, 0), out _, hollow: true);
			sel.SetCorner(Grid.XYToCell(4, 4), out _, hollow: true);
			// The open middle is not selected, so clearing there must not
			// remove the hollow frame; the edge still clears it
			bool interiorRemoved = sel.ClearRectAtCursor(Grid.XYToCell(2, 2));
			bool edgeRemoved = sel.ClearRectAtCursor(Grid.XYToCell(0, 2));
			bool ok = !interiorRemoved && edgeRemoved && sel.RectangleCount == 0;
			return Assert("RectSelectionHollowClearInteriorNoOp", ok,
				$"interiorRemoved={interiorRemoved}, edgeRemoved={edgeRemoved}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionFilledInsideHollowClearsInnerOnly() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.SetCorner(Grid.XYToCell(0, 0), out _, hollow: true);
			sel.SetCorner(Grid.XYToCell(6, 6), out _, hollow: true);
			sel.SetCorner(Grid.XYToCell(2, 2), out _);
			sel.SetCorner(Grid.XYToCell(4, 4), out _);
			bool removed = sel.ClearRectAtCursor(Grid.XYToCell(3, 3));
			// Inner filled rect removed, hollow frame still selected
			bool ok = removed && sel.RectangleCount == 1
				&& sel.IsCellSelected(Grid.XYToCell(0, 3))
				&& !sel.IsCellSelected(Grid.XYToCell(3, 3));
			return Assert("RectSelectionFilledInsideHollowClearsInnerOnly", ok,
				$"removed={removed}, rects={sel.RectangleCount}");
		}

		private static (string, bool, string) RectSelectionIsCellWithinBounds() {
			SetupGrid(100);
			var sel = new RectangleSelection();
			sel.SetCorner(Grid.XYToCell(0, 0), out _, hollow: true);
			sel.SetCorner(Grid.XYToCell(4, 4), out _, hollow: true);
			// The open middle is within bounds; cells outside are not
			bool ok = sel.IsCellWithinBounds(Grid.XYToCell(2, 2))
				&& sel.IsCellWithinBounds(Grid.XYToCell(0, 0))
				&& !sel.IsCellWithinBounds(Grid.XYToCell(5, 5));
			return Assert("RectSelectionIsCellWithinBounds", ok, "bounds check wrong");
		}

		// ========================================
		// HexPathfinder.FormatResult tests
		// ========================================

		private static (string, bool, string) FormatResultNoPath() {
			var r = new HexPathfinder.PathResult();
			string result = HexPathfinder.FormatResult(r);
			string expected = (string)STRINGS.ONIACCESS.CLUSTER_MAP.NO_PATH;
			bool ok = result == expected;
			return Assert("FormatResultNoPath", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		private static (string, bool, string) FormatResultVisibleOnly() {
			var r = new HexPathfinder.PathResult {
				HasVisiblePath = true,
				VisiblePathLength = 5
			};
			string result = HexPathfinder.FormatResult(r);
			string expected = string.Format(
				(string)STRINGS.ONIACCESS.CLUSTER_MAP.PATH_RESULT, 5);
			bool ok = result == expected;
			return Assert("FormatResultVisibleOnly", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		private static (string, bool, string) FormatResultFogOnly() {
			var r = new HexPathfinder.PathResult {
				HasFogPath = true,
				FogPathLength = 7,
				FogCellCount = 3
			};
			string result = HexPathfinder.FormatResult(r);
			string expected = string.Format(
				(string)STRINGS.ONIACCESS.CLUSTER_MAP.PATH_THROUGH_FOG, 7, 3);
			bool ok = result == expected;
			return Assert("FormatResultFogOnly", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		private static (string, bool, string) FormatResultBothFogShorter() {
			var r = new HexPathfinder.PathResult {
				HasVisiblePath = true,
				VisiblePathLength = 10,
				HasFogPath = true,
				FogPathLength = 6,
				FogCellCount = 2
			};
			string result = HexPathfinder.FormatResult(r);
			string expected = string.Format(
				(string)STRINGS.ONIACCESS.CLUSTER_MAP.PATH_FOG_WITH_ALT,
				6, 2, 10);
			bool ok = result == expected;
			return Assert("FormatResultBothFogShorter", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		private static (string, bool, string) FormatResultBothVisibleShorter() {
			var r = new HexPathfinder.PathResult {
				HasVisiblePath = true,
				VisiblePathLength = 4,
				HasFogPath = true,
				FogPathLength = 8,
				FogCellCount = 3
			};
			string result = HexPathfinder.FormatResult(r);
			string expected = string.Format(
				(string)STRINGS.ONIACCESS.CLUSTER_MAP.PATH_RESULT, 4);
			bool ok = result == expected;
			return Assert("FormatResultBothVisibleShorter", ok,
				$"got \"{result}\", expected \"{expected}\"");
		}

		// ========================================
		// StatusFilter.ShouldSpeak tests
		// ========================================
		// Isolated in a nested class so HashedString/StatusItem types are
		// only loaded after Main() sets up the assembly resolver.

		private static class StatusFilterTests {
			private static readonly HashedString PowerOverlay =
				new HashedString("Power");
			private static readonly HashedString GasOverlay =
				new HashedString("GasConduit");
			private static readonly HashedString CropOverlay =
				new HashedString("Crop");
			private static readonly HashedString DefaultOverlay =
				HashedString.Invalid;

			public static void Initialize() {
				var flags = BindingFlags.NonPublic | BindingFlags.Static;
				var type = typeof(StatusFilter);

				var overlayItems =
						new Dictionary<HashedString, HashSet<string>> {
					{ PowerOverlay, new HashSet<string> {
						"NeedPower", "NotEnoughPower" } },
					{ GasOverlay, new HashSet<string> {
						"NeedGasIn", "NeedGasOut" } },
					{ CropOverlay, new HashSet<string> {
						"NeedPlant", "NeedSeed" } },
				};
				type.GetField("overlayItems", flags)
					.SetValue(null, overlayItems);

				var allOverlay = new HashSet<string>();
				foreach (var set in overlayItems.Values)
					foreach (var id in set)
						allOverlay.Add(id);
				type.GetField("allOverlayItems", flags)
					.SetValue(null, allOverlay);

				type.GetField("alwaysNeutrals", flags).SetValue(null,
					new HashSet<string> {
						"UnderConstruction", "BuildingDisabled" });

				type.GetField("sharedWithDefault", flags).SetValue(null,
					new HashSet<string> { "NeedGasOut" });

				type.GetField("cropOverlay", flags)
					.SetValue(null, CropOverlay);
			}

			private static StatusItem MakeStatusItem(string id,
					NotificationType severity) {
				var item = (StatusItem)FormatterServices
					.GetUninitializedObject(typeof(StatusItem));
				item.Id = id;
				item.notificationType = severity;
				return item;
			}

			public static (string, bool, string) OverlayMatchingItem() {
				var item = MakeStatusItem("NeedPower",
					NotificationType.Bad);
				bool result = StatusFilter.ShouldSpeak(item,
					PowerOverlay, isPlant: false);
				return Assert("ShouldSpeakOverlayMatchingItem", result,
					"expected true for power item in power overlay");
			}

			public static (string, bool, string) OverlayNonMatchingItem() {
				var item = MakeStatusItem("NeedPower",
					NotificationType.Bad);
				bool result = StatusFilter.ShouldSpeak(item,
					GasOverlay, isPlant: false);
				return Assert("ShouldSpeakOverlayNonMatchingItem",
					!result,
					"expected false for power item in gas overlay");
			}

			public static (string, bool, string) FarmingNeutralPlant() {
				var item = MakeStatusItem("SomePlantStatus",
					NotificationType.Neutral);
				bool result = StatusFilter.ShouldSpeak(item,
					CropOverlay, isPlant: true);
				return Assert("ShouldSpeakFarmingNeutralPlant", result,
					"expected true for neutral plant in farming overlay");
			}

			public static (string, bool, string) FarmingNeutralNonPlant() {
				var item = MakeStatusItem("SomeBuildingStatus",
					NotificationType.Neutral);
				bool result = StatusFilter.ShouldSpeak(item,
					CropOverlay, isPlant: false);
				return Assert("ShouldSpeakFarmingNeutralNonPlant",
					!result,
					"expected false for neutral non-plant in farming overlay");
			}

			public static (string, bool, string) DefaultAlwaysNeutral() {
				var item = MakeStatusItem("UnderConstruction",
					NotificationType.Neutral);
				bool result = StatusFilter.ShouldSpeak(item,
					DefaultOverlay, isPlant: false);
				return Assert("ShouldSpeakDefaultAlwaysNeutral", result,
					"expected true for always-neutral in default view");
			}

			public static (string, bool, string) DefaultOtherNeutralSuppressed() {
				var item = MakeStatusItem("SomeRandomNeutral",
					NotificationType.Neutral);
				bool result = StatusFilter.ShouldSpeak(item,
					DefaultOverlay, isPlant: false);
				return Assert(
					"ShouldSpeakDefaultOtherNeutralSuppressed",
					!result,
					"expected false for unlisted neutral in default view");
			}

			public static (string, bool, string) DefaultBadNotOverlay() {
				var item = MakeStatusItem("EntombedItem",
					NotificationType.Bad);
				bool result = StatusFilter.ShouldSpeak(item,
					DefaultOverlay, isPlant: false);
				return Assert("ShouldSpeakDefaultBadNotOverlay", result,
					"expected true for bad item not claimed by any overlay");
			}

			public static (string, bool, string) DefaultBadClaimedByOverlay() {
				var item = MakeStatusItem("NeedPower",
					NotificationType.Bad);
				bool result = StatusFilter.ShouldSpeak(item,
					DefaultOverlay, isPlant: false);
				return Assert(
					"ShouldSpeakDefaultBadClaimedByOverlay", !result,
					"expected false for bad item claimed by power overlay");
			}

			public static (string, bool, string) DefaultBadSharedWithOverlay() {
				var item = MakeStatusItem("NeedGasOut",
					NotificationType.BadMinor);
				bool result = StatusFilter.ShouldSpeak(item,
					DefaultOverlay, isPlant: false);
				return Assert(
					"ShouldSpeakDefaultBadSharedWithOverlay", result,
					"expected true for overlay item shared with the default view");
			}
		}

		// ========================================
		// SectionMerger tests
		// ========================================

		static DetailSection MakeSection(string key, params (string key, string label)[] items) {
			var s = new DetailSection { Key = key, Header = key };
			foreach (var (k, l) in items)
				s.Items.Add(new LabelWidget { Key = k, Label = l });
			return s;
		}

		static string ItemKeys(List<DetailSection> sections) {
			var sb = new System.Text.StringBuilder();
			foreach (var s in sections) {
				if (sb.Length > 0) sb.Append("|");
				sb.Append(s.Key ?? s.Header).Append(":");
				for (int i = 0; i < s.Items.Count; i++) {
					if (i > 0) sb.Append(",");
					sb.Append(s.Items[i].Key ?? s.Items[i].Label);
				}
			}
			return sb.ToString();
		}

		static (string, bool, string) MergerMatchedItemsPreserveOrder() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("b", "B"), ("c", "C"))
			};
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("a", "A2"), ("b", "B2"), ("c", "C2"))
			};
			SectionMerger.Merge(existing, fresh);
			bool labelsUpdated = existing[0].Items[0].Label == "A2"
				&& existing[0].Items[1].Label == "B2"
				&& existing[0].Items[2].Label == "C2";
			return Assert("MergerMatchedItemsPreserveOrder", labelsUpdated,
				$"labels not updated: {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerItemRemoved() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("b", "B"), ("c", "C"))
			};
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("c", "C"))
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing[0].Items.Count == 2
				&& existing[0].Items[0].Key == "a"
				&& existing[0].Items[1].Key == "c";
			return Assert("MergerItemRemoved", ok,
				$"expected a,c got {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerItemAdded() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("c", "C"))
			};
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("b", "B"), ("c", "C"))
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing[0].Items.Count == 3
				&& existing[0].Items[0].Key == "a"
				&& existing[0].Items[1].Key == "b"
				&& existing[0].Items[2].Key == "c";
			return Assert("MergerItemAdded", ok,
				$"expected a,b,c got {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerSectionRemoved() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A")),
				MakeSection("s2", ("b", "B")),
				MakeSection("s3", ("c", "C"))
			};
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("a", "A")),
				MakeSection("s3", ("c", "C"))
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing.Count == 2
				&& existing[0].Key == "s1"
				&& existing[1].Key == "s3";
			return Assert("MergerSectionRemoved", ok,
				$"expected s1,s3 got {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerSectionAdded() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A")),
				MakeSection("s3", ("c", "C"))
			};
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("a", "A")),
				MakeSection("s2", ("b", "B")),
				MakeSection("s3", ("c", "C"))
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing.Count == 3
				&& existing[0].Key == "s1"
				&& existing[1].Key == "s2"
				&& existing[2].Key == "s3";
			return Assert("MergerSectionAdded", ok,
				$"expected s1,s2,s3 got {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerJitterPreservesOrder() {
			var existing = new List<DetailSection> {
				MakeSection("s1", ("a", "A"), ("b", "B"), ("c", "C"))
			};
			// Fresh has same items but reordered (jitter).
			var fresh = new List<DetailSection> {
				MakeSection("s1", ("c", "C2"), ("a", "A2"), ("b", "B2"))
			};
			SectionMerger.Merge(existing, fresh);
			bool orderPreserved = existing[0].Items[0].Key == "a"
				&& existing[0].Items[1].Key == "b"
				&& existing[0].Items[2].Key == "c";
			bool labelsUpdated = existing[0].Items[0].Label == "A2"
				&& existing[0].Items[1].Label == "B2"
				&& existing[0].Items[2].Label == "C2";
			return Assert("MergerJitterPreservesOrder",
				orderPreserved && labelsUpdated,
				$"order or labels wrong: {ItemKeys(existing)}");
		}

		static (string, bool, string) MergerChildrenMerged() {
			var parent = new LabelWidget {
				Key = "p",
				Label = "Parent",
				Children = new List<Widget> {
					new LabelWidget { Key = "c1", Label = "Child1" },
					new LabelWidget { Key = "c2", Label = "Child2" }
				}
			};
			var existing = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { parent } }
			};

			var freshParent = new LabelWidget {
				Key = "p",
				Label = "ParentNew",
				Children = new List<Widget> {
					new LabelWidget { Key = "c2", Label = "Child2New" },
					new LabelWidget { Key = "c1", Label = "Child1New" }
				}
			};
			var fresh = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { freshParent } }
			};

			SectionMerger.Merge(existing, fresh);

			var children = existing[0].Items[0].Children;
			bool ok = children != null && children.Count == 2
				&& children[0].Key == "c1" && children[0].Label == "Child1New"
				&& children[1].Key == "c2" && children[1].Label == "Child2New";
			return Assert("MergerChildrenMerged", ok,
				$"children wrong: c1={children?[0]?.Label}, c2={children?[1]?.Label}");
		}

		static (string, bool, string) MergerMissingKeyFallback() {
			var existing = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { new LabelWidget { Label = "NoKey" } } }
			};
			var fresh = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { new LabelWidget { Label = "NoKey" } } }
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing.Count == 1 && existing[0].Items.Count == 1
				&& existing[0].Items[0].Label == "NoKey";
			return Assert("MergerMissingKeyFallback", ok,
				$"expected 1 item, got {existing[0].Items.Count}");
		}

		static (string, bool, string) MergerTypeMismatchReplaces() {
			var existing = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { new LabelWidget { Key = "x", Label = "Old" } } }
			};
			var fresh = new List<DetailSection> {
				new DetailSection { Key = "s1", Header = "S1",
					Items = { new ButtonWidget { Key = "x", Label = "New" } } }
			};
			SectionMerger.Merge(existing, fresh);
			bool ok = existing[0].Items.Count == 1
				&& existing[0].Items[0] is ButtonWidget
				&& existing[0].Items[0].Label == "New";
			return Assert("MergerTypeMismatchReplaces", ok,
				$"expected ButtonWidget, got {existing[0].Items[0].GetType().Name}");
		}

		static (string, bool, string) MergerUpdateFromCopiesFields() {
			var oldW = new LabelWidget {
				Key = "k",
				Label = "Old",
				SuppressTooltip = false
			};
			var newW = new LabelWidget {
				Key = "k",
				Label = "New",
				SuppressTooltip = true
			};
			oldW.UpdateFrom(newW);
			bool ok = oldW.Label == "New" && oldW.SuppressTooltip;
			return Assert("MergerUpdateFromCopiesFields", ok,
				$"Label={oldW.Label}, SuppressTooltip={oldW.SuppressTooltip}");
		}

		// ========================================
		// FlowTracker tests
		// ========================================

		private static readonly BindingFlags FTFlags =
			BindingFlags.NonPublic | BindingFlags.Instance;

		/// <summary>
		/// Injects internal state into a FlowTracker for testing the
		/// read methods without needing ConduitFlow game objects.
		/// </summary>
		static FlowTracker MakeFlowTracker(int conduitCount, int samplesRecorded,
				int writePos, int[] buffer, Tag[] contentBuffer) {
			var tracker = new FlowTracker();
			var t = typeof(FlowTracker);
			t.GetField("_conduitCount", FTFlags).SetValue(tracker, conduitCount);
			t.GetField("_samplesRecorded", FTFlags).SetValue(tracker, samplesRecorded);
			t.GetField("_writePos", FTFlags).SetValue(tracker, writePos);
			t.GetField("_buffer", FTFlags).SetValue(tracker, buffer);
			t.GetField("_contentBuffer", FTFlags).SetValue(tracker, contentBuffer);
			return tracker;
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsUninitialized() {
			var tracker = new FlowTracker();
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(0, counts);
			bool ok = samples == 0
				&& counts[0] == 0 && counts[1] == 0 && counts[2] == 0
				&& counts[3] == 0 && counts[4] == 0;
			return Assert("FlowTrackerGetDirectionCountsUninitialized", ok,
				$"samples={samples}");
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsOutOfRange() {
			// 2 conduits, 1 sample — query index 5 (out of range)
			var buffer = new int[2 * FlowTracker.BufferSize];
			var tags = new Tag[2 * FlowTracker.BufferSize];
			var tracker = MakeFlowTracker(2, 1, 1, buffer, tags);
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(5, counts);
			bool ok = samples == 0;
			return Assert("FlowTrackerGetDirectionCountsOutOfRange", ok,
				$"samples={samples}, expected 0 for out-of-range index");
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsSingleSample() {
			// 1 conduit, 1 sample at slot 0 with DirUp
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirUp;
			var tracker = MakeFlowTracker(conduits, 1, 1, buffer, tags);
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(0, counts);
			bool ok = samples == 1 && counts[FlowTracker.DirUp] == 1
				&& counts[FlowTracker.DirNone] == 0;
			return Assert("FlowTrackerGetDirectionCountsSingleSample", ok,
				$"samples={samples}, up={counts[FlowTracker.DirUp]}");
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsPartialBuffer() {
			// 1 conduit, 5 samples (not yet wrapped). Slots 0-4 filled.
			// Pattern: Up, Down, Left, Right, Up
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirUp;
			buffer[1] = FlowTracker.DirDown;
			buffer[2] = FlowTracker.DirLeft;
			buffer[3] = FlowTracker.DirRight;
			buffer[4] = FlowTracker.DirUp;
			var tracker = MakeFlowTracker(conduits, 5, 5, buffer, tags);
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(0, counts);
			bool ok = samples == 5
				&& counts[FlowTracker.DirUp] == 2
				&& counts[FlowTracker.DirDown] == 1
				&& counts[FlowTracker.DirLeft] == 1
				&& counts[FlowTracker.DirRight] == 1;
			return Assert("FlowTrackerGetDirectionCountsPartialBuffer", ok,
				$"samples={samples}, up={counts[FlowTracker.DirUp]}, " +
				$"down={counts[FlowTracker.DirDown]}, " +
				$"left={counts[FlowTracker.DirLeft]}, " +
				$"right={counts[FlowTracker.DirRight]}");
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsWrappedBuffer() {
			// 1 conduit, buffer fully wrapped (samplesRecorded > BufferSize).
			// writePos=3 means oldest slot is 3, newest is 2.
			// Fill all 20 slots: slots 0-2 = DirLeft, slots 3-19 = DirRight.
			// Reading order starts at slot 3, so we expect 17 Right + 3 Left.
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			for (int i = 0; i < FlowTracker.BufferSize; i++)
				buffer[i] = i < 3 ? FlowTracker.DirLeft : FlowTracker.DirRight;
			// samplesRecorded=25 (> BufferSize), writePos=3
			var tracker = MakeFlowTracker(conduits, 25, 3, buffer, tags);
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(0, counts);
			bool ok = samples == FlowTracker.BufferSize
				&& counts[FlowTracker.DirRight] == 17
				&& counts[FlowTracker.DirLeft] == 3;
			return Assert("FlowTrackerGetDirectionCountsWrappedBuffer", ok,
				$"samples={samples}, right={counts[FlowTracker.DirRight]}, " +
				$"left={counts[FlowTracker.DirLeft]}");
		}

		static (string, bool, string) FlowTrackerGetDirectionCountsMultiConduit() {
			// 3 conduits, 2 samples. Verify correct per-conduit indexing.
			// Slot layout: [slot * conduitCount + conduitIdx]
			// Slot 0: conduit0=Up, conduit1=Down, conduit2=Left
			// Slot 1: conduit0=Right, conduit1=Up, conduit2=Down
			int conduits = 3;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			// Slot 0
			buffer[0 * conduits + 0] = FlowTracker.DirUp;
			buffer[0 * conduits + 1] = FlowTracker.DirDown;
			buffer[0 * conduits + 2] = FlowTracker.DirLeft;
			// Slot 1
			buffer[1 * conduits + 0] = FlowTracker.DirRight;
			buffer[1 * conduits + 1] = FlowTracker.DirUp;
			buffer[1 * conduits + 2] = FlowTracker.DirDown;
			var tracker = MakeFlowTracker(conduits, 2, 2, buffer, tags);

			var c0 = new int[5];
			tracker.GetDirectionCounts(0, c0);
			var c1 = new int[5];
			tracker.GetDirectionCounts(1, c1);
			var c2 = new int[5];
			tracker.GetDirectionCounts(2, c2);

			bool ok = c0[FlowTracker.DirUp] == 1 && c0[FlowTracker.DirRight] == 1
				&& c1[FlowTracker.DirDown] == 1 && c1[FlowTracker.DirUp] == 1
				&& c2[FlowTracker.DirLeft] == 1 && c2[FlowTracker.DirDown] == 1;
			return Assert("FlowTrackerGetDirectionCountsMultiConduit", ok,
				$"c0: up={c0[FlowTracker.DirUp]} right={c0[FlowTracker.DirRight]}, " +
				$"c1: down={c1[FlowTracker.DirDown]} up={c1[FlowTracker.DirUp]}, " +
				$"c2: left={c2[FlowTracker.DirLeft]} down={c2[FlowTracker.DirDown]}");
		}

		static (string, bool, string) FlowTrackerGetContentCountsSkipsDirNone() {
			// 1 conduit, 3 samples: DirNone, DirUp, DirNone.
			// GetContentDirectionCounts should only report the DirUp sample.
			int conduits = 1;
			var water = new Tag("Water");
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirNone;
			tags[0] = water;
			buffer[1] = FlowTracker.DirUp;
			tags[1] = water;
			buffer[2] = FlowTracker.DirNone;
			tags[2] = water;
			var tracker = MakeFlowTracker(conduits, 3, 3, buffer, tags);
			var counts = new Dictionary<Tag, int[]>();
			int samples = tracker.GetContentDirectionCounts(0, counts);
			bool hasWater = counts.TryGetValue(water, out int[] dirs);
			bool ok = samples == 3 && hasWater
				&& dirs[FlowTracker.DirUp] == 1
				&& dirs[FlowTracker.DirNone] == 0;
			return Assert("FlowTrackerGetContentCountsSkipsDirNone", ok,
				$"samples={samples}, hasWater={hasWater}, " +
				$"up={dirs?[FlowTracker.DirUp]}, none={dirs?[FlowTracker.DirNone]}");
		}

		static (string, bool, string) FlowTrackerGetContentCountsGroupsByContent() {
			// 1 conduit, 4 samples with two different contents.
			int conduits = 1;
			var water = new Tag("Water");
			var oxygen = new Tag("Oxygen");
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirUp; tags[0] = water;
			buffer[1] = FlowTracker.DirDown; tags[1] = oxygen;
			buffer[2] = FlowTracker.DirUp; tags[2] = water;
			buffer[3] = FlowTracker.DirLeft; tags[3] = oxygen;
			var tracker = MakeFlowTracker(conduits, 4, 4, buffer, tags);
			var counts = new Dictionary<Tag, int[]>();
			int samples = tracker.GetContentDirectionCounts(0, counts);
			bool hasWater = counts.TryGetValue(water, out int[] waterDirs);
			bool hasOxygen = counts.TryGetValue(oxygen, out int[] oxygenDirs);
			bool ok = samples == 4 && counts.Count == 2
				&& hasWater && waterDirs[FlowTracker.DirUp] == 2
				&& hasOxygen && oxygenDirs[FlowTracker.DirDown] == 1
				&& oxygenDirs[FlowTracker.DirLeft] == 1;
			return Assert("FlowTrackerGetContentCountsGroupsByContent", ok,
				$"samples={samples}, contents={counts.Count}, " +
				$"water.up={waterDirs?[FlowTracker.DirUp]}, " +
				$"oxygen.down={oxygenDirs?[FlowTracker.DirDown]}, " +
				$"oxygen.left={oxygenDirs?[FlowTracker.DirLeft]}");
		}

		static (string, bool, string) FlowTrackerGetContentCountsWrapped() {
			// 1 conduit, buffer wrapped. Verify content counts use correct
			// start slot and read the full ring.
			int conduits = 1;
			var water = new Tag("Water");
			var oxygen = new Tag("Oxygen");
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			// Fill all slots with DirUp/Water, except slot 0 = DirDown/Oxygen
			for (int i = 0; i < FlowTracker.BufferSize; i++) {
				buffer[i] = FlowTracker.DirUp;
				tags[i] = water;
			}
			buffer[0] = FlowTracker.DirDown;
			tags[0] = oxygen;
			// writePos=1 means slot 1 is oldest, slot 0 is newest
			var tracker = MakeFlowTracker(conduits, 30, 1, buffer, tags);
			var counts = new Dictionary<Tag, int[]>();
			int samples = tracker.GetContentDirectionCounts(0, counts);
			bool hasWater = counts.TryGetValue(water, out int[] waterDirs);
			bool hasOxygen = counts.TryGetValue(oxygen, out int[] oxygenDirs);
			bool ok = samples == FlowTracker.BufferSize
				&& hasWater && waterDirs[FlowTracker.DirUp] == 19
				&& hasOxygen && oxygenDirs[FlowTracker.DirDown] == 1;
			return Assert("FlowTrackerGetContentCountsWrapped", ok,
				$"samples={samples}, water.up={waterDirs?[FlowTracker.DirUp]}, " +
				$"oxygen.down={oxygenDirs?[FlowTracker.DirDown]}");
		}

		static (string, bool, string) FlowSpeechNamesFlowingContent() {
			// A conduit whose samples all carry the same content should
			// speak that content's name ahead of its direction share.
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirRight;
			tags[0] = new Tag("Cuprite");
			var tracker = MakeFlowTracker(conduits, 1, 1, buffer, tags);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: true,
				out bool moved);
			string expected = string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_ELEMENT_DIRECTIONS,
				TagManager.GetProperName(new Tag("Cuprite"), stripLink: true),
				string.Format(STRINGS.ONIACCESS.GLANCE.FLOW_DIRECTION_PERCENT,
					100, (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT));
			bool ok = text == expected && moved;
			return Assert("FlowSpeechNamesFlowingContent", ok,
				$"got \"{text}\", expected \"{expected}\"");
		}

		static (string, bool, string) FlowSpeechUnnamedContentKeepsDirection() {
			// Content that could not be identified still reports its
			// direction rather than dropping to "empty".
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirLeft;
			tags[0] = Tag.Invalid;
			var tracker = MakeFlowTracker(conduits, 1, 1, buffer, tags);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: true,
				out bool moved);
			string expected = string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_DIRECTION_PERCENT,
				100, (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT);
			bool ok = text == expected && moved;
			return Assert("FlowSpeechUnnamedContentKeepsDirection", ok,
				$"got \"{text}\", expected \"{expected}\"");
		}

		static (string, bool, string) FlowSpeechIdleConduitNotMoved() {
			// A full pipe whose samples saw nothing leave reads "not
			// flowing" and reports no movement, so the glance adds the
			// routed direction after it.
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			var tracker = MakeFlowTracker(conduits, 3, 3, buffer, tags);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: false,
				out bool moved);
			bool ok = text == (string)STRINGS.ONIACCESS.GLANCE.FLOW_NOT_FLOWING
				&& !moved;
			return Assert("FlowSpeechIdleConduitNotMoved", ok,
				$"got \"{text}\", moved={moved}");
		}

		static (string, bool, string) FlowRoutingFormatsDirectionList() {
			// Directions read in a fixed order, the last one joined with
			// "and", so a junction reads the same every time.
			int one = 1 << FlowTracker.DirRight;
			int three = (1 << FlowTracker.DirRight) | (1 << FlowTracker.DirDown)
				| (1 << FlowTracker.DirLeft);
			string right = STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT;
			string expectedOne = string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_WILL_FLOW, right);
			string expectedThree = string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_WILL_FLOW,
				string.Format(STRINGS.ONIACCESS.GLANCE.FLOW_DIRECTION_AND,
					(string)STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN + ", "
						+ STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT,
					right));
			string gotOne = FlowRouting.FormatWillFlow(one);
			string gotThree = FlowRouting.FormatWillFlow(three);
			string gotNone = FlowRouting.FormatWillFlow(0);
			bool ok = gotOne == expectedOne && gotThree == expectedThree
				&& gotNone == null;
			return Assert("FlowRoutingFormatsDirectionList", ok,
				$"one=\"{gotOne}\", three=\"{gotThree}\", none={gotNone ?? "null"}");
		}

		static (string, bool, string) FlowTrackerClearResetsState() {
			int conduits = 1;
			var buffer = new int[conduits * FlowTracker.BufferSize];
			var tags = new Tag[conduits * FlowTracker.BufferSize];
			buffer[0] = FlowTracker.DirUp;
			var tracker = MakeFlowTracker(conduits, 1, 1, buffer, tags);
			tracker.Clear();
			var counts = new int[5];
			int samples = tracker.GetDirectionCounts(0, counts);
			bool ok = samples == 0;
			return Assert("FlowTrackerClearResetsState", ok,
				$"samples={samples} after Clear, expected 0");
		}

	}
}

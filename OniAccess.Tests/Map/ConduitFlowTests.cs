using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.ConduitTracking;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>
	/// Offline tests for the conduit flow history and its words. The history
	/// is written the way the flow patches write it (one sample per step, one
	/// entry per conduit), without the game's flow objects.
	/// </summary>
	static class ConduitFlowTests {
		private static (string, bool, string) Assert(string name, bool ok, string detail)
			=> (name, ok, ok ? "OK" : detail);

		// One step's sample: every conduit's direction, and its content when given.
		private static void Sample(FlowTracker tracker, int[] dirs, Tag[] contents = null) {
			tracker.BeginSample(dirs.Length);
			for (int i = 0; i < dirs.Length; i++)
				tracker.SetSample(i, dirs[i], contents != null ? contents[i] : Tag.Invalid);
			tracker.EndSample();
		}

		// One conduit, one step.
		private static void Sample(FlowTracker tracker, int dir, Tag content = default(Tag)) {
			Sample(tracker, new[] { dir }, new[] { content });
		}

		// A conduit's directions, for samples whose content was not given.
		private static int DirectionCounts(FlowTracker tracker, int conduit, int[] counts) {
			var byContent = new Dictionary<Tag, int[]>();
			int samples = tracker.GetContentDirectionCounts(conduit, byContent);
			if (byContent.TryGetValue(Tag.Invalid, out int[] dirs)) dirs.CopyTo(counts, 0);
			return samples;
		}

		[Fact]
		private static (string, bool, string) FlowTrackerUninitialized() {
			var tracker = new FlowTracker();
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 0, counts);
			bool ok = samples == 0
				&& counts[0] == 0 && counts[1] == 0 && counts[2] == 0
				&& counts[3] == 0 && counts[4] == 0;
			return Assert("FlowTrackerUninitialized", ok,
				$"samples={samples}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerOutOfRange() {
			// 2 conduits, 1 sample: query index 5 (out of range)
			var tracker = new FlowTracker();
			Sample(tracker, new[] { FlowTracker.DirUp, FlowTracker.DirUp });
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 5, counts);
			bool ok = samples == 0;
			return Assert("FlowTrackerOutOfRange", ok,
				$"samples={samples}, expected 0 for out-of-range index");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerSingleSample() {
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirUp);
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 0, counts);
			bool ok = samples == 1 && counts[FlowTracker.DirUp] == 1
				&& counts[FlowTracker.DirNone] == 0;
			return Assert("FlowTrackerSingleSample", ok,
				$"samples={samples}, up={counts[FlowTracker.DirUp]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerPartialBuffer() {
			// 1 conduit, 5 samples (not yet wrapped): Up, Down, Left, Right, Up
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirUp);
			Sample(tracker, FlowTracker.DirDown);
			Sample(tracker, FlowTracker.DirLeft);
			Sample(tracker, FlowTracker.DirRight);
			Sample(tracker, FlowTracker.DirUp);
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 0, counts);
			bool ok = samples == 5
				&& counts[FlowTracker.DirUp] == 2
				&& counts[FlowTracker.DirDown] == 1
				&& counts[FlowTracker.DirLeft] == 1
				&& counts[FlowTracker.DirRight] == 1;
			return Assert("FlowTrackerPartialBuffer", ok,
				$"samples={samples}, up={counts[FlowTracker.DirUp]}, " +
				$"down={counts[FlowTracker.DirDown]}, " +
				$"left={counts[FlowTracker.DirLeft]}, " +
				$"right={counts[FlowTracker.DirRight]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerWrappedBuffer() {
			// 1 conduit, 25 samples: the first 5 (Up) are overwritten, so the
			// window holds 3 Left and 17 Right.
			var tracker = new FlowTracker();
			for (int i = 0; i < 25; i++)
				Sample(tracker, i < 5 ? FlowTracker.DirUp
					: i < 8 ? FlowTracker.DirLeft : FlowTracker.DirRight);
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 0, counts);
			bool ok = samples == FlowTracker.BufferSize
				&& counts[FlowTracker.DirRight] == 17
				&& counts[FlowTracker.DirLeft] == 3
				&& counts[FlowTracker.DirUp] == 0;
			return Assert("FlowTrackerWrappedBuffer", ok,
				$"samples={samples}, right={counts[FlowTracker.DirRight]}, " +
				$"left={counts[FlowTracker.DirLeft]}, up={counts[FlowTracker.DirUp]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerMultiConduit() {
			// 3 conduits, 2 samples. Verify correct per-conduit indexing.
			var tracker = new FlowTracker();
			Sample(tracker, new[] { FlowTracker.DirUp, FlowTracker.DirDown, FlowTracker.DirLeft });
			Sample(tracker, new[] { FlowTracker.DirRight, FlowTracker.DirUp, FlowTracker.DirDown });

			var c0 = new int[5];
			DirectionCounts(tracker, 0, c0);
			var c1 = new int[5];
			DirectionCounts(tracker, 1, c1);
			var c2 = new int[5];
			DirectionCounts(tracker, 2, c2);

			bool ok = c0[FlowTracker.DirUp] == 1 && c0[FlowTracker.DirRight] == 1
				&& c1[FlowTracker.DirDown] == 1 && c1[FlowTracker.DirUp] == 1
				&& c2[FlowTracker.DirLeft] == 1 && c2[FlowTracker.DirDown] == 1;
			return Assert("FlowTrackerMultiConduit", ok,
				$"c0: up={c0[FlowTracker.DirUp]} right={c0[FlowTracker.DirRight]}, " +
				$"c1: down={c1[FlowTracker.DirDown]} up={c1[FlowTracker.DirUp]}, " +
				$"c2: left={c2[FlowTracker.DirLeft]} down={c2[FlowTracker.DirDown]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerConduitCountChangeStartsAfresh() {
			// The game renumbers its conduits when their number changes, so a
			// sample of another size must not be read against the old ones.
			var tracker = new FlowTracker();
			Sample(tracker, new[] { FlowTracker.DirUp, FlowTracker.DirUp });
			Sample(tracker, new[] { FlowTracker.DirUp, FlowTracker.DirUp });
			Sample(tracker, new[] { FlowTracker.DirLeft, FlowTracker.DirRight, FlowTracker.DirDown });
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 1, counts);
			bool ok = samples == 1 && counts[FlowTracker.DirRight] == 1
				&& counts[FlowTracker.DirUp] == 0;
			return Assert("FlowTrackerConduitCountChangeStartsAfresh", ok,
				$"samples={samples}, right={counts[FlowTracker.DirRight]}, up={counts[FlowTracker.DirUp]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerGetContentCountsSkipsDirNone() {
			// 1 conduit, 3 samples: DirNone, DirUp, DirNone.
			// GetContentDirectionCounts should only report the DirUp sample.
			var water = new Tag("Water");
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirNone, water);
			Sample(tracker, FlowTracker.DirUp, water);
			Sample(tracker, FlowTracker.DirNone, water);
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

		[Fact]
		private static (string, bool, string) FlowTrackerGetContentCountsGroupsByContent() {
			// 1 conduit, 4 samples with two different contents.
			var water = new Tag("Water");
			var oxygen = new Tag("Oxygen");
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirUp, water);
			Sample(tracker, FlowTracker.DirDown, oxygen);
			Sample(tracker, FlowTracker.DirUp, water);
			Sample(tracker, FlowTracker.DirLeft, oxygen);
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

		[Fact]
		private static (string, bool, string) FlowTrackerGetContentCountsWrapped() {
			// 1 conduit, 30 samples. The first 10 (Left/Oxygen) are
			// overwritten; the window holds 19 Up/Water and 1 Down/Oxygen.
			var water = new Tag("Water");
			var oxygen = new Tag("Oxygen");
			var tracker = new FlowTracker();
			for (int i = 0; i < 30; i++) {
				if (i < 10) Sample(tracker, FlowTracker.DirLeft, oxygen);
				else if (i == 20) Sample(tracker, FlowTracker.DirDown, oxygen);
				else Sample(tracker, FlowTracker.DirUp, water);
			}
			var counts = new Dictionary<Tag, int[]>();
			int samples = tracker.GetContentDirectionCounts(0, counts);
			bool hasWater = counts.TryGetValue(water, out int[] waterDirs);
			bool hasOxygen = counts.TryGetValue(oxygen, out int[] oxygenDirs);
			bool ok = samples == FlowTracker.BufferSize
				&& hasWater && waterDirs[FlowTracker.DirUp] == 19
				&& hasOxygen && oxygenDirs[FlowTracker.DirDown] == 1
				&& oxygenDirs[FlowTracker.DirLeft] == 0;
			return Assert("FlowTrackerGetContentCountsWrapped", ok,
				$"samples={samples}, water.up={waterDirs?[FlowTracker.DirUp]}, " +
				$"oxygen.down={oxygenDirs?[FlowTracker.DirDown]}, " +
				$"oxygen.left={oxygenDirs?[FlowTracker.DirLeft]}");
		}

		[Fact]
		private static (string, bool, string) FlowTrackerClearResetsState() {
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirUp);
			tracker.Clear();
			var counts = new int[5];
			int samples = DirectionCounts(tracker, 0, counts);
			bool ok = samples == 0;
			return Assert("FlowTrackerClearResetsState", ok,
				$"samples={samples} after Clear, expected 0");
		}

		[Fact]
		private static (string, bool, string) FlowSpeechNamesFlowingContent() {
			// A conduit whose samples all carry the same content should
			// speak that content's name ahead of its direction share.
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirRight, new Tag("Cuprite"));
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

		[Fact]
		private static (string, bool, string) FlowSpeechOrdersByShare() {
			// The content that moved most is read first, and each content's
			// directions from the largest share down, as shares of every
			// sample in the window.
			var water = new Tag("Water");
			var oxygen = new Tag("Oxygen");
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirUp, oxygen);
			Sample(tracker, FlowTracker.DirLeft, water);
			Sample(tracker, FlowTracker.DirRight, water);
			Sample(tracker, FlowTracker.DirRight, water);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: false,
				out bool moved);
			string Share(int percent, LocString direction) => string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_DIRECTION_PERCENT, percent, (string)direction);
			string expected = string.Format(
					STRINGS.ONIACCESS.GLANCE.FLOW_ELEMENT_DIRECTIONS,
					TagManager.GetProperName(water, stripLink: true),
					Share(50, STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT) + " "
						+ Share(25, STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT))
				+ ", " + string.Format(
					STRINGS.ONIACCESS.GLANCE.FLOW_ELEMENT_DIRECTIONS,
					TagManager.GetProperName(oxygen, stripLink: true),
					Share(25, STRINGS.ONIACCESS.SCANNER.DIRECTION_UP));
			bool ok = text == expected && moved;
			return Assert("FlowSpeechOrdersByShare", ok,
				$"got \"{text}\", expected \"{expected}\"");
		}

		[Fact]
		private static (string, bool, string) FlowSpeechUnnamedContentKeepsDirection() {
			// Content that could not be identified still reports its
			// direction rather than dropping to "empty".
			var tracker = new FlowTracker();
			Sample(tracker, FlowTracker.DirLeft, Tag.Invalid);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: true,
				out bool moved);
			string expected = string.Format(
				STRINGS.ONIACCESS.GLANCE.FLOW_DIRECTION_PERCENT,
				100, (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT);
			bool ok = text == expected && moved;
			return Assert("FlowSpeechUnnamedContentKeepsDirection", ok,
				$"got \"{text}\", expected \"{expected}\"");
		}

		[Fact]
		private static (string, bool, string) FlowSpeechIdleConduitNotMoved() {
			// A full pipe whose samples saw nothing leave reads "not
			// flowing" and reports no movement, so the readout adds the
			// routed direction after it.
			var tracker = new FlowTracker();
			for (int i = 0; i < 3; i++)
				Sample(tracker, FlowTracker.DirNone, Tag.Invalid);
			string text = FlowSpeech.Format(tracker, 0, currentlyEmpty: false,
				out bool moved);
			bool ok = text == (string)STRINGS.ONIACCESS.GLANCE.FLOW_NOT_FLOWING
				&& !moved;
			return Assert("FlowSpeechIdleConduitNotMoved", ok,
				$"got \"{text}\", moved={moved}");
		}

		[Fact]
		private static (string, bool, string) FlowRoutingFormatsDirectionList() {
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

		[Fact]
		private static (string, bool, string) FlowConflictOnlyOnPipes() {
			// The game tests Flow Conflict on liquid and gas pipes only. A
			// network without the test answers false without asking the game
			// for a flow it does not have (there is no game here to ask).
			bool conveyor = FlowRouting.IsFlowConflict(UtilityNetworks.Conveyor, 0);
			bool power = FlowRouting.IsFlowConflict(UtilityNetworks.Power, 0);
			bool automation = FlowRouting.IsFlowConflict(UtilityNetworks.Automation, 0);
			bool ok = !conveyor && !power && !automation;
			return Assert("FlowConflictOnlyOnPipes", ok,
				$"conveyor={conveyor}, power={power}, automation={automation}");
		}
	}
}

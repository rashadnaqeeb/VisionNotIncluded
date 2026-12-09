using System.Collections.Generic;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	// Left and Right on a value: the direction and one of four step sizes reach the node.
	public class AdjustStepTests {
		private static ControlId Id(string key) => ControlId.Structural(key);

		private static KeyGraph One(NodeVtable vtable)
			=> new KeyGraph(() => new GraphBuilder().AddItem(Id("value"), vtable).Build(), new GraphState());

		private static NodeVtable Value(System.Action<int, AdjustStep> onAdjust) => new NodeVtable {
			Announcements = new[] { NodeAnnouncement.Static("Value") },
			OnAdjust = onAdjust,
		};

		[Theory]
		[InlineData(-1, AdjustStep.Small)]
		[InlineData(1, AdjustStep.Medium)]
		[InlineData(-1, AdjustStep.Large)]
		[InlineData(1, AdjustStep.Huge)]
		public void TheHandlerGetsTheDirectionAndTheSize(int sign, AdjustStep step) {
			int gotSign = 0;
			AdjustStep? gotStep = null;
			var g = One(Value((s, size) => { gotSign = s; gotStep = size; }));

			Assert.True(g.TryAdjust(sign, step));
			Assert.Equal(sign, gotSign);
			Assert.Equal<AdjustStep?>(step, gotStep);
		}

		[Fact]
		public void TheSizesRunFromSmallestToLargest() {
			// The navigator maps no modifier, Shift, Ctrl and Ctrl+Shift onto them in this order.
			Assert.True(AdjustStep.Small < AdjustStep.Medium);
			Assert.True(AdjustStep.Medium < AdjustStep.Large);
			Assert.True(AdjustStep.Large < AdjustStep.Huge);
		}

		[Fact]
		public void ATwoSizeNodeTakesOnlyTheSmallestAsFine() {
			var calls = new List<string>();
			var g = One(Value(Adjust.TwoSizes((sign, large) => calls.Add(sign + (large ? " coarse" : " fine")))));

			g.TryAdjust(1, AdjustStep.Small);
			g.TryAdjust(-1, AdjustStep.Medium);
			g.TryAdjust(1, AdjustStep.Large);
			g.TryAdjust(-1, AdjustStep.Huge);
			Assert.Equal("1 fine, -1 coarse, 1 coarse, -1 coarse", string.Join(", ", calls));
		}

		[Fact]
		public void AOneSizeNodeStepsTheSameAtEverySize() {
			int total = 0;
			var g = One(Value(Adjust.OneSize(sign => total += sign)));

			g.TryAdjust(1, AdjustStep.Small);
			g.TryAdjust(1, AdjustStep.Huge);
			g.TryAdjust(-1, AdjustStep.Medium);
			Assert.Equal(1, total);
		}

		[Fact]
		public void ANodeWithNoAdjustLeavesTheArrowsToNavigation() {
			var plain = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static("Plain") } };
			var g = One(plain);

			Assert.False(g.TryAdjust(1, AdjustStep.Small));
			Assert.False(KeyGraph.ArrowsAdjust(g.CurrentNode));
			Assert.True(KeyGraph.ArrowsAdjust(new GraphNode { Id = Id("v"), Vtable = Value((s, size) => { }) }));
		}
	}
}

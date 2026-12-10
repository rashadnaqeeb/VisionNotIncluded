using System.Collections.Generic;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	public class LiveWatchTests {
		private sealed class Control {
			public bool Enabled = true;
			public string Value = "off";
			public GraphNode Node;
		}

		// A control shaped like the real factories' output: label, live value, live enabled part.
		private static Control Make(string id = "quit") {
			var c = new Control();
			c.Node = new GraphNode {
				Id = ControlId.Structural(id),
				Vtable = new NodeVtable {
					Announcements = new List<NodeAnnouncement> {
						new NodeAnnouncement(() => "Quit", kind: AnnouncementKinds.Label),
						new NodeAnnouncement(() => c.Value, live: true, kind: AnnouncementKinds.Value),
						new NodeAnnouncement(() => c.Enabled ? null : "disabled", live: true, kind: AnnouncementKinds.Enabled),
					},
				},
			};
			return c;
		}

		[Fact]
		public void FirstPollIsASilentBaseline() {
			var c = Make();
			var watch = new LiveWatch();
			Assert.Null(watch.Poll(c.Node, 0f));
			Assert.Null(watch.Poll(c.Node, 0.1f));
		}

		[Fact]
		public void AChangedLivePartIsSpokenOnce() {
			var c = Make();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Value = "on";
			Assert.Equal<IEnumerable<string>>(new[] { "on" }, watch.Poll(c.Node, 0.1f));
			Assert.Null(watch.Poll(c.Node, 0.2f));
		}

		[Fact]
		public void GoingDisabledUnderFocusIsSpoken() {
			var c = Make();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Enabled = false;
			Assert.Equal<IEnumerable<string>>(new[] { "disabled" }, watch.Poll(c.Node, 0.1f));
		}

		[Fact]
		public void APartGoingBlankReadsTheLineAsItIsNow() {
			var c = Make();
			c.Enabled = false;
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Enabled = true; // available again: the "disabled" part has no words now
			Assert.Equal<IEnumerable<string>>(new[] { "Quit, off" }, watch.Poll(c.Node, 0.1f));
			Assert.Null(watch.Poll(c.Node, 0.2f));
		}

		[Fact]
		public void TheLineReadAfterAPartGoesBlankIsReadAsALandingReadsIt() {
			var c = Make();
			c.Enabled = false;
			var parts = new List<NodeAnnouncement>(c.Node.Vtable.Announcements) {
				new NodeAnnouncement(() => "Ends the game.", kind: AnnouncementKinds.Tooltip),
			};
			c.Node.Vtable = new NodeVtable { Announcements = parts };
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Enabled = true;
			Assert.Equal<IEnumerable<string>>(new[] { GraphAnnouncer.LeafText(c.Node) }, watch.Poll(c.Node, 0.1f));
			Assert.Equal("Quit, off, Ends the game", GraphAnnouncer.LeafText(c.Node));
		}

		[Fact]
		public void AControlMadeAnewWithTheSameValueIsSilent() {
			var c = Make();
			c.Node.Vtable.Target = new object();
			c.Value = "10000 Germs";
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			// The game makes the control again: for one frame it shows its prefab's text.
			c.Node.Vtable.Target = new object();
			c.Value = "45699.";
			Assert.Null(watch.Poll(c.Node, 0.1f));
			c.Value = "10000 Germs";
			Assert.Null(watch.Poll(c.Node, 0.2f));
		}

		[Fact]
		public void AControlMadeAnewWithAnotherValueSaysItOnce() {
			var c = Make();
			c.Node.Vtable.Target = new object();
			c.Value = "10000 Germs";
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Node.Vtable.Target = new object();
			c.Value = "45699.";
			Assert.Null(watch.Poll(c.Node, 0.1f));
			c.Value = "20000 Germs";
			Assert.Equal<IEnumerable<string>>(new[] { "20000 Germs" }, watch.Poll(c.Node, 0.2f));
			Assert.Null(watch.Poll(c.Node, 0.3f));
		}

		[Fact]
		public void AControlAPressMadeAnewIsTakenAsTheAnswerReadIt() {
			var c = Make();
			c.Node.Vtable.Target = new object();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Node.Vtable.Target = new object();
			c.Value = "on";
			Assert.Null(watch.Poll(c.Node, 0.1f, answered: true));
			Assert.Null(watch.Poll(c.Node, 0.2f));
		}

		[Fact]
		public void MovingToAnotherNodeBaselinesInSilence() {
			var a = Make("a");
			var b = Make("b");
			b.Value = "on";
			var watch = new LiveWatch();
			watch.Poll(a.Node, 0f);
			Assert.Null(watch.Poll(b.Node, 0.1f));
		}

		[Fact]
		public void ANodeThatChangesShapeIsReadAgainAsAWhole() {
			// A button under the focus becomes a plain line: fewer parts, same identity.
			var c = Make();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Node.Vtable = new NodeVtable {
				Announcements = new List<NodeAnnouncement> { new NodeAnnouncement(() => "Quitting", kind: AnnouncementKinds.Label) },
			};
			Assert.Equal<IEnumerable<string>>(new[] { "Quitting" }, watch.Poll(c.Node, 0.1f));
			Assert.Null(watch.Poll(c.Node, 0.2f));
		}

		[Fact]
		public void ANodeThatGainsASilentPartSaysNothing() {
			var c = Make();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			var parts = new List<NodeAnnouncement>(c.Node.Vtable.Announcements) { new NodeAnnouncement(() => null, live: true) };
			c.Node.Vtable = new NodeVtable { Announcements = parts };
			Assert.Null(watch.Poll(c.Node, 0.1f));
		}

		[Fact]
		public void RebaselineSwallowsTheChangeJustSpoken() {
			var c = Make();
			var watch = new LiveWatch();
			watch.Poll(c.Node, 0f);
			c.Value = "on";
			watch.Rebaseline();
			Assert.Null(watch.Poll(c.Node, 0.1f));
		}
	}
}

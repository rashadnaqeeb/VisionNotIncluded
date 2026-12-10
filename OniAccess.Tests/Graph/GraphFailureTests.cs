using System;
using System.Collections.Generic;

using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	/// <summary>Containment: a duplicate id or a throwing label costs one control, never the screen,
	/// and every such fault reaches the error hook.</summary>
	public class GraphFailureTests: IDisposable {
		private static NodeVtable Vt(string label) => new NodeVtable { Announcements = new[] { NodeAnnouncement.Static(label) } };
		private static ControlId Id(string key) => ControlId.Structural(key);

		private readonly List<string> _reports = new List<string>();
		private readonly Action<string> _hookBefore = GraphErrors.OnError;

		public GraphFailureTests() {
			GraphErrors.Reset();
			GraphErrors.OnError = _reports.Add;
		}

		public void Dispose() {
			GraphErrors.OnError = _hookBefore;
			GraphErrors.Reset();
		}

		// Run a body and return what it reported.
		private List<string> CaptureErrors(System.Action body) {
			_reports.Clear();
			body();
			return new List<string>(_reports);
		}

		[Fact]
		public void DuplicateIdsAreNumberedInDeclarationOrder() {
			GraphRender render = null;
			var reports = CaptureErrors(() => {
				render = new GraphBuilder()
					.AddItem(Id("a"), Vt("First"))
					.AddItem(Id("a"), Vt("Second"))
					.AddItem(Id("a"), Vt("Third"))
					.AddItem(Id("b"), Vt("Other"))
					.Build();
			});

			Assert.Equal(4, render.Order.Count);
			Assert.Equal(Id("a"), render.Order[0].Id);
			Assert.Equal(Id("a").WithOrdinal(2), render.Order[1].Id);
			Assert.Equal(Id("a").WithOrdinal(3), render.Order[2].Id);
			Assert.Equal("a#2", render.Order[1].Id.StructuralKey.ToString());
			// The numbered nodes are wired like any other.
			Assert.Equal(Id("a").WithOrdinal(2), render.Nodes[Id("a")].Transitions[GraphDir.Down].Destination);
			Assert.Equal(Id("b"), render.Nodes[Id("a").WithOrdinal(3)].Transitions[GraphDir.Down].Destination);
			// One report per colliding id per build, however many times it repeats.
			Assert.Single(reports);
			Assert.Contains("a", reports[0]);
		}

		[Fact]
		public void DuplicateNumberingIsStableAcrossRebuilds() {
			GraphRender Build() => new GraphBuilder()
				.AddItem(Id("x"), Vt("One"))
				.AddItem(Id("x"), Vt("Two"))
				.Build();

			var state = new GraphState();
			var g = new KeyGraph(Build, state);
			CaptureErrors(() => {
				Assert.True(g.Rerender());
				Assert.True(g.Focus(Id("x").WithOrdinal(2)));
				Assert.True(g.Rerender());
			});
			Assert.Equal(Id("x").WithOrdinal(2), state.CurKey);
		}

		[Fact]
		public void NumberedKeyNeverEqualsADeclaredString() {
			var render = new GraphBuilder()
				.AddItem(Id("a"), Vt("A"))
				.AddItem(Id("a#2"), Vt("Literal"))
				.AddItem(Id("a"), Vt("Duplicate"))
				.Build();
			Assert.Equal(3, render.Nodes.Count);
			Assert.Equal("Literal", GraphAnnouncer.LeafText(render.Nodes[Id("a#2")]));
			Assert.Equal("Duplicate", GraphAnnouncer.LeafText(render.Nodes[Id("a").WithOrdinal(2)]));
		}

		[Fact]
		public void DuplicateGroupHeaderExpandsByItsNumberedId() {
			var expanded = new HashSet<ControlId> { Id("g").WithOrdinal(2) };
			var render = new GraphBuilder(expanded)
				.BeginGroup(Id("g"), Vt("Group one")).AddItem(Id("c1"), Vt("Hidden")).EndGroup()
				.BeginGroup(Id("g"), Vt("Group two")).AddItem(Id("c2"), Vt("Shown")).EndGroup()
				.Build();

			Assert.False(render.Nodes.ContainsKey(Id("c1")));
			Assert.True(render.Nodes.ContainsKey(Id("c2")));
			Assert.True(render.Nodes[Id("g").WithOrdinal(2)].Expanded);
		}

		[Fact]
		public void ThrowingPartIsSkippedAndReported() {
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable {
					Announcements = new[] {
						NodeAnnouncement.Static("Woodcutters' camp"),
						new NodeAnnouncement(() => throw new InvalidOperationException("gone")),
						NodeAnnouncement.Static("idle"),
					},
				},
			};

			string text = null;
			var reports = CaptureErrors(() => text = GraphAnnouncer.LeafText(node));
			Assert.Equal("Woodcutters' camp, idle", text);
			Assert.Single(reports);
			Assert.Contains("gone", reports[0]);
		}

		[Fact]
		public void ThrowingLabelReadsAsEmpty() {
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable { Announcements = new[] { new NodeAnnouncement(() => throw new Exception("x")) } },
			};
			CaptureErrors(() => {
				Assert.Null(GraphAnnouncer.FirstPartText(node));
				Assert.Null(GraphAnnouncer.Compose(null, node));
			});
		}

		[Fact]
		public void TheSameFaultIsReportedOnceAndAgainAfterAReset() {
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable { Announcements = new[] { new NodeAnnouncement(() => throw new InvalidOperationException("gone")) } },
			};
			GraphAnnouncer.LeafText(node);
			GraphAnnouncer.LeafText(node);
			Assert.Single(_reports);

			GraphErrors.Reset();
			GraphAnnouncer.LeafText(node);
			Assert.Equal(2, _reports.Count);
		}

		[Fact]
		public void ADuplicateDeclaredOnEveryRenderIsReportedOnce() {
			for (int render = 0; render < 3; render++)
				new GraphBuilder().AddItem(Id("a"), Vt("A")).AddItem(Id("a"), Vt("B")).Build();
			Assert.Single(_reports);
		}

		[Fact]
		public void TwoFaultsInOnePlaceAreToldApart() {
			string message = "first";
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable { Announcements = new[] { new NodeAnnouncement(() => throw new InvalidOperationException(message)) } },
			};
			GraphAnnouncer.LeafText(node);
			message = "second";
			GraphAnnouncer.LeafText(node);
			Assert.Equal(2, _reports.Count);
			Assert.Contains("second", _reports[1]);
		}

		[Fact]
		public void WithNoHookAFaultThrows() {
			GraphErrors.OnError = null;
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable { Announcements = new[] { new NodeAnnouncement(() => throw new InvalidOperationException("gone")) } },
			};
			var thrown = Assert.Throws<InvalidOperationException>(() => GraphAnnouncer.LeafText(node));
			Assert.Equal("gone", thrown.InnerException.Message);
			Assert.Throws<InvalidOperationException>(() => new GraphBuilder().AddItem(Id("a"), Vt("A")).AddItem(Id("a"), Vt("B")));
		}

		[Fact]
		public void AThrowingControlTypeCostsOnlyItsCommonParts() {
			var type = new ControlType { Key = "broken", Common = () => throw new InvalidOperationException("no role") };
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static("Label") }, ControlType = type },
			};
			Assert.Equal("Label", GraphAnnouncer.LeafText(node));
			Assert.Single(_reports);
			Assert.Contains("broken", _reports[0]);
		}

		[Fact]
		public void AThrowingSelectedPartOrLandingHintCountsAsNotSet() {
			var broken = new NodeVtable {
				Announcements = new[] {
					NodeAnnouncement.Static("Broken"),
					new NodeAnnouncement(() => throw new InvalidOperationException("selected"), kind: AnnouncementKinds.Selected),
				},
				LandHere = () => throw new InvalidOperationException("hint"),
			};
			var picked = new NodeVtable {
				Announcements = new[] {
					NodeAnnouncement.Static("Picked"),
					new NodeAnnouncement(() => "selected", kind: AnnouncementKinds.Selected),
				},
			};
			var render = new GraphBuilder().AddItem(Id("broken"), broken).AddItem(Id("picked"), picked).Build();

			Assert.Equal(Id("picked"), KeyGraph.SelectedNodeInStop(render, render.Order[0].StopKey).Id);
			Assert.Equal(2, _reports.Count);
			Assert.Contains("hint", _reports[0]);
			Assert.Contains("selected", _reports[1]);
		}

		[Fact]
		public void AThrowingLivePartIsReportedByTheWatch() {
			bool broken = false;
			var node = new GraphNode {
				Id = Id("n"),
				Vtable = new NodeVtable {
					Announcements = new[] {
						NodeAnnouncement.Static("Valve"),
						new NodeAnnouncement(() => broken ? throw new InvalidOperationException("flow") : "open", live: true),
					},
				},
			};
			var watch = new LiveWatch();
			watch.Poll(node, 0f);
			broken = true;
			// The part reads as blank: the line is read as it is now, and the failure reported.
			Assert.Equal<IEnumerable<string>>(new[] { "Valve" }, watch.Poll(node, 0.1f));
			Assert.Single(_reports);
			Assert.Contains("flow", _reports[0]);
		}
	}
}

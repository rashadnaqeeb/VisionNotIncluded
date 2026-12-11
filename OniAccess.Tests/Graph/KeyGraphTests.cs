using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	public class KeyGraphTests {
		private static NodeVtable Vt(string label) => new NodeVtable { Announcements = new[] { NodeAnnouncement.Static(label) } };
		private static ControlId Id(string key) => ControlId.Structural(key);

		private static KeyGraph Menu(GraphState state, params string[] items)
			=> new KeyGraph(() => {
				var b = new GraphBuilder();
				foreach (var i in items) b.AddItem(Id(i), Vt(i));
				return b.Build();
			}, state);

		[Fact]
		public void FirstRenderLandsOnStart() {
			var state = new GraphState();
			var g = Menu(state, "a", "b");
			Assert.True(g.Rerender());
			Assert.Equal(Id("a"), state.CurKey);
		}

		[Fact]
		public void NodesSharingOneReferenceKeepTheirOwnFocus() {
			// A recipe's header, priority and limit lines are all made from the recipe object.
			var recipe = new object();
			var state = new GraphState();
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				b.AddItem(ControlId.Referenced(recipe, "recipe:header"), Vt("Planks"));
				b.AddItem(ControlId.Referenced(recipe, "recipe:priority"), Vt("Priority"));
				b.AddItem(ControlId.Referenced(recipe, "recipe:limit"), Vt("Limit"));
				return b.Build();
			}, state);
			g.Rerender();
			Assert.True(g.Focus(ControlId.Structural("recipe:limit")));
			g.Rerender();
			g.Rerender();
			Assert.Equal(ControlId.Structural("recipe:limit"), state.CurKey);
		}

		[Fact]
		public void AReferenceStillFollowsAnObjectWhoseKeyChanged() {
			var row = new object();
			string key = "row:1";
			var state = new GraphState();
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				b.AddItem(Id("first"), Vt("First"));
				b.AddItem(ControlId.Referenced(row, key), Vt("Row"));
				return b.Build();
			}, state);
			g.Rerender();
			Assert.True(g.Focus(ControlId.Structural("row:1")));
			key = "row:7"; // the row moved
			g.Rerender();
			Assert.Equal(ControlId.Structural("row:7"), state.CurKey);
		}

		[Fact]
		public void AGroupWhoseFirstContentIsALabelledBlockStillOpens() {
			var state = new GraphState();
			var g = new KeyGraph(() => {
				var b = new GraphBuilder(state.OpenGroups);
				b.BeginGroup(Id("group"), Vt("Species"));
				b.PushContext("Humans");
				b.AddItem(Id("child"), Vt("Biscuits"));
				b.PopContext();
				b.EndGroup();
				return b.Build();
			}, state);
			g.Rerender();
			Assert.Equal(KeyGraph.SubmenuMove.Descended, g.EnterSubmenu().Kind); // not "empty"
			Assert.Equal(Id("child"), state.CurKey);
		}

		[Fact]
		public void AVanishedLineLandsOnTheNextLineOfItsStop() {
			// "Return 12 Ale" is pressed and its line goes: focus belongs on "Return 16 Wine", not
			// on the tab strip before the section.
			var goods = new System.Collections.Generic.List<string> { "ale", "wine" };
			var state = new GraphState();
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				b.BeginStop("tabs");
				b.AddItem(Id("tab"), Vt("Storage"));
				b.BeginStop("storage");
				foreach (var good in goods) b.AddItem(Id(good), Vt(good));
				b.BeginStop("after");
				b.AddItem(Id("after"), Vt("After"));
				return b.Build();
			}, state);
			g.Rerender();
			Assert.True(g.Focus(Id("ale")));
			goods.Remove("ale");
			g.Rerender();
			Assert.Equal(Id("wine"), state.CurKey);

			goods.Add("mead"); // wine, mead: the last line goes, focus steps back within the stop
			g.Rerender();
			Assert.True(g.Focus(Id("mead")));
			goods.Remove("mead");
			g.Rerender();
			Assert.Equal(Id("wine"), state.CurKey);

			goods.Clear(); // the stop is empty: only then does focus leave it, backward
			g.Rerender();
			Assert.Equal(Id("tab"), state.CurKey);
		}

		[Fact]
		public void WhenTheLastLineGoesFocusLandsOnWhatTheStopShowsInstead() {
			// The last good is returned and the section now shows an "empty" line that was not
			// there before: focus belongs on it, not on the tab strip.
			var goods = new System.Collections.Generic.List<string> { "wine" };
			var state = new GraphState();
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				b.BeginStop("tabs");
				b.AddItem(Id("tab"), Vt("Storage"));
				b.BeginStop("storage");
				foreach (var good in goods) b.AddItem(Id(good), Vt(good));
				if (goods.Count == 0) b.AddItem(Id("empty"), Vt("Empty"));
				return b.Build();
			}, state);
			g.Rerender();
			Assert.True(g.Focus(Id("wine")));
			goods.Clear();
			g.Rerender();
			Assert.Equal(Id("empty"), state.CurKey);
		}

		[Fact]
		public void MoveStepsAndStopsAtEdges() {
			var state = new GraphState();
			var g = Menu(state, "a", "b");

			var r = g.Move(GraphDir.Down);
			Assert.True(r.Moved);
			Assert.Equal(Id("b"), r.To.Id);

			r = g.Move(GraphDir.Down); // at the end
			Assert.False(r.Moved);
			Assert.Equal(Id("b"), r.To.Id);
			Assert.Same(r.From, r.To);
		}

		[Fact]
		public void MoveToEdgeGoesAllTheWay() {
			var state = new GraphState();
			var g = Menu(state, "a", "b", "c", "d");
			var r = g.MoveToEdge(GraphDir.Down);
			Assert.True(r.Moved);
			Assert.Equal(Id("d"), r.To.Id);
		}

		[Fact]
		public void TransitionLabelIsReported() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddNode(Id("a"), Vt("A")).AddNode(Id("b"), Vt("B"))
				.Connect(Id("a"), GraphDir.Right, Id("b"), "lane change")
				.Build(), state);

			var r = g.Move(GraphDir.Right);
			Assert.True(r.Moved);
			Assert.Equal("lane change", r.TransitionLabel);
		}

		[Fact]
		public void ReconcileTier2FollowsStructuralKeyAcrossRebuilds() {
			var state = new GraphState();
			int generation = 0;
			var g = new KeyGraph(() => {
				generation++; // fresh vtables/nodes each render: only the structural keys repeat
				return new GraphBuilder()
					.AddItem(Id("a"), Vt("A" + generation))
					.AddItem(Id("b"), Vt("B" + generation))
					.Build();
			}, state);

			g.Move(GraphDir.Down);
			Assert.Equal(Id("b"), state.CurKey);
			Assert.True(g.Rerender()); // a whole new render
			Assert.Equal(Id("b"), state.CurKey);
		}

		[Fact]
		public void VanishedTopRowLandsOnItsOwnListsNextRow() {
			// Two Tab-stop lists (two storage lists). Taking the TOP row of the second
			// list must land on that list's next row: not walk backward into the first list's
			// last row, as if Shift+Tab had been pressed. Rows carry a landing group.
			var state = new GraphState();
			bool taken = false;
			NodeVtable Row(string label, string group) { var v = Vt(label); v.LandGroup = group; return v; }
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				b.BeginStop("src0");
				b.AddItem(Id("s0:a"), Row("wood", "src0"));
				b.AddItem(Id("s0:b"), Row("clay", "src0"));
				b.BeginStop("src1");
				if (!taken) b.AddItem(Id("s1:a"), Row("planks", "src1"));
				b.AddItem(Id("s1:b"), Row("bricks", "src1"));
				b.AddItem(Id("s1:c"), Row("fabric", "src1"));
				return b.Build();
			}, state);

			Assert.True(g.Rerender());
			g.Focus(Id("s1:a")); // the second list's top row
			Assert.Equal(Id("s1:a"), state.CurKey);

			taken = true; // the top row is used up and vanishes
			Assert.True(g.Rerender());
			Assert.Equal(Id("s1:b"), state.CurKey); // its own list's next row
		}

		[Fact]
		public void ReconcileTier1FollowsAMovedObject() {
			var state = new GraphState();
			var thing = new object(); // the backing domain object
			int slot = 1;             // its structural position, which will change

			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(ControlId.Structural("header"), Vt("Header"))
				.AddItem(ControlId.Referenced(thing, "slot" + slot), Vt("Thing"))
				.Build(), state);

			g.Move(GraphDir.Down); // focus the thing (at slot1)
			Assert.Equal("slot1", state.CurKey.StructuralKey);

			slot = 2; // the object moves to a different slot
			Assert.True(g.Rerender());
			Assert.Equal("slot2", state.CurKey.StructuralKey); // followed the reference, not the old key
		}

		[Fact]
		public void ReconcileFallsBackToNearestSurvivor() {
			var state = new GraphState();
			var items = new List<string> { "a", "b", "c", "d" };
			var g = new KeyGraph(() => {
				var b = new GraphBuilder();
				foreach (var i in items) b.AddItem(Id(i), Vt(i));
				return b.Build();
			}, state);

			g.MoveToEdge(GraphDir.Down); // on "d"
			items.Remove("d");
			items.Remove("c");
			Assert.True(g.Rerender());
			Assert.Equal(Id("b"), state.CurKey); // nearest earlier survivor
		}

		[Fact]
		public void ComputeOrderCoversAllStops() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a"), Vt("A"))
				.BeginStop().AddItem(Id("b"), Vt("B"))
				.BeginStop().AddItem(Id("c"), Vt("C"))
				.Build(), state);

			Assert.True(g.Rerender());
			Assert.Equal(3, state.KeyOrder.Count); // later stops appended despite no cross-stop edges
		}

		[Fact]
		public void StopCyclingRemembersPositionPerStop() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a1"), Vt("A1")).AddItem(Id("a2"), Vt("A2"))
				.BeginStop()
				.AddItem(Id("b1"), Vt("B1")).AddItem(Id("b2"), Vt("B2"))
				.Build(), state);

			g.Move(GraphDir.Down); // a2 (remembered for stop 1)
			var second = g.Current.NodeAt(Id("b1")).StopKey;
			var first = g.CurrentNode.StopKey;
			Assert.Equal(Id("b1"), KeyGraph.StopLanding(g.Current, state, second).Id);
			g.Focus(Id("b1"));
			g.Move(GraphDir.Down); // b2

			Assert.Equal(Id("a2"), KeyGraph.StopLanding(g.Current, state, first).Id); // remembered, not the stop's first node
			g.Focus(Id("a2"));
			Assert.Equal(Id("b2"), KeyGraph.StopLanding(g.Current, state, second).Id);
		}

		[Fact]
		public void RegionJumpsWithinStop() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.SetRegion("filters").AddItem(Id("f1"), Vt("F1"))
				.SetRegion("items").AddItem(Id("i1"), Vt("I1")).AddItem(Id("i2"), Vt("I2"))
				.SetRegion("footer").AddItem(Id("z1"), Vt("Z1"))
				.Build(), state);

			var r = g.MoveRegion(+1);
			Assert.Equal(Id("i1"), r.To.Id);
			r = g.MoveRegion(+1);
			Assert.Equal(Id("z1"), r.To.Id);
			r = g.MoveRegion(+1); // from the last region round to the first
			Assert.True(r.Wrapped);
			Assert.Equal(Id("f1"), r.To.Id);
			r = g.MoveRegion(-1);
			Assert.Equal(Id("z1"), r.To.Id);
		}

		[Fact]
		public void BehaviorInvokersReportAbsence() {
			var state = new GraphState();
			bool clicked = false, adjusted = false;
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a"), new NodeVtable {
					Announcements = new[] { NodeAnnouncement.Static("A") },
					OnActivate = () => clicked = true,
					OnAdjust = (sign, large) => adjusted = sign > 0,
				})
				.Build(), state);

			Assert.True(g.Activate());
			Assert.True(clicked);
			Assert.True(g.TryAdjust(+1, AdjustStep.Small));
			Assert.True(adjusted);
		}

		private static NodeVtable Radio(string label, bool selected) => new NodeVtable {
			Announcements = new[] {
				NodeAnnouncement.Static(label),
				new NodeAnnouncement(() => selected ? "selected" : null, kind: AnnouncementKinds.Selected),
			},
		};

		[Fact]
		public void InitialFocusLandsOnSelectedMember() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a"), Radio("A", false))
				.AddItem(Id("b"), Radio("B", false))
				.AddItem(Id("c"), Radio("C", true))   // the checked radio, deep in the list
				.AddItem(Id("d"), Radio("D", false))
				.Build(), state);

			Assert.True(g.Rerender());
			Assert.Equal(Id("c"), state.CurKey); // not the first node
		}

		[Fact]
		public void TabIntoStopLandsOnSelectedMemberWhenNoMemory() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a1"), Vt("A1"))
				.BeginStop()
				.AddItem(Id("b1"), Radio("B1", false))
				.AddItem(Id("b2"), Radio("B2", true))  // selected in the second stop
				.Build(), state);

			Assert.True(g.Rerender());
			var second = g.Current.NodeAt(Id("b1")).StopKey;
			Assert.Equal(Id("b2"), KeyGraph.StopLanding(g.Current, state, second).Id); // the checked one, not b1

			// But remembered position wins on return.
			g.Focus(Id("b2"));
			g.Move(GraphDir.Up); // b1
			g.Focus(Id("a1"));
			Assert.Equal(Id("b1"), KeyGraph.StopLanding(g.Current, state, second).Id); // memory beats selection
		}

		[Fact]
		public void RawBlockBetweenMenuRowsStaysReachable() {
			// Menu row, raw block (its own internal wiring), menu row: all one stop. Menu wiring must
			// BREAK at the raw block (declaration order), and the stitcher wires the seams; otherwise
			// the menu edges skip over the block and it becomes an unreachable island (a table between
			// a filter list and a confirm button).
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("above"), Vt("Above"))
				.AddNode(Id("raw1"), Vt("Raw 1"))
				.AddNode(Id("raw2"), Vt("Raw 2"))
				.Connect(Id("raw1"), GraphDir.Down, Id("raw2"))
				.Connect(Id("raw2"), GraphDir.Up, Id("raw1"))
				.AddItem(Id("below"), Vt("Below"))
				.Build(), state);

			Assert.True(g.Rerender());
			Assert.Equal(Id("above"), state.CurKey);
			g.Move(GraphDir.Down);
			Assert.Equal(Id("raw1"), state.CurKey);   // into the block, not over it
			g.Move(GraphDir.Down);
			Assert.Equal(Id("raw2"), state.CurKey);
			g.Move(GraphDir.Down);
			Assert.Equal(Id("below"), state.CurKey);  // out the bottom
			g.Move(GraphDir.Up);
			Assert.Equal(Id("raw2"), state.CurKey);   // and back in
		}

		[Fact]
		public void CollapseWhileInsideLandsOnNearestSurvivor() {
			var state = new GraphState();
			state.OpenGroups.Add(Id("combat"));
			var g = new KeyGraph(() => new GraphBuilder(state.OpenGroups)
				.BeginGroup(Id("combat"), Vt("Combat"))
					.AddItem(Id("pause"), Vt("Auto pause"))
				.EndGroup()
				.Build(), state);

			g.Rerender();
			g.Focus(Id("pause"));
			state.OpenGroups.Remove(Id("combat")); // collapsed externally while focus was inside
			Assert.True(g.Rerender());
			Assert.Equal(Id("combat"), state.CurKey); // nearest survivor = the header
		}

		[Fact]
		public void FocusMovesToANodeThatIsThere() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a"), Vt("A"))
				.AddItem(Id("b"), Vt("B"))
				.Build(), state);

			Assert.True(g.Focus(Id("b")));
			Assert.Equal(Id("b"), state.CurKey);
			Assert.False(g.Focus(Id("nope")));
		}

		[Fact]
		public void TabIntoStopPrefersTheLandingHintOverTheSelectedMember() {
			var hinted = Vt("B2");
			hinted.LandHere = () => true;
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.AddItem(Id("a1"), Vt("A1"))
				.BeginStop()
				.AddItem(Id("b1"), Vt("B1"))
				.AddItem(Id("b2"), hinted)
				.AddItem(Id("b3"), Radio("B3", true))
				.Build(), state);

			Assert.True(g.Rerender());
			Assert.Equal(Id("b2"), KeyGraph.StopLanding(g.Current, state, g.Current.NodeAt(Id("b1")).StopKey).Id);
		}

		[Fact]
		public void AStepPastTheEndOfAListGoesRound() {
			var g = Menu(new GraphState(), "a", "b", "c");
			g.MoveToEdge(GraphDir.Down);
			Assert.False(g.Move(GraphDir.Down).Moved);

			var r = g.Wrap(GraphDir.Down);
			Assert.True(r.Moved);
			Assert.True(r.Wrapped);
			Assert.Equal(Id("a"), r.To.Id);
			Assert.Equal(Id("c"), g.Wrap(GraphDir.Up).To.Id);
			// A list has no sideways end to go round.
			Assert.False(g.Wrap(GraphDir.Right).Moved);
		}

		[Fact]
		public void ATableGoesRoundSidewaysAndNotFromItsLastRow() {
			NodeVtable Cell(string label, int column) {
				var vt = Vt(label);
				vt.Column = column;
				return vt;
			}
			var g = new KeyGraph(() => new GraphBuilder()
				.StartRow("t").AddItem(Id("r1c0"), Cell("r1c0", 0)).AddItem(Id("r1c1"), Cell("r1c1", 1)).EndRow()
				.StartRow("t").AddItem(Id("r2c0"), Cell("r2c0", 0)).AddItem(Id("r2c1"), Cell("r2c1", 1)).EndRow()
				.Build(), new GraphState());
			g.Focus(Id("r2c1"));

			Assert.False(g.Wrap(GraphDir.Down).Moved);
			var r = g.Wrap(GraphDir.Right);
			Assert.True(r.Wrapped);
			Assert.Equal(Id("r2c0"), r.To.Id);
		}

		[Fact]
		public void AFirstSeatKeepsWhatItsStopRemembers() {
			// Focus was dropped (the screen was left for the map) while the stop remembered "c".
			// Coming back seats focus on the start node, and Tab into the stop still finds "c".
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder()
				.BeginStop("list").AddItem(Id("a"), Vt("A")).AddItem(Id("b"), Vt("B")).AddItem(Id("c"), Vt("C"))
				.BeginStop("other").AddItem(Id("z"), Vt("Z"))
				.Build(), state);
			g.Focus(Id("c"));
			state.CurKey = null;
			state.KeyOrder = null;

			Assert.True(g.Rerender());
			Assert.Equal(Id("a"), state.CurKey);
			Assert.Equal(Id("c"), KeyGraph.StopLanding(g.Current, state, "list").Id);
		}

		[Fact]
		public void ForgetStartsEveryStopAtTheTopWithEveryGroupClosed() {
			var state = new GraphState();
			var g = new KeyGraph(() => new GraphBuilder(state.OpenGroups)
				.BeginGroup(Id("g"), Vt("G")).AddItem(Id("child"), Vt("Child")).EndGroup()
				.AddItem(Id("last"), Vt("Last"))
				.Build(), state);
			Assert.True(g.Rerender());
			state.OpenGroups.Add(Id("g"));
			g.Focus(Id("last"));

			// Focus is dropped and the place forgotten, as when the player leaves the list.
			state.CurKey = null;
			state.Forget();
			Assert.True(g.Rerender());
			Assert.Null(g.Current.NodeAt(Id("child")));
			Assert.Equal(Id("g"), state.CurKey);
		}
	}
}

using System.Collections.Generic;
using System.Linq;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	// What type-ahead searches. One stop holds: dig, a note left out of searches, base (ladder, tile,
	// and doors with airlock and bunker), power (a battery row of two cells, and wire) and a group
	// with nothing in it. A second stop holds close.
	public class SearchCandidatesTests {
		private readonly GraphState _state = new GraphState();
		private readonly KeyGraph _graph;

		public SearchCandidatesTests() {
			_graph = new KeyGraph(() => Build(openAll: false), _state) { RenderAll = () => Build(openAll: true) };
			_graph.Rerender();
		}

		private static ControlId Id(string key) => ControlId.Structural(key);
		private static NodeVtable Vt(string label) => new NodeVtable { Announcements = new[] { NodeAnnouncement.Static(label) } };

		private GraphRender Build(bool openAll) {
			var b = new GraphBuilder(_state.Expanded) { OpenAll = openAll };
			b.BeginStop("build");
			b.AddItem(Id("dig"), Vt("dig"));
			var note = Vt("note");
			note.ExcludeFromSearch = true;
			b.AddItem(Id("note"), note);
			b.BeginGroup(Id("base"), Vt("base")).AddItem(Id("ladder"), Vt("ladder")).AddItem(Id("tile"), Vt("tile"));
			b.BeginGroup(Id("doors"), Vt("doors")).AddItem(Id("airlock"), Vt("airlock")).AddItem(Id("bunker"), Vt("bunker")).EndGroup();
			b.EndGroup();
			var power = Vt("power");
			power.SearchInside = true;
			b.BeginGroup(Id("power"), power);
			var battery = Vt("battery");
			battery.Column = 0;
			var charge = Vt("battery charge");
			charge.Column = 1;
			b.StartRow("cells").AddItem(Id("battery"), battery).AddItem(Id("battery charge"), charge).EndRow();
			b.AddItem(Id("wire"), Vt("wire"));
			b.EndGroup();
			b.BeginGroup(Id("empty"), Vt("empty")).EndGroup();
			b.BeginStop("other").AddItem(Id("close"), Vt("close"));
			return b.Build();
		}

		private static string Keys(IEnumerable<SearchCandidate> found)
			=> string.Join(" ", found.Select(c => (string)c.Node.Id.StructuralKey));

		private string At => (string)_graph.CurrentNode.Id.StructuralKey;

		private SearchCandidate Find(string key)
			=> _graph.SearchCandidates(SearchScope.Leaves).Single(c => c.Node.Id.Equals(Id(key)));

		[Fact]
		public void LeavesAreFoundInsideClosedGroupsInTreeOrder() {
			var found = _graph.SearchCandidates(SearchScope.Leaves);
			// No group that has lines, no second cell of a row, nothing left out of searches, nothing
			// of the other stop. The group with nothing in it counts as a leaf.
			Assert.Equal("dig ladder tile airlock bunker battery wire empty", Keys(found));
		}

		[Fact]
		public void ACandidateKnowsItsDepthAndTheGroupsAroundIt() {
			var airlock = Find("airlock");
			Assert.Equal(2, airlock.Depth);
			Assert.Equal("base, doors", string.Join(", ", airlock.GroupLabels()));
			Assert.Equal(Id("base"), airlock.Root.Id);

			var dig = Find("dig");
			Assert.Equal(0, dig.Depth);
			Assert.Empty(dig.Groups);
			Assert.Null(dig.Root);
		}

		[Fact]
		public void LookingOpensNothing() {
			_graph.SearchCandidates(SearchScope.Leaves);
			Assert.Empty(_state.Expanded);
			Assert.Null(_graph.Current.NodeAt(Id("ladder")));
			Assert.Equal("dig", At);
		}

		[Fact]
		public void FromTheHeaderOfAnOpenGroupTheCurrentLevelStartsWithTheLinesInsideIt() {
			_graph.Focus(Id("base"));
			// Closed: the header's own level only, with what the group marked for it holds.
			Assert.Equal("dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
			_state.Expanded.Add(Id("base"));
			_graph.Rerender();
			_graph.Focus(Id("base"));
			// Open: what it holds first (a group inside it as one line), then its own level.
			Assert.Equal("ladder tile doors dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
		}

		[Fact]
		public void AGroupMarkedSearchInsideIsSearchedOnItsOwnLevelOpenOrClosed() {
			// Its lines follow it, once each, whether it is closed, open, or the open header focused.
			Assert.Equal("dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
			_state.Expanded.Add(Id("power"));
			_graph.Rerender();
			Assert.Equal("dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
			_graph.Focus(Id("power"));
			Assert.Equal("battery wire dig base power empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
			// A group not marked is searched by its name alone.
			Assert.DoesNotContain("ladder", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
		}

		[Fact]
		public void FromALineInsideASearchInsideGroupTheLevelIsTheGroups() {
			Assert.True(_graph.FocusInTree(Find("wire").Node, -1));
			// Its own group's lines first, then the group's level with the other groups' names.
			Assert.Equal("battery wire dig base power empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
		}

		[Fact]
		public void LandingOnALineInsideAClosedSearchInsideGroupOpensIt() {
			var battery = _graph.SearchCandidates(SearchScope.CurrentLevel).Single(c => c.Node.Id.Equals(Id("battery")));
			Assert.Equal(1, battery.Depth);
			Assert.True(_graph.FocusInTree(battery.Node, -1));
			Assert.Equal("battery", At);
			Assert.Contains(Id("power"), _state.Expanded);
		}

		[Fact]
		public void TheCurrentLevelIsTheDepthOfTheFocusInEveryGroup() {
			Assert.Equal("dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));

			Assert.True(_graph.FocusInTree(Find("ladder").Node, -1));
			Assert.Equal("ladder tile doors battery wire", Keys(_graph.SearchCandidates(SearchScope.CurrentLevel)));
		}

		[Fact]
		public void RootsAreTheTopLevelHoweverDeepTheFocus() {
			Assert.True(_graph.FocusInTree(Find("airlock").Node, -1));
			Assert.Equal("dig base power battery wire empty", Keys(_graph.SearchCandidates(SearchScope.Roots)));
		}

		[Fact]
		public void AFixedDepthOverridesTheScope() {
			Assert.Equal("airlock bunker", Keys(_graph.SearchCandidates(SearchScope.Roots, fixedDepth: 2)));
			Assert.Equal("ladder tile doors battery wire", Keys(_graph.SearchCandidates(SearchScope.Leaves, fixedDepth: 1)));
		}

		[Fact]
		public void WithNoAllOpenRenderOnlyWhatIsOpenIsFound() {
			_graph.RenderAll = null;
			Assert.Equal("dig base power empty", Keys(_graph.SearchCandidates(SearchScope.Leaves)));
		}

		[Fact]
		public void AGivenRenderIsSearchedInstead() {
			_graph.RenderAll = null;
			var found = _graph.SearchCandidates(SearchScope.Leaves, from: Build(openAll: true));
			Assert.Equal("dig ladder tile airlock bunker battery wire empty", Keys(found));
		}

		[Fact]
		public void LandingInATreeOpensTheWayAndClosesWhatTheSearchOpenedBefore() {
			var opened = new List<ControlId>();
			Assert.True(_graph.FocusInTree(Find("airlock").Node, -1, opened));
			Assert.Equal("airlock", At);
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("base"), Id("doors") }, opened);

			Assert.True(_graph.FocusInTree(Find("wire").Node, -1, opened));
			Assert.Equal("wire", At);
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("power") }, opened);
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("power") }, _state.Expanded);
		}

		[Fact]
		public void LandingInATreeLeavesTheGroupsThePlayerOpened() {
			_state.Expanded.Add(Id("base"));
			var opened = new List<ControlId>();
			Assert.True(_graph.FocusInTree(Find("airlock").Node, -1, opened));
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("doors") }, opened);

			Assert.True(_graph.FocusInTree(Find("dig").Node, -1, opened));
			Assert.Empty(opened);
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("base") }, _state.Expanded);
		}

		[Fact]
		public void LandingKeepsTheColumnOfATableRow() {
			Assert.True(_graph.FocusInTree(Find("battery").Node, 1));
			Assert.Equal("battery charge", At);
		}

		[Fact]
		public void ANodeThatIsNotThereIsNotLandedOn() {
			var gone = new GraphNode { Id = Id("gone"), Vtable = Vt("gone") };
			Assert.False(_graph.FocusInTree(gone, -1));
			Assert.Equal("dig", At);
		}

		[Fact]
		public void LandingInSubmenusLeavesOnlyTheResultsOwnWayOpen() {
			Assert.True(_graph.FocusInSubmenu(Find("airlock").Node, -1));
			Assert.True(_graph.FocusInSubmenu(Find("wire").Node, -1));
			Assert.Equal("wire", At);
			Assert.Equal<IEnumerable<ControlId>>(new[] { Id("power") }, _state.Expanded);
		}
	}
}

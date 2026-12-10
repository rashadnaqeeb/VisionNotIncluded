using System.Collections.Generic;

namespace OniAccess.UI.Graph {
	/// <summary>Which nodes of the focused Tab stop a type-ahead search ranges over.</summary>
	public enum SearchScope {
		/// <summary>Every node with nothing under it, at any depth, in tree order. A group is left
		/// out when it has lines of its own and counts when it has none, so a tool on the top level
		/// and a building two groups down are found by the same search.</summary>
		Leaves,

		/// <summary>The nodes as deep as the focused one, in every group: the level the player is
		/// on. From the header of a group that stands open, the lines inside that group as well,
		/// ahead of the header's own level. The lines inside a group on the level that is marked
		/// <see cref="NodeVtable.SearchInside"/> count as on the level, open or closed; from one of
		/// those lines, the level is its group's, with the group's own lines first.</summary>
		CurrentLevel,

		/// <summary>The top level of the stop, however deep the focus is, with the lines inside a
		/// top-level group marked <see cref="NodeVtable.SearchInside"/>.</summary>
		Roots,
	}

	/// <summary>One node a search may land on, with its place in the tree.</summary>
	public sealed class SearchCandidate {
		/// <summary>The node, from the render the search read. It may sit inside a closed group or
		/// submenu and so be absent from the current render; land on it with
		/// <see cref="KeyGraph.FocusInSubmenu"/> or <see cref="KeyGraph.FocusInTree"/>, which open
		/// the way to it.</summary>
		public GraphNode Node;

		/// <summary>How many groups the node is inside: 0 on the top level of its stop.</summary>
		public int Depth;

		/// <summary>A line of the group the player is in or on: among matches equally good, it
		/// comes first.</summary>
		public bool First;

		/// <summary>The groups the node is inside, outermost first. Empty on the top level.</summary>
		public IReadOnlyList<GraphNode> Groups;

		/// <summary>The outermost group the node is inside, or null on the top level: what keeps
		/// results of one top-level group together.</summary>
		public GraphNode Root => Groups.Count > 0 ? Groups[0] : null;

		/// <summary>The labels of <see cref="Groups"/>, outermost first, read live.</summary>
		public List<string> GroupLabels() {
			var labels = new List<string>(Groups.Count);
			foreach (var group in Groups) labels.Add(GraphAnnouncer.FirstPartText(group));
			return labels;
		}
	}

	// What type-ahead searches. The candidates come from a render with every group open
	// (RenderAll), so a line inside a closed group or a submenu is found without opening anything;
	// only landing on a result opens the groups around it.
	public sealed partial class KeyGraph {
		/// <summary>
		/// The nodes of the focused stop a search ranges over, in declaration order (tree order).
		/// A table row gives one candidate, its first cell; from a cell marked
		/// <see cref="NodeVtable.SearchAcross"/> the candidates are the cells of that cell's row
		/// instead. Nodes marked <see cref="NodeVtable.ExcludeFromSearch"/> are left out.
		/// </summary>
		/// <param name="scope">Which levels to take.</param>
		/// <param name="fixedDepth">When 0 or more, the nodes exactly this deep are taken and
		/// <paramref name="scope"/> is ignored.</param>
		/// <param name="from">The render to read. Null = <see cref="RenderAll"/>, or the current
		/// render when that is not set (then only what is open is found).</param>
		public List<SearchCandidate> SearchCandidates(SearchScope scope, int fixedDepth = -1, GraphRender from = null) {
			var found = new List<SearchCandidate>();
			if (!Rerender()) return found;
			var focus = CurrentNode;
			if (focus == null) return found;
			var all = from ?? RenderAll?.Invoke() ?? _current;

			// A table searched by its column names: the cells of the focused row.
			if (focus.Vtable.SearchAcross && focus.Vtable.RowKey != null) {
				foreach (var n in all.Order) {
					if (n.Vtable.ExcludeFromSearch || !Equals(n.StopKey, focus.StopKey) || !Equals(n.Vtable.RowKey, focus.Vtable.RowKey)) continue;
					var around = new List<GraphNode>();
					for (var p = SubmenuOf(n); p != null; p = SubmenuOf(p)) around.Insert(0, p);
					found.Add(new SearchCandidate { Node = n, Depth = around.Count, Groups = around });
				}
				return found;
			}

			// On a line inside a group marked SearchInside, the level the player is on is the
			// group's: its lines count as on that level, and the other groups' names are there.
			var at = focus;
			if (fixedDepth < 0 && scope == SearchScope.CurrentLevel) {
				var group = SubmenuOf(focus);
				if (group != null && group.Vtable.SearchInside) at = group;
			}

			HashSet<ControlId> filled = null;
			int depth = fixedDepth;
			if (depth < 0) {
				if (scope == SearchScope.Roots) depth = 0;
				else if (scope == SearchScope.CurrentLevel) depth = LevelOf(at);
				else {
					filled = new HashSet<ControlId>();
					foreach (var n in all.Order) {
						var group = SubmenuOf(n);
						if (group != null) filled.Add(group.Id);
					}
				}
			}

			// On the level the player is on, from the header of a group that stands open: the
			// lines inside that group come first. The player opened it to get at them, and the
			// header's own level seldom holds what they are typing.
			HashSet<GraphNode> first = null;
			if (fixedDepth < 0 && scope == SearchScope.CurrentLevel && at.Expandable && at.Expanded) {
				first = new HashSet<GraphNode>();
				foreach (var n in all.Order) {
					if (n.Vtable.ExcludeFromSearch || n.Vtable.Column > 0 || !Equals(n.StopKey, focus.StopKey)) continue;
					var group = SubmenuOf(n);
					if (group == null || !group.Id.Equals(at.Id)) continue;
					var around = new List<GraphNode>();
					for (var p = group; p != null; p = SubmenuOf(p)) around.Insert(0, p);
					found.Add(new SearchCandidate { Node = n, Depth = around.Count, Groups = around, First = true });
					first.Add(n);
				}
			}

			foreach (var n in all.Order) {
				if (!Equals(n.StopKey, focus.StopKey)) continue;
				if (n.Vtable.ExcludeFromSearch || n.Vtable.Column > 0) continue;
				if (first != null && first.Contains(n)) continue;
				var groups = new List<GraphNode>();
				for (var p = SubmenuOf(n); p != null; p = SubmenuOf(p)) groups.Insert(0, p);
				// The section a line is reached through: its own group's, or for a line inside a
				// group marked SearchInside on the level, that group's.
				var section = SubmenuOf(n);
				if (filled != null) {
					if (filled.Contains(n.Id) && !n.Vtable.FoundByName) continue;
				} else if (groups.Count != depth) {
					if (fixedDepth >= 0 || groups.Count != depth + 1 || !section.Vtable.SearchInside) continue;
					section = SubmenuOf(section);
				}
				// The level the player is on, kept inside the section they are in.
				if (fixedDepth < 0 && scope == SearchScope.CurrentLevel && OutOfReach(at, section)) continue;
				found.Add(new SearchCandidate { Node = n, Depth = groups.Count, Groups = groups });
			}
			return found;
		}

		/// <summary>
		/// Focus a node of the all-open render (a search result) in a tree: the closed groups around
		/// it are opened, and no other group is closed. False when it is not there.
		/// </summary>
		/// <param name="column">The table column to land on in the node's row, or -1.</param>
		/// <param name="searchOpened">The groups this search has opened so far. Those the node is
		/// not inside are closed again, and the ones opened now are added, so stepping through
		/// results leaves only the last result's groups open. Null = nothing is closed or
		/// recorded.</param>
		public bool FocusInTree(GraphNode wanted, int column, List<ControlId> searchOpened = null) {
			if (!Rerender()) return false;
			if (searchOpened != null) {
				var around = new HashSet<ControlId>();
				for (var p = SubmenuOf(wanted); p != null; p = SubmenuOf(p)) around.Add(p.Id);
				bool closed = false;
				for (int i = searchOpened.Count - 1; i >= 0; i--) {
					if (around.Contains(searchOpened[i])) continue;
					var group = _current.NodeAt(searchOpened[i]);
					if (group != null && group.Expanded) {
						SetExpanded(group, false);
						closed = true;
					}
					searchOpened.RemoveAt(i);
				}
				if (closed && !Rerender()) return false;
			}
			if (Reveal(wanted, searchOpened) == null) return false;
			var target = _current.NodeAt(SlideToColumn(_current, wanted.Id, column));
			if (target == null) return false;
			SetCurrent(target);
			return true;
		}
	}
}

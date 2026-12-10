using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// A tree of the game's (the research tree, a skill tree) laid out as a grid: tiers as rows,
	/// the game's categories as columns, one cell per tech or skill.
	///  - Left and Right walk the tier: every entry of it, category by category in the game's
	///    order, the entries of one category together, going round at the ends.
	///  - Up and Down stay in the category: to the nearest tier above or below that has an entry
	///    in it. At the end they go round to the category's other end.
	///  - Ctrl+Up and Ctrl+Down jump to the previous and next tier.
	///  - A cell says the tier when the move changed it, the category when the move changed it,
	///    then what the entry says. Arriving from anywhere else it says both.
	///  - Type-ahead finds every cell by its own name (and its <see cref="NodeVtable.SearchSecondary"/>).
	///  - Shift+Up goes to the entry's prerequisites and Shift+Down to what it leads to: straight
	///    there when there is one, from a list when there are several (<see cref="Links"/>).
	///
	/// It is not a <see cref="GraphSheet"/>: a tier often has two entries in one category, and the
	/// sheet's type-ahead finds a row by its first cell only, where here every cell is a thing the
	/// player looks for by name.
	/// </summary>
	internal static class TierGrid {
		/// <summary>One cell: the game object it stands for, where it sits, and what it says.</summary>
		public sealed class Entry {
			/// <summary>The tech or skill. The cell's identity, so focus follows it.</summary>
			public object Item;
			public int Tier;
			/// <summary>The category's place among the columns, in the game's order.</summary>
			public int Column;
			/// <summary>The order within its tier and category (the game's own, top first).</summary>
			public float Order;
			public NodeVtable Node;
		}

		// Where a cell sits, for what a move says.
		private sealed class Place {
			public string Grid;
			public int Tier, Column;
		}

		/// <summary>The identity of an entry's cell, for focus. Structural: the same tech or skill
		/// is on the screen's other parts too, and focus leaving a line there that went (a queued
		/// tech cancelled) must not follow the object here.</summary>
		public static ControlId Id(object item) => ControlId.Structural(new ItemKey("tree", item));

		/// <summary>A structural key that is one game object (compared by reference) in one place.</summary>
		internal sealed class ItemKey: IEquatable<ItemKey> {
			private readonly string _place;
			private readonly object _item;

			public ItemKey(string place, object item) {
				_place = place;
				_item = item;
			}

			public bool Equals(ItemKey other) => other != null && _place == other._place && ReferenceEquals(_item, other._item);
			public override bool Equals(object obj) => Equals(obj as ItemKey);
			public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_item) * 31 + _place.GetHashCode();
			public override string ToString() => _place + ":" + _item;
		}

		/// <summary>Declare the grid into the current Tab stop. <paramref name="tierName"/> and
		/// <paramref name="columnName"/> name a row and a column, read when spoken.</summary>
		public static void Declare(GraphBuilder b, string key, Func<int, string> tierName, Func<int, string> columnName,
			List<Entry> entries) {
			var sorted = new List<Entry>(entries);
			sorted.Sort((x, y) => x.Tier != y.Tier ? x.Tier.CompareTo(y.Tier)
				: x.Column != y.Column ? x.Column.CompareTo(y.Column) : x.Order.CompareTo(y.Order));

			// tier -> column -> the column's cells in that tier, top first
			var grid = new SortedDictionary<int, SortedDictionary<int, List<Entry>>>();
			foreach (var e in sorted) {
				if (!grid.TryGetValue(e.Tier, out var row)) grid[e.Tier] = row = new SortedDictionary<int, List<Entry>>();
				if (!row.TryGetValue(e.Column, out var cell)) row[e.Column] = cell = new List<Entry>();
				cell.Add(e);
			}

			foreach (var tier in grid) {
				b.SetRegion(key + ":tier:" + tier.Key);
				Entry first = null, left = null;
				foreach (var column in tier.Value)
					foreach (var e in column.Value) {
						Decorate(e, key, tierName, columnName);
						b.AddNode(Id(e.Item), e.Node);
						if (left != null) {
							b.Connect(Id(left.Item), GraphDir.Right, Id(e.Item));
							b.Connect(Id(e.Item), GraphDir.Left, Id(left.Item));
						}
						if (first == null) first = e;
						left = e;
					}
				// Round from the tier's end to its start, as a menu goes round.
				if (left != first) {
					b.Connect(Id(left.Item), GraphDir.Right, Id(first.Item));
					b.Connect(Id(first.Item), GraphDir.Left, Id(left.Item));
				}
			}
			b.SetRegion(null);

			// Up and Down: the same slot of the nearest tier with the category, or its last. The
			// category's ends get no edge: there the navigator's own wrap goes round, with its
			// sound, following the edges back to the other end.
			var tiers = new List<SortedDictionary<int, List<Entry>>>(grid.Values);
			for (int t = 0; t < tiers.Count; t++)
				foreach (var column in tiers[t])
					for (int slot = 0; slot < column.Value.Count; slot++) {
						var id = Id(column.Value[slot].Item);
						var up = Nearest(tiers, t, -1, column.Key, slot);
						var down = Nearest(tiers, t, 1, column.Key, slot);
						if (up != null) b.Connect(id, GraphDir.Up, Id(up.Item));
						if (down != null) b.Connect(id, GraphDir.Down, Id(down.Item));
					}
		}

		private static Entry Nearest(List<SortedDictionary<int, List<Entry>>> tiers, int from, int step, int column, int slot) {
			for (int t = from + step; t >= 0 && t < tiers.Count; t += step)
				if (tiers[t].TryGetValue(column, out var cells)) return cells[Math.Min(slot, cells.Count - 1)];
			return null;
		}

		// The tier and the category before what the cell says, each only when the move changed it.
		private static void Decorate(Entry e, string key, Func<int, string> tierName, Func<int, string> columnName) {
			var place = new Place { Grid = key, Tier = e.Tier, Column = e.Column };
			var node = e.Node;
			node.Cell = place;
			if (node.SearchText == null && node.Announcements.Count > 0) {
				var label = node.Announcements[0].Text;
				node.SearchText = label;
			}
			int tier = e.Tier, col = e.Column;
			var parts = new List<NodeAnnouncement> {
				new NodeAnnouncement(() => Came(place, sameTier: true) ? null : tierName(tier), kind: AnnouncementKinds.Label),
				new NodeAnnouncement(() => Came(place, sameTier: false) ? null : columnName(col), kind: AnnouncementKinds.Label),
			};
			parts.AddRange(node.Announcements);
			node.Announcements = parts;
		}

		// Whether the move being spoken came from a cell of the same grid in the same tier
		// (or the same category).
		private static bool Came(Place place, bool sameTier) {
			var from = GraphSheet.From?.Vtable.Cell as Place;
			if (from == null || from.Grid != place.Grid) return false;
			return sameTier ? from.Tier == place.Tier : from.Column == place.Column;
		}

		// ---- prerequisites and what an entry leads to ----

		/// <summary>The keys of a tree grid: Shift+Up to the prerequisites, Shift+Down to what the
		/// entry leads to.</summary>
		public static readonly InputCategory Keys = new InputCategory("knowledge_tree", () => STRINGS.ONIACCESS.KEY_CATEGORIES.KNOWLEDGE_TREE, inMenus: true);
		public const string BackKey = "knowledge.tree_prerequisites";
		public const string ForwardKey = "knowledge.tree_leads_to";

		public static void RegisterInput() {
			InputManager.Register(BackKey, () => STRINGS.ONIACCESS.RESEARCH.HELP_PREREQUISITES, Keys, () => Run(BackKey))
				.AddBinding(KeyCode.UpArrow, shift: true);
			InputManager.Register(ForwardKey, () => STRINGS.ONIACCESS.RESEARCH.HELP_LEADS_TO, Keys, () => Run(ForwardKey))
				.AddBinding(KeyCode.DownArrow, shift: true);
		}

		private static void Run(string key) {
			if (!Navigation.RunKey(key)) Press.Refused();
		}

		/// <summary>
		/// Give a cell its two keys. <paramref name="prerequisites"/> and <paramref name="leadsTo"/>
		/// are read when the key is pressed; <paramref name="name"/> names an entry in the list of
		/// several. <paramref name="none"/> and <paramref name="noneAfter"/> are said where there
		/// is nothing to go to.
		/// </summary>
		public static NodeVtable Links<T>(this NodeVtable node, Screen screen, Func<IList<T>> prerequisites, Func<IList<T>> leadsTo,
			Func<T, string> name, Func<string> none, Func<string> noneAfter) where T : class {
			string answer = null;
			node.On(BackKey, () => answer = Go(screen, prerequisites(), name, none, () => STRINGS.ONIACCESS.RESEARCH.PREREQUISITES), () => answer);
			node.On(ForwardKey, () => answer = Go(screen, leadsTo(), name, noneAfter, () => STRINGS.ONIACCESS.RESEARCH.LEADS_TO), () => answer);
			return node;
		}

		// Straight to the one entry, or a list of several. The answer is what is said at once:
		// the "none" line, or nothing (the landing or the list says itself).
		private static string Go<T>(Screen screen, IList<T> targets, Func<T, string> name, Func<string> none, Func<string> title) where T : class {
			if (targets.Count == 0) {
				Press.Refused();
				return none();
			}
			if (targets.Count == 1) {
				Navigation.FocusNode(Id(targets[0]), byKey: true);
				return null;
			}
			var items = new List<object>(targets.Count);
			foreach (var t in targets) items.Add(t);
			screen.PushChild(new LinkList(screen, title, items, item => name((T)item)));
			return null;
		}

		/// <summary>A list of entries to go to. Enter closes it and moves focus to the entry's
		/// cell; Escape goes back to the cell it was opened from.</summary>
		private sealed class LinkList: Screen {
			private readonly Screen _parent;
			private readonly Func<string> _title;
			private readonly List<object> _items;
			private readonly Func<object, string> _name;

			public LinkList(Screen parent, Func<string> title, List<object> items, Func<object, string> name) {
				_parent = parent;
				_title = title;
				_items = items;
				_name = name;
			}

			public override string Key => "knowledge.tree_links";
			public override string ScreenName => _title();
			public override int Layer => _parent.Layer;
			public override bool IsActive() => _parent.IsActive();

			public override IEnumerable<ElementAction> GetActions() {
				yield return new ElementAction(ActionIds.Back, () => _parent.RemoveChild(this));
			}

			public override void Build(GraphBuilder b) {
				b.BeginStop("links");
				foreach (var item in _items) {
					var target = item;
					b.AddItem(ControlId.Structural(new ItemKey("link", target)), GraphNodes.Button(() => _name(target), () => {
						_parent.RemoveChild(this);
						Navigation.FocusNode(Id(target), byKey: true, on: _parent);
					}));
				}
			}
		}
	}
}

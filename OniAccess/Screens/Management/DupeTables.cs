using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Graph;
using OniAccess.UI.Controls;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>A duplicant table over one of the game's table screens, with the world filter.</summary>
	public abstract class DupeTableScreen<T>: GameScreen<T>, DupeTables.IFiltered where T : TableScreen {
		protected DupeTableScreen(T view) : base(view) { }

		public int Filter { get; set; } = DupeTables.AllWorlds;

		public List<int> FilterWorlds() {
			var worlds = new List<int>();
			foreach (var group in DupeTables.Rows(View)) worlds.Add(group.World);
			return worlds;
		}

		public object FirstRow() {
			foreach (var group in DupeTables.Rows(View))
				if (Shows(group.World) && group.Rows.Count > 0) return group.Rows[0].Identity;
			return null;
		}

		/// <summary>The duplicants' rows, a region for each world shown, named where the game
		/// splits its tables by world and every world is shown. <paramref name="columns"/> names
		/// the columns; focus lands on the first cell of <see cref="DupeTables.Landing"/>.</summary>
		protected void DupeRows(GraphSheet sheet, string[] columns, System.Func<DupeTables.DupeRow, NodeVtable> name,
			System.Func<DupeTables.DupeRow, NodeVtable[]> cells) {
			var worlds = DupeTables.Rows(View);
			var landing = DupeTables.Landing(worlds, Filter);
			bool headings = DlcManager.FeatureClusterSpaceEnabled() && Filter == DupeTables.AllWorlds;
			foreach (var world in worlds) {
				if (!Shows(world.World)) continue;
				sheet.Region(headings ? DupeTables.WorldName(world.World) : null, columns);
				foreach (var row in world.Rows) {
					var rowCells = cells(row);
					if (ReferenceEquals(row.Identity, landing)) rowCells[0].LandHere = () => true;
					sheet.Row(name(row), row.Identity, rowCells);
				}
			}
		}

		/// <summary>The duplicant's name, over the game's own widget for it.</summary>
		protected NodeVtable NameCell(DupeTables.DupeRow row) {
			var node = GraphNodes.Text(() => row.Identity.GetProperName());
			node.Target = row.Row.GetWidget(View.columns["Names"]);
			return node;
		}

		protected bool Shows(int world) => Filter == DupeTables.AllWorlds || Filter == world;

		// The filter is chosen when the game has its rows: on the first opening it fills them on
		// its first update after showing the screen.
		private bool _filterChosen;

		public override void OnPush() {
			base.OnPush();
			_filterChosen = false;
			Filter = DupeTables.AllWorlds;
		}

		/// <summary>Called at the top of each table's Build: the opening filter, once the rows exist.</summary>
		protected void ChooseFilter() {
			if (_filterChosen || View.all_sortable_rows.Count == 0) return;
			_filterChosen = true;
			Filter = DupeTables.OpeningFilter(FilterWorlds());
		}
	}

	/// <summary>
	/// What the three duplicant tables (priorities, consumables, vitals) share: the game's
	/// rows grouped by world, the world filter on Tab, the game's sort state as a
	/// <see cref="SheetSort"/>.
	///
	/// The rows are the game's own (<see cref="TableScreen.all_sortable_rows"/>), in the order
	/// the game's sort left them, so a sort is the game's. They are grouped by world in the
	/// cluster's order, then the stored duplicants (the game's world 255).
	/// </summary>
	public static class DupeTables {
		/// <summary>The keys of every duplicant table: Tab and Shift+Tab are the world filter.</summary>
		public static readonly InputCategory Keys = new InputCategory("management_tables", () => STRINGS.ONIACCESS.KEY_CATEGORIES.MANAGEMENT_TABLES, inMenus: true);

		/// <summary>The game's world id for duplicants in storage (pods, rockets in flight).</summary>
		public const int StoredWorld = 255;

		/// <summary>The filter that shows every world.</summary>
		public const int AllWorlds = -1;

		public static void RegisterInput() {
			InputManager.Register("tables.next_world", () => STRINGS.ONIACCESS.TABLE.SWITCH_WORLD, Keys, () => CycleWorld(1))
				.AddBinding(KeyCode.Tab).Repeating();
			InputManager.Register("tables.prev_world", () => STRINGS.ONIACCESS.TABLE.SWITCH_WORLD, Keys, () => CycleWorld(-1))
				.AddBinding(KeyCode.Tab, shift: true).Repeating();
		}

		/// <summary>One duplicant row of the game's table.</summary>
		public struct DupeRow {
			public TableRow Row;
			public IAssignableIdentity Identity;
			public int World;
			public MinionIdentity Live => Identity as MinionIdentity;
			public StoredMinionIdentity Stored => Identity as StoredMinionIdentity;
		}

		/// <summary>One world's rows, in the game's order.</summary>
		public sealed class WorldRows {
			public int World;
			public readonly List<DupeRow> Rows = new List<DupeRow>();
		}

		/// <summary>The game's duplicant rows, grouped by world: the cluster's worlds in the
		/// game's sorted order, then storage. A world with no duplicant has no group.</summary>
		public static List<WorldRows> Rows(TableScreen view) {
			var byWorld = new Dictionary<int, WorldRows>();
			foreach (var row in view.all_sortable_rows) {
				if (row == null) continue; // destroyed this frame; the game removes it on its next refresh
				var identity = row.GetIdentity();
				if (identity == null || (identity as Object) == null) continue;
				int world = identity is MinionIdentity live ? live.GetMyWorldId() : StoredWorld;
				if (!byWorld.TryGetValue(world, out var group)) byWorld[world] = group = new WorldRows { World = world };
				group.Rows.Add(new DupeRow { Row = row, Identity = identity, World = world });
			}
			var result = new List<WorldRows>();
			foreach (int id in ClusterManager.Instance.GetWorldIDsSorted())
				if (byWorld.TryGetValue(id, out var group)) {
					result.Add(group);
					byWorld.Remove(id);
				}
			// Storage last; anything the cluster's list does not name (it never should) before it,
			// so no duplicant is ever left out.
			foreach (var kv in byWorld)
				if (kv.Key != StoredWorld) result.Add(kv.Value);
			if (byWorld.TryGetValue(StoredWorld, out var stored)) result.Add(stored);
			return result;
		}

		/// <summary>A world's name as a filter and as a region heading.</summary>
		public static string WorldName(int world) {
			if (world == StoredWorld) return STRINGS.ONIACCESS.TABLE.STORED;
			if (world == AllWorlds) return STRINGS.ONIACCESS.TABLE.ALL_WORLDS;
			var container = ClusterManager.Instance.GetWorld(world);
			return container != null ? container.GetProperName() : world.ToString();
		}

		/// <summary>A column's header, pressing the game's own sort toggle for it.
		/// <paramref name="firstIsDescending"/> says which way the column's own comparison orders
		/// the rows before the game reverses it.</summary>
		public static NodeVtable SortHeader(TableScreen view, TableColumn column, System.Func<string> name,
			bool firstIsDescending, bool alphabetical = false) {
			var node = GraphSheet.SortHeader(name, () => SortOf(view, column, firstIsDescending),
				() => Press.Click(column.column_sort_toggle), alphabetical);
			node.Target = column.column_sort_toggle;
			return node;
		}

		/// <summary>The header over the duplicants' names: the game's alphabetical sort.</summary>
		public static NodeVtable NameHeader(TableScreen view) =>
			SortHeader(view, view.columns["Names"], () => STRINGS.UI.VITALSSCREEN_NAME, firstIsDescending: false, alphabetical: true);

		private static SheetSort SortOf(TableScreen view, TableColumn column, bool firstIsDescending) {
			if (view.active_sort_column != column) return SheetSort.None;
			bool descending = firstIsDescending != view.sort_is_reversed;
			return descending ? SheetSort.Descending : SheetSort.Ascending;
		}

		// ---- the world filter ----

		/// <summary>A table screen with a world filter: the Tab keys find it through this.</summary>
		public interface IFiltered {
			/// <summary>The worlds that have rows, in table order.</summary>
			List<int> FilterWorlds();
			int Filter { get; set; }
			/// <summary>The duplicant to land on after the filter changed.</summary>
			object FirstRow();
		}

		/// <summary>The filter a table opens with: the active world when duplicants live on more
		/// than one, else every world.</summary>
		public static int OpeningFilter(List<int> worlds) {
			if (worlds.Count <= 1) return AllWorlds;
			int active = ClusterManager.Instance.activeWorldId;
			return worlds.Contains(active) ? active : AllWorlds;
		}

		private static void CycleWorld(int direction) {
			var screen = ScreenManager.Focused as IFiltered;
			if (screen == null) return;
			var worlds = screen.FilterWorlds();
			if (worlds.Count <= 1) return; // one world: nothing to filter
			var cycle = new List<int>(worlds) { AllWorlds };
			int at = cycle.IndexOf(screen.Filter);
			if (at < 0) at = cycle.Count - 1;
			screen.Filter = cycle[(at + direction + cycle.Count) % cycle.Count];
			// The world, then the first row shown. Where focus is on that row already nothing
			// lands, so the line is read again after the world's name.
			var first = screen.FirstRow();
			var nav = Navigation.Active as GraphNavigator;
			var focused = nav?.FocusedNodeId != null ? nav.CurrentRender?.NodeAt(nav.FocusedNodeId) : null;
			if (first != null && ReferenceEquals(GraphSheet.RowObject(focused), first) && Navigation.ReadFocused(WorldName(screen.Filter)))
				return;
			Tts.Speak(WorldName(screen.Filter), SpeechKind.KeyAnswer);
			Navigation.FocusRow(first);
		}

		/// <summary>A plain text cell of a table, for a row of nodes. <paramref name="live"/> when
		/// a change under the focus should be spoken (not for a value that ticks all the time).</summary>
		public static NodeVtable Cell(System.Func<string> text, bool live) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new[] { live ? GraphNodes.ValuePart(text) : GraphNodes.LabelPart(text) },
		};

		/// <summary>The duplicant focus lands on when a table opens: the first of the active
		/// world's, else the first shown.</summary>
		public static object Landing(List<WorldRows> worlds, int filter) {
			object first = null;
			foreach (var world in worlds) {
				if (filter != AllWorlds && world.World != filter) continue;
				if (world.Rows.Count == 0) continue;
				if (world.World == ClusterManager.Instance.activeWorldId) return world.Rows[0].Identity;
				if (first == null) first = world.Rows[0].Identity;
			}
			return first;
		}

		/// <summary>What a stored duplicant's cell says: the game's "N/A" and why.</summary>
		public static string NotAvailable(StoredMinionIdentity stored) =>
			STRINGS.UI.TABLESCREENS.NA + ", " + string.Format(STRINGS.UI.TABLESCREENS.INFORMATION_NOT_AVAILABLE_TOOLTIP,
				stored.GetStorageReason(), stored.GetProperName());
	}
}

using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Graph;
using OniAccess.UI.Controls;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// What the three duplicant tables (priorities, consumables, vitals) share: the game's
	/// rows grouped by world, the world filter on Tab, the game's sort state as a
	/// <see cref="SheetSort"/>, and focusing a row by its duplicant.
	///
	/// The rows are the game's own (<see cref="TableScreen.all_sortable_rows"/>), in the order
	/// the game's sort left them, so a sort is the game's. They are grouped by world in the
	/// cluster's order, then the stored duplicants (the game's world 255).
	/// </summary>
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

		protected bool Shows(int world) => Filter == DupeTables.AllWorlds || Filter == world;

		/// <summary>Whether the regions carry the worlds' names: in Spaced Out, with every world shown.</summary>
		protected bool WorldHeadings => DupeTables.ShowsWorlds && Filter == DupeTables.AllWorlds;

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

	public static class DupeTables {
		/// <summary>The keys of every duplicant table: Tab and Shift+Tab are the world filter.</summary>
		public static readonly InputCategory Keys = new InputCategory("management_tables");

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
			public bool IsStored => Identity is StoredMinionIdentity;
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

		/// <summary>Whether the game splits its tables by world at all (Spaced Out).</summary>
		public static bool ShowsWorlds => DlcManager.FeatureClusterSpaceEnabled();

		/// <summary>How a column of the game's table is sorted now. <paramref name="firstIsDescending"/>
		/// says which way the column's own comparison orders the rows before the game reverses it.</summary>
		public static SheetSort SortOf(TableScreen view, TableColumn column, bool firstIsDescending) {
			if (column == null || view.active_sort_column != column) return SheetSort.None;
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
			if (worlds.Count <= 1) return; // one world: nothing to filter, as today
			var cycle = new List<int>(worlds) { AllWorlds };
			int at = cycle.IndexOf(screen.Filter);
			if (at < 0) at = cycle.Count - 1;
			screen.Filter = cycle[(at + direction + cycle.Count) % cycle.Count];
			// The world, then the first row shown. Where focus is on that row already nothing
			// lands, so the line is read here with the world.
			var target = CellOf(screen.FirstRow(), -1);
			if (target != null && target.Equals(Navigation.FocusedIdentity)) {
				Tts.Speak(WorldName(screen.Filter) + ", " + Navigation.FocusedText(), SpeechKind.KeyAnswer);
				return;
			}
			Tts.Speak(WorldName(screen.Filter), SpeechKind.KeyAnswer);
			if (target != null) Navigation.FocusNode(target);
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

		/// <summary>The header over the duplicants' names: the game's alphabetical sort.</summary>
		public static NodeVtable NameHeader(TableScreen view) {
			var column = view.columns["Names"];
			var node = GraphSheet.SortHeader(() => STRINGS.UI.VITALSSCREEN_NAME,
				() => SortOf(view, column, firstIsDescending: false),
				() => Press.Click(column.column_sort_toggle));
			node.Target = column.column_sort_toggle;
			return node;
		}

		/// <summary>What a stored duplicant's cell says: the game's "N/A" and why.</summary>
		public static string NotAvailable(StoredMinionIdentity stored) =>
			STRINGS.UI.TABLESCREENS.NA + ", " + string.Format(STRINGS.UI.TABLESCREENS.INFORMATION_NOT_AVAILABLE_TOOLTIP,
				stored.GetStorageReason(), stored.GetProperName());

		/// <summary>
		/// A double click on a button, as a player makes it: a first click, then a second
		/// with a click count of two. <see cref="Press.Click(Component)"/> sends single clicks
		/// only, and a <c>KButton</c> runs its double-click listeners only on a count of two.
		/// </summary>
		public static void DoubleClick(KButton button) {
			Press.Click(button);
			if (!Press.Shown(button)) return;
			var system = UnityEngine.EventSystems.EventSystem.current;
			var data = new PointerEventData(system) {
				button = PointerEventData.InputButton.Left,
				clickCount = 2,
				position = Press.ScreenPoint(button),
				pointerPress = button.gameObject,
				rawPointerPress = button.gameObject,
				pointerClick = button.gameObject,
				eligibleForClick = true,
			};
			ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
		}

		/// <summary>Move focus to a row of the focused table by the object it stands for,
		/// keeping the column focus is in. The landing is read after anything said this frame.</summary>
		public static void FocusRow(object rowRef) => FocusRow(rowRef, -1, quiet: false);

		/// <summary>
		/// A click that leaves the control selected. <see cref="Press.Click(Component)"/> clears
		/// the selection after its click, so Enter does not reach the control again; a control
		/// that opens a panel which closes itself when it loses the selection (the priority
		/// header's list, <c>SelectablePanel</c>) needs the selection kept, as a mouse keeps it
		/// while it moves to the panel's entry.
		/// </summary>
		public static bool ClickKeepingSelection(Component control) {
			if (!Press.Shown(control)) return false;
			var system = UnityEngine.EventSystems.EventSystem.current;
			var data = new PointerEventData(system) {
				button = PointerEventData.InputButton.Left,
				clickCount = 1,
				position = Press.ScreenPoint(control),
				pointerPress = control.gameObject,
				rawPointerPress = control.gameObject,
				pointerClick = control.gameObject,
				eligibleForClick = true,
			};
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerClickHandler);
			return true;
		}

		/// <summary>Move focus to a cell of a row of the focused screen's table, found by the
		/// row's object: at <paramref name="column"/>, or the column focus is in when it is -1.
		/// <paramref name="quiet"/> for a cell the player has just been told about.
		/// <c>GraphSheet</c> makes its cells' identities itself, so the cell is looked up in a
		/// fresh render of the screen.</summary>
		public static bool FocusRow(object rowRef, int column, bool quiet) {
			var target = CellOf(rowRef, column);
			if (target == null) return false;
			Navigation.FocusNode(target, quiet);
			return true;
		}

		/// <summary>The identity of a row's cell in a fresh render of the focused screen, or null.</summary>
		private static ControlId CellOf(object rowRef, int column) {
			if (rowRef == null) return null;
			var nav = Navigation.Active as GraphNavigator;
			var render = nav?.PeekRender();
			if (render == null) return null;
			var focused = nav.FocusedNodeId;
			if (column < 0 && focused != null && nav.CurrentRender?.NodeAt(focused) is GraphNode at) column = at.Vtable.Column;
			// The row's primary carries the object; its other cells share its row key.
			GraphNode primary = null;
			foreach (var node in render.Order)
				if (node.Vtable.Column == 0 && node.Vtable.RowKey != null && RowOf(node, rowRef)) { primary = node; break; }
			if (primary == null) return null;
			if (column > 0)
				foreach (var node in render.Order)
					if (node.Vtable.Column == column && Equals(node.Vtable.RowKey, primary.Vtable.RowKey)) return node.Id;
			return primary.Id;
		}

		// Whether a row's primary cell stands for this object: by reference for a game object,
		// by value for a key made of values (a schedule and a row number).
		private static bool RowOf(GraphNode primary, object rowRef) =>
			rowRef is System.ValueType ? Equals(primary.Id.Reference, rowRef) : primary.Id.ReferenceMatches(rowRef);
	}
}

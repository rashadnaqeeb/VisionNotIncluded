using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The mode of one of the game's drag tools: dig, cancel, deconstruct,
	/// prioritize, disinfect, sweep, attack, mop, capture, harvest, empty pipe,
	/// disconnect, paste blueprint, and any other drag tool.
	///
	/// The player selects rectangles with the cursor (two corners each, or the
	/// big cursor's area, or single cells), hears each rectangle's size and
	/// target count, and confirms. Each rectangle is then given to the game's
	/// tool as a mouse drag from one corner to the other: tool rectangles are
	/// one of the places the mod drives the game's tool directly, with the
	/// cursor standing in for the mouse (<c>DragTool.OnLeftClickDown</c> and
	/// <c>OnLeftClickUp</c>).
	/// </summary>
	internal sealed class DragToolMode: ToolMode {
		public static readonly InputCategory Keys = new InputCategory("tools", () => STRINGS.ONIACCESS.KEY_CATEGORIES.TOOLS, inMenus: false);
		private static readonly InputCategory[] KeysOnly = { Keys };

		private readonly ModToolInfo _info;
		private readonly RectangleSelection _selection = new RectangleSelection();
		private bool _singleMode;
		// The filters the tool had last frame: the game makes a new array when an
		// overlay switches them and when it puts the player's own back.
		private ToolParameterMenu.ToggleData[] _filters;

		public DragToolMode(DragTool tool) : base(tool) {
			_info = ToolCatalog.Find(tool);
		}

		/// <summary>The drag tool's mode, or null when another mode is current.</summary>
		public static DragToolMode Active => ToolModes.Current as DragToolMode;

		private DragTool Drag => (DragTool)Tool;

		public override IReadOnlyList<InputCategory> Categories => KeysOnly;

		private bool IsLineMode => _info != null && _info.IsLineMode;

		public bool HasSelection => _selection.HasSelection;

		public void ClearSelection() => _selection.ClearAll();

		public override int PendingCorner => _singleMode ? Grid.InvalidCell : _selection.PendingFirstCorner;

		public override bool IsCellSelected(int cell) => _selection.IsCellSelected(cell);

		public override void Started() {
			if (Tool is FilteredDragTool filtered) _filters = filtered.currentFilters;
		}

		public override void Tick() => WatchFilters();

		// ---- the tool's line ----

		public string Label => _info != null ? _info.Label() : (string)STRINGS.ONIACCESS.TOOLS.FALLBACK_LABEL;

		/// <summary>"Name, filter, priority", each part only when the tool has it.</summary>
		public override string Announcement() {
			string label = Label;
			string priority = TakesPriority ? PriorityFormat.FormatPriority(PriorityScreen.GetLastSelectedPriority()) : null;
			string filter = ActiveFilterName();
			if (filter != null && priority != null)
				return string.Format(STRINGS.ONIACCESS.TOOLS.ACTIVATION_WITH_FILTER, label, filter, priority);
			if (priority != null || filter != null)
				return string.Format(STRINGS.ONIACCESS.TOOLS.ACTIVATION, label, priority ?? filter);
			return string.Format(STRINGS.ONIACCESS.TOOLS.ACTIVATION_PLAIN, label);
		}

		private static PriorityScreen PriorityScreen => ToolMenu.Instance.PriorityScreen;

		/// <summary>Whether the tool takes a priority: the game shows its
		/// priority buttons while such a tool is active.</summary>
		public static bool TakesPriority => PriorityScreen.gameObject.activeSelf;

		/// <summary>Whether the tool has filters or modes: the game shows its
		/// parameter menu while such a tool is active. The menu keeps the last
		/// tool's toggles after it is cleared, so its contents are read only
		/// while it shows.</summary>
		public static bool HasFilters => ToolMenu.Instance.toolParameterMenu.content.activeSelf;

		/// <summary>The name of the one filter that is on. None for a menu of
		/// check boxes (dig), whose boxes are independent: as the game's
		/// <c>ToolParameterMenu.PopulateMenu</c> has it, one inclusive toggle
		/// makes the whole menu check boxes.</summary>
		public static string ActiveFilterName() {
			if (!HasFilters) return null;
			var toggles = ToolMenu.Instance.toolParameterMenu.currentTogglesData;
			foreach (var toggle in toggles)
				if (toggle.isToggleInclusive) return null;
			foreach (var toggle in toggles)
				if (toggle.state == ToolParameterMenu.ToggleState.On) return FilterName(toggle.name);
			return null;
		}

		/// <summary>The game's name for a filter.</summary>
		public static string FilterName(string filter) => Strings.Get("STRINGS.UI.TOOLS.FILTERLAYERS." + filter + ".NAME");

		// ---- filters the game switches ----

		// Switching to a utility overlay makes the game set a filtered tool to that
		// utility, and leaving it puts the player's filter back
		// (FilteredDragTool.OnOverlayChanged; the dig tool keeps its own). The
		// filters are read after the game has changed them.
		private void WatchFilters() {
			if (!(Tool is FilteredDragTool filtered)) return;
			var filters = filtered.currentFilters;
			if (ReferenceEquals(filters, _filters)) return;
			_filters = filters;
			bool hadSelection = _selection.HasSelection;
			_selection.ClearAll();
			string line;
			if (filtered.isOverlayDriven) line = STRINGS.ONIACCESS.TOOLS.FILTERED;
			else if (filtered.IsActiveLayer(ToolParameterMenu.FILTERLAYERS.ALL)) line = STRINGS.ONIACCESS.TOOLS.FILTER_REMOVED;
			else line = ActiveFilterName() ?? (string)STRINGS.ONIACCESS.TOOLS.FILTERED;
			if (hadSelection) line += ", " + STRINGS.ONIACCESS.TOOLS.SELECTION_CLEARED;
			Tts.Speak(line, SpeechKind.LiveChange);
		}

		// ---- rectangle selection ----

		public override void CursorMoved(int cell) {
			int corner = PendingCorner;
			if (corner == Grid.InvalidCell || cell == _selection.LastDragCell) return;
			_selection.LastDragCell = cell;
			PlayDrag(RectangleGeometry.TileCountBetween(corner, cell));
		}

		private void PlayDrag(int tileCount) => ToolSounds.Drag(Drag.GetDragSound(), tileCount);

		/// <summary>Space: a corner, or the cell in single selection.</summary>
		public void Corner() {
			int cell = TileCursor.Cell;
			if (!Fog.IsRevealed(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			if (_singleMode) {
				_selection.AddRectangle(cell, cell);
				PlayDrag(1);
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CELL_SELECTED, SpeechKind.KeyAnswer);
				return;
			}
			// The big cursor gives both corners at once. A line tool ignores it.
			if (CursorSize.IsArea && !IsLineMode) {
				var (c1, c2) = CursorSize.Corners();
				_selection.AddRectangle(c1, c2);
				PlayDrag(RectangleGeometry.ComputeArea(c1, c2));
				Tts.Speak(Summary(c1, c2), SpeechKind.KeyAnswer);
				return;
			}
			if (!LineAllows(cell)) return;
			if (_selection.SetCorner(cell, out var rect) == RectangleSelection.SetCornerResult.FirstCornerSet) {
				PlayDrag(1);
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CORNER_SET, SpeechKind.KeyAnswer);
				return;
			}
			PlayDrag(RectangleGeometry.ComputeArea(rect.Cell1, rect.Cell2));
			Tts.Speak(Summary(rect.Cell1, rect.Cell2), SpeechKind.KeyAnswer);
		}

		private string Summary(int c1, int c2) =>
			RectangleGeometry.BuildRectSummary(c1, c2, _info?.CountTargets, countInCells: _info?.CountTargetsInCells);

		// A line tool's second corner is the first's neighbour in a row or column.
		private bool LineAllows(int cell) {
			int first = _selection.PendingFirstCorner;
			if (!IsLineMode || first == Grid.InvalidCell) return true;
			int dx = Math.Abs(Grid.CellColumn(cell) - Grid.CellColumn(first));
			int dy = Math.Abs(Grid.CellRow(cell) - Grid.CellRow(first));
			if ((dx == 0 || dy == 0) && dx + dy <= 1) return true;
			MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.DISCONNECT_TOO_FAR);
			return false;
		}

		/// <summary>Shift+Space: take the cursor cell out of the selection.</summary>
		public void ClearCell() {
			if (_selection.ExcludeCell(TileCursor.Cell))
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CELL_CLEARED, SpeechKind.KeyAnswer);
			else
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NOT_SELECTED);
		}

		/// <summary>Ctrl+G: single cells or rectangles.</summary>
		public void ToggleSingleMode() {
			_singleMode = !_singleMode;
			if (_singleMode && _selection.PendingFirstCorner != Grid.InvalidCell) _selection.ClearAll();
			Tts.Speak(_singleMode ? STRINGS.ONIACCESS.TOOLS.SINGLE_MODE_ON : STRINGS.ONIACCESS.TOOLS.SINGLE_MODE_OFF, SpeechKind.KeyAnswer);
		}

		// ---- confirming ----

		/// <summary>Enter: apply the tool to the selection, or to the cursor when
		/// nothing is selected, and leave the tool. Every confirm leaves it.</summary>
		public void Confirm() {
			int cell = TileCursor.Cell;
			if (!_selection.HasSelection) {
				if (!Fog.IsRevealed(cell)) {
					MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
					return;
				}
				if (CursorSize.IsArea && !IsLineMode) {
					var (c1, c2) = CursorSize.Corners();
					_selection.AddRectangle(c1, c2);
				} else {
					_selection.AutoSelectSingle(cell);
				}
			}
			if (_selection.PendingFirstCorner != Grid.InvalidCell) {
				if (!Fog.IsRevealed(cell)) {
					MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
					return;
				}
				if (!LineAllows(cell)) return;
				_selection.SetCorner(cell, out _);
			}
			Submit();
		}

		private void Submit() {
			// Counted before anything is submitted: the tool changes the cells,
			// and a count afterwards reads nothing.
			string summary = ConfirmSummary(out int total);
			if (total == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NO_VALID_CELLS);
				ToolModes.Leave();
				return;
			}
			var rects = _selection.GetRectangles();
			try {
				for (int i = 0; i < rects.Count; i++) {
					// The game's confirm sound for the last rectangle only.
					DragToolPatches.SuppressConfirmSound = i < rects.Count - 1;
					Drag.OnLeftClickDown(Grid.CellToPosCCC(rects[i].Cell1, Grid.SceneLayer.Move));
					Drag.OnLeftClickUp(Grid.CellToPosCCC(rects[i].Cell2, Grid.SceneLayer.Move));
				}
			} finally {
				DragToolPatches.SuppressConfirmSound = false;
			}
			Tts.Speak(summary, SpeechKind.KeyAnswer);
			ToolModes.Leave();
		}

		// Cells are counted once across overlapping rectangles, and only
		// revealed ones, which are the only ones the game's drag acts on.
		private string ConfirmSummary(out int total) {
			var cells = new HashSet<int>();
			int count = 0;
			int plants = 0;
			var seenPlants = new HashSet<GameObject>();
			bool uproot = ToolCounts.DigUproots();
			foreach (var r in _selection.GetRectangles()) {
				r.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				for (int y = minY; y <= maxY; y++)
					for (int x = minX; x <= maxX; x++) {
						int cell = Grid.XYToCell(x, y);
						if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell) || !cells.Add(cell)) continue;
						count += _info?.CountTargets != null ? _info.CountTargets(cell) : 1;
						if (uproot) plants += ToolCounts.Uproot(cell, seenPlants);
					}
			}
			if (_info?.CountTargetsInCells != null) count = _info.CountTargetsInCells(cells);
			total = count + plants;

			string priority = "";
			if (TakesPriority) {
				var p = PriorityScreen.GetLastSelectedPriority();
				priority = p.priority_class == PriorityScreen.PriorityClass.topPriority
					? (string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY
					: p.priority_value.ToString();
			}
			if (count == 0 && plants > 0) return UprootCount(plants);
			string format = _info != null ? _info.ConfirmFormat() : (string)STRINGS.ONIACCESS.TOOLS.CONFIRM_DIG;
			// The singular line where the plural reads wrong for one, as Counted.Of
			// chooses; these lines carry the priority too, so the choice is made here.
			if (count == 1 && _info?.ConfirmFormatOne != null) format = _info.ConfirmFormatOne();
			string noun = count == 1 ? (string)STRINGS.ONIACCESS.TOOLS.ITEM_SINGULAR : (string)STRINGS.ONIACCESS.TOOLS.ITEM_PLURAL;
			string summary = string.Format(format, count, priority, noun);
			return plants > 0 ? summary + ", " + UprootCount(plants) : summary;
		}

		private static string UprootCount(int plants) => plants == 1
			? (string)STRINGS.ONIACCESS.TOOLS.CONFIRM_DIG_UPROOT_ONE
			: string.Format(STRINGS.ONIACCESS.TOOLS.CONFIRM_DIG_UPROOT_MANY, plants);

		/// <summary>Ctrl+Delete, cancel tool only: drag the cancel tool over the
		/// whole active world and leave it.</summary>
		public void CancelEntireMap() {
			if (!(Tool is CancelTool cancel)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.CANCEL_ALL_ONLY);
				return;
			}
			var world = ClusterManager.Instance.activeWorld;
			cancel.OnLeftClickDown(new Vector3(world.minimumBounds.x, world.minimumBounds.y, 0f));
			cancel.OnLeftClickUp(new Vector3(world.maximumBounds.x, world.maximumBounds.y, 0f));
			string filter = ActiveFilterName() ?? FilterName(ToolParameterMenu.FILTERLAYERS.ALL);
			Tts.Speak(string.Format(STRINGS.ONIACCESS.TOOLS.CANCEL_ALL_MAP, filter), SpeechKind.KeyAnswer);
			ToolModes.Leave();
		}

		// ---- priority ----

		/// <summary>0 to 9: press the game's priority button. 0 is the
		/// emergency priority.</summary>
		public void SetPriority(int digit) {
			if (!TakesPriority) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NO_PRIORITY);
				return;
			}
			var screen = PriorityScreen;
			var button = digit == 0 ? screen.button_emergency : screen.buttons_basic[digit - 1];
			if (!Press.Click(button.toggle)) {
				Log.Error("DragToolMode: the priority button for " + digit + " is not showing");
				return;
			}
			// The tool menu's buttons are made without their selection sound; the
			// game's own priority keys play this one.
			PriorityScreen.PlayPriorityConfirmSound(button.priority);
			Tts.Speak(PriorityFormat.FormatPriority(screen.GetLastSelectedPriority()), SpeechKind.KeyAnswer);
		}

		// ---- filters ----

		/// <summary>F: the tool's filter menu.</summary>
		public void OpenFilters() {
			if (!HasFilters) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NO_FILTER);
				return;
			}
			FilterMenu.Open();
		}

		/// <summary>A filter the player chose from the menu changed what is
		/// selectable: the selection is cleared, and whether there was one is said.</summary>
		public bool ClearSelectionForFilter() {
			bool had = _selection.HasSelection;
			_selection.ClearAll();
			return had;
		}
	}
}

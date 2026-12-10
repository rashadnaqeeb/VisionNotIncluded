using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Tools.Sections;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The mode of a sandbox tool. The brush tools (brush, sprinkle, heat,
	/// stress, clear floor, destroy, reveal, critter) take rectangles as the
	/// drag tools do, in place of the game's round brush; the others (fill,
	/// spawn, story trait, sample) act on the cursor cell.
	///
	/// A brush is driven as the game's brush stroke is: its cells are put in
	/// <c>cellsInRadius</c> and its <c>Paint</c> runs, which is the tool
	/// rectangle bypass the end state lists. The single-cell tools get the
	/// game's click at the cursor.
	/// </summary>
	internal sealed class SandboxMode: ToolMode {
		public static readonly InputCategory Keys = new InputCategory("sandbox", () => STRINGS.ONIACCESS.KEY_CATEGORIES.SANDBOX, inMenus: false);
		private static readonly InputCategory[] KeysOnly = { Keys };

		private static readonly HashSet<Type> RectangleTools = new HashSet<Type> {
			typeof(SandboxBrushTool),
			typeof(SandboxSprinkleTool),
			typeof(SandboxHeatTool),
			typeof(SandboxStressTool),
			typeof(SandboxClearFloorTool),
			typeof(SandboxDestroyerTool),
			typeof(SandboxFOWTool),
			typeof(SandboxCritterTool),
		};

		private static readonly HashSet<Type> CellTools = new HashSet<Type> {
			typeof(SandboxFloodTool),
			typeof(SandboxSpawnerTool),
			typeof(SandboxStoryTraitTool),
			typeof(SandboxSampleTool),
		};

		public static bool Handles(InterfaceTool tool) {
			var type = tool.GetType();
			return RectangleTools.Contains(type) || CellTools.Contains(type);
		}

		private readonly RectangleSelection _selection = new RectangleSelection();
		private readonly bool _rectangles;

		public SandboxMode(InterfaceTool tool) : base(tool) {
			_rectangles = RectangleTools.Contains(tool.GetType());
		}

		public static SandboxMode Active => ToolModes.Current as SandboxMode;

		public override IReadOnlyList<InputCategory> Categories => KeysOnly;

		public override int PendingCorner => _rectangles ? _selection.PendingFirstCorner : Grid.InvalidCell;

		// The reveal tool is the one tool that works in the fog.
		private bool AllowsUnexplored => Tool is SandboxFOWTool;

		private bool Usable(int cell) => AllowsUnexplored || Fog.IsRevealed(cell);

		/// <summary>The tool's name on the game's sandbox toolbar. The fill tool
		/// on a revealed cell also says how far it would fill.</summary>
		public override string Announcement() {
			string label = Label(Tool);
			int cell = TileCursor.Cell;
			if (Tool is SandboxFloodTool flood && Fog.IsRevealed(cell))
				return label + ", " + FloodFillSection.Describe(flood, cell);
			return label;
		}

		/// <summary>The name the game's sandbox toolbar gives a tool.</summary>
		public static string Label(InterfaceTool tool) {
			string name = tool.GetType().Name;
			foreach (var collection in ToolMenu.Instance.sandboxTools)
				foreach (var info in collection.tools)
					if (info.toolName == name) return info.text;
			return STRINGS.ONIACCESS.SANDBOX.TOOL_FALLBACK;
		}

		public override void CursorMoved(int cell) {
			int corner = PendingCorner;
			if (corner == Grid.InvalidCell || cell == _selection.LastDragCell) return;
			_selection.LastDragCell = cell;
			ToolSounds.Drag("Tile_Drag", RectangleGeometry.TileCountBetween(corner, cell));
		}

		/// <summary>Space: a corner of a rectangle, or the tool at the cursor.</summary>
		public void Corner() {
			int cell = TileCursor.Cell;
			if (!_rectangles) {
				if (!Fog.IsRevealed(cell)) {
					MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
					return;
				}
				ApplyAt(cell);
				return;
			}
			if (!Usable(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			if (CursorSize.IsArea) {
				var (c1, c2) = CursorSize.Corners();
				_selection.AddRectangle(c1, c2);
				ToolSounds.Drag("Tile_Drag", RectangleGeometry.ComputeArea(c1, c2));
				Tts.Speak(RectangleGeometry.BuildRectSummary(c1, c2, null, AllowsUnexplored), SpeechKind.KeyAnswer);
				return;
			}
			if (_selection.SetCorner(cell, out var rect) == RectangleSelection.SetCornerResult.FirstCornerSet) {
				ToolSounds.Drag("Tile_Drag", 1);
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CORNER_SET, SpeechKind.KeyAnswer);
				return;
			}
			ToolSounds.Drag("Tile_Drag", RectangleGeometry.ComputeArea(rect.Cell1, rect.Cell2));
			Tts.Speak(RectangleGeometry.BuildRectSummary(rect.Cell1, rect.Cell2, null, AllowsUnexplored), SpeechKind.KeyAnswer);
		}

		/// <summary>Shift+Space: remove the last rectangle the cursor is in.</summary>
		public void ClearRectangle() {
			if (_rectangles && _selection.ClearRectAtCursor(TileCursor.Cell))
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.RECT_CLEARED, SpeechKind.KeyAnswer);
			else
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NOT_SELECTED);
		}

		/// <summary>Enter: apply to the selection, or the cursor, and leave the tool.</summary>
		public void Confirm() {
			int cell = TileCursor.Cell;
			if (!Usable(cell) || (!_rectangles && !Fog.IsRevealed(cell))) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			if (!_rectangles) {
				ApplyAt(cell);
				ToolModes.Leave();
				return;
			}
			// A pending first corner counts as a selection and is not completed
			// here: with no rectangle the selection has no cells.
			if (!_selection.HasSelection) {
				if (CursorSize.IsArea) {
					var (c1, c2) = CursorSize.Corners();
					_selection.AddRectangle(c1, c2);
				} else {
					_selection.AutoSelectSingle(cell);
				}
			}
			var cells = new HashSet<int>();
			foreach (var r in _selection.GetRectangles()) {
				r.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				for (int y = minY; y <= maxY; y++)
					for (int x = minX; x <= maxX; x++) {
						int c = Grid.XYToCell(x, y);
						if (Grid.IsValidCell(c) && Usable(c)) cells.Add(c);
					}
			}
			if (cells.Count == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NO_VALID_CELLS);
				ToolModes.Leave();
				return;
			}
			Paint((BrushTool)Tool, cells);
			Tts.Speak(Applied(cells.Count), SpeechKind.KeyAnswer);
			ToolModes.Leave();
		}

		private static string Applied(int count) => count == 1
			? (string)STRINGS.ONIACCESS.SANDBOX.APPLIED_ONE
			: string.Format(STRINGS.ONIACCESS.SANDBOX.APPLIED, count);

		// The game's brush stroke: the cells under the brush are cellsInRadius,
		// and Paint gives each to OnPaintCell once, measured from currentCell.
		// Paint skips cells on other worlds and, unless the tool affects
		// foundations, foundation cells, so the count said can exceed what is painted.
		private static void Paint(BrushTool brush, HashSet<int> cells) {
			brush.visitedCells.Clear();
			brush.cellsInRadius.Clear();
			int first = Grid.InvalidCell;
			foreach (int cell in cells) {
				if (first == Grid.InvalidCell) first = cell;
				brush.cellsInRadius.Add(cell);
			}
			brush.currentCell = first;
			brush.Paint();
		}

		// A single-cell tool at a cell: the game's click there.
		private static void ApplyAt(int cell) {
			var tool = PlayerController.Instance.ActiveTool;
			var pos = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
			if (tool is SandboxStoryTraitTool story) {
				string error = story.GetError(pos, out _, out _);
				if (error != null) {
					MapInput.Refuse(error);
					return;
				}
			}
			// Counted first: the fill changes the cells it counts. FillCount also
			// moves the fill tool's mouse cell to the cursor, so the fill starts
			// where its extent was counted.
			int count = tool is SandboxFloodTool flood ? FloodFillSection.FillCount(flood, cell) : 1;
			tool.OnLeftClickDown(pos);
			Tts.Speak(Applied(count), SpeechKind.KeyAnswer);
		}

		/// <summary>
		/// Ctrl+Space: sample the cursor cell into the tool's parameters. Stands in
		/// for the game's SandboxCopyElement key (Ctrl and a left click), which only
		/// the brush, sprinkle and fill tools answer, with
		/// <c>SandboxSampleTool.Sample</c> on the mouse cell.
		/// </summary>
		public void Sample() {
			if (!(Tool is SandboxBrushTool || Tool is SandboxSprinkleTool || Tool is SandboxFloodTool)) {
				MapInput.Refuse(STRINGS.ONIACCESS.SANDBOX.NO_SAMPLE);
				return;
			}
			int cell = TileCursor.Cell;
			if (!Fog.IsRevealed(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			SandboxSampleTool.Sample(cell);
			Tts.Speak(STRINGS.ONIACCESS.SANDBOX.SAMPLE, SpeechKind.KeyAnswer);
		}

		/// <summary>F: the parameter menu.</summary>
		public void OpenParameters() {
			if (SandboxToolParameterMenu.instance == null || !SandboxToolParameterMenu.instance.gameObject.activeInHierarchy) {
				MapInput.Refuse(STRINGS.ONIACCESS.GLANCE.SETTING_FILTER_NONE);
				return;
			}
			SandboxParameters.Open();
		}
	}
}

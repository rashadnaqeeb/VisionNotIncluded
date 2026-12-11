using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;
using OniAccess.Map.Tools;
using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;

namespace OniAccess.Map.Building {
	/// <summary>
	/// Placing a building: the mode that runs while one of the game's
	/// building tools is active (the prebuild tool, the build tool, the
	/// utility and wire tools), however it was turned on: the action menu, the
	/// game's copy-building key, a tutorial. Whether it runs, which building
	/// and which tool are read from the game every frame; the mod keeps only
	/// the player's own state (a line's start, rectangles) and what it last
	/// said.
	///
	/// The cursor stands in for the mouse: the mod moves the build tool's
	/// visualizer to the building's origin and clicks the tool there, as the game
	/// has no control to press. What is spoken after a click is what the game built
	/// (<see cref="PlacementResults"/>).
	/// </summary>
	public static class Placement {
		private enum RectMode { Off, Filled, Hollow }

		// One building in hand, from when its tool comes on until it goes.
		private sealed class Session {
			public BuildingDef Def;
			public System.Type ToolType;
			public Orientation Orientation;
			public int LineStart = Grid.InvalidCell;
			public RectMode RectMode;
			public readonly RectangleSelection Rects = new RectangleSelection();

			// The mod has ended the tool itself and said what happened.
			public bool LeaveQuietly;
		}

		// Null while nothing is being placed.
		private static Session _session;

		/// <summary>Whether a building is being placed.</summary>
		public static bool Active => _session != null;

		/// <summary>The building being placed, or null.</summary>
		public static BuildingDef Def => _session?.Def;

		/// <summary>The building the game's active tool places, or null when no
		/// building tool is active.</summary>
		public static BuildingDef ActiveDef() {
			var player = PlayerController.Instance;
			if (player == null) return null;
			switch (player.ActiveTool) {
				case BuildTool build: return build.def;
				case PrebuildTool prebuild: return prebuild.def;
				case BaseUtilityBuildTool utility: return utility.def;
				default: return null;
			}
		}

		/// <summary>Whether a tool is one of the game's building tools.</summary>
		internal static bool IsBuildingTool(InterfaceTool tool) =>
			tool is BuildTool || tool is PrebuildTool || tool is BaseUtilityBuildTool;

		private static bool InPrebuild => PlayerController.Instance.ActiveTool is PrebuildTool;

		private static bool BuildToolActive => PlayerController.Instance.ActiveTool is BuildTool;

		private static BaseUtilityBuildTool UtilityTool => PlayerController.Instance.ActiveTool as BaseUtilityBuildTool;

		/// <summary>The orientation the building would be placed in: the build
		/// tool's own while it is active, else the building's first one (the
		/// build tool starts there).</summary>
		public static Orientation CurrentOrientation() =>
			BuildToolActive ? BuildTool.Instance.GetBuildingOrientation : _session.Def.InitialOrientation;

		/// <summary>Whether rectangle mode is on.</summary>
		public static bool RectangleMode => Active && _session.RectMode != RectMode.Off;

		/// <summary>The rectangles laid out in rectangle mode.</summary>
		internal static RectangleSelection Rectangles => _session.Rects;

		/// <summary>A utility line's start, or <c>Grid.InvalidCell</c>.</summary>
		public static int LineStart => _session?.LineStart ?? Grid.InvalidCell;

		/// <summary>The pending first corner of a rectangle, for the rectangle size readout.</summary>
		internal static int PendingCorner() => RectangleMode ? _session.Rects.PendingCorner : Grid.InvalidCell;

		// ---- following the game ----

		/// <summary>Every frame: notice the game's building tool starting,
		/// stopping, changing between prebuild and build, and turning the
		/// building.</summary>
		internal static void Tick() {
			if (!TileCursor.GameReady) {
				// The colony is going away: nothing was cancelled.
				Reset();
				return;
			}
			var def = ActiveDef();
			if (def == null) {
				if (Active) Left();
				return;
			}
			if (def != Def) {
				Entered(def);
				return;
			}
			var toolType = PlayerController.Instance.ActiveTool.GetType();
			if (toolType != _session.ToolType) {
				_session.ToolType = toolType;
				_session.Orientation = CurrentOrientation();
				ToolChanged();
				return;
			}
			var orientation = CurrentOrientation();
			if (orientation != _session.Orientation) {
				// The game turned it: its own rotate key, or a new material or
				// blueprint, which starts the build tool again at the first orientation.
				_session.Orientation = orientation;
				Tts.Speak(RotationLine(), SpeechKind.LiveChange);
			}
		}

		private static void Entered(BuildingDef def) {
			_session = new Session { Def = def, ToolType = PlayerController.Instance.ActiveTool.GetType() };
			_session.Orientation = CurrentOrientation();
			string name = BuildMenu.NameWithOrientation(def, _session.Orientation);
			if (InPrebuild) {
				Tts.Speak(string.Format(STRINGS.ONIACCESS.BUILD_MENU.PREBUILD_ERROR, name, PrebuildError()), SpeechKind.KeyAnswer);
				return;
			}
			string materials = BuildMenu.MaterialSummary();
			Tts.Speak(materials == null ? name
				: string.Format(STRINGS.ONIACCESS.BUILD_MENU.NAME_AND_MATERIALS, name, materials), SpeechKind.KeyAnswer);
		}

		/// <summary>The building in hand was chosen again: start afresh and say it.</summary>
		internal static void Restart() => Entered(_session.Def);

		private static void ToolChanged() {
			if (InPrebuild) {
				// The game cannot build it any more (a material ran out).
				Tts.Speak(PrebuildError(), SpeechKind.LiveChange);
				return;
			}
			// It can be built now (a material arrived, or another was chosen).
			Tts.Speak(BuildMenu.MaterialSummary(), SpeechKind.LiveChange);
		}

		private static void Left() {
			bool quiet = _session.LeaveQuietly;
			_session = null;
			if (quiet) return;
			// Escape, a right click, or another tool: the game ended the placement.
			MapInput.PlaySound("Tile_Cancel");
			Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.CANCELED, SpeechKind.KeyAnswer);
		}

		internal static void Reset() => _session = null;

		/// <summary>End the placement from the mod (Enter after placing, Tab to
		/// the menu): the game's select tool, as Escape would give. The mod has
		/// said what happened; nothing more is said when the mode ends.</summary>
		internal static void ExitQuietly(bool sound = true) {
			_session.LeaveQuietly = true;
			// The game's own way out of a building tool: PlanScreen closes the
			// recipe and its category when the select tool comes on.
			SelectTool.Instance.Activate();
			if (sound) MapInput.PlaySound("Tile_Cancel");
		}

		// After a click: a building the world may hold only one of ends the
		// tool (BuildTool.PostProcessBuild turns on the select tool), and the
		// "placed" just spoken is all there is to say.
		private static void AfterClick() {
			if (ActiveDef() == null) _session.LeaveQuietly = true;
		}

		// The game's reason the building cannot be built, as its hover card shows it.
		private static string PrebuildError() {
			string error = PrebuildTool.Instance.GetComponent<PrebuildToolHoverTextCard>().errorMessage;
			return string.IsNullOrEmpty(error) ? STRINGS.ONIACCESS.BUILD_MENU.NOT_BUILDABLE : error;
		}

		// While the game will not let the building be built, every placing key
		// answers with the game's reason.
		private static bool RefusedInPrebuild() {
			if (!InPrebuild) return false;
			MapInput.Refuse(PrebuildError());
			return true;
		}

		// ---- the keys ----

		/// <summary>Whether the game's tool is still the one the mode follows: a
		/// key pressed on the frame the game ended the tool does nothing.</summary>
		internal static bool Current => Active && ActiveDef() == Def;

		/// <summary>Space: place here and stay, set a line's start or end, or a
		/// rectangle's corner.</summary>
		internal static void Place() {
			if (RefusedInPrebuild()) return;
			if (RectangleMode) SetCorner();
			else if (BuildMenu.IsUtility(_session.Def)) LineKey(exit: false);
			else PlaceOne(exit: false);
		}

		/// <summary>Enter: place and leave; lay the line or the rectangles and leave.</summary>
		internal static void Confirm() {
			if (RefusedInPrebuild()) return;
			if (RectangleMode) ConfirmRectangles();
			else if (BuildMenu.IsUtility(_session.Def)) LineKey(exit: true);
			else PlaceOne(exit: true);
		}

		/// <summary>Shift+Space: clear a line's start, a rectangle or the
		/// pending corner, else cancel a construction of this building here.</summary>
		internal static void Clear() {
			int cell = TileCursor.Cell;
			if (_session.LineStart != Grid.InvalidCell) {
				_session.LineStart = Grid.InvalidCell;
				Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.START_CLEARED, SpeechKind.KeyAnswer);
				return;
			}
			if (RectangleMode) {
				if (_session.Rects.ClearAt(cell)) {
					Tts.Speak(STRINGS.ONIACCESS.TOOLS.RECT_CLEARED, SpeechKind.KeyAnswer);
					return;
				}
				if (_session.Rects.PendingCorner != Grid.InvalidCell) {
					_session.Rects.Clear();
					Tts.Speak(STRINGS.ONIACCESS.TOOLS.SELECTION_CLEARED, SpeechKind.KeyAnswer);
					return;
				}
				// The open middle of a hollow rectangle: nothing to clear and
				// nothing to cancel there.
				if (_session.Rects.IsWithinBounds(cell)) {
					MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.NO_CONSTRUCTION);
					return;
				}
			}
			CancelConstruction(cell);
		}

		private static void CancelConstruction(int cell) {
			var go = ConstructionAt(cell);
			if (go == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.NO_CONSTRUCTION);
				return;
			}
			// What the game's cancel tool does to an order on a cell
			// (CancelTool.OnDragTool triggers Cancel on each object there).
			go.Trigger((int)GameHashes.Cancel);
			MapInput.PlaySound("Tile_Confirm_NegativeTool");
			Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.CANCEL_CONSTRUCTION, SpeechKind.KeyAnswer);
		}

		// A construction of the building in hand whose footprint covers the
		// cell. A building is on its layer only at some of its cells (a
		// bridge's middle holds nothing), so the constructions near the cell
		// are asked for their footprint.
		private static UnityEngine.GameObject ConstructionAt(int cell) {
			int reach = System.Math.Max(_session.Def.WidthInCells, _session.Def.HeightInCells);
			var layers = new[] { _session.Def.ObjectLayer, _session.Def.TileLayer, _session.Def.ReplacementLayer };
			for (int dy = -reach; dy <= reach; dy++) {
				for (int dx = -reach; dx <= reach; dx++) {
					int near = Grid.OffsetCell(cell, dx, dy);
					if (!Grid.IsValidCell(near)) continue;
					foreach (var layer in layers) {
						if (layer == ObjectLayer.NumLayers) continue;
						var go = Grid.Objects[near, (int)layer];
						if (go == null) continue;
						var construction = go.GetComponent<BuildingUnderConstruction>();
						if (construction != null && construction.Def == _session.Def && construction.PlacementCellsContainCell(cell))
							return go;
					}
				}
			}
			return null;
		}

		/// <summary>R and Shift+R: the game's rotate button, once, or three
		/// times for one step back on a building that turns four ways.</summary>
		internal static void Rotate(bool reverse) {
			if (BuildMenu.IsUtility(_session.Def) || _session.Def.PermittedRotations == PermittedRotations.Unrotatable) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.NOT_ROTATABLE);
				return;
			}
			if (RefusedInPrebuild()) return;
			var button = PlanScreen.Instance.ProductInfoScreen.materialSelectionPanel.buildToolRotateButton.button;
			int steps = reverse && _session.Def.PermittedRotations == PermittedRotations.R360 ? 3 : 1;
			for (int i = 0; i < steps; i++) {
				if (Press.Click(button)) continue;
				Log.Error("Placement.Rotate: the build panel's rotate button is not showing for " + _session.Def.PrefabID);
				return;
			}
			_session.Orientation = CurrentOrientation();
			Tts.Speak(RotationLine(), SpeechKind.KeyAnswer);
		}

		/// <summary>0 to 9: the build panel's priority buttons, 0 for emergency.
		/// The build tool takes its priority from this panel, not the tool menu's.</summary>
		internal static void SetPriority(int value) {
			if (RefusedInPrebuild()) return;
			var screen = PlanScreen.Instance.ProductInfoScreen.materialSelectionPanel.PriorityScreen;
			var button = value == 0 ? screen.button_emergency : screen.buttons_basic[value - 1];
			if (!Press.Click(button.toggle)) {
				Log.Error("Placement.SetPriority: the build panel's priority buttons are not showing for " + _session.Def.PrefabID);
				return;
			}
			Tts.Speak(PriorityFormat.FormatPriority(screen.GetLastSelectedPriority()), SpeechKind.KeyAnswer);
		}

		/// <summary>Shift+P: the building's ports where it stands now.</summary>
		internal static void Ports() =>
			Tts.Speak(PortLayout.Describe(_session.Def, CurrentOrientation()), SpeechKind.KeyAnswer);

		/// <summary>Ctrl+G: single, rectangle, hollow rectangle, for a one-cell
		/// building that is not a line.</summary>
		internal static void CycleRectangleMode() {
			if (_session.Def.PlacementOffsets.Length != 1 || BuildMenu.IsUtility(_session.Def)) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.RECT_MODE_UNAVAILABLE);
				return;
			}
			switch (_session.RectMode) {
				case RectMode.Off:
					_session.RectMode = RectMode.Filled;
					Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.RECT_MODE_ON, SpeechKind.KeyAnswer);
					break;
				case RectMode.Filled:
					_session.RectMode = RectMode.Hollow;
					Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.RECT_MODE_HOLLOW, SpeechKind.KeyAnswer);
					break;
				default:
					_session.RectMode = RectMode.Off;
					_session.Rects.Clear();
					Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.RECT_MODE_OFF, SpeechKind.KeyAnswer);
					break;
			}
		}

		// ---- one building ----

		/// <summary>The game's origin cell for the building with the cursor on a cell.</summary>
		internal static int OriginAt(int cursorCell) => Footprint.OriginFor(_session.Def, CurrentOrientation(), cursorCell);

		/// <summary>
		/// The game's own placement test at an origin, with the build tool's
		/// visualizer moved there first: the test reads linked cells from the
		/// visualizer, and the build tool skips a building with automation ports
		/// whose visualizer is not on the cell. A building that can replace a
		/// tile is tested again as a replacement, as the build tool tries.
		/// </summary>
		internal static bool CanPlace(int origin, out string reason) {
			var tool = BuildTool.Instance;
			var orientation = tool.GetBuildingOrientation;
			var pos = Grid.CellToPosCBC(origin, _session.Def.SceneLayer);
			tool.visualizer.transform.SetPosition(pos);
			// The game's own placement (TryPlace) keeps to the active world.
			if (_session.Def.IsValidPlaceLocation(tool.visualizer, origin, orientation, replace_tile: false, out reason, restrictToActiveWorld: true)) return true;
			if (_session.Def.ReplacementLayer != ObjectLayer.NumLayers
				&& _session.Def.IsValidPlaceLocation(tool.visualizer, origin, orientation, replace_tile: true, out _, restrictToActiveWorld: true)) {
				reason = null;
				return true;
			}
			return false;
		}

		/// <summary>Whether every cell the building would cover is revealed. The
		/// game's build tool builds wherever its origin is revealed.</summary>
		internal static bool FootprintRevealed(int origin) {
			var orientation = CurrentOrientation();
			foreach (var offset in _session.Def.PlacementOffsets)
				if (!Fog.IsRevealed(Grid.OffsetCell(origin, Rotatable.GetRotatedCellOffset(offset, orientation)))) return false;
			return true;
		}

		// One click of the build tool at an origin, as the mouse would give it.
		// Answers how many the game built.
		private static int Click(int origin) {
			var tool = BuildTool.Instance;
			var pos = Grid.CellToPosCBC(origin, _session.Def.SceneLayer);
			tool.visualizer.transform.SetPosition(pos);
			// The tool skips the cell it last built on (a drag over it), which
			// would lose a placement on a cell whose construction was just cancelled.
			tool.lastDragCell = -1;
			PlacementResults.Begin();
			try {
				tool.OnLeftClickDown(pos);
				tool.OnLeftClickUp(pos);
			} finally {
				PlacementResults.End();
			}
			return PlacementResults.Built;
		}

		private static void PlaceOne(bool exit) {
			int cell = TileCursor.Cell;
			int origin = OriginAt(cell);
			// The game's build tool would place in the fog.
			if (!Fog.IsRevealed(cell) || (Grid.IsValidCell(origin) && !FootprintRevealed(origin))) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			string reason = null;
			if (!Grid.IsValidCell(origin) || !CanPlace(origin, out reason)) {
				MapInput.Refuse(reason ?? STRINGS.ONIACCESS.BUILD_MENU.OBSTRUCTED);
				return;
			}
			if (Click(origin) == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.OBSTRUCTED);
				return;
			}
			Tts.Speak(PlacementResults.MaterialsAvailable
				? STRINGS.ONIACCESS.BUILD_MENU.PLACED
				: STRINGS.ONIACCESS.BUILD_MENU.PLACED_NO_MATERIAL, SpeechKind.KeyAnswer);
			AfterClick();
			if (exit && !_session.LeaveQuietly) ExitQuietly();
		}

		/// <summary>The orientation, why the building would not fit at the
		/// cursor if it would not, and its extent.</summary>
		internal static string RotationLine() {
			var orientation = CurrentOrientation();
			var parts = new List<string> { BuildingOrientation.GetOrientationName(orientation, _session.Def) };
			int cell = TileCursor.Cell;
			if (BuildToolActive && Fog.IsRevealed(cell)) {
				int origin = OriginAt(cell);
				string reason = null;
				if (!Grid.IsValidCell(origin) || !CanPlace(origin, out reason))
					parts.Add(reason ?? STRINGS.ONIACCESS.BUILD_MENU.OBSTRUCTED);
			}
			string extent = Footprint.ExtentText(_session.Def, orientation);
			if (extent != null) parts.Add(extent);
			return string.Join(", ", parts);
		}

		// ---- rectangles ----

		private static void SetCorner() {
			int cell = TileCursor.Cell;
			if (MapInput.RefusedInFog(cell)) return;
			bool hollow = _session.RectMode == RectMode.Hollow;
			var rect = _session.Rects.Corner(cell, hollow, ToolSounds.TileDrag);
			if (rect == null) {
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CORNER_SET, SpeechKind.KeyAnswer);
				return;
			}
			var r = rect.Value;
			Tts.Speak(RectangleGeometry.BuildRectSummary(r.Cell1, r.Cell2, CountValid, hollow: hollow), SpeechKind.KeyAnswer);
		}

		private static int CountValid(int cell) => CanPlace(cell, out _) ? 1 : 0;

		private static void ConfirmRectangles() {
			if (!_session.Rects.HasSelection) {
				PlaceOne(exit: true);
				return;
			}
			if (_session.Rects.PendingCorner != Grid.InvalidCell) {
				int cell = TileCursor.Cell;
				if (MapInput.RefusedInFog(cell)) return;
				_session.Rects.SetCorner(cell, _session.RectMode == RectMode.Hollow);
			}

			int placed = 0;
			bool materials = true;
			foreach (int cell in _session.Rects.Cells(Fog.IsRevealed)) {
				if (!Fog.IsRevealed(cell) || !CanPlace(cell, out _)) continue;
				placed += Click(cell);
				materials &= PlacementResults.MaterialsAvailable;
				if (ActiveDef() == null) break;
			}
			if (placed == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.NO_VALID_CELLS);
			} else {
				string level = PriorityFormat.FormatLevel(PlanScreen.Instance.GetBuildingPriority());
				Tts.Speak(string.Format(materials ? STRINGS.ONIACCESS.BUILD_MENU.CONFIRM_BUILD_RECT
					: STRINGS.ONIACCESS.BUILD_MENU.CONFIRM_BUILD_RECT_NO_MATERIAL, placed, level), SpeechKind.KeyAnswer);
			}
			AfterClick();
			if (!_session.LeaveQuietly) ExitQuietly();
		}

		// ---- lines ----

		private static void LineKey(bool exit) {
			int cell = TileCursor.Cell;
			if (MapInput.RefusedInFog(cell)) return;
			var tool = UtilityTool;
			int start = _session.LineStart;
			if (start == Grid.InvalidCell) {
				// The game's own test for a piece of a line: an empty cell, or one
				// that holds a line already.
				if (!tool.CheckValidPathPiece(cell)) {
					MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.OBSTRUCTED);
					return;
				}
				if (!exit) {
					_session.LineStart = cell;
					ToolSounds.TileDrag(1);
					Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.START_SET, SpeechKind.KeyAnswer);
					return;
				}
				start = cell;
			}
			if (!LayLine(tool, start, cell)) return;
			_session.LineStart = Grid.InvalidCell;
			AfterClick();
			if (exit && !_session.LeaveQuietly) ExitQuietly();
		}

		/// <summary>Whether a straight line from start to end can be laid: every
		/// cell revealed and a valid piece by the game's own test.</summary>
		internal static bool LineValid(BaseUtilityBuildTool tool, List<int> path) {
			foreach (int cell in path)
				if (!Fog.IsRevealed(cell) || !tool.CheckValidPathPiece(cell)) return false;
			return true;
		}

		private static bool LayLine(BaseUtilityBuildTool tool, int start, int end) {
			var path = Footprint.LinePath(start, end);
			if (path == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.MUST_BE_STRAIGHT);
				return false;
			}
			if (!LineValid(tool, path)) {
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.INVALID_LINE);
				return false;
			}
			// The line as a drag of the mouse: down on the first cell, the tool's
			// own drag step for each later one, up on the last.
			PlacementResults.Begin();
			try {
				tool.OnLeftClickDown(Grid.CellToPosCCC(path[0], Grid.SceneLayer.Move));
				for (int i = 1; i < path.Count; i++)
					tool.OnDragTool(path[i], i);
				tool.OnLeftClickUp(Grid.CellToPosCCC(path[path.Count - 1], Grid.SceneLayer.Move));
			} finally {
				PlacementResults.End();
			}
			// The whole path is counted: the game applies every cell of it,
			// laying new pieces and joining the ones already there.
			bool materials = PlacementResults.MaterialsAvailable;
			if (path.Count == 1)
				Tts.Speak(materials ? STRINGS.ONIACCESS.BUILD_MENU.PLACED : STRINGS.ONIACCESS.BUILD_MENU.PLACED_NO_MATERIAL, SpeechKind.KeyAnswer);
			else
				Tts.Speak(string.Format(materials ? STRINGS.ONIACCESS.BUILD_MENU.LINE_PLACED
					: STRINGS.ONIACCESS.BUILD_MENU.LINE_PLACED_NO_MATERIAL, path.Count), SpeechKind.KeyAnswer);
			return true;
		}

		// ---- sound while dragging ----

		/// <summary>The cursor moved: the game's drag sound while a line's start
		/// or a rectangle's corner is set, as dragging the mouse would give.</summary>
		internal static void CursorMoved(CursorMoved move) {
			if (!Active) return;
			int cell = move.Cell;
			if (_session.LineStart != Grid.InvalidCell) {
				var tool = UtilityTool;
				var path = Footprint.LinePath(_session.LineStart, cell);
				if (tool != null && path != null && LineValid(tool, path)) ToolSounds.TileDrag(path.Count);
			} else if (RectangleMode) {
				_session.Rects.DragTo(cell, ToolSounds.TileDrag);
			}
		}
	}
}

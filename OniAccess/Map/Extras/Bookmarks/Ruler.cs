using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Skip;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The ruler: an invisible cross along the row and column of one cell. One
	/// ruler at a time. As the cursor moves, for any reason, a sound says how
	/// near it is: a click on the crossing, a high pluck on either line, a low
	/// pluck one row or column off a line. Every skip stops where it steps onto
	/// a line it was not on.
	///
	/// The cell is on the shared grid, so the ruler is not tied to a world. It
	/// lasts until another game is loaded. The sounds have no setting.
	/// </summary>
	internal static class Ruler {
		private static int _cell = Grid.InvalidCell;
		private static Game _game;
		private static int _lastSoundCell = Grid.InvalidCell;

		private enum Zone { None, Near, OnLine, Crossing }

		internal static void RegisterInput() {
			// Ctrl+B and Ctrl+Shift+B: no game hotkey.
			InputManager.Register("map.ruler_place", () => STRINGS.ONIACCESS.RULER.HELP_PLACE, MapInput.Category, Place)
				.AddBinding(KeyCode.B, ctrl: true);
			InputManager.Register("map.ruler_clear", () => STRINGS.ONIACCESS.RULER.HELP_CLEAR, MapInput.Category, Clear)
				.AddBinding(KeyCode.B, ctrl: true, shift: true);
		}

		internal static void Start() {
			TileCursor.Moved += OnMoved;
			SkipEngine.AddStop(EntersLine);
		}

		private static bool Placed {
			get {
				if (_cell != Grid.InvalidCell && !ReferenceEquals(_game, Game.Instance)) _cell = Grid.InvalidCell;
				return _cell != Grid.InvalidCell;
			}
		}

		private static void Place() {
			_cell = TileCursor.Cell;
			_game = Game.Instance;
			_lastSoundCell = Grid.InvalidCell;
			Tts.Speak(STRINGS.ONIACCESS.RULER.PLACED, SpeechKind.KeyAnswer);
		}

		// Said whether or not there was a ruler: the result is the same.
		private static void Clear() {
			_cell = Grid.InvalidCell;
			_lastSoundCell = Grid.InvalidCell;
			Tts.Speak(STRINGS.ONIACCESS.RULER.CLEARED, SpeechKind.KeyAnswer);
		}

		/// <summary>
		/// Whether a move from one cell to another steps onto a ruler line the
		/// first cell was not on. A cell on the row still enters the column at
		/// the crossing, so a skip along either line stops there.
		/// </summary>
		internal static bool EntersLine(int fromCell, int toCell) {
			if (!Placed) return false;
			return EntersLine(_cell, fromCell, toCell);
		}

		internal static bool EntersLine(int rulerCell, int fromCell, int toCell) {
			int row = Grid.CellRow(rulerCell);
			int column = Grid.CellColumn(rulerCell);
			bool entersRow = Grid.CellRow(toCell) == row && Grid.CellRow(fromCell) != row;
			bool entersColumn = Grid.CellColumn(toCell) == column && Grid.CellColumn(fromCell) != column;
			return entersRow || entersColumn;
		}

		private static void OnMoved(CursorMoved move) {
			if (!Placed || move.Cell == _lastSoundCell) return;
			_lastSoundCell = move.Cell;
			switch (ZoneOf(_cell, move.Cell)) {
				case Zone.Crossing:
					KFMOD.PlayUISound(GlobalAssets.GetSound("HUD_Click"));
					break;
				case Zone.OnLine:
					Pluck(12f);
					break;
				case Zone.Near:
					Pluck(4f);
					break;
			}
		}

		private static Zone ZoneOf(int rulerCell, int cell) {
			int rulerRow = Grid.CellRow(rulerCell);
			int rulerColumn = Grid.CellColumn(rulerCell);
			int row = Grid.CellRow(cell);
			int column = Grid.CellColumn(cell);
			bool onRow = row == rulerRow;
			bool onColumn = column == rulerColumn;
			if (onRow && onColumn) return Zone.Crossing;
			if (onRow || onColumn) return Zone.OnLine;
			if (System.Math.Abs(row - rulerRow) <= 1 || System.Math.Abs(column - rulerColumn) <= 1) return Zone.Near;
			return Zone.None;
		}

		// The schedule screen's paint sound; its drag count sets the pitch.
		private static void Pluck(float dragCount) {
			var instance = SoundEvent.BeginOneShot(GlobalAssets.GetSound("ScheduleMenu_Select"), SoundListenerController.Instance.transform.GetPosition());
			instance.setParameterByName("Drag_Count", dragCount);
			SoundEvent.EndOneShot(instance);
		}

		internal static void Reset() {
			_cell = Grid.InvalidCell;
			_game = null;
			_lastSoundCell = Grid.InvalidCell;
		}
	}
}

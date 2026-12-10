using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Speech;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The big cursor: the tile cursor as a square of 1, 3, 5, 9 or 21 cells a
	/// side, centred on the cursor cell. With a size above 1 an arrow moves the
	/// cursor by its own width and the readout is a summary of the area.
	///
	/// The cursor area owns the size, the keys and the stepping. The summary is
	/// supplied through <see cref="AreaReadout"/> by the area that owns the
	/// area scanners; tools read <see cref="Corners"/> to treat the area as a
	/// rectangle.
	/// </summary>
	public static class CursorSize {
		private static readonly int[] RadiusSteps = { 0, 1, 2, 4, 10 };
		private static int _step;

		/// <summary>Cells from the centre to the edge: 0 for the plain cursor.</summary>
		public static int Radius => RadiusSteps[_step];

		/// <summary>Cells along one side.</summary>
		public static int Size => Radius * 2 + 1;

		/// <summary>Whether the cursor covers more than its own cell.</summary>
		public static bool IsArea => _step > 0;

		/// <summary>The size has changed.</summary>
		public static event System.Action Changed;

		internal static void Grow() {
			if (_step >= RadiusSteps.Length - 1) {
				MapInput.Refuse(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.LARGEST_SIZE, Size));
				return;
			}
			Set(_step + 1);
		}

		internal static void Shrink() {
			if (_step <= 0) {
				MapInput.Refuse(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.SMALLEST_SIZE, Size));
				return;
			}
			Set(_step - 1);
		}

		internal static void ResetSize() {
			if (_step == 0) {
				MapInput.Refuse(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.SMALLEST_SIZE, Size));
				return;
			}
			Set(0);
		}

		private static void Set(int step) {
			_step = step;
			MapInput.PlaySound("HUD_Click_Deselect");
			Tts.Speak(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.SIZE_FORMAT, Size), SpeechKind.KeyAnswer);
			Changed?.Invoke();
		}

		/// <summary>
		/// The two corner cells of the area around a centre cell, clamped to the
		/// active world: bottom left, then top right. Both are the centre for
		/// the plain cursor.
		/// </summary>
		public static (int corner1, int corner2) Corners(int centre) {
			if (!IsArea) return (centre, centre);
			int cx = Grid.CellColumn(centre);
			int cy = Grid.CellRow(centre);
			var world = ClusterManager.Instance.activeWorld;
			int minX = Math.Max(cx - Radius, (int)world.minimumBounds.x);
			int maxX = Math.Min(cx + Radius, (int)world.maximumBounds.x);
			int minY = Math.Max(cy - Radius, (int)world.minimumBounds.y);
			int maxY = Math.Min(cy + Radius, (int)world.maximumBounds.y);
			return (Grid.XYToCell(minX, minY), Grid.XYToCell(maxX, maxY));
		}

		/// <summary>The area around the cursor cell.</summary>
		public static (int corner1, int corner2) Corners() => Corners(TileCursor.Cell);

		/// <summary>
		/// Where an arrow takes the big cursor: one cursor width on, stopped
		/// where the whole area still fits inside the active world. The centre
		/// cell itself when it cannot move.
		/// </summary>
		internal static int StepFrom(int centre, StepDirection direction) {
			int cx = Grid.CellColumn(centre);
			int cy = Grid.CellRow(centre);
			int targetX = cx, targetY = cy;
			switch (direction) {
				case StepDirection.Up: targetY = cy + Size; break;
				case StepDirection.Down: targetY = cy - Size; break;
				case StepDirection.Left: targetX = cx - Size; break;
				case StepDirection.Right: targetX = cx + Size; break;
			}
			var world = ClusterManager.Instance.activeWorld;
			int minX = (int)world.minimumBounds.x + Radius;
			int maxX = (int)world.maximumBounds.x - Radius;
			int minY = (int)world.minimumBounds.y + Radius;
			int maxY = (int)world.maximumBounds.y - Radius;
			// A world smaller than the cursor leaves no room: stay put.
			if (minX > maxX || minY > maxY) return centre;
			targetX = Math.Max(minX, Math.Min(maxX, targetX));
			targetY = Math.Max(minY, Math.Min(maxY, targetY));
			return Grid.XYToCell(targetX, targetY);
		}

		/// <summary>Back to the plain cursor without a word: a new colony.</summary>
		internal static void ToPlain() {
			if (_step == 0) return;
			_step = 0;
			Changed?.Invoke();
		}

		internal static void Reset() {
			_step = 0;
			Changed = null;
		}
	}

	/// <summary>The cells under the big cursor, as an area reader gets them.</summary>
	public readonly struct CursorArea {
		/// <summary>The revealed cells inside the active world.</summary>
		public readonly IReadOnlyList<int> Cells;
		/// <summary>Every cell of the square, counted whether or not it can be read.</summary>
		public readonly int TotalCells;
		/// <summary>The cells in the fog.</summary>
		public readonly int UnexploredCount;
		/// <summary>The overlay the readout is for.</summary>
		public readonly HashedString Overlay;

		public CursorArea(IReadOnlyList<int> cells, int totalCells, int unexploredCount, HashedString overlay) {
			Cells = cells;
			TotalCells = totalCells;
			UnexploredCount = unexploredCount;
			Overlay = overlay;
		}
	}

	/// <summary>
	/// The hook the big cursor's summary plugs into. The area that owns the
	/// area scanners registers one reader for an overlay, and one default for
	/// every overlay without its own:
	///
	/// <code>
	/// AreaReadout.RegisterDefault(area => DefaultAreaScanner.Scan(area));
	/// AreaReadout.Register(OverlayModes.Light.ID, area => LightAreaScanner.Scan(area));
	/// </code>
	///
	/// With no reader registered the big cursor reads its centre cell as the
	/// plain cursor does.
	/// </summary>
	public static class AreaReadout {
		private static readonly Dictionary<HashedString, Func<CursorArea, string>> _readers = new Dictionary<HashedString, Func<CursorArea, string>>();
		private static Func<CursorArea, string> _default;
		private static readonly List<int> _cells = new List<int>();

		public static void Register(HashedString overlay, Func<CursorArea, string> reader) => _readers[overlay] = reader;

		public static void RegisterDefault(Func<CursorArea, string> reader) => _default = reader;

		/// <summary>The summary of the area around a centre cell under an overlay,
		/// or null when no reader is registered for it.</summary>
		internal static string Read(int centre, HashedString overlay) {
			if (!_readers.TryGetValue(overlay, out var reader)) reader = _default;
			if (reader == null) return null;
			int cx = Grid.CellColumn(centre);
			int cy = Grid.CellRow(centre);
			int radius = CursorSize.Radius;
			_cells.Clear();
			int unexplored = 0;
			for (int dy = -radius; dy <= radius; dy++) {
				for (int dx = -radius; dx <= radius; dx++) {
					int cell = Grid.XYToCell(cx + dx, cy + dy);
					if (!TileCursor.IsInWorldBounds(cell)) continue;
					if (!Fog.IsRevealed(cell)) {
						unexplored++;
						continue;
					}
					_cells.Add(cell);
				}
			}
			return reader(new CursorArea(_cells, CursorSize.Size * CursorSize.Size, unexplored, overlay));
		}

		internal static void Reset() {
			_readers.Clear();
			_default = null;
			_cells.Clear();
		}
	}
}

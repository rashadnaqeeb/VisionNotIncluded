using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor {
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
			_cells.Clear();
			int unexplored = 0;
			foreach (int cell in Square(centre, CursorSize.Radius)) {
				if (!TileCursor.IsInWorldBounds(cell)) continue;
				if (!Fog.IsRevealed(cell)) {
					unexplored++;
					continue;
				}
				_cells.Add(cell);
			}
			return reader(new CursorArea(_cells, CursorSize.Size * CursorSize.Size, unexplored, overlay));
		}

		/// <summary>The cells of the square around a centre cell, without those past the
		/// grid's left or right edge, whose numbers are cells at the other edge. The
		/// rows past the top and bottom give numbers that are no cell.</summary>
		internal static IEnumerable<int> Square(int centre, int radius) {
			int cx = Grid.CellColumn(centre);
			int cy = Grid.CellRow(centre);
			for (int y = cy - radius; y <= cy + radius; y++)
				for (int x = Math.Max(cx - radius, 0); x <= Math.Min(cx + radius, Grid.WidthInCells - 1); x++)
					yield return Grid.XYToCell(x, y);
		}

		internal static void Reset() {
			_readers.Clear();
			_default = null;
			_cells.Clear();
		}
	}
}

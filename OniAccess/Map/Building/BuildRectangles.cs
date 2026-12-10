using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The rectangles of a one-cell building being laid out before Enter
	/// places it on every cell: a pending first corner and the rectangles
	/// completed so far, filled or hollow. The player's own state: the game
	/// knows nothing of it until the cells are placed.
	/// </summary>
	public sealed class BuildRectangles {
		private readonly List<RectangleGeometry.RectCorners> _rectangles = new List<RectangleGeometry.RectCorners>();

		/// <summary>The first corner of a rectangle being dragged out, or <c>Grid.InvalidCell</c>.</summary>
		public int PendingCorner { get; private set; } = Grid.InvalidCell;

		public bool HasSelection => _rectangles.Count > 0 || PendingCorner != Grid.InvalidCell;

		public IReadOnlyList<RectangleGeometry.RectCorners> Rectangles => _rectangles;

		/// <summary>Set a corner: the first one starts a rectangle and answers
		/// null; the second completes it and answers it.</summary>
		public RectangleGeometry.RectCorners? SetCorner(int cell, bool hollow) {
			if (PendingCorner == Grid.InvalidCell) {
				PendingCorner = cell;
				return null;
			}
			var rect = new RectangleGeometry.RectCorners { Cell1 = PendingCorner, Cell2 = cell, Hollow = hollow };
			_rectangles.Add(rect);
			PendingCorner = Grid.InvalidCell;
			return rect;
		}

		/// <summary>Whether a cell will be built on: inside a filled rectangle,
		/// or on the edge of a hollow one.</summary>
		public bool IsSelected(int cell) {
			foreach (var rect in _rectangles)
				if (rect.IsSelected(cell)) return true;
			return false;
		}

		/// <summary>Whether a cell is inside any rectangle's bounds, the open
		/// middle of a hollow one included.</summary>
		public bool IsWithinBounds(int cell) {
			foreach (var rect in _rectangles)
				if (rect.Contains(cell)) return true;
			return false;
		}

		/// <summary>Remove the last rectangle that selects the cell. The open
		/// middle of a hollow rectangle does not, so a filled rectangle inside a
		/// hollow one is cleared without touching the frame.</summary>
		public bool ClearAt(int cell) {
			for (int i = _rectangles.Count - 1; i >= 0; i--) {
				if (!_rectangles[i].IsSelected(cell)) continue;
				_rectangles.RemoveAt(i);
				return true;
			}
			return false;
		}

		public void Clear() {
			_rectangles.Clear();
			PendingCorner = Grid.InvalidCell;
		}

		/// <summary>Every selected cell once, rectangle by rectangle, row by row
		/// from the bottom.</summary>
		public List<int> SelectedCells() {
			var cells = new List<int>();
			var seen = new HashSet<int>();
			foreach (var rect in _rectangles) {
				rect.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				for (int y = minY; y <= maxY; y++)
					for (int x = minX; x <= maxX; x++) {
						if (rect.Hollow && x != minX && x != maxX && y != minY && y != maxY) continue;
						int cell = Grid.XYToCell(x, y);
						if (Grid.IsValidCell(cell) && seen.Add(cell)) cells.Add(cell);
					}
			}
			return cells;
		}
	}
}

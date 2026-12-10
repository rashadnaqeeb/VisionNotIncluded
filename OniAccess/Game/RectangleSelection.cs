using System;
using System.Collections.Generic;
using RectCorners = OniAccess.GameHelpers.RectangleGeometry.RectCorners;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// The rectangles a map mode has selected: a pending first corner and the
	/// completed rectangles, filled or hollow. The drag tools, the sandbox
	/// tools and building placement each keep one. Pure state: the mode checks
	/// the cells (fog, the big cursor, line tools) before it calls in.
	/// </summary>
	public sealed class RectangleSelection {
		private readonly List<RectCorners> _rectangles = new List<RectCorners>();

		/// <summary>The first corner of a rectangle being dragged out, or <c>Grid.InvalidCell</c>.</summary>
		public int PendingCorner { get; private set; } = Grid.InvalidCell;

		/// <summary>The cell the last drag sound was played for.</summary>
		public int LastDragCell { get; private set; } = Grid.InvalidCell;

		public bool HasSelection => _rectangles.Count > 0 || PendingCorner != Grid.InvalidCell;

		public int RectangleCount => _rectangles.Count;

		public IReadOnlyList<RectCorners> Rectangles => _rectangles;

		/// <summary>Set a corner: the first one starts a rectangle and answers
		/// null; the second completes it and answers it.</summary>
		public RectCorners? SetCorner(int cell, bool hollow = false) {
			if (PendingCorner == Grid.InvalidCell) {
				PendingCorner = cell;
				LastDragCell = cell;
				return null;
			}
			var rect = new RectCorners { Cell1 = PendingCorner, Cell2 = cell, Hollow = hollow };
			_rectangles.Add(rect);
			PendingCorner = Grid.InvalidCell;
			return rect;
		}

		/// <summary>
		/// The corner key: <see cref="SetCorner"/>, with the game's drag sound
		/// through <paramref name="dragSound"/>, given the drag's cell count: 1
		/// for a first corner, then the cells the finished rectangle covers.
		/// </summary>
		public RectCorners? Corner(int cell, bool hollow, Action<int> dragSound) {
			var rect = SetCorner(cell, hollow);
			if (rect == null) {
				dragSound(1);
				return null;
			}
			var r = rect.Value;
			dragSound(hollow ? RectangleGeometry.ComputePerimeter(r.Cell1, r.Cell2) : RectangleGeometry.ComputeArea(r.Cell1, r.Cell2));
			return rect;
		}

		/// <summary>The cursor moved: the drag sound for the rectangle being
		/// dragged out, once per cell, as dragging the mouse gives it.</summary>
		public void DragTo(int cell, Action<int> dragSound) {
			if (PendingCorner == Grid.InvalidCell || cell == LastDragCell) return;
			LastDragCell = cell;
			dragSound(RectangleGeometry.TileCountBetween(PendingCorner, cell));
		}

		/// <summary>Add a whole rectangle (the big cursor's area, one cell); a
		/// pending corner is dropped.</summary>
		public void AddRectangle(int cell1, int cell2, bool hollow = false) {
			_rectangles.Add(new RectCorners { Cell1 = cell1, Cell2 = cell2, Hollow = hollow });
			PendingCorner = Grid.InvalidCell;
		}

		/// <summary>Whether a cell is selected: inside a filled rectangle, or on
		/// the edge of a hollow one.</summary>
		public bool IsSelected(int cell) {
			for (int i = 0; i < _rectangles.Count; i++)
				if (_rectangles[i].IsSelected(cell)) return true;
			return false;
		}

		/// <summary>Whether a cell is inside any rectangle's bounds, the open
		/// middle of a hollow one included.</summary>
		public bool IsWithinBounds(int cell) {
			for (int i = 0; i < _rectangles.Count; i++)
				if (_rectangles[i].Contains(cell)) return true;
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

		/// <summary>Take one cell out of the selection: the rectangle that holds
		/// it is split into up to four around it. False when no rectangle holds it.</summary>
		public bool ExcludeCell(int cell) {
			for (int i = _rectangles.Count - 1; i >= 0; i--) {
				if (!_rectangles[i].Contains(cell)) continue;
				var r = _rectangles[i];
				_rectangles.RemoveAt(i);
				r.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				int cx = Grid.CellColumn(cell);
				int cy = Grid.CellRow(cell);
				if (cy > minY) AddPart(minX, minY, maxX, cy - 1);
				if (cy < maxY) AddPart(minX, cy + 1, maxX, maxY);
				if (cx > minX) AddPart(minX, cy, cx - 1, cy);
				if (cx < maxX) AddPart(cx + 1, cy, maxX, cy);
				return true;
			}
			return false;
		}

		private void AddPart(int x1, int y1, int x2, int y2) =>
			_rectangles.Add(new RectCorners { Cell1 = Grid.XYToCell(x1, y1), Cell2 = Grid.XYToCell(x2, y2) });

		public void Clear() {
			_rectangles.Clear();
			PendingCorner = Grid.InvalidCell;
			LastDragCell = Grid.InvalidCell;
		}

		/// <summary>Every selected cell once, on the grid and passing
		/// <paramref name="usable"/>: rectangle by rectangle, row by row from the
		/// bottom, only the edges of a hollow rectangle.</summary>
		public List<int> Cells(Func<int, bool> usable) {
			var cells = new List<int>();
			var seen = new HashSet<int>();
			foreach (var rect in _rectangles) {
				rect.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				for (int y = minY; y <= maxY; y++)
					for (int x = minX; x <= maxX; x++) {
						if (rect.Hollow && x != minX && x != maxX && y != minY && y != maxY) continue;
						int cell = Grid.XYToCell(x, y);
						if (Grid.IsValidCell(cell) && usable(cell) && seen.Add(cell)) cells.Add(cell);
					}
			}
			return cells;
		}
	}
}

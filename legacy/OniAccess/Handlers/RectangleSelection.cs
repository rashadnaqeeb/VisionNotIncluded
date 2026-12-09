using System;
using System.Collections.Generic;

namespace OniAccess.Handlers {
	/// <summary>
	/// Two-press rectangle accumulation state machine. Tracks pending
	/// first corners and completed rectangles. Game-independent: the
	/// handler validates cells (visibility, big cursor, line mode)
	/// before calling into this class.
	/// </summary>
	public class RectangleSelection {
		// Moved to OniAccess/Game/RectangleGeometry.cs.

		public enum SetCornerResult { FirstCornerSet, RectangleComplete }

		private int _pendingFirstCorner = Grid.InvalidCell;
		private int _lastDragCell = Grid.InvalidCell;
		private readonly List<RectCorners> _rectangles = new List<RectCorners>();

		public bool HasSelection => _rectangles.Count > 0 || _pendingFirstCorner != Grid.InvalidCell;
		public int PendingFirstCorner => _pendingFirstCorner;
		public int LastDragCell {
			get => _lastDragCell;
			set => _lastDragCell = value;
		}
		public int RectangleCount => _rectangles.Count;

		/// <summary>
		/// Records a corner. First call sets the pending first corner;
		/// second call completes a rectangle and adds it to the list.
		/// Returns the result and (for RectangleComplete) the new rect.
		/// </summary>
		public SetCornerResult SetCorner(int cell, out RectCorners rect, bool hollow = false) {
			rect = default;
			if (_pendingFirstCorner == Grid.InvalidCell) {
				_pendingFirstCorner = cell;
				_lastDragCell = cell;
				return SetCornerResult.FirstCornerSet;
			}

			rect = new RectCorners { Cell1 = _pendingFirstCorner, Cell2 = cell, Hollow = hollow };
			_rectangles.Add(rect);
			_pendingFirstCorner = Grid.InvalidCell;
			return SetCornerResult.RectangleComplete;
		}

		/// <summary>
		/// Adds a rectangle directly (for big cursor or programmatic use).
		/// </summary>
		public void AddRectangle(int cell1, int cell2) {
			_rectangles.Add(new RectCorners { Cell1 = cell1, Cell2 = cell2 });
			_pendingFirstCorner = Grid.InvalidCell;
		}

		/// <summary>
		/// Creates a single-cell rectangle (for Enter with no selection).
		/// </summary>
		public void AutoSelectSingle(int cell) {
			_rectangles.Add(new RectCorners { Cell1 = cell, Cell2 = cell });
		}

		public bool IsCellSelected(int cell) {
			for (int i = 0; i < _rectangles.Count; i++) {
				if (_rectangles[i].IsSelected(cell))
					return true;
			}
			return false;
		}

		/// <summary>
		/// Removes a single cell from the selection by decomposing
		/// the containing rectangle into up to 4 sub-rectangles.
		/// Returns true if the cell was found and excluded.
		/// </summary>
		public bool ExcludeCell(int cell) {
			for (int i = _rectangles.Count - 1; i >= 0; i--) {
				if (!_rectangles[i].Contains(cell)) continue;
				var r = _rectangles[i];
				_rectangles.RemoveAt(i);
				r.GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				int cx = Grid.CellColumn(cell);
				int cy = Grid.CellRow(cell);
				if (cy > minY)
					_rectangles.Add(new RectCorners {
						Cell1 = Grid.XYToCell(minX, minY),
						Cell2 = Grid.XYToCell(maxX, cy - 1)
					});
				if (cy < maxY)
					_rectangles.Add(new RectCorners {
						Cell1 = Grid.XYToCell(minX, cy + 1),
						Cell2 = Grid.XYToCell(maxX, maxY)
					});
				if (cx > minX)
					_rectangles.Add(new RectCorners {
						Cell1 = Grid.XYToCell(minX, cy),
						Cell2 = Grid.XYToCell(cx - 1, cy)
					});
				if (cx < maxX)
					_rectangles.Add(new RectCorners {
						Cell1 = Grid.XYToCell(cx + 1, cy),
						Cell2 = Grid.XYToCell(maxX, cy)
					});
				return true;
			}
			return false;
		}

		/// <summary>
		/// Removes the last rectangle whose selection includes the given
		/// cell. The open middle of a hollow rectangle does not match, so
		/// a filled rectangle placed inside a hollow one can be cleared
		/// without touching the hollow frame.
		/// Returns true if a rectangle was removed.
		/// </summary>
		public bool ClearRectAtCursor(int cell) {
			for (int i = _rectangles.Count - 1; i >= 0; i--) {
				if (_rectangles[i].IsSelected(cell)) {
					_rectangles.RemoveAt(i);
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// True if the cell falls within any rectangle's bounding box,
		/// selected or not. Distinguishes the open middle of a hollow
		/// rectangle from cells outside every rectangle.
		/// </summary>
		public bool IsCellWithinBounds(int cell) {
			for (int i = 0; i < _rectangles.Count; i++) {
				if (_rectangles[i].Contains(cell))
					return true;
			}
			return false;
		}

		public void ClearAll() {
			_rectangles.Clear();
			_pendingFirstCorner = Grid.InvalidCell;
			_lastDragCell = Grid.InvalidCell;
		}

		public IReadOnlyList<RectCorners> GetRectangles() => _rectangles;

		// ========================================
		// STATIC HELPERS
		// ========================================

		// Moved to OniAccess/Game/RectangleGeometry.cs.

		public static void PlayDragSound(string soundName, int tileCount) {
			try {
				var pos = Grid.CellToPosCCC(
					Tiles.TileCursor.Instance.Cell, Grid.SceneLayer.Move);
				var ev = KFMOD.BeginOneShot(GlobalAssets.GetSound(soundName), pos);
				ev.setParameterByName("tileCount", tileCount);
				KFMOD.EndOneShot(ev);
			} catch (Exception ex) {
				Util.Log.Warn($"RectangleSelection.PlayDragSound: {ex}");
			}
		}
	}
}

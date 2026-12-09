using System;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// Rectangles on the grid, given by two corner cells: their bounds, their
	/// cell counts and how their size and contents are spoken.
	/// </summary>
	public static class RectangleGeometry {
		public struct RectCorners {
			public int Cell1;
			public int Cell2;
			public bool Hollow;

			public void GetBounds(out int minX, out int maxX, out int minY, out int maxY) {
				minX = Math.Min(Grid.CellColumn(Cell1), Grid.CellColumn(Cell2));
				maxX = Math.Max(Grid.CellColumn(Cell1), Grid.CellColumn(Cell2));
				minY = Math.Min(Grid.CellRow(Cell1), Grid.CellRow(Cell2));
				maxY = Math.Max(Grid.CellRow(Cell1), Grid.CellRow(Cell2));
			}

			/// <summary>
			/// Bounding-box containment, ignoring hollowness.
			/// </summary>
			public bool Contains(int cell) {
				GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				int cx = Grid.CellColumn(cell);
				int cy = Grid.CellRow(cell);
				return cx >= minX && cx <= maxX && cy >= minY && cy <= maxY;
			}

			/// <summary>
			/// Whether the cell is part of the selection the tool will act
			/// on: full box for filled rects, edges only for hollow rects.
			/// </summary>
			public bool IsSelected(int cell) {
				GetBounds(out int minX, out int maxX, out int minY, out int maxY);
				int cx = Grid.CellColumn(cell);
				int cy = Grid.CellRow(cell);
				if (cx < minX || cx > maxX || cy < minY || cy > maxY)
					return false;
				return !Hollow || cx == minX || cx == maxX || cy == minY || cy == maxY;
			}
		}

		public static int ComputeArea(int cell1, int cell2) {
			int width = Math.Abs(Grid.CellColumn(cell2) - Grid.CellColumn(cell1)) + 1;
			int height = Math.Abs(Grid.CellRow(cell2) - Grid.CellRow(cell1)) + 1;
			return width * height;
		}

		/// <summary>
		/// Number of cells on the edges of the rectangle spanned by the
		/// two corners. When either dimension is 1, every cell is an edge.
		/// </summary>
		public static int ComputePerimeter(int cell1, int cell2) {
			int width = Math.Abs(Grid.CellColumn(cell2) - Grid.CellColumn(cell1)) + 1;
			int height = Math.Abs(Grid.CellRow(cell2) - Grid.CellRow(cell1)) + 1;
			if (width == 1 || height == 1)
				return width * height;
			return 2 * width + 2 * height - 4;
		}

		/// <summary>
		/// Width by height of the rectangle spanned by the two corners.
		/// </summary>
		public static string FormatDimensions(int cell1, int cell2) {
			int width = Math.Abs(Grid.CellColumn(cell2) - Grid.CellColumn(cell1)) + 1;
			int height = Math.Abs(Grid.CellRow(cell2) - Grid.CellRow(cell1)) + 1;
			return string.Format(
				(string)STRINGS.ONIACCESS.TOOLS.RECT_DIMENSIONS, width, height);
		}

		public static int TileCountBetween(int cell1, int cell2) {
			int width = Math.Abs(Grid.CellColumn(cell2) - Grid.CellColumn(cell1)) + 1;
			int height = Math.Abs(Grid.CellRow(cell2) - Grid.CellRow(cell1)) + 1;
			return width + height - 1;
		}

		/// <param name="countInCells">Counts targets over all the rectangle's
		/// usable cells at once, for targets that span several cells. Used in
		/// place of countTargets when set; only unusable cells are invalid.</param>
		public static string BuildRectSummary(int cell1, int cell2, Func<int, int> countTargets,
			bool allowUnexplored = false, bool hollow = false,
			Func<System.Collections.Generic.HashSet<int>, int> countInCells = null) {
			int minX = Math.Min(Grid.CellColumn(cell1), Grid.CellColumn(cell2));
			int maxX = Math.Max(Grid.CellColumn(cell1), Grid.CellColumn(cell2));
			int minY = Math.Min(Grid.CellRow(cell1), Grid.CellRow(cell2));
			int maxY = Math.Max(Grid.CellRow(cell1), Grid.CellRow(cell2));
			int width = maxX - minX + 1;
			int height = maxY - minY + 1;
			int valid = 0;
			int invalid = 0;
			var usable = countInCells != null
				? new System.Collections.Generic.HashSet<int>() : null;

			for (int y = minY; y <= maxY; y++) {
				for (int x = minX; x <= maxX; x++) {
					if (hollow && x != minX && x != maxX && y != minY && y != maxY)
						continue;
					int cell = Grid.XYToCell(x, y);
					if (!Grid.IsValidCell(cell) || (!allowUnexplored && !Grid.IsVisible(cell))) {
						invalid++;
						continue;
					}
					if (usable != null) {
						usable.Add(cell);
					} else if (countTargets != null) {
						int count = countTargets(cell);
						if (count > 0)
							valid += count;
						else
							invalid++;
					} else {
						valid++;
					}
				}
			}
			if (usable != null)
				valid = countInCells(usable);

			string format;
			if (hollow)
				format = invalid > 0
					? (string)STRINGS.ONIACCESS.TOOLS.RECT_SUMMARY_HOLLOW_INVALID
					: (string)STRINGS.ONIACCESS.TOOLS.RECT_SUMMARY_HOLLOW;
			else
				format = invalid > 0
					? (string)STRINGS.ONIACCESS.TOOLS.RECT_SUMMARY_INVALID
					: (string)STRINGS.ONIACCESS.TOOLS.RECT_SUMMARY;
			return string.Format(format, width, height, valid, invalid);
		}
	}
}

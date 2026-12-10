using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Building {
	/// <summary>
	/// Where a building being placed sits around the cursor, and how its
	/// extent and its ports are said. The cursor is not the game's origin
	/// cell: it stands on the bottom-left cell of the rotated footprint, or on
	/// the input end of a flow building (a bridge, a gate, a valve), and the
	/// origin is worked out from it. Pure arithmetic on the def's offsets.
	/// </summary>
	public static class Footprint {
		/// <summary>The cell the cursor stands on, relative to the origin: the
		/// rotated input end for a flow building, else the bottom-left of the
		/// rotated footprint.</summary>
		public static CellOffset Anchor(BuildingDef def, Orientation orientation) =>
			BuildingOrientation.IsFlowBuilding(def)
				? Rotatable.GetRotatedCellOffset(BuildingOrientation.FlowInputOffset(def), orientation)
				: BottomLeft(def.PlacementOffsets, orientation);

		/// <summary>The game's origin cell for a cursor cell.</summary>
		public static int OriginFor(BuildingDef def, Orientation orientation, int cursorCell) {
			var anchor = Anchor(def, orientation);
			return Grid.OffsetCell(cursorCell, -anchor.x, -anchor.y);
		}

		/// <summary>The bottom-left cell of the rotated footprint, relative to the origin.</summary>
		public static CellOffset BottomLeft(CellOffset[] offsets, Orientation orientation) {
			int minX = 0, minY = 0;
			foreach (var offset in offsets) {
				var rotated = Rotatable.GetRotatedCellOffset(offset, orientation);
				if (rotated.x < minX) minX = rotated.x;
				if (rotated.y < minY) minY = rotated.y;
			}
			return new CellOffset(minX, minY);
		}

		/// <summary>
		/// "extends 2 right, 1 up" for a building of more than one cell. From the
		/// bottom-left an ordinary building only reaches right and up. From the
		/// input end (<paramref name="inputEnd"/>, already rotated) a flow
		/// building names right, left, up and down, in that order. Null for one
		/// cell.
		/// </summary>
		public static string ExtentText(CellOffset[] offsets, Orientation orientation, CellOffset? inputEnd) {
			if (offsets == null || offsets.Length <= 1) return null;
			int minX = 0, maxX = 0, minY = 0, maxY = 0;
			foreach (var offset in offsets) {
				var rotated = Rotatable.GetRotatedCellOffset(offset, orientation);
				if (rotated.x < minX) minX = rotated.x;
				if (rotated.x > maxX) maxX = rotated.x;
				if (rotated.y < minY) minY = rotated.y;
				if (rotated.y > maxY) maxY = rotated.y;
			}

			var parts = new List<string>();
			if (inputEnd.HasValue) {
				var end = inputEnd.Value;
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_RIGHT, maxX - end.x);
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_LEFT, end.x - minX);
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_UP, maxY - end.y);
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_DOWN, end.y - minY);
			} else {
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_RIGHT, maxX - minX);
				Add(parts, STRINGS.ONIACCESS.BUILD_MENU.EXTENT_UP, maxY - minY);
			}
			if (parts.Count == 0) return null;
			return string.Format(STRINGS.ONIACCESS.BUILD_MENU.EXTENT_FORMAT, string.Join(", ", parts));
		}

		/// <summary>The extent of a def in an orientation, measured from where
		/// the cursor stands (see <see cref="Anchor"/>).</summary>
		public static string ExtentText(BuildingDef def, Orientation orientation) =>
			ExtentText(def.PlacementOffsets, orientation,
				BuildingOrientation.IsFlowBuilding(def) ? Anchor(def, orientation) : (CellOffset?)null);

		private static void Add(List<string> parts, LocString format, int count) {
			if (count > 0) parts.Add(string.Format(format, count));
		}

		/// <summary>Where a port is from the cursor's cell: "here", or "2 left 1 up".
		/// Both offsets are rotated and relative to the origin.</summary>
		public static string OffsetText(CellOffset port, CellOffset anchor) {
			int dx = port.x - anchor.x;
			int dy = port.y - anchor.y;
			if (dx == 0 && dy == 0) return STRINGS.ONIACCESS.SCANNER.HERE;
			var parts = new List<string>();
			if (dx < 0) parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.EXTENT_LEFT, -dx));
			else if (dx > 0) parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.EXTENT_RIGHT, dx));
			if (dy > 0) parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.EXTENT_UP, dy));
			else if (dy < 0) parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.EXTENT_DOWN, -dy));
			return string.Join(" ", parts);
		}

		/// <summary>The cells of a straight line from start to end, both
		/// included, in the order a drag from start lays them. Null when the two
		/// cells share neither a row nor a column.</summary>
		public static List<int> LinePath(int startCell, int endCell) {
			int startCol = Grid.CellColumn(startCell), startRow = Grid.CellRow(startCell);
			int endCol = Grid.CellColumn(endCell), endRow = Grid.CellRow(endCell);
			if (startCol != endCol && startRow != endRow) return null;
			var path = new List<int>();
			if (startRow == endRow) {
				int step = startCol <= endCol ? 1 : -1;
				for (int x = startCol; x != endCol + step; x += step)
					path.Add(Grid.XYToCell(x, startRow));
			} else {
				int step = startRow <= endRow ? 1 : -1;
				for (int y = startRow; y != endRow + step; y += step)
					path.Add(Grid.XYToCell(startCol, y));
			}
			return path;
		}
	}
}

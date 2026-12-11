using System;
using OniAccess.GameHelpers;
using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// Whether a duplicant or bot can reach the cursor cell. When it cannot,
	/// the nearest cell around the cursor it can reach, as an offset from the
	/// cursor.
	/// </summary>
	internal static class PathCheck {
		private const int MaxSearchRadius = 20;

		internal static string Check(UnityEngine.GameObject entity, int cursorCell) {
			int entityCell = Grid.PosToCell(entity);
			if (cursorCell == entityCell) return STRINGS.ONIACCESS.SCANNER.HERE;

			var navigator = entity.GetComponent<Navigator>();
			int cost = navigator.GetNavigationCost(cursorCell);
			if (cost != -1) return string.Format(STRINGS.ONIACCESS.DUPES.PATHABILITY.REACHABLE, cost);

			string nearest = FindNearestReachable(cursorCell, entityCell, navigator);
			if (nearest != null) return string.Format(STRINGS.ONIACCESS.DUPES.PATHABILITY.UNREACHABLE_NEAREST, nearest);
			return STRINGS.ONIACCESS.DUPES.PATHABILITY.UNREACHABLE_NO_NEARBY;
		}

		/// <summary>
		/// Expands outward from the cursor in square rings, in every direction.
		/// The nearest reachable cell wins; a tie goes to the cell nearer the
		/// entity. Searching only the half toward the entity would make the
		/// answer jump about as the cursor moves.
		/// </summary>
		private static string FindNearestReachable(int cursorCell, int entityCell, Navigator navigator) {
			int cursorX = Grid.CellColumn(cursorCell);
			int cursorY = Grid.CellRow(cursorCell);
			int entityX = Grid.CellColumn(entityCell);
			int entityY = Grid.CellRow(entityCell);

			int bestCell = Grid.InvalidCell;
			int bestDist = int.MaxValue;
			int bestEntityDist = int.MaxValue;

			for (int ring = 1; ring <= MaxSearchRadius; ring++) {
				if (bestCell != Grid.InvalidCell && ring > bestDist) break;

				for (int dx = -ring; dx <= ring; dx++) {
					for (int dy = -ring; dy <= ring; dy++) {
						if (Math.Abs(dx) != ring && Math.Abs(dy) != ring) continue;

						int x = cursorX + dx;
						int y = cursorY + dy;
						if (x < 0 || x >= Grid.WidthInCells || y < 0 || y >= Grid.HeightInCells) continue;

						int cell = Grid.XYToCell(x, y);
						if (!TileCursor.IsInWorldBounds(cell)) continue;

						int dist = Math.Abs(dx) + Math.Abs(dy);
						if (dist > bestDist) continue;

						if (navigator.GetNavigationCost(cell) != -1) {
							int entityDist = Math.Abs(x - entityX) + Math.Abs(y - entityY);
							if (dist < bestDist || entityDist < bestEntityDist) {
								bestCell = cell;
								bestDist = dist;
								bestEntityDist = entityDist;
							}
						}
					}
				}
			}

			if (bestCell == Grid.InvalidCell) return null;
			return FormatOffset(Grid.CellColumn(bestCell) - cursorX, Grid.CellRow(bestCell) - cursorY);
		}

		// In the map's one order for an offset: "1 up 3 right". Null for no offset.
		internal static string FormatOffset(int dx, int dy) {
			string offset = GridDistance.FormatOffset(dx, dy);
			return offset.Length > 0 ? offset : null;
		}
	}
}

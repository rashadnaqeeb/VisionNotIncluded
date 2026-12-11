using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	// OniAccess.Map.Building is a namespace, and would win over the game's type here.
	using Building = global::Building;

	/// <summary>How transit tubes join on a cell: the shape of a tube there, and
	/// what a tube could join where there is none.</summary>
	internal static class TubeConnections {
		/// <summary>
		/// A tube's shape: what the tube network says, plus the directions of
		/// the crossing on this cell. A neighbouring crossing's link is added
		/// only when the cell is not a crossing itself: adding both would make a
		/// false tee junction where two crossings share an end.
		/// </summary>
		internal static string Shape(int cell, CellContext ctx) {
			var crossing = OwnCrossing(cell);
			var connections = UtilityNetworks.TravelTube.Manager.GetConnections(cell, true) | crossing;
			if (crossing == (UtilityConnections)0)
				connections |= Links(cell, ctx, out _);
			return Bridges.FormatConnections(connections);
		}

		/// <summary>A cell with no tube of its own that a tube can join: the cell
		/// above a transit tube entrance, or the link cell of a crossing.</summary>
		internal static void ReadJoin(int cell, CellContext ctx, List<string> tokens) {
			if (Links(cell, ctx, out string name) == (UtilityConnections)0) return;
			tokens.Add(name);
			tokens.Add(STRINGS.ONIACCESS.GLANCE.TUBE_CONNECTION);
		}

		// The directions of the crossing that stands on the cell.
		private static UtilityConnections OwnCrossing(int cell) =>
			LinkCells(Grid.Objects[cell, (int)ObjectLayer.Building], out int cell1, out int cell2)
				? DirectionTo(cell, cell1) | DirectionTo(cell, cell2)
				: (UtilityConnections)0;

		private static UtilityConnections DirectionTo(int from, int to) {
			int dx = Grid.CellColumn(to) - Grid.CellColumn(from);
			int dy = Grid.CellRow(to) - Grid.CellRow(from);
			if (dx > 0) return UtilityConnections.Right;
			if (dx < 0) return UtilityConnections.Left;
			if (dy > 0) return UtilityConnections.Up;
			return UtilityConnections.Down;
		}

		// The directions in which something beside the cell takes a tube, and the
		// name of the first such thing.
		private static UtilityConnections Links(int cell, CellContext ctx, out string buildingName) {
			buildingName = null;
			var connections = (UtilityConnections)0;
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);

			// Entrance: connection cell is at (tx, ty+2)
			var entrance = ctx.ObjectAt(Grid.XYToCell(cx, cy - 2), ObjectLayer.Building);
			if (entrance != null && entrance.GetComponent<TravelTubeEntrance>() != null) {
				int tx = (int)entrance.transform.GetPosition().x;
				int ty = (int)entrance.transform.GetPosition().y;
				if (tx == cx && ty + 2 == cy) {
					connections |= UtilityConnections.Down;
					buildingName = entrance.GetComponent<KSelectable>().GetName();
				}
			}

			// Wall bridge: link cells at rotated offsets
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int near = Grid.XYToCell(cx + dx, cy + dy);
					AddCrossing(ctx.ObjectAt(near, ObjectLayer.Building), cell, ref connections, ref buildingName);
					AddCrossing(ctx.ObjectAt(near, ObjectLayer.FoundationTile), cell, ref connections, ref buildingName);
				}
			}
			return connections;
		}

		private static void AddCrossing(GameObject go, int cell, ref UtilityConnections connections, ref string buildingName) {
			if (!LinkCells(go, out int cell1, out int cell2) || (cell != cell1 && cell != cell2)) return;
			connections |= Bridges.GetBridgeDirection(go, cell);
			if (buildingName == null)
				buildingName = go.GetComponent<KSelectable>().GetName();
		}

		// The two cells a crossing links; false for an object that is none.
		private static bool LinkCells(GameObject go, out int cell1, out int cell2) {
			cell1 = cell2 = Grid.InvalidCell;
			if (go == null) return false;
			var link = go.GetComponent<TravelTubeUtilityNetworkLink>();
			if (link == null || link.visualizeOnly) return false;
			var building = go.GetComponent<Building>();
			link.GetCells(Grid.PosToCell(building.transform.GetPosition()), building.Orientation, out cell1, out cell2);
			return true;
		}
	}
}

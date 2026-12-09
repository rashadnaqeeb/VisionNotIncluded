using System.Collections.Generic;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// What the game's utility bridges are and how they sit on the grid, and
	/// the words for a line's shape. A bridge is registered on its network's
	/// connection layer at its two ends only; the cell between them holds
	/// nothing of it. Joint plates link cells outside their own footprint.
	/// Shared by the tile readout, the skips, the scanner and the shape sounds.
	/// </summary>
	public static class Bridges {
		public static UtilityConnections GetBridgeDirection(
				UnityEngine.GameObject go, int cell) {
			var building = go.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			int dx = Grid.CellColumn(origin) - Grid.CellColumn(cell);
			int dy = Grid.CellRow(origin) - Grid.CellRow(cell);
			if (dx > 0) return UtilityConnections.Right;
			if (dx < 0) return UtilityConnections.Left;
			if (dy > 0) return UtilityConnections.Up;
			return UtilityConnections.Down;
		}

		/// <summary>
		/// Joint plates (HighWattBridgeTile) have link cells outside their
		/// 1x1 footprint that aren't on any conduit layer. Scan adjacent
		/// cells on Building/FoundationTile for WireUtilityNetworkLink
		/// components whose link cells match the cursor, and return the
		/// bridge direction so it's included in the wire shape.
		/// </summary>
		public static UtilityConnections FindJointPlateConnections(int cell) {
			if (UtilityNetworks.ActiveOverlay != OverlayModes.Power.ID)
				return (UtilityConnections)0;

			var result = (UtilityConnections)0;
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			var seen = new HashSet<UnityEngine.GameObject>();

			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int nc = Grid.XYToCell(cx + dx, cy + dy);
					// Nothing in the fog is read, a neighbour's plate included.
					if (!Fog.IsRevealed(nc)) continue;

					result |= CheckJointPlateAt(nc, (int)ObjectLayer.Building,
						seen, cell);
					result |= CheckJointPlateAt(nc, (int)ObjectLayer.FoundationTile,
						seen, cell);
				}
			}
			return result;
		}

		private static UtilityConnections CheckJointPlateAt(
				int nearbyCell, int layer,
				HashSet<UnityEngine.GameObject> seen, int targetCell) {
			var go = Grid.Objects[nearbyCell, layer];
			if (go == null || !seen.Add(go)) return (UtilityConnections)0;

			var building = go.GetComponent<Building>();
			if (building == null) return (UtilityConnections)0;
			if (building.Def.BuildLocationRule != BuildLocationRule.HighWattBridgeTile)
				return (UtilityConnections)0;

			var wireLink = go.GetComponent<WireUtilityNetworkLink>();
			if (wireLink == null) return (UtilityConnections)0;

			int origin = Grid.PosToCell(building.transform.GetPosition());
			wireLink.GetCells(origin, building.Orientation,
				out int linkCell1, out int linkCell2);
			if (targetCell != linkCell1 && targetCell != linkCell2)
				return (UtilityConnections)0;

			return GetBridgeDirection(go, targetCell);
		}

		/// <summary>
		/// True when the object is a bridge, found at one of its ends: it
		/// carries a line from one end to the other over the cell between.
		/// Bridge endpoints are read by the building section (port labels +
		/// name), not here. Overflow and priority valves share the Conduit
		/// build rule but sit on the Building layer; their ports are ordinary
		/// ports with nothing between them.
		/// </summary>
		public static bool IsBridgeEndpoint(UnityEngine.GameObject go) {
			var building = go.GetComponent<Building>();
			if (building == null) return false;
			var def = building.Def;
			switch (def.BuildLocationRule) {
				case BuildLocationRule.WireBridge:
				case BuildLocationRule.LogicBridge:
				case BuildLocationRule.HighWattBridgeTile:
					return true;
				case BuildLocationRule.Conduit:
					return def.ObjectLayer != ObjectLayer.Building;
				default:
					return false;
			}
		}

		/// <summary>
		/// Prefixes a bridge's name with its orientation. Liquid, gas, and
		/// conveyor bridges get their flow direction in the words placement
		/// uses for their rotation. Wire and automation bridges and joint
		/// plates carry nothing one way, so they get their axis. Other
		/// buildings keep their name.
		/// </summary>
		public static string WithBridgeOrientation(
				UnityEngine.GameObject go, string name) {
			var building = go.GetComponent<Building>();
			if (building == null) return name;
			var def = building.Def;
			string orientation;
			switch (def.BuildLocationRule) {
				case BuildLocationRule.Conduit:
					if (!BuildingOrientation.IsHorizontalFlowBuilding(def))
						return name;
					orientation = BuildingOrientation.GetOrientationName(
						building.Orientation, def);
					break;
				case BuildLocationRule.WireBridge:
				case BuildLocationRule.LogicBridge:
				case BuildLocationRule.HighWattBridgeTile:
					// Unrotated, all of these link the cells left and right
					orientation = building.Orientation == Orientation.R90
						|| building.Orientation == Orientation.R270
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
					break;
				default:
					return name;
			}
			return string.Format(
				(string)STRINGS.ONIACCESS.GLANCE.BRIDGE_ORIENTATION,
				orientation, name);
		}

		public static string ConstructionName(
				UnityEngine.GameObject go, KSelectable sel) {
			string name = WithBridgeOrientation(go, sel.GetName());
			if (go.GetComponent<Constructable>() != null)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name);
			var decon = go.GetComponent<Deconstructable>();
			if (decon != null && decon.IsMarkedForDeconstruction())
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.MARKED_DECONSTRUCTION, name);
			return name;
		}

		/// <summary>
		/// True when a building on this layer is one the building section reads
		/// with its port labels: either it was registered here for port
		/// tracking, or it is a ported building that lives on the
		/// connection layer itself.
		/// </summary>
		public static bool IsPortRegistration(
				UnityEngine.GameObject go, int layer) {
			var building = go.GetComponent<Building>();
			return building != null
				&& ((int)building.Def.ObjectLayer != layer
					|| IsPortedConnectionBuilding(go));
		}

		/// <summary>
		/// True for a building that occupies a conduit connection layer
		/// across its whole footprint and is neither a line nor a bridge.
		/// The Conduction Panel is one: it moves liquid from the pipe at
		/// its input end to the pipe at its output end.
		/// </summary>
		public static bool IsPortedConnectionBuilding(
				UnityEngine.GameObject go) {
			var building = go.GetComponent<Building>();
			if (building == null) return false;
			var def = building.Def;
			return !def.isUtility && !IsBridgeEndpoint(go)
				&& (def.InputConduitType != ConduitType.None
					|| def.OutputConduitType != ConduitType.None);
		}

		/// <summary>
		/// Formats a UtilityConnections flags value as a shape name
		/// (e.g. "vertical", "up right corner"). Returns "unconnected"
		/// when no connections exist.
		/// </summary>
		public static string FormatConnections(UtilityConnections connections) {
			bool up = (connections & UtilityConnections.Up) != 0;
			bool down = (connections & UtilityConnections.Down) != 0;
			bool left = (connections & UtilityConnections.Left) != 0;
			bool right = (connections & UtilityConnections.Right) != 0;
			int count = (up ? 1 : 0) + (down ? 1 : 0)
				+ (left ? 1 : 0) + (right ? 1 : 0);

			switch (count) {
				case 0:
					return STRINGS.ONIACCESS.GLANCE.SHAPE_ALONE;
				case 1:
					string dir = up ? STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN
						: down ? STRINGS.ONIACCESS.SCANNER.DIRECTION_UP
						: left ? STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT
						: STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT;
					return string.Format(
						STRINGS.ONIACCESS.GLANCE.SHAPE_END, dir);
				case 2:
					if (up && down)
						return STRINGS.ONIACCESS.GLANCE.SHAPE_VERTICAL;
					if (left && right)
						return STRINGS.ONIACCESS.GLANCE.SHAPE_HORIZONTAL;
					string d1 = up
						? STRINGS.ONIACCESS.SCANNER.DIRECTION_UP
						: STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN;
					string d2 = left
						? STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT
						: STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT;
					return string.Format(
						STRINGS.ONIACCESS.GLANCE.SHAPE_CORNER, d1, d2);
				case 3:
					string branch = !up
						? STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN
						: !down ? STRINGS.ONIACCESS.SCANNER.DIRECTION_UP
						: !left ? STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT
						: STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT;
					return string.Format(
						STRINGS.ONIACCESS.GLANCE.SHAPE_T, branch);
				default:
					return STRINGS.ONIACCESS.GLANCE.SHAPE_CROSS;
			}
		}
	}
}

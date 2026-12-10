using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// Skips along utility lines (power, plumbing, ventilation, conveyor,
	/// automation). A step carries on while the line connects across it,
	/// including through the middle of a bridge that runs the way the skip
	/// goes. It stops on entering a junction, a corner or an end, at the
	/// edges of blueprint and replacement runs, and where the line stops
	/// connecting. A bridge ending on a line
	/// counts as one of its branches, so a bridge landing mid-pipe makes a
	/// junction. Settings add a stop at every bridge middle and count
	/// building ports as branches.
	/// Blueprints have no physical network, so their connections come from
	/// the visual connection grid and their prefab separates planned runs.
	/// One instance per network: its layers, replacement layer and manager
	/// come from the network's row.
	/// The skip engine only asks about revealed cells. A bridge is found
	/// from the cells beside its middle, so those are checked here: a
	/// bridge whose ends are both in the fog is not seen.
	/// </summary>
	public class UtilitySkipStrategy: ILineSkipStrategy {
		private readonly UtilityType _network;

		public UtilitySkipStrategy(UtilityType network) {
			_network = network;
		}

		public bool Continues(int from, int to, StepDirection direction) {
			if (CursorSettings.SkipStopsAtBridgeMiddles
				&& FindBridgeSpanning(to) != null)
				return false;
			bool vertical = direction == StepDirection.Up
				|| direction == StepDirection.Down;
			return UtilityPiece.Continues(
				ReadPiece(from, vertical), ReadPiece(to, vertical), direction);
		}

		/// <summary>
		/// A cell under a bridge's middle holds two lines: the bridge and
		/// whatever it crosses. The one running along the skip's axis is
		/// the one being followed.
		/// </summary>
		private UtilityPiece ReadPiece(int cell, bool vertical) {
			var bridge = FindBridgeSpanning(cell);
			var line = FindLine(cell);
			if (bridge != null && (line == null || IsVertical(bridge) == vertical))
				return BridgePiece(bridge);
			if (line != null)
				return LinePiece(cell, line);
			return UtilityPiece.None;
		}

		private UnityEngine.GameObject FindLine(int cell) {
			var go = Grid.Objects[cell, (int)_network.LineLayer];
			if (go == null) return null;
			var building = go.GetComponent<global::Building>();
			return building != null && building.Def.isUtility ? go : null;
		}

		private UtilityPiece LinePiece(int cell, UnityEngine.GameObject go) {
			bool blueprint = go.GetComponent<Constructable>() != null;
			var connections = _network.Manager.GetConnections(cell, !blueprint)
				| BridgeEndDirections(cell, blueprint);
			int branches = UtilityPiece.CountDirections(connections);
			if (CursorSettings.SkipStopsAtPorts && HasPort(cell))
				branches++;
			Tag replacement = default;
			if (!blueprint) {
				var replacementGo = Grid.Objects[cell, (int)_network.ReplacementLayer];
				if (replacementGo != null)
					replacement = replacementGo.PrefabID();
			}
			return new UtilityPiece {
				Present = true,
				Blueprint = blueprint,
				Prefab = blueprint ? go.PrefabID() : default,
				Replacement = replacement,
				Connections = connections,
				Junction = branches >= 3,
			};
		}

		private static UtilityPiece BridgePiece(UnityEngine.GameObject bridge) {
			return new UtilityPiece {
				Present = true,
				Blueprint = bridge.GetComponent<Constructable>() != null,
				Connections = IsVertical(bridge)
					? UtilityConnections.Up | UtilityConnections.Down
					: UtilityConnections.Left | UtilityConnections.Right,
			};
		}

		/// <summary>
		/// Directions toward the middles of bridges that end in this cell.
		/// A blueprint bridge is not part of a built line yet, nor a built
		/// bridge part of a planned one.
		/// </summary>
		private UtilityConnections BridgeEndDirections(int cell, bool blueprint) {
			var result = (UtilityConnections)0;
			var layers = _network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				if (go == null || !Bridges.IsBridgeEndpoint(go))
					continue;
				if ((go.GetComponent<Constructable>() != null) != blueprint)
					continue;
				result |= Bridges.GetBridgeDirection(go, cell);
			}
			return result;
		}

		/// <summary>
		/// Bridges are registered on the grid at their two ends only, so
		/// the bridge spanning a cell is found from the cells beside it.
		/// An end in the fog is not read.
		/// </summary>
		private UnityEngine.GameObject FindBridgeSpanning(int cell) {
			int x = Grid.CellColumn(cell);
			int y = Grid.CellRow(cell);
			return BridgeCenteredOn(cell, x - 1, y)
				?? BridgeCenteredOn(cell, x + 1, y)
				?? BridgeCenteredOn(cell, x, y - 1)
				?? BridgeCenteredOn(cell, x, y + 1);
		}

		private UnityEngine.GameObject BridgeCenteredOn(int cell, int x, int y) {
			int neighbor = Grid.XYToCell(x, y);
			if (!Fog.IsRevealed(neighbor)) return null;
			var layers = _network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[neighbor, layers[i]];
				if (go != null && Bridges.IsBridgeEndpoint(go)
					&& Grid.PosToCell(go.transform.GetPosition()) == cell)
					return go;
			}
			return null;
		}

		/// <summary>
		/// True when a building's port is on this cell. Conduit and power
		/// ports register on the connection layer; automation ports are
		/// only known to the circuit system as endpoints. Bridge ends
		/// register the same ways and are not ports.
		/// </summary>
		private bool HasPort(int cell) {
			var layers = _network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				if (go == null) continue;
				if (Bridges.IsBridgeEndpoint(go)) return false;
				if (Bridges.IsPortRegistration(go, layers[i]))
					return true;
			}
			return _network.Manager.GetEndpoint(cell) != null;
		}

		// Unrotated, every bridge runs left to right
		private static bool IsVertical(UnityEngine.GameObject bridge) {
			var orientation = bridge.GetComponent<global::Building>().Orientation;
			return orientation == Orientation.R90
				|| orientation == Orientation.R270;
		}
	}
}

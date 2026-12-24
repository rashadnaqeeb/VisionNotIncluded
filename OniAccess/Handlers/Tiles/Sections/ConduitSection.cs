using System;
using System.Collections.Generic;
using OniAccess.ConduitTracking;

namespace OniAccess.Handlers.Tiles.Sections {
	/// <summary>
	/// Reads conduit/wire infrastructure at a cell. Skips buildings that
	/// are registered on a layer only for port tracking (handled by
	/// BuildingSection). Parameterized by the object layers to scan.
	/// </summary>
	public class ConduitSection: ICellSection {
		private readonly int[] _layers;
		private readonly int _replacementLayer;
		private readonly Func<IUtilityNetworkMgr> _getManager;
		private readonly Func<FlowTracker> _getFlowTracker;
		private readonly Func<int, int> _getConduitIdx;
		private readonly Func<int, bool> _isConduitEmpty;
		private readonly Func<int, int> _getRouteDirections;
		private readonly Func<int, bool> _isFlowConflict;

		public ConduitSection(Func<IUtilityNetworkMgr> getManager,
				ObjectLayer replacementLayer,
				params int[] layers)
			: this(getManager, null, null, null, null, null,
				replacementLayer, layers) {
		}

		/// <param name="getRouteDirections">The directions the network
		/// routes contents out of a cell, as a FlowRouting mask.</param>
		/// <param name="isFlowConflict">Null for lines the game never
		/// marks with Flow Conflict.</param>
		public ConduitSection(Func<IUtilityNetworkMgr> getManager,
				Func<FlowTracker> getFlowTracker,
				Func<int, int> getConduitIdx,
				Func<int, bool> isConduitEmpty,
				Func<int, int> getRouteDirections,
				Func<int, bool> isFlowConflict,
				ObjectLayer replacementLayer,
				params int[] layers) {
			_getManager = getManager;
			_getFlowTracker = getFlowTracker;
			_getConduitIdx = getConduitIdx;
			_isConduitEmpty = isConduitEmpty;
			_getRouteDirections = getRouteDirections;
			_isFlowConflict = isFlowConflict;
			_replacementLayer = (int)replacementLayer;
			_layers = layers;
		}

		public IEnumerable<string> Read(int cell, CellContext ctx) {
			var tokens = new List<string>();
			var warnings = new List<string>();
			var bridgeConnections = (UtilityConnections)0;
			foreach (int layer in _layers) {
				var go = Grid.Objects[cell, layer];
				if (go == null || ctx.Claimed.Contains(go)) continue;
				if (IsPortRegistration(go, layer)) continue;
				if (IsBridgeEndpoint(go)) {
					// Blueprints are not part of the network yet, so they
					// contribute no direction to the pipe shape. Ports and
					// name come from BuildingSection either way.
					if (go.GetComponent<Constructable>() == null)
						bridgeConnections |= GetBridgeDirection(go, cell);
					continue;
				}
				ctx.Claimed.Add(go);
				var sel = go.GetComponent<KSelectable>();
				if (sel != null) {
					tokens.Add(ConstructionName(go, sel));
					AddWarnings(sel, warnings);
				}
			}
			var repGo = Grid.Objects[cell, _replacementLayer];
			if (repGo != null) {
				var repSel = repGo.GetComponent<KSelectable>();
				if (repSel != null)
					tokens.Add(string.Format(
						(string)STRINGS.ONIACCESS.GLANCE.REPLACING_WITH,
						repSel.GetName()));
			}
			bridgeConnections |= FindJointPlateConnections(cell);
			if (tokens.Count > 0 && !ConfigManager.Config.PipeShapeEarcons)
				tokens.Add(FormatConnections(
					_getManager().GetConnections(cell, true)
					| bridgeConnections));
			FindBridgeMiddle(cell, _layers, ctx, tokens);
			if (tokens.Count > 0 && ConfigManager.Config.FlowDirectionReadout
					&& _getFlowTracker != null) {
				var flowText = FlowSpeech.Format(
					_getFlowTracker(), _getConduitIdx(cell),
					_isConduitEmpty(cell), out bool moved);
				if (flowText != null)
					tokens.Add(flowText);
				if (!moved && (_isFlowConflict == null || !_isFlowConflict(cell))) {
					var willFlow = FlowRouting.FormatWillFlow(
						_getRouteDirections(cell));
					if (willFlow != null)
						tokens.Add(willFlow);
				}
			}
			if (tokens.Count > 0 && _isFlowConflict != null
					&& _isFlowConflict(cell))
				tokens.Add(STRINGS.UI.OVERLAYS.CONDUITFLOW.CONFLICTED);
			if (tokens.Count > 0 && ConfigManager.Config.FlowDirectionReadout
					&& OverlayScreen.Instance != null
					&& OverlayScreen.Instance.GetMode() == OverlayModes.Power.ID) {
				ushort circuitID = Game.Instance.circuitManager.GetCircuitID(cell);
				if (circuitID != ushort.MaxValue) {
					float wattsUsed = Game.Instance.circuitManager.GetWattsUsedByCircuit(circuitID);
					float maxWatts = Game.Instance.circuitManager.GetMaxSafeWattageForCircuit(circuitID);
					if (maxWatts > 0f) {
						int percent = (int)(wattsUsed / maxWatts * 100f);
						tokens.Add(string.Format(
							(string)STRINGS.ONIACCESS.GLANCE.WIRE_LOAD_PERCENT, percent));
					}
				}
			}
			tokens.AddRange(warnings);
			return tokens;
		}

		/// <summary>
		/// Speaks a line's warnings (broken, disconnected, damaged, no
		/// intake on the network). A line has no ports or overlay-specific
		/// states for StatusFilter to sort, so every warning it carries is
		/// worth hearing in any overlay that shows the line.
		/// </summary>
		internal static void AddWarnings(KSelectable selectable,
				List<string> tokens) {
			var group = selectable.GetStatusItemGroup();
			if (group == null) return;
			var enumerator = group.GetEnumerator();
			try {
				while (enumerator.MoveNext()) {
					var entry = enumerator.Current;
					if (!StatusFilter.IsWarning(entry.item)
							|| StatusFilter.IsIconHidden(group, entry.item))
						continue;
					string name = entry.GetName();
					if (!string.IsNullOrEmpty(name))
						tokens.Add(name);
				}
			} finally {
				enumerator.Dispose();
			}
		}

		internal static UtilityConnections GetBridgeDirection(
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
		internal static UtilityConnections FindJointPlateConnections(int cell) {
			if (OverlayScreen.Instance == null
				|| OverlayScreen.Instance.GetMode() != OverlayModes.Power.ID)
				return (UtilityConnections)0;

			var result = (UtilityConnections)0;
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			var seen = new HashSet<UnityEngine.GameObject>();

			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int nc = Grid.XYToCell(cx + dx, cy + dy);
					if (!GameHelpers.Fog.IsRevealed(nc)) continue;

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
		/// Bridges (Conduit, WireBridge, LogicBridge build rules) are not
		/// registered on any object layer at their middle cell. Scan
		/// adjacent cells on the given layers for buildings whose
		/// PlacementCells include the current cell.
		/// </summary>
		internal static void FindBridgeMiddle(
				int cell, int[] layers, CellContext ctx,
				List<string> tokens) {
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			foreach (int layer in layers) {
				CheckBridgeNeighbor(Grid.XYToCell(cx - 1, cy),
					layer, cell, ctx, tokens);
				CheckBridgeNeighbor(Grid.XYToCell(cx + 1, cy),
					layer, cell, ctx, tokens);
				CheckBridgeNeighbor(Grid.XYToCell(cx, cy - 1),
					layer, cell, ctx, tokens);
				CheckBridgeNeighbor(Grid.XYToCell(cx, cy + 1),
					layer, cell, ctx, tokens);
			}
		}

		private static void CheckBridgeNeighbor(
				int neighbor, int layer, int targetCell,
				CellContext ctx, List<string> tokens) {
			if (!GameHelpers.Fog.IsRevealed(neighbor)) return;
			var go = Grid.Objects[neighbor, layer];
			if (go == null || ctx.Claimed.Contains(go)) return;
			if (!IsBridgeEndpoint(go)) return;
			var building = go.GetComponent<Building>();
			if (!building.PlacementCellsContainCell(targetCell)) return;
			ctx.Claimed.Add(go);
			var sel = go.GetComponent<KSelectable>();
			if (sel != null)
				tokens.Add(string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.BRIDGE_MIDDLE,
					ConstructionName(go, sel)));
		}

		/// <summary>
		/// True when the object is a bridge, found at one of its ends: it
		/// carries a line from one end to the other over the cell between.
		/// Bridge endpoints are handled by BuildingSection (port labels +
		/// name), not here. Overflow and priority valves share the Conduit
		/// build rule but sit on the Building layer; their ports are ordinary
		/// ports with nothing between them.
		/// </summary>
		internal static bool IsBridgeEndpoint(UnityEngine.GameObject go) {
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
		internal static string WithBridgeOrientation(
				UnityEngine.GameObject go, string name) {
			var building = go.GetComponent<Building>();
			if (building == null) return name;
			var def = building.Def;
			string orientation;
			switch (def.BuildLocationRule) {
				case BuildLocationRule.Conduit:
					if (!Build.BuildMenuData.IsHorizontalFlowBuilding(def))
						return name;
					orientation = Build.BuildMenuData.GetOrientationName(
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

		internal static string ConstructionName(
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
		/// True when a building on this layer is one BuildingSection reads
		/// with its port labels: either it was registered here for port
		/// tracking, or it is a ported building that lives on the
		/// connection layer itself.
		/// </summary>
		internal static bool IsPortRegistration(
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
		internal static bool IsPortedConnectionBuilding(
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
		internal static string FormatConnections(UtilityConnections connections) {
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

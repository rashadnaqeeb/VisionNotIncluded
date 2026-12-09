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
					if (!StatusFilter.IsWarning(entry.item)) continue;
					string name = entry.GetName();
					if (!string.IsNullOrEmpty(name))
						tokens.Add(name);
				}
			} finally {
				enumerator.Dispose();
			}
		}

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.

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
			if (!Grid.IsValidCell(neighbor)) return;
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

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.

		// Moved to OniAccess/Game/Bridges.cs.
	}
}

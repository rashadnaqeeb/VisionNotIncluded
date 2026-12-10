using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.ConduitTracking;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The lines of one utility network on a cell: wires, pipes or rails. Per
	/// line its name (with constructing or deconstructing), a planned
	/// replacement, its shape, the bridge whose middle is here, its recent
	/// flow, Flow Conflict, the circuit's load, then its warnings.
	///
	/// A building that is on the network's layers only for its ports, and the
	/// Conduction Panel, are the building section's. So is a bridge found at
	/// one of its ends: here it only adds its direction to the line's shape.
	/// </summary>
	public sealed class ConduitSection: CellSection {
		private readonly UtilityType _network;

		public ConduitSection(UtilityType network) {
			_network = network;
		}

		public override void Read(int cell, CellContext ctx, List<string> into) {
			int start = into.Count;
			List<string> warnings = null;
			var bridgeConnections = (UtilityConnections)0;
			var layers = _network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				if (go == null || ctx.IsClaimed(go)) continue;
				if (Bridges.IsPortRegistration(go, layers[i])) continue;
				if (Bridges.IsBridgeEndpoint(go)) {
					// Blueprints are not part of the network yet, so they
					// contribute no direction to the line's shape.
					if (go.GetComponent<Constructable>() == null)
						bridgeConnections |= Bridges.GetBridgeDirection(go, cell);
					continue;
				}
				ctx.Claim(go);
				var sel = go.GetComponent<KSelectable>();
				into.Add(Bridges.ConstructionName(go, sel));
				AddWarnings(sel, ref warnings);
			}
			var replacement = Grid.Objects[cell, (int)_network.ReplacementLayer];
			if (replacement != null && !ctx.IsClaimed(replacement))
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.REPLACING_WITH,
					replacement.GetComponent<KSelectable>().GetName()));

			if (into.Count > start && LineShapes.ShapesSpoken()) {
				// Joint plates link wires at cells outside their own footprint.
				if (_network == UtilityNetworks.Power)
					bridgeConnections |= Bridges.FindJointPlateConnections(cell);
				into.Add(Bridges.FormatConnections(
					_network.Manager.GetConnections(cell, true) | bridgeConnections));
			}
			FindBridgeMiddle(cell, _network, ctx, into);

			bool any = into.Count > start;
			bool conflict = any && FlowRouting.IsFlowConflict(_network, cell);
			if (any && _network.HasFlow && CursorSettings.FlowDirectionReadout) {
				into.Add(FlowSpeech.Read(_network, cell, out bool moved));
				// Where the contents will go once they move. Not on a Flow
				// Conflict, which is the game saying they have no way to go.
				if (!moved && !conflict)
					into.Add(FlowRouting.FormatWillFlow(
						FlowRouting.GetDirections(_network, cell)));
			}
			if (conflict)
				into.Add(STRINGS.UI.OVERLAYS.CONDUITFLOW.CONFLICTED);
			if (any && _network == UtilityNetworks.Power
					&& ctx.Overlay == OverlayModes.Power.ID
					&& CursorSettings.FlowDirectionReadout)
				into.Add(WireLoad(cell));
			if (warnings != null)
				into.AddRange(warnings);
		}

		// The circuit's draw as a share of what its weakest wire carries
		// safely. Null for a wire on no circuit.
		private static string WireLoad(int cell) {
			var circuits = Game.Instance.circuitManager;
			ushort circuitID = circuits.GetCircuitID(cell);
			if (circuitID == ushort.MaxValue) return null;
			float maxWatts = circuits.GetMaxSafeWattageForCircuit(circuitID);
			if (maxWatts <= 0f) return null;
			int percent = (int)(circuits.GetWattsUsedByCircuit(circuitID) / maxWatts * 100f);
			return string.Format(STRINGS.ONIACCESS.GLANCE.WIRE_LOAD_PERCENT, percent);
		}

		/// <summary>
		/// Collects a line's warnings (broken, disconnected, damaged, no
		/// intake on the network). A line has no ports or overlay-specific
		/// states for StatusFilter to sort, so every warning it carries is
		/// worth hearing in any overlay that shows the line.
		/// </summary>
		internal static void AddWarnings(KSelectable selectable,
				ref List<string> warnings) {
			foreach (var entry in selectable.GetStatusItemGroup()) {
				if (!StatusFilter.IsWarning(entry.item)) continue;
				if (warnings == null) warnings = new List<string>();
				warnings.Add(entry.GetName());
			}
		}

		/// <summary>
		/// A bridge is registered on its network's layers at its two ends
		/// only: the cell between them holds nothing of it. The four cells
		/// next to this one are searched for a bridge whose footprint covers
		/// it, read as "{name} middle". A neighbour in the fog is not looked at.
		/// </summary>
		internal static void FindBridgeMiddle(int cell, UtilityType network,
				CellContext ctx, List<string> into) {
			var layers = network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				CheckBridgeNeighbor(Grid.CellLeft(cell), layers[i], cell, ctx, into);
				CheckBridgeNeighbor(Grid.CellRight(cell), layers[i], cell, ctx, into);
				CheckBridgeNeighbor(Grid.CellBelow(cell), layers[i], cell, ctx, into);
				CheckBridgeNeighbor(Grid.CellAbove(cell), layers[i], cell, ctx, into);
			}
		}

		private static void CheckBridgeNeighbor(int neighbor, int layer,
				int targetCell, CellContext ctx, List<string> into) {
			GameObject go = ctx.ObjectAt(neighbor, layer);
			if (go == null || ctx.IsClaimed(go)) return;
			if (!Bridges.IsBridgeEndpoint(go)) return;
			if (!go.GetComponent<global::Building>().PlacementCellsContainCell(targetCell)) return;
			ctx.Claim(go);
			into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.BRIDGE_MIDDLE,
				Bridges.ConstructionName(go, go.GetComponent<KSelectable>())));
		}
	}
}

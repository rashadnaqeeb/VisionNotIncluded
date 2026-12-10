using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// Automation on a cell: the wire and whatever is on the gate layer (gates,
	/// and every other building with an automation bridge's build rule). Their
	/// names, a planned replacement of the wire, the wire's shape and signal,
	/// the bridge whose middle is here, then the warnings.
	///
	/// A built bridge found at one of its ends adds its direction to the wire's
	/// shape and is not named; a bridge blueprint is named and adds none.
	/// </summary>
	public sealed class AutomationSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var network = UtilityNetworks.Automation;
			int start = into.Count;
			List<string> warnings = null;
			var bridgeConnections = (UtilityConnections)0;
			LogicWire wire = null;
			var layers = network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				if (go == null || !ctx.Claim(go)) continue;
				var sel = go.GetComponent<KSelectable>();
				if (Bridges.IsBridgeEndpoint(go)) {
					// A blueprint is not part of the network yet.
					if (go.GetComponent<Constructable>() != null)
						into.Add(Bridges.ConstructionName(go, sel));
					else
						bridgeConnections |= Bridges.GetBridgeDirection(go, cell);
					continue;
				}
				if (wire == null)
					wire = go.GetComponent<LogicWire>();
				into.Add(Bridges.ConstructionName(go, sel));
				ConduitSection.AddWarnings(sel, ref warnings);
			}
			var replacement = Grid.Objects[cell, (int)network.ReplacementLayer];
			if (replacement != null && !ctx.IsClaimed(replacement))
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.REPLACING_WITH,
					replacement.GetComponent<KSelectable>().GetName()));

			if (into.Count > start) {
				if (LineShapes.ShapesSpoken())
					into.Add(Bridges.FormatConnections(
						network.Manager.GetConnections(cell, true) | bridgeConnections));
				if (wire != null)
					into.Add(FormatSignal(cell, wire));
			}
			ConduitSection.FindBridgeMiddle(cell, network, ctx, into);
			if (warnings != null)
				into.AddRange(warnings);
		}

		// The game's "0" or "1" for a wire, four of them for a ribbon. Null
		// for a wire on no circuit (a blueprint).
		private static string FormatSignal(int cell, LogicWire wire) {
			var circuit = Game.Instance.logicCircuitManager
				.GetNetworkForCell(cell) as LogicCircuitNetwork;
			if (circuit == null)
				return null;
			if (wire.MaxBitDepth == LogicWire.BitDepth.OneBit)
				return BitLabel(circuit.IsBitActive(0));
			var bits = new string[4];
			for (int i = 0; i < 4; i++)
				bits[i] = BitLabel(circuit.IsBitActive(i));
			return string.Join(" ", bits);
		}

		private static string BitLabel(bool active) {
			return active
				? STRINGS.UI.OVERLAYS.LOGIC.ONE
				: STRINGS.UI.OVERLAYS.LOGIC.ZERO;
		}
	}
}

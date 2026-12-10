using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each order on the cell the cancel tool's filters allow: "dig
	/// order", "mop order", "marked for deconstruct", "constructing" and the
	/// building.</summary>
	public sealed class CancelToolSection: CellSection {
		private static readonly ObjectLayer[] Layers = {
			ObjectLayer.Building, ObjectLayer.FoundationTile, ObjectLayer.Backwall, ObjectLayer.Gantry,
			ObjectLayer.Wire, ObjectLayer.WireConnectors,
			ObjectLayer.LiquidConduit, ObjectLayer.LiquidConduitConnection,
			ObjectLayer.GasConduit, ObjectLayer.GasConduitConnection,
			ObjectLayer.SolidConduit, ObjectLayer.SolidConduitConnection,
			ObjectLayer.LogicGate, ObjectLayer.LogicWire,
			ObjectLayer.DigPlacer, ObjectLayer.MopPlacer,
		};

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			var seen = new HashSet<GameObject>();
			foreach (var layer in Layers) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null || !seen.Add(go)) continue;
				if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) continue;
				if (ReadOrder(go, into) && Claimable(layer)) ctx.Claim(go);
			}
		}

		private static bool ReadOrder(GameObject go, List<string> into) {
			if (go.GetComponent<Diggable>() != null) {
				into.Add(STRINGS.ONIACCESS.TOOLS.DIG_ORDER);
				return true;
			}
			if (go.GetComponent<Moppable>() != null) {
				into.Add(STRINGS.ONIACCESS.TOOLS.MOP_ORDER);
				return true;
			}
			var deconstructable = go.GetComponent<Deconstructable>();
			if (deconstructable != null && deconstructable.IsMarkedForDeconstruction()) {
				into.Add(STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT);
				return true;
			}
			if (go.GetComponent<Constructable>() != null) {
				var sel = go.GetComponent<KSelectable>();
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, sel != null ? sel.GetName() : ""));
				return true;
			}
			return false;
		}

		// A building, tile or backwall, or an order, read here is not read again
		// by the overlay's sections. A pipe or wire is: its line sections say
		// what the tool does not.
		private static bool Claimable(ObjectLayer layer) =>
			layer == ObjectLayer.Building || layer == ObjectLayer.FoundationTile || layer == ObjectLayer.Backwall
			|| layer == ObjectLayer.DigPlacer || layer == ObjectLayer.MopPlacer;
	}
}

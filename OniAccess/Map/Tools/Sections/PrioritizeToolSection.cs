using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each errand on the cell the priority tool's filters allow, items
	/// included, with its priority: "dig order, priority 5", "constructing
	/// Ladder priority 5", "marked for sweep, priority 5", "Ladder priority 5".</summary>
	public sealed class PrioritizeToolSection: CellSection {
		private static readonly ObjectLayer[] Layers = {
			ObjectLayer.Building, ObjectLayer.FoundationTile, ObjectLayer.Gantry,
			ObjectLayer.Wire, ObjectLayer.WireConnectors,
			ObjectLayer.LiquidConduit, ObjectLayer.LiquidConduitConnection,
			ObjectLayer.GasConduit, ObjectLayer.GasConduitConnection,
			ObjectLayer.SolidConduit, ObjectLayer.SolidConduitConnection,
			ObjectLayer.LogicGate, ObjectLayer.LogicWire, ObjectLayer.Backwall,
			ObjectLayer.DigPlacer, ObjectLayer.MopPlacer, ObjectLayer.Pickupables,
		};

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			var seen = new HashSet<GameObject>();
			foreach (var layer in Layers) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null || !seen.Add(go)) continue;
				if (layer != ObjectLayer.Pickupables) {
					if (ReadErrand(go, tool, into) && Claimable(layer)) ctx.Claim(go);
					continue;
				}
				var pickupable = go.GetComponent<Pickupable>();
				if (pickupable == null) continue;
				for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
					var obj = item.gameObject;
					if (obj == null || obj.GetComponent<MinionIdentity>() != null) continue;
					if (ReadErrand(obj, tool, into)) ctx.Claim(obj);
				}
			}
		}

		private static bool ReadErrand(GameObject go, FilteredDragTool tool, List<string> into) {
			if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) return false;
			var pri = go.GetComponent<Prioritizable>();
			if (pri == null || !pri.showIcon || !pri.IsPrioritizable()) return false;
			string priority = PriorityFormat.FormatPriority(pri.GetMasterPriority());
			var sel = go.GetComponent<KSelectable>();
			string name = sel != null ? sel.GetName() : "";
			if (go.GetComponent<Diggable>() != null) {
				into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.DIG_ORDER_PRIORITY, priority));
			} else if (go.GetComponent<Constructable>() != null) {
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY,
					string.Format(STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name), priority));
			} else if (go.GetComponent<Deconstructable>() is Deconstructable d && d.IsMarkedForDeconstruction()) {
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY,
					string.Format(STRINGS.ONIACCESS.GLANCE.MARKED_DECONSTRUCTION, name), priority));
			} else if (go.GetComponent<Clearable>() != null) {
				into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP_PRIORITY, priority));
			} else if (go.GetComponent<Moppable>() != null) {
				into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.MOP_ORDER_PRIORITY, priority));
			} else if (sel != null) {
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY, name, priority));
			} else {
				return false;
			}
			return true;
		}

		// A building, tile or backwall, or an order, read here is not read again
		// by the overlay's sections. A pipe or wire is: its line sections say
		// what the tool does not.
		private static bool Claimable(ObjectLayer layer) =>
			layer == ObjectLayer.Building || layer == ObjectLayer.FoundationTile || layer == ObjectLayer.Backwall
			|| layer == ObjectLayer.DigPlacer || layer == ObjectLayer.MopPlacer;
	}
}

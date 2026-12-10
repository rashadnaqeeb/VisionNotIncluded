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

		private static readonly Dictionary<GameObject, OrderKind> _orders = new Dictionary<GameObject, OrderKind>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			_orders.Clear();
			ToolOrders.ByTarget(cell, _orders, OrderKind.Build, OrderKind.Replace, OrderKind.Deconstruct, OrderKind.Dig, OrderKind.Mop);
			var seen = new HashSet<GameObject>();
			foreach (var layer in Layers) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null || !seen.Add(go)) continue;
				if (layer != ObjectLayer.Pickupables) {
					if (ReadErrand(go, tool, into) && ToolOrders.Claimable(go)) ctx.Claim(go);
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
			_orders.Clear();
		}

		private static bool ReadErrand(GameObject go, FilteredDragTool tool, List<string> into) {
			if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) return false;
			var pri = go.GetComponent<Prioritizable>();
			if (pri == null || !pri.showIcon || !pri.IsPrioritizable()) return false;
			string priority = PriorityFormat.FormatPriority(pri.GetMasterPriority());
			var sel = go.GetComponent<KSelectable>();
			string name = sel != null ? sel.GetName() : "";
			if (Orders.IsMarkedForSweep(go)) {
				// The item is claimed, so the debris line does not name it: it is named here.
				into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP_PRIORITY, priority));
				into.Add(ToolOrders.ItemName(go));
				return true;
			}
			_orders.TryGetValue(go, out var kind);
			if (!_orders.ContainsKey(go)) {
				if (sel == null) return false;
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY, name, priority));
				return true;
			}
			switch (kind) {
				case OrderKind.Dig:
					into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.DIG_ORDER_PRIORITY, priority));
					break;
				case OrderKind.Mop:
					into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.MOP_ORDER_PRIORITY, priority));
					break;
				case OrderKind.Deconstruct:
					into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY,
						string.Format(STRINGS.ONIACCESS.GLANCE.MARKED_DECONSTRUCTION, name), priority));
					break;
				default:
					into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY,
						string.Format(STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name), priority));
					break;
			}
			return true;
		}
	}
}

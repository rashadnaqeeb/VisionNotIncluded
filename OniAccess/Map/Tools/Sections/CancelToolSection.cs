using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each order on the cell the cancel tool's filters allow:
	/// "constructing" and the building, "marked for deconstruct", "dig order",
	/// "mop order".</summary>
	public sealed class CancelToolSection: CellSection {
		private static readonly Dictionary<GameObject, OrderKind> _orders = new Dictionary<GameObject, OrderKind>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			_orders.Clear();
			ToolOrders.ByTarget(cell, _orders, OrderKind.Build, OrderKind.Replace, OrderKind.Deconstruct, OrderKind.Dig, OrderKind.Mop);
			foreach (var pair in _orders) {
				var go = pair.Key;
				if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) continue;
				switch (pair.Value) {
					case OrderKind.Dig:
						into.Add(STRINGS.ONIACCESS.TOOLS.DIG_ORDER);
						break;
					case OrderKind.Mop:
						into.Add(STRINGS.ONIACCESS.TOOLS.MOP_ORDER);
						break;
					case OrderKind.Deconstruct:
						into.Add(STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT);
						break;
					default:
						var sel = go.GetComponent<KSelectable>();
						into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, sel != null ? sel.GetName() : ""));
						break;
				}
				if (ToolOrders.Claimable(go)) ctx.Claim(go);
			}
			_orders.Clear();
		}
	}
}

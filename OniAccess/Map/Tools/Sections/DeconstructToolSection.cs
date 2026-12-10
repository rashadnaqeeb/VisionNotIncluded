using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each thing on the cell the deconstruct tool's filters allow and
	/// can take apart: "marked for deconstruct" with its priority when marked,
	/// then its name.</summary>
	public sealed class DeconstructToolSection: CellSection {
		private static readonly Dictionary<GameObject, OrderKind> _marked = new Dictionary<GameObject, OrderKind>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			_marked.Clear();
			ToolOrders.ByTarget(cell, _marked, OrderKind.Deconstruct);
			var seen = new HashSet<GameObject>();
			foreach (int layer in Orders.BuildingLayers) {
				var go = Grid.Objects[cell, layer];
				if (go == null || !seen.Add(go)) continue;
				if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) continue;
				// What the deconstruct tool can act on (DeconstructTool.DeconstructCell).
				var demolishable = go.GetComponent<Demolishable>();
				if (go.GetComponent<Deconstructable>() == null && demolishable == null) continue;
				var sel = go.GetComponent<KSelectable>();
				if (sel == null) continue;
				// Orders does not know a demolish order (a Gravitas building's), so
				// that one is read from its chore.
				bool marked = _marked.ContainsKey(go) || (demolishable != null && demolishable.chore != null);
				if (marked)
					into.Add(ToolOrders.WithPriority(go, STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT_PRIORITY, STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT));
				into.Add(sel.GetName());
				if (ToolOrders.Claimable(go)) ctx.Claim(go);
			}
			_marked.Clear();
		}
	}
}

using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each living thing on the cell the duplicants do not assist:
	/// "name, marked for attack" or its name, and "ready to shear".</summary>
	public sealed class AttackToolSection: CellSection {
		private static readonly Dictionary<GameObject, OrderKind> _marked = new Dictionary<GameObject, OrderKind>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			_marked.Clear();
			ToolOrders.ByTarget(cell, _marked, OrderKind.Attack);
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var obj = item.gameObject;
				// The attack tool's own test of a target (AttackTool.OnDragComplete).
				var faction = obj.GetComponent<FactionAlignment>();
				if (faction == null || !faction.IsAlignmentActive()) continue;
				if (FactionManager.Instance.GetDisposition(FactionManager.FactionID.Duplicant, faction.Alignment)
					== FactionManager.Disposition.Assist) continue;
				var sel = obj.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(obj);
				ToolOrders.AddCritter(obj, _marked.ContainsKey(obj)
					? sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_ATTACK
					: sel.GetName(), into);
			}
			_marked.Clear();
		}
	}
}

using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each living thing on the cell the duplicants do not assist:
	/// "name, marked for attack" or its name, and "ready to shear".</summary>
	public sealed class AttackToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var marked = ToolOrders.ByTarget(cell, OrderKind.Attack);
			for (var item = LooseItems.First(cell); item != null; item = item.nextItem) {
				var obj = item.gameObject;
				// The attack tool's own test of a target (AttackTool.OnDragComplete).
				var faction = obj.GetComponent<FactionAlignment>();
				if (faction == null || !faction.IsAlignmentActive()) continue;
				if (FactionManager.Instance.GetDisposition(FactionManager.FactionID.Duplicant, faction.Alignment)
					== FactionManager.Disposition.Assist) continue;
				var sel = obj.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(obj);
				EntitySection.AddCritter(obj, marked.ContainsKey(obj)
					? sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_ATTACK
					: sel.GetName(), into);
			}
		}
	}
}

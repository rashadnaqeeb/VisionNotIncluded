using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each living thing on the cell the duplicants do not assist:
	/// "name, marked for attack" or its name.</summary>
	public sealed class AttackToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var faction = item.gameObject.GetComponent<FactionAlignment>();
				if (faction == null || !faction.IsAlignmentActive()) continue;
				if (FactionManager.Instance.GetDisposition(FactionManager.FactionID.Duplicant, faction.Alignment)
					== FactionManager.Disposition.Assist) continue;
				var sel = item.gameObject.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(item.gameObject);
				into.Add(faction.IsPlayerTargeted()
					? sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_ATTACK
					: sel.GetName());
			}
		}
	}
}

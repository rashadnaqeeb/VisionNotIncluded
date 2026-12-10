using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each item on the cell that can be swept (not duplicants or
	/// critters): "marked for sweep" with its priority, or its name.</summary>
	public sealed class SweepToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var obj = item.gameObject;
				if (obj.GetComponent<MinionIdentity>() != null || obj.GetComponent<CreatureBrain>() != null) continue;
				var clearable = obj.GetComponent<Clearable>();
				if (clearable == null) continue;
				// Marked for sweeping is the Garbage tag.
				if (clearable.HasTag(GameTags.Garbage)) {
					var pri = obj.GetComponent<Prioritizable>();
					into.Add(pri != null
						? string.Format(STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP_PRIORITY, PriorityFormat.FormatPriority(pri.GetMasterPriority()))
						: (string)STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP);
					ctx.Claim(obj);
				} else {
					var sel = obj.GetComponent<KSelectable>();
					if (sel == null) continue;
					into.Add(sel.GetName());
					ctx.Claim(obj);
				}
			}
		}
	}
}

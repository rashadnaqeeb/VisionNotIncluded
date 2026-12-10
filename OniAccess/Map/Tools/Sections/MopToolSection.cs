using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>"mop order" with its priority, on a cell marked for mopping.</summary>
	public sealed class MopToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var mop = Grid.Objects[cell, (int)ObjectLayer.MopPlacer];
			if (mop == null || mop.GetComponent<Moppable>() == null) return;
			ctx.Claim(mop);
			var pri = mop.GetComponent<Prioritizable>();
			into.Add(pri != null
				? string.Format(STRINGS.ONIACCESS.TOOLS.MOP_ORDER_PRIORITY, PriorityFormat.FormatPriority(pri.GetMasterPriority()))
				: (string)STRINGS.ONIACCESS.TOOLS.MOP_ORDER);
		}
	}
}

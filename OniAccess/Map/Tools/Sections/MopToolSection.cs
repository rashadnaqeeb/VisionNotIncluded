using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>"mop order" with its priority, on a cell marked for mopping.</summary>
	public sealed class MopToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var mop = Orders.Find(cell, OrderKind.Mop);
			if (mop == null) return;
			ctx.Claim(mop);
			into.Add(ToolOrders.WithPriority(mop, STRINGS.ONIACCESS.TOOLS.MOP_ORDER_PRIORITY, STRINGS.ONIACCESS.TOOLS.MOP_ORDER));
		}
	}
}

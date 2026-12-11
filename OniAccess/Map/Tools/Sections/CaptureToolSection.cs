using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each capturable on the cell: "name, marked for capture", "name,"
	/// and the game's reason it cannot be captured, or its name; and "ready to shear".</summary>
	public sealed class CaptureToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var marked = ToolOrders.ByTarget(cell, OrderKind.Capture);
			for (var item = LooseItems.First(cell); item != null; item = item.nextItem) {
				var obj = item.gameObject;
				var capturable = obj.GetComponent<Capturable>();
				if (capturable == null) continue;
				var sel = obj.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(obj);
				string line;
				if (marked.ContainsKey(obj)) line = sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_CAPTURE;
				else if (!capturable.allowCapture) line = sel.GetName() + ", " + (string)STRINGS.UI.TOOLS.CAPTURE.NOT_CAPTURABLE;
				else line = sel.GetName();
				EntitySection.AddCritter(obj, line, into);
			}
		}
	}
}

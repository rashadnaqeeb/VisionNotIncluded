using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each capturable on the cell: "name, marked for capture", "name,"
	/// and the game's reason it cannot be captured, or its name.</summary>
	public sealed class CaptureToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var capturable = item.gameObject.GetComponent<Capturable>();
				if (capturable == null) continue;
				var sel = item.gameObject.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(item.gameObject);
				if (capturable.IsMarkedForCapture)
					into.Add(sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_CAPTURE);
				else if (!capturable.allowCapture)
					into.Add(sel.GetName() + ", " + (string)STRINGS.UI.TOOLS.CAPTURE.NOT_CAPTURABLE);
				else
					into.Add(sel.GetName());
			}
		}
	}
}

using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each capturable on the cell: "name, marked for capture", "name,"
	/// and the game's reason it cannot be captured, or its name; and "ready to shear".</summary>
	public sealed class CaptureToolSection: CellSection {
		private static readonly Dictionary<GameObject, OrderKind> _marked = new Dictionary<GameObject, OrderKind>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			_marked.Clear();
			ToolOrders.ByTarget(cell, _marked, OrderKind.Capture);
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var obj = item.gameObject;
				var capturable = obj.GetComponent<Capturable>();
				if (capturable == null) continue;
				var sel = obj.GetComponent<KSelectable>();
				if (sel == null) continue;
				ctx.Claim(obj);
				string line;
				if (_marked.ContainsKey(obj)) line = sel.GetName() + ", " + (string)STRINGS.ONIACCESS.TOOLS.MARKED_CAPTURE;
				else if (!capturable.allowCapture) line = sel.GetName() + ", " + (string)STRINGS.UI.TOOLS.CAPTURE.NOT_CAPTURABLE;
				else line = sel.GetName();
				ToolOrders.AddCritter(obj, line, into);
			}
			_marked.Clear();
		}
	}
}

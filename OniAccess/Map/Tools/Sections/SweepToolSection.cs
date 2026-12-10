using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>
	/// Each item on the cell marked for sweeping: "marked for sweep" with its
	/// priority, and the item's name (with its temperature in the Temperature
	/// overlay, as the debris line says it). Unmarked items are left to the overlay's
	/// debris line, which names them and, in the Temperature overlay, says
	/// their temperature.
	/// </summary>
	public sealed class SweepToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var obj = item.gameObject;
				if (!Orders.IsMarkedForSweep(obj)) continue;
				into.Add(ToolOrders.WithPriority(obj, STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP_PRIORITY, STRINGS.ONIACCESS.TOOLS.MARKED_SWEEP));
				string name = ToolOrders.ItemName(obj);
				// The overlay's debris line skips a claimed item, so its temperature
				// in the Temperature overlay is said here in the same form.
				into.Add(ctx.Overlay == OverlayModes.Temperature.ID
					? DebrisSection.WithTemperature(name, item.pickupable.PrimaryElement, Grid.Temperature[cell])
					: name);
				ctx.Claim(obj);
			}
		}
	}
}

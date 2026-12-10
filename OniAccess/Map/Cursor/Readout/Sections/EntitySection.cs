using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The duplicant on the cell (the Minion layer), with the suit it wears,
	/// and every critter. Critters are among the items of the Pickupables
	/// layer, which holds only the first one: the rest are reached through its
	/// linked list.
	/// </summary>
	public sealed class EntitySection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			ReadMinion(cell, into);
			ReadCritters(cell, into);
		}

		private static void ReadMinion(int cell, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Minion];
			if (go == null) return;
			into.Add(go.GetComponent<KSelectable>().GetName());
			// Null when the duplicant wears no suit.
			into.Add(WornSuit.GetName(go.GetComponent<MinionIdentity>()));
		}

		private static void ReadCritters(int cell, List<string> into) {
			var head = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (head == null) return;
			for (var item = head.GetComponent<Pickupable>().objectLayerListItem; item != null; item = item.nextItem) {
				var go = item.gameObject;
				if (go.GetComponent<CreatureBrain>() == null) continue;
				into.Add(go.GetComponent<KSelectable>().GetName());
				// Only a critter that grows something to shear has this state machine.
				var shearable = go.GetSMI<IShearable>();
				if (shearable != null && shearable.IsFullyGrown())
					into.Add(STRINGS.ONIACCESS.STATES.READY_TO_SHEAR);
			}
		}
	}
}

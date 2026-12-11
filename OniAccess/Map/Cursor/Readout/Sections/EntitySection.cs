using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The duplicant on the cell (the Minion layer), with the suit it wears,
	/// and every critter. One an earlier section has claimed (a tool's target)
	/// is not said again.
	/// </summary>
	public sealed class EntitySection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			ReadMinion(cell, ctx, into);
			ReadCritters(cell, ctx, into);
		}

		private static void ReadMinion(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Minion];
			if (go == null || ctx.IsClaimed(go)) return;
			into.Add(go.GetComponent<KSelectable>().GetName());
			// Null when the duplicant wears no suit.
			into.Add(WornSuit.GetName(go.GetComponent<MinionIdentity>()));
		}

		private static void ReadCritters(int cell, CellContext ctx, List<string> into) {
			for (var item = Orders.FirstPickupable(cell); item != null; item = item.nextItem) {
				var go = item.gameObject;
				if (go.GetComponent<CreatureBrain>() == null || ctx.IsClaimed(go)) continue;
				AddCritter(go, go.GetComponent<KSelectable>().GetName(), into);
			}
		}

		/// <summary>A critter's name, then "ready to shear" when it is.</summary>
		internal static void AddCritter(GameObject go, string name, List<string> into) {
			into.Add(name);
			// Only a critter that grows something to shear has this state machine.
			var shearable = go.GetSMI<IShearable>();
			if (shearable != null && shearable.IsFullyGrown()) into.Add(STRINGS.ONIACCESS.STATES.READY_TO_SHEAR);
		}
	}
}

using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>OwnablesSidescreen</c> (a duplicant's equipment and amenities): one
	/// group per category the game shows (Suits, Amenities), holding one line
	/// per slot with the game's text ("Bed: Cot", "Toilet: Assign", "Mess
	/// Table: Ineligible"), "selected" for the slot whose list is open beside
	/// the details screen, and the slot's tooltip (the item's description).
	/// Enter clicks the slot, which opens the game's list of items for it
	/// (<see cref="OwnablesSlotScreen"/>), or closes it again on the open slot.
	///
	/// The game makes the slot rows anew for each duplicant, so a line's
	/// identity is the slot it stands for.
	/// </summary>
	internal sealed class OwnablesSection: SideScreenSection<OwnablesSidescreen> {
		protected override void Build(GraphBuilder b, OwnablesSidescreen screen, GameObject target) {
			if (screen.categoryRows == null) return;
			foreach (var category in screen.categoryRows) {
				if (!Press.Shown(category) || category.itemRows == null) continue;
				var title = category.titleLabel;
				var header = GraphNodes.Group(() => Spoken.Text(title));
				header.Target = category;
				b.BeginGroup(ControlId.ForObject(category.gameObject), header);
				foreach (var row in category.itemRows) {
					if (!Press.Shown(row)) continue;
					var slot = row.SlotInstance;
					var node = ControlNodes.Button(row.toggle, () => Spoken.Text(row.textLabel))
						.WithValue(() => screen.lastSelectedSlot == slot ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null)
						.WithTooltip(() => Spoken.Tooltip(row.tooltip));
					b.AddItem(ControlId.Referenced(row.gameObject, ("ownable slot", row.Slot)), node);
				}
				b.EndGroup();
			}
		}
	}
}

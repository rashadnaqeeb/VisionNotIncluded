using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using SlotState = BionicSideScreenUpgradeSlot.State;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>BionicSideScreen</c> (a Bionic duplicant's boosters): one line per
	/// booster slot. A slot with a booster installed or on its way says the
	/// booster and then the game's word ("Installed", "Assigned"); an empty slot
	/// says the game's "Empty"; a slot not yet unlocked says "locked" (the game
	/// shows "N/A"). "selected" marks the slot whose list is open beside the
	/// details screen. The tooltip is the game's: the booster's effects, or how
	/// to unlock the slot. Enter clicks the slot, which opens the game's list of
	/// boosters for it (<see cref="OwnablesSlotScreen"/>), or closes it again on
	/// the open slot.
	///
	/// The game keeps a slot object per index and points it at the duplicant's
	/// slot of that index, so a line's identity is the duplicant's slot.
	/// </summary>
	internal sealed class BionicSection: SideScreenSection<BionicSideScreen> {
		protected override void Build(GraphBuilder b, BionicSideScreen screen, GameObject target) {
			foreach (var slot in screen.bionicSlots) {
				if (!Press.Shown(slot) || slot.upgradeSlot == null) continue;
				var upgrade = slot.upgradeSlot;
				var node = ControlNodes.Button(slot.toggle, () => Name(slot))
					.WithValue(() => {
						var state = StateOf(upgrade);
						// An empty slot's word is its name already; a locked one has none.
						string word = state == SlotState.Installed || state == SlotState.Assigned ? Spoken.Text(slot.label) : null;
						bool open = screen.lastSlotSelected != null && screen.lastSlotSelected == upgrade.GetAssignableSlotInstance();
						if (!open) return word;
						return word == null ? (string)STRINGS.ONIACCESS.STATES.SELECTED : word + ", " + STRINGS.ONIACCESS.STATES.SELECTED;
					})
					.WithTooltip(() => Spoken.Tooltip(slot.tooltip));
				b.AddItem(ControlId.Referenced(slot.gameObject, ("bionic slot", upgrade)), node);
			}
		}

		// The line's name: the booster in the slot, or the slot's own word.
		private static string Name(BionicSideScreenUpgradeSlot slot) {
			var upgrade = slot.upgradeSlot;
			switch (StateOf(upgrade)) {
				case SlotState.Locked: return STRINGS.ONIACCESS.STATES.LOCKED;
				case SlotState.Installed: return upgrade.installedUpgradeComponent.GetProperName();
				case SlotState.Assigned: return upgrade.assignedUpgradeComponent.GetProperName();
				default: return Spoken.Text(slot.label);
			}
		}

		private static SlotState StateOf(BionicUpgradesMonitor.UpgradeComponentSlot upgrade) =>
			StateOf(upgrade.IsLocked, upgrade.HasUpgradeInstalled,
				upgrade.HasUpgradeComponentAssigned, upgrade.HasUpgradeComponentAssigned && upgrade.GetAssignableSlotInstance().IsUnassigning());

		/// <summary>What the game shows for a booster slot
		/// (<c>BionicSideScreenUpgradeSlot.Refresh</c>): a booster being taken
		/// out of the slot shows as empty.</summary>
		internal static SlotState StateOf(bool locked, bool installed, bool assigned, bool unassigning) {
			if (locked) return SlotState.Locked;
			if (installed) return SlotState.Installed;
			if (assigned && !unassigning) return SlotState.Assigned;
			return SlotState.Empty;
		}
	}
}

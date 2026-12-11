using System.Collections.Generic;

namespace OniAccess.Screens.Knowledge {
	/// <summary>What the skills screen says of a bionic duplicant's boosters, read live.</summary>
	internal static class BoosterHelper {
		private static BionicUpgradesMonitor.Instance Monitor(MinionIdentity minion) => minion.GetSMI<BionicUpgradesMonitor.Instance>();

		private static bool Holds(BionicUpgradesMonitor.UpgradeComponentSlot slot, Tag tag) =>
			slot.assignedUpgradeComponent != null && slot.assignedUpgradeComponent.PrefabID() == tag;

		internal static string SlotSummary(MinionIdentity minion) {
			var monitor = Monitor(minion);
			return string.Format(STRINGS.ONIACCESS.SKILLS.BOOSTER_SLOTS, monitor.AssignedSlotCount, monitor.UnlockedSlotCount);
		}

		/// <summary>
		/// One kind of booster for a bionic duplicant, as the game's booster row counts it:
		/// assigned is the duplicant's slots holding one of this kind, available the boosters
		/// of this kind on the duplicant's world assigned to nobody.
		/// </summary>
		internal static string Detail(MinionIdentity minion, Tag tag) {
			var parts = new List<string> {
				string.Format(STRINGS.ONIACCESS.SKILLS.ASSIGNED, Assigned(minion, tag)),
				string.Format(STRINGS.ONIACCESS.SKILLS.BOOSTER_AVAILABLE, Free(minion, tag)),
			};
			if (BionicUpgradeComponentConfig.UpgradesData.TryGetValue(tag, out var upgradeData))
				parts.Add(upgradeData.stateMachineDescription);
			return ResearchHelper.Sentences(parts);
		}

		/// <summary>The boosters of a kind on the duplicant's world that nobody has.</summary>
		internal static int Free(MinionIdentity minion, Tag tag) {
			var items = ClusterManager.Instance.GetWorld(minion.GetMyWorldId()).worldInventory.CreatePickupablesList(tag);
			int free = 0;
			if (items != null)
				foreach (var item in items)
					if (item.GetComponent<Assignable>().assignee == null) free++;
			return free;
		}

		/// <summary>Whether the duplicant has a slot a new booster can go in: unlocked,
		/// holding no assignment and no installed booster (one being ejected).</summary>
		internal static bool HasEmptySlot(MinionIdentity minion) {
			foreach (var slot in Monitor(minion).upgradeComponentSlots)
				if (!slot.IsLocked && !slot.HasUpgradeComponentAssigned && !slot.HasUpgradeInstalled)
					return true;
			return false;
		}

		/// <summary>How many of the duplicant's slots hold a booster of this kind.</summary>
		internal static int Assigned(MinionIdentity minion, Tag tag) {
			int count = 0;
			foreach (var slot in Monitor(minion).upgradeComponentSlots)
				if (Holds(slot, tag)) count++;
			return count;
		}

		/// <summary>
		/// The slot to take a booster of this kind out of, in the order the game's own
		/// decrement means to (its button tests its condition the wrong way round and does
		/// nothing): the last one whose booster is installed and is the one assigned, else the
		/// last one holding this kind. -1 when none does.
		/// </summary>
		internal static int SlotToUnassign(MinionIdentity minion, Tag tag) {
			var slots = Monitor(minion).upgradeComponentSlots;
			int installed = System.Array.FindLastIndex(slots, slot =>
				Holds(slot, tag) && slot.HasUpgradeInstalled && slot.AssignedUpgradeMatchesInstalledUpgrade);
			return installed >= 0 ? installed : System.Array.FindLastIndex(slots, slot => Holds(slot, tag));
		}
	}
}

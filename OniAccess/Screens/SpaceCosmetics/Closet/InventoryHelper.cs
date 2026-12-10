using System.Collections.Generic;
using Database;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The words for the blueprint gallery, read from the permit database at
	/// the moment of speaking, and the small rules behind its filters.
	/// </summary>
	internal static class InventoryHelper {
		/// <summary>"{name}, {rarity}, owned {n}" or "..., unowned"; a blueprint
		/// that cannot be owned on the server says its name and rarity.</summary>
		internal static string GetPermitLabel(PermitResource permit) {
			string name = permit.Name;
			string rarity = permit.Rarity.GetLocStringName();
			if (!permit.IsOwnableOnServer()) return name + ", " + rarity;
			int owned = PermitItems.GetOwnedCount(permit);
			if (owned > 0)
				return name + ", " + rarity + ", " + string.Format(STRINGS.ONIACCESS.INVENTORY.OWNED, owned);
			return name + ", " + rarity + ", " + STRINGS.ONIACCESS.INVENTORY.UNOWNED;
		}

		/// <summary>Whether a blueprint's description is empty or the "n/a"
		/// placeholder some of the game's blueprints carry.</summary>
		internal static bool IsPlaceholder(string description) =>
			string.IsNullOrWhiteSpace(description) || description.Trim().Equals("n/a", System.StringComparison.OrdinalIgnoreCase);

		/// <summary>The game's ownership filter, by its state (0 all, 1 owned
		/// only, 2 doubles only), as "Ownership: ...".</summary>
		internal static string OwnershipFilterLabel(int state) {
			string value;
			switch (state) {
				case 1: value = STRINGS.ONIACCESS.INVENTORY.FILTER_OWNERSHIP_OWNED; break;
				case 2: value = STRINGS.ONIACCESS.INVENTORY.FILTER_OWNERSHIP_DOUBLES; break;
				default: value = STRINGS.ONIACCESS.INVENTORY.FILTER_OWNERSHIP_ALL; break;
			}
			return string.Format(STRINGS.ONIACCESS.INVENTORY.OWNERSHIP_FILTER, value);
		}

		/// <summary>
		/// How many clicks of a control that only steps forward through
		/// <paramref name="states"/> states take it one step the other way too:
		/// one forward, or all but one to come round to the state before.
		/// </summary>
		internal static int ClicksFor(int sign, int states) => sign > 0 ? 1 : states - 1;

		/// <summary>The game's DLC filter as "Collection: ...". Null is all.</summary>
		internal static string DlcFilterLabel(string dlcId) {
			string value = dlcId == null ? (string)STRINGS.ONIACCESS.INVENTORY.FILTER_DLC_ALL : DlcManager.GetDlcTitleNoFormatting(dlcId);
			return string.Format(STRINGS.ONIACCESS.INVENTORY.DLC_FILTER, value);
		}

		/// <summary>
		/// The DLC each of the game's DLC filter buttons stands for, in the order
		/// the game makes them (<c>KleiInventoryDLCFilter.ConfigButtons</c>): all
		/// first, then the active DLCs from last to first.
		/// </summary>
		internal static List<string> DlcFilterOrder(IList<string> activeDlcIds) {
			var order = new List<string> { null };
			for (int i = activeDlcIds.Count - 1; i >= 0; i--) order.Add(activeDlcIds[i]);
			return order;
		}
	}
}

using Database;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The words for outfits, their slots and their items, read from the game's
	/// permit database and outfit targets at the moment of speaking.
	/// </summary>
	internal static class OutfitHelper {
		/// <summary>"Type: Clothing", for the outfit type the game has chosen.</summary>
		internal static string GetOutfitTypeLabel(ClothingOutfitUtility.OutfitType type) {
			string typeName;
			switch (type) {
				case ClothingOutfitUtility.OutfitType.Clothing:
					typeName = STRINGS.ONIACCESS.WARDROBE.TYPE_CLOTHING;
					break;
				case ClothingOutfitUtility.OutfitType.AtmoSuit:
					typeName = STRINGS.ONIACCESS.WARDROBE.TYPE_ATMO_SUIT;
					break;
				case ClothingOutfitUtility.OutfitType.JetSuit:
					typeName = STRINGS.ONIACCESS.WARDROBE.TYPE_JET_SUIT;
					break;
				case ClothingOutfitUtility.OutfitType.JoyResponse:
					typeName = STRINGS.ONIACCESS.WARDROBE.TYPE_JOY_RESPONSE;
					break;
				default:
					typeName = type.GetName();
					break;
			}
			return string.Format(STRINGS.ONIACCESS.WARDROBE.OUTFIT_TYPE, typeName);
		}

		/// <summary>An outfit in a list: its name, and that it holds blueprints
		/// the colony does not own.</summary>
		internal static string GetOutfitLabel(ClothingOutfitTarget outfit) {
			string name = outfit.ReadName();
			if (outfit.DoesContainLockedItems())
				return name + ", " + STRINGS.ONIACCESS.WARDROBE.CONTAINS_LOCKED;
			return name;
		}

		/// <summary>The overjoyed response a duplicant has: "Overjoyed Response:
		/// {balloon or the game's none name}".</summary>
		internal static string GetJoyResponseLine(MinionBrowserScreen.GridItem gridItem) {
			string slotName = PermitCategories.GetDisplayName(PermitCategory.JoyResponse);
			string itemName = KleiItemsUI.GetNoneClothingItemStrings(PermitCategory.JoyResponse).name;
			var facadeId = gridItem.GetJoyResponseOutfitTarget().ReadFacadeId();
			if (facadeId.HasValue) {
				var facade = Db.Get().Permits.BalloonArtistFacades.TryGet(facadeId.Unwrap());
				if (facade != null) itemName = facade.Name;
			}
			return string.Format(STRINGS.ONIACCESS.WARDROBE.SLOT_ITEM, slotName, itemName);
		}

		/// <summary>The slots of an outfit type, in the game's order.</summary>
		internal static PermitCategory[] GetSlotCategories(ClothingOutfitUtility.OutfitType outfitType) {
			switch (outfitType) {
				case ClothingOutfitUtility.OutfitType.Clothing:
					return ClothingOutfitUtility.PERMIT_CATEGORIES_FOR_CLOTHING;
				case ClothingOutfitUtility.OutfitType.AtmoSuit:
					return ClothingOutfitUtility.PERMIT_CATEGORIES_FOR_ATMO_SUITS;
				case ClothingOutfitUtility.OutfitType.JetSuit:
					return ClothingOutfitUtility.PERMIT_CATEGORIES_FOR_JET_SUITS;
				default:
					return System.Array.Empty<PermitCategory>();
			}
		}

		/// <summary>
		/// "{slot}: {item}, {description}": the item of an outfit's items that
		/// goes in a slot, or the game's default item name for an empty slot.
		/// </summary>
		internal static string GetSlotLine(PermitCategory category, string[] itemIds) {
			string itemText = KleiItemsUI.GetNoneClothingItemStrings(category).name;
			foreach (string itemId in itemIds) {
				var item = Db.Get().Permits.ClothingItems.TryGet(itemId);
				if (item == null || item.Category != category) continue;
				itemText = item.Name;
				if (!InventoryHelper.IsPlaceholder(item.Description)) itemText += ", " + item.Description;
			}
			return string.Format(STRINGS.ONIACCESS.WARDROBE.SLOT_ITEM, PermitCategories.GetDisplayName(category), itemText);
		}

		/// <summary>"{slot}: {item}", the item an outfit being designed has in a
		/// slot, or the game's default name for an empty one.</summary>
		internal static string GetSlotLabel(PermitCategory category, Option<ClothingItemResource> item) {
			string itemName = item.HasValue ? item.Value.Name : KleiItemsUI.GetNoneClothingItemStrings(category).name;
			return string.Format(STRINGS.ONIACCESS.WARDROBE.SLOT_ITEM, PermitCategories.GetDisplayName(category), itemName);
		}

		/// <summary>
		/// A blueprint in a designer's gallery: name, rarity, "unowned" when the
		/// colony could own it and does not, then its description.
		/// </summary>
		internal static string GetItemLabel(PermitResource item) {
			string label = item.Name + ", " + item.Rarity.GetLocStringName();
			if (item.IsOwnableOnServer() && PermitItems.GetOwnedCount(item) <= 0)
				label += ", " + STRINGS.ONIACCESS.INVENTORY.UNOWNED;
			if (!InventoryHelper.IsPlaceholder(item.Description))
				label += ", " + item.Description;
			return label;
		}
	}
}

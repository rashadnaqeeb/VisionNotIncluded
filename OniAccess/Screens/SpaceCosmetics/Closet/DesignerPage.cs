using Database;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The outfit designer (<c>OutfitDesignerScreen</c>), as the game's columns,
	/// each a Tab stop:
	///  - Slots: the outfit's name, then the game's slot buttons, each saying
	///    what the outfit has in it ("Top: Basic Blue Top"), the game's Save and
	///    Copy buttons (Apply to the duplicant and Apply to template when
	///    editing a duplicant) and its DLC filter. Landing on a slot presses it,
	///    which makes the game list its blueprints; Enter goes to them. A slot
	///    opens like a group (Right) and lists the slot's items, so type-ahead
	///    finds an item in any slot; Enter on one presses the slot and then the
	///    item.
	///  - Blueprints: the game's default item for the slot, then its blueprints,
	///    under the game's subcategory headings, which open and close with the
	///    game's own buttons. Enter presses one, which puts it in the outfit.
	/// Escape is the game's: with unsaved changes it asks first, in its own dialog.
	/// </summary>
	internal static class DesignerPage {
		internal static void Build(GraphBuilder b, OutfitDesignerScreen d) {
			// The game returns its slot rows to the pool as the designer closes, a
			// frame before the navigator turns to the next page: nothing to declare.
			if (ClosetControls.Borrowed(d.categoryRowPool).Count == 0) return;
			Slots(b, d);
			Blueprints(b, d);
		}

		private static void Slots(GraphBuilder b, OutfitDesignerScreen d) {
			b.BeginStop("slots");
			b.Line(d.selectionHeaderLabel);
			// The game borrows one row per slot, in the order of the outfit type's slots.
			var categories = OutfitDesignerScreen.outfitTypeToCategoriesDict[d.outfitState.outfitType];
			foreach (var pair in ClosetControls.Pair(categories, ClosetControls.Borrowed(d.categoryRowPool))) {
				var category = pair.Key;
				var toggle = pair.Value.GetComponent<MultiToggle>();
				System.Func<bool> selected = () => d.SelectedCategory == category;
				var header = ControlNodes.Choice(toggle, selected,
						() => OutfitHelper.GetSlotLabel(category, d.outfitState.GetItemForCategory(category)))
					.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("blueprints", byKey: true));
				header.SearchText = () => PermitCategories.GetDisplayName(category);
				// The slot opens as a group of the navigator's own: the game's slot is
				// pressed when an item is chosen, so type-ahead can open any slot.
				b.BeginGroup(ControlId.Referenced(pair.Value, "slot:" + category), header.WithoutTooltip());
				SlotItems(b, d, category, toggle);
				b.EndGroup();
			}
			b.Button(d.primaryButton);
			b.Button(d.secondaryButton);
			ClosetControls.DlcFilter(b, d.dlcFilter);
		}

		/// <summary>
		/// A slot's items, as the game would list them once the slot is pressed
		/// (<c>OutfitDesignerScreen.PopulateGallery</c>): its default item, then every
		/// clothing item of the slot and the outfit's type, without the game's
		/// visual-only ones. They are declared closed or open, so type-ahead finds
		/// an item in any slot. Enter presses the slot, then the item's own button
		/// in the game's gallery.
		/// </summary>
		private static void SlotItems(GraphBuilder b, OutfitDesignerScreen d, PermitCategory category, MultiToggle slot) {
			SlotItem(b, d, category, slot, null);
			var type = d.Config.sourceTarget.OutfitType;
			foreach (var item in Db.Get().Permits.ClothingItems.resources)
				if (item.Category == category && item.outfitType == type && !item.Id.StartsWith("visonly_"))
					SlotItem(b, d, category, slot, item);
		}

		private static void SlotItem(GraphBuilder b, OutfitDesignerScreen d, PermitCategory category, MultiToggle slot, ClothingItemResource item) {
			string name = item != null ? item.Name : KleiItemsUI.GetNoneClothingItemStrings(category).name;
			System.Func<bool> chosen = () => {
				var worn = d.outfitState.GetItemForCategory(category);
				return item != null ? worn.HasValue && worn.Value == item : !worn.HasValue;
			};
			var node = GraphNodes.Button(() => {
				string label = item != null ? OutfitHelper.GetItemLabel(item) : name;
				return chosen() ? label + ", " + STRINGS.ONIACCESS.OUTFIT_DESIGNER.SELECTED : label;
			}, () => PickFromSlot(d, category, slot, item));
			node.SearchText = () => name;
			b.AddItem(ControlId.Structural("slotitem:" + category + ":" + (item != null ? item.Id : "none")), node);
		}

		// The slot's button, then the item's button in the gallery the game fills
		// for it, opening the item's subcategory first if the game has it closed.
		private static void PickFromSlot(OutfitDesignerScreen d, PermitCategory category, MultiToggle slot, ClothingItemResource item) {
			if (d.SelectedCategory != category) Press.Click(slot);
			GameObject button;
			if (item != null) d.permitItemToggles.TryGetValue(item.Id, out button);
			else button = d.nonPermitItemToggles.Count > 0 ? d.nonPermitItemToggles[0] : null;
			var sub = button != null ? button.GetComponentInParent<KleiInventoryUISubcategory>() : null;
			if (sub != null && !sub.IsOpen) Press.Click(sub.expandButton);
			// The DLC filter hides it: the game offers no button to press.
			if (button == null || !Press.Click(button.GetComponent<MultiToggle>())) {
				Press.Refused();
				Speech.Tts.Speak(STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE, Speech.SpeechKind.KeyAnswer);
			}
		}

		private static void Blueprints(GraphBuilder b, OutfitDesignerScreen d) {
			b.BeginStop("blueprints");
			var permits = new Dictionary<GameObject, string>();
			foreach (var pair in d.permitItemToggles) permits[pair.Value] = pair.Key;
			foreach (var subObject in ClosetControls.Borrowed(d.subcategoryUiPool)) {
				// The game hides a subcategory with nothing to show.
				if (!subObject.activeInHierarchy) continue;
				var sub = subObject.GetComponent<KleiInventoryUISubcategory>();
				var header = GraphNodes.Group(() => Spoken.Text(sub.label));
				header.OnExpand = () => Press.Click(sub.expandButton);
				header.OnCollapse = () => Press.Click(sub.expandButton);
				header.Target = sub.expandButton;
				b.BeginGroup(ControlId.Referenced(subObject, "subcategory:" + sub.subcategoryID), header, expanded: sub.IsOpen);
				if (sub.IsOpen) {
					var grid = sub.gridLayout.transform;
					for (int i = 0; i < grid.childCount; i++) {
						var item = grid.GetChild(i).gameObject;
						var toggle = item.GetComponent<MultiToggle>();
						// The grid's padding cells, and blueprints the DLC filter hides.
						if (toggle == null || !item.activeSelf) continue;
						if (permits.TryGetValue(item, out var permitId)) Item(b, d, toggle, Db.Get().Permits.ClothingItems.Get(permitId));
						else if (d.nonPermitItemToggles.Contains(item)) Item(b, d, toggle, null);
					}
				}
				b.EndGroup();
			}
		}

		// One blueprint, or the slot's default item when null.
		private static void Item(GraphBuilder b, OutfitDesignerScreen d, MultiToggle toggle, PermitResource permit) {
			var category = d.SelectedCategory;
			var node = ControlNodes.Choice(toggle, () => toggle.CurrentState == 1, () => permit != null
				? OutfitHelper.GetItemLabel(permit)
				: KleiItemsUI.GetNoneClothingItemStrings(category).name);
			node.SearchText = () => permit != null ? permit.Name : KleiItemsUI.GetNoneClothingItemStrings(category).name;
			var id = ControlId.Referenced(toggle.gameObject, "item:" + (permit != null ? permit.Id : "none:" + category));
			b.AddItem(id, node.WithoutTooltip());
		}
	}
}

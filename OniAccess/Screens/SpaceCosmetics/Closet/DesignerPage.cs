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
	///    editing a duplicant) and its DLC filter. Enter on a slot presses it,
	///    which makes the game show that slot's blueprints, and goes to them.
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
				var node = ControlNodes.Choice(toggle, () => d.SelectedCategory == category,
					() => OutfitHelper.GetSlotLabel(category, d.outfitState.GetItemForCategory(category)));
				node.SearchText = () => PermitCategories.GetDisplayName(category);
				node.OnActivate = () => {
					Press.Click(toggle);
					Navigation.FocusStop("blueprints", byKey: true);
				};
				b.AddItem(ControlId.Referenced(pair.Value, "slot:" + category), node.WithoutTooltip());
			}
			b.Button(d.primaryButton);
			b.Button(d.secondaryButton);
			ClosetControls.DlcFilter(b, d.dlcFilter);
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

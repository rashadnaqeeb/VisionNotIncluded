using Database;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The inventory (<c>KleiInventoryScreen</c>), as the game's columns, each a
	/// Tab stop:
	///  - Categories: the game's category buttons. Landing on one presses it,
	///    which makes the game show that category and select its first
	///    blueprint. Enter goes to the gallery.
	///  - Gallery: the blueprints the game shows for the category under its
	///    filters, under the game's subcategory headings, which open and close
	///    with the game's own buttons. Landing on a blueprint presses it, which
	///    makes the game select it. Enter goes to its details.
	///  - Filters: the game's ownership filter and DLC filter as pickers, and its
	///    search field.
	///  - Details: the game's panel for the selected blueprint, the filament
	///    wallet, and the game's buy and sell buttons, which open the game's
	///    barter dialog, or refuse with the game's reason as their tooltip.
	/// </summary>
	internal static class InventoryPage {
		internal static void Build(GraphBuilder b, KleiInventoryScreen k) {
			// Tab from the details goes on to the gallery they were chosen from.
			Categories(b, k);
			Filters(b, k);
			Details(b, k);
			Gallery(b, k);
		}

		private static void Categories(GraphBuilder b, KleiInventoryScreen k) {
			b.BeginStop("categories");
			var toggles = new List<KeyValuePair<string, MultiToggle>>(k.categoryToggles);
			toggles.Sort((x, y) => x.Value.transform.GetSiblingIndex().CompareTo(y.Value.transform.GetSiblingIndex()));
			foreach (var pair in toggles) {
				string id = pair.Key;
				var toggle = pair.Value;
				// The game greys out a category with no blueprints and ignores its button.
				if (InventoryOrganization.categoryIdToIsEmptyMap[id]) continue;
				System.Func<bool> selected = () => k.SelectedCategoryId == id;
				var node = ControlNodes.Choice(toggle, selected, () => InventoryOrganization.GetCategoryName(id))
					.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("gallery", byKey: true));
				var category = ControlId.Referenced(toggle.gameObject, "category:" + id);
				b.AddItem(category, node.WithoutTooltip());
				// Where the gallery has no line for the selected blueprint (below), focus starts on
				// its category: starting on another would select that one.
				if (selected()) b.SetStart(category);
			}
		}

		private static void Gallery(GraphBuilder b, KleiInventoryScreen k) {
			b.BeginStop("gallery");
			var permits = new Dictionary<MultiToggle, PermitResource>();
			foreach (var pair in k.galleryGridButtons) permits[pair.Value] = pair.Key;
			var subcategories = new List<KleiInventoryUISubcategory>(k.subcategories);
			subcategories.Sort((x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));
			foreach (var sub in subcategories) {
				// The game hides a subcategory with nothing to show.
				if (!sub.gameObject.activeInHierarchy) continue;
				var header = GraphNodes.Group(() => Spoken.Text(sub.label));
				header.OnExpand = () => Press.Click(sub.expandButton);
				header.OnCollapse = () => Press.Click(sub.expandButton);
				header.Target = sub.expandButton;
				b.BeginGroup(ControlId.Referenced(sub.gameObject, "subcategory:" + sub.subcategoryID), header, expanded: sub.IsOpen);
				if (sub.IsOpen) {
					var grid = sub.gridLayout.transform;
					for (int i = 0; i < grid.childCount; i++) {
						var toggle = grid.GetChild(i).GetComponent<MultiToggle>();
						// The grid's padding cells are no blueprint.
						if (toggle == null || !toggle.gameObject.activeSelf || !permits.TryGetValue(toggle, out var permit)) continue;
						Item(b, toggle, permit);
					}
				}
				b.EndGroup();
			}
		}

		private static void Item(GraphBuilder b, MultiToggle toggle, PermitResource permit) {
			System.Func<bool> selected = () => toggle.CurrentState == 1;
			var node = ControlNodes.Choice(toggle, selected, () => InventoryHelper.GetPermitLabel(permit))
				.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("details", byKey: true));
			node.SearchText = () => permit.Name;
			var id = ControlId.Referenced(toggle.gameObject, "permit:" + permit.Id);
			b.AddItem(id, node.WithoutTooltip());
			if (toggle.CurrentState == 1) b.SetStart(id);
		}

		private static void Filters(GraphBuilder b, KleiInventoryScreen k) {
			b.BeginStop("filters");
			var ownership = k.doublesOnlyToggle;
			b.Add(ownership, () => {
				// The game's toggle only steps forward through its three states
				// (KleiInventoryScreen.FILTER_SHOW_ALL to FILTER_SHOW_DOUBLES_ONLY).
				var node = GraphNodes.Picker(() => null, () => InventoryHelper.OwnershipFilterLabel(k.showFilterState), sign => {
					int clicks = InventoryHelper.ClicksFor(sign, KleiInventoryScreen.FILTER_SHOW_DOUBLES_ONLY + 1);
					for (int i = 0; i < clicks; i++) Press.Click(ownership);
				});
				node.Target = ownership;
				return node;
			});
			ClosetControls.DlcFilter(b, k.dlcFilter);
			b.TextField(k.searchField, () => STRINGS.UI.KLEI_INVENTORY_SCREEN.SEARCH_PLACEHOLDER);
		}

		private static void Details(GraphBuilder b, KleiInventoryScreen k) {
			b.BeginStop("details");
			b.Line(k.selectionNameLabel);
			if (!InventoryHelper.IsPlaceholder(Spoken.Text(k.selectionDescriptionLabel))) b.Line(k.selectionDescriptionLabel);
			b.Line(k.selectionFacadeForLabel);
			b.Line(k.selectionCollectionLabel);
			b.Line(k.selectionRarityDetailsLabel);
			b.Line(k.selectionOwnedCount);
			var wallet = k.filamentWalletSection;
			if (wallet.activeInHierarchy) {
				var amount = wallet.GetComponentInChildren<LocText>();
				b.Line("wallet", () => string.Format(STRINGS.ONIACCESS.INVENTORY.FILAMENTS, Spoken.Text(amount)));
			}
			var offline = k.barterOfflineLabel;
			if (offline.activeInHierarchy)
				b.Line(offline.transform);
			b.Button(k.barterBuyButton);
			b.Button(k.barterSellButton);
		}
	}
}

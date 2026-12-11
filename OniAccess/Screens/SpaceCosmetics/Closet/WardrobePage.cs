using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The wardrobe (<c>OutfitBrowserScreen</c>), as two Tab stops:
	///  - Outfits: the gallery's heading (it names the duplicant an outfit is
	///    being picked for), the game's three outfit type buttons as one picker
	///    (the game hides them when the wardrobe was opened for one type), its
	///    search field, then the outfits the game shows, in its order: the none
	///    outfit while picking for a duplicant, the duplicant's own outfit, then
	///    the templates of the type, and last its New Outfit button. Landing on
	///    an outfit presses it, which makes the game select it. Enter goes to
	///    its details.
	///  - Details: the selected outfit's name, one line per slot, the game's line
	///    for an outfit with blueprints the colony does not own, and the game's
	///    Assign, Edit, Rename and Delete buttons. Each disabled one says the
	///    game's reason. Rename and Delete open the game's own dialogs.
	/// </summary>
	internal static class WardrobePage {
		internal static void Build(GraphBuilder b, OutfitBrowserScreen o) {
			Outfits(b, o);
			Details(b, o);
		}

		// The outfits the game's gallery stands for, in the order it borrows a
		// grid item for each (OutfitBrowserScreen.PopulateGallery).
		private static List<Option<ClothingOutfitTarget>> Targets(OutfitBrowserScreen o) {
			var targets = new List<Option<ClothingOutfitTarget>>();
			if (o.Config.isPickingOutfitForDupe) targets.Add(Option.None);
			if (o.Config.targetMinionInstance.HasValue)
				targets.Add(ClothingOutfitTarget.FromMinion(o.state.CurrentOutfitType, o.Config.targetMinionInstance.Value));
			foreach (var outfit in ClothingOutfitTarget.GetAllTemplates().Where(t => t.OutfitType == o.state.CurrentOutfitType))
				targets.Add(outfit);
			return targets;
		}

		private static void Outfits(GraphBuilder b, OutfitBrowserScreen o) {
			b.BeginStop("outfits");
			b.Line(o.galleryHeaderLabel);
			TypePicker(b, o);
			b.TextField(o.categoriesAndSearchBar.searchTextField, () => STRINGS.UI.KLEI_INVENTORY_SCREEN.SEARCH_PLACEHOLDER);

			foreach (var pair in ClosetControls.Pair(Targets(o), ClosetControls.Borrowed(o.galleryGridItemPool))) {
				var target = pair.Key;
				var item = pair.Value;
				// The game hides the outfits its search leaves out.
				if (!item.activeSelf) continue;
				var toggle = item.GetComponent<MultiToggle>();
				System.Func<bool> selected = () => toggle.CurrentState == 1;
				var node = ControlNodes.Choice(toggle, selected, () => target.HasValue
						? OutfitHelper.GetOutfitLabel(target.Value)
						: KleiItemsUI.GetNoneOutfitName(o.state.CurrentOutfitType))
					.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("details", byKey: true));
				node.SearchText = () => target.HasValue ? target.Value.ReadName() : KleiItemsUI.GetNoneOutfitName(o.state.CurrentOutfitType);
				var id = ControlId.Referenced(item, "outfit:" + (target.HasValue ? target.Value.OutfitId : "none"));
				b.AddItem(id, node.WithoutTooltip());
				if (toggle.CurrentState == 1) b.SetStart(id);
			}

			var add = o.addButtonGridItem.GetComponent<MultiToggle>();
			b.Button(add, () => STRINGS.UI.OUTFIT_BROWSER_SCREEN.BUTTON_ADD_OUTFIT);
		}

		// The game's three outfit type buttons are pictures; the picker says the
		// type the game has chosen, and Left and Right press the neighbouring button.
		private static readonly ClothingOutfitUtility.OutfitType[] TypeOrder = {
			ClothingOutfitUtility.OutfitType.Clothing,
			ClothingOutfitUtility.OutfitType.AtmoSuit,
			ClothingOutfitUtility.OutfitType.JetSuit,
		};

		private static void TypePicker(GraphBuilder b, OutfitBrowserScreen o) {
			var bar = o.categoriesAndSearchBar;
			var buttons = new Component[] {
				bar.clothingOutfitTypeButton.button,
				bar.atmosuitOutfitTypeButton.button,
				bar.jetsuitOutfitTypeButton.button,
			};
			b.Picker(() => null, buttons, () => System.Array.IndexOf(TypeOrder, o.state.CurrentOutfitType),
				() => OutfitHelper.GetOutfitTypeLabel(o.state.CurrentOutfitType)).WithoutTooltip();
		}

		private static void Details(GraphBuilder b, OutfitBrowserScreen o) {
			b.BeginStop("details");
			b.Line(o.selectionHeaderLabel);
			if (o.state.SelectedOutfitOpt.HasValue)
				foreach (var category in OutfitHelper.GetSlotCategories(o.state.CurrentOutfitType)) {
					var slot = category;
					b.Line("slot:" + slot, () => o.state.SelectedOutfitOpt.HasValue
						? OutfitHelper.GetSlotLine(slot, o.state.SelectedOutfitOpt.Value.ReadItems())
						: null);
				}
			var panel = o.outfitDescriptionPanel;
			b.Line(panel.usesUnownedItemsLabel);
			b.Line(panel.collectionLabel);
			b.Button(o.pickOutfitButton);
			b.Button(o.editOutfitButton);
			// Rename and Delete are pictures; the game's tooltips name them.
			b.Button(o.renameOutfitButton, () => STRINGS.UI.OUTFIT_BROWSER_SCREEN.TOOLTIP_RENAME_OUTFIT);
			b.Button(o.deleteOutfitButton, () => STRINGS.UI.OUTFIT_BROWSER_SCREEN.TOOLTIP_DELETE_OUTFIT);
		}
	}

	// Each selection of an outfit makes the game subscribe its gallery refresh to its own events
	// once more (OutfitBrowserScreen.FirstTimeSetup), so every selection, over the life of the
	// screen, refreshes the whole gallery one more time than the one before. A click here and
	// there hides it; landing selects on every arrow key, and the list would slow down as the
	// player walks it. A refresh that repeats one already made in this frame, for the same
	// gallery, selection and search, is left out: it would set everything to what it is.
	[HarmonyPatch(typeof(OutfitBrowserScreen), nameof(OutfitBrowserScreen.RefreshGallery))]
	internal static class OutfitBrowserScreen_RefreshGallery_Patch {
		private static int _frame = -1;
		private static System.Action _gallery;
		private static Option<ClothingOutfitTarget> _selected;
		private static string _filter;

		private static bool Prefix(OutfitBrowserScreen __instance) {
			var state = __instance.state;
			if (_frame == Time.frameCount && ReferenceEquals(_gallery, __instance.RefreshGalleryFn)
				&& _selected == state.SelectedOutfitOpt && _filter == state.Filter) return false;
			_frame = Time.frameCount;
			_gallery = __instance.RefreshGalleryFn;
			_selected = state.SelectedOutfitOpt;
			_filter = state.Filter;
			return true;
		}
	}
}

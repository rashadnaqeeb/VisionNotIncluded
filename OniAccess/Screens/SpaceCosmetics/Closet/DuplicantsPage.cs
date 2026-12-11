using OniAccess.Screens.Details;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Duplicants browser (<c>MinionBrowserScreen</c>), as two Tab stops:
	///  - Duplicants: one line per duplicant the game lists, with the
	///    personality's name where the duplicant was renamed, its appearance
	///    and the game's personality description. Landing on one presses it,
	///    which makes the game select that duplicant. Enter goes to the details.
	///  - Details: the duplicant's name, the game's outfit type cycler as a
	///    picker ("Type: Clothing"), whose Left and Right press the game's own
	///    previous and next buttons, the outfit's name and one line per slot
	///    (for the overjoyed response, the balloon), then the game's edit
	///    button, which says the game's reason when it is disabled, and its
	///    change outfit button where the game shows it.
	/// </summary>
	internal static class DuplicantsPage {
		internal static void Build(GraphBuilder b, MinionBrowserScreen m) {
			Duplicants(b, m);
			Details(b, m);
		}

		private static void Duplicants(GraphBuilder b, MinionBrowserScreen m) {
			b.BeginStop("duplicants");
			// The game borrows one grid item per entry of its config, in order.
			foreach (var pair in ClosetControls.Pair(m.Config.items, ClosetControls.Borrowed(m.galleryGridItemPool))) {
				var dupe = pair.Key;
				var toggle = pair.Value.GetComponent<MultiToggle>();
				System.Func<bool> selected = () => toggle.CurrentState == 1;
				var node = ControlNodes.Choice(toggle, selected, () => Label(dupe))
					.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("details", byKey: true));
				node.SearchText = dupe.GetName;
				var id = ControlId.Referenced(pair.Value, "duplicant:" + dupe.GetUniqueId());
				b.AddItem(id, node);
				if (toggle.CurrentState == 1) b.SetStart(id);
			}
		}

		/// <summary>The name, "{name} ({personality})" for a renamed duplicant,
		/// then the appearance and the personality's description.</summary>
		private static string Label(MinionBrowserScreen.GridItem dupe) {
			string name = dupe.GetName();
			var personality = dupe.GetPersonality();
			string label = name == personality.Name ? name : string.Format(STRINGS.ONIACCESS.WARDROBE.DUPE_RENAMED, name, personality.Name);
			string appearance = AppearanceDescriptions.ForPersonality(personality);
			if (appearance != null) label += ", " + appearance;
			if (!string.IsNullOrEmpty(personality.description)) label += ", " + personality.description;
			return label;
		}

		private static void Details(GraphBuilder b, MinionBrowserScreen m) {
			b.BeginStop("details");
			b.Line(m.detailsHeaderText);
			var cycler = m.Cycler;
			b.Add(cycler.cycleNextButton, () => {
				var node = GraphNodes.Picker(() => null, () => OutfitHelper.GetOutfitTypeLabel(m.currentOutfitType),
					sign => Press.Click(sign > 0 ? cycler.cycleNextButton : cycler.cyclePrevButton),
					() => Press.Enabled(cycler.cycleNextButton));
				node.Target = cycler.currentLabel;
				return node;
			}, ControlId.Referenced(cycler.currentLabel, "outfit type"));

			if (m.currentOutfitType == ClothingOutfitUtility.OutfitType.JoyResponse) {
				b.Line("joy response", () => OutfitHelper.GetJoyResponseLine(m.selectedGridItem));
			} else {
				b.Line(m.outfitDescriptionPanel.outfitNameLabel);
				foreach (var category in OutfitHelper.GetSlotCategories(m.currentOutfitType)) {
					var slot = category;
					b.Line("slot:" + slot, () => OutfitHelper.GetSlotLine(slot,
						m.selectedOutfit.HasValue ? m.selectedOutfit.Value.ReadItems() : OutfitDescriptionPanel.NO_ITEMS));
				}
			}
			b.Button(m.editButton);
			b.Button(m.changeOutfitButton);
		}
	}
}

using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The overjoyed response designer (<c>JoyResponseDesignerScreen</c>): the
	/// balloons the game offers, the game's none first, each with its rarity,
	/// whether the colony owns it, and its description, then the game's Apply
	/// button, which says the game's reason when it is disabled. Enter on a
	/// balloon presses it, which makes the game select it. Focus starts on the
	/// balloon the game has selected.
	/// Escape is the game's: with an unsaved choice it asks first, in its own dialog.
	/// </summary>
	internal static class JoyResponsePage {
		internal static void Build(GraphBuilder b, JoyResponseDesignerScreen j) {
			b.BeginStop("balloons");
			if (j.selectedCategoryOpt.HasValue) {
				// The game borrows one grid item per item of the category, in order.
				var items = j.selectedCategoryOpt.Value.items;
				foreach (var pair in ClosetControls.Pair(items, ClosetControls.Borrowed(j.galleryGridItemPool))) {
					var item = pair.Key;
					var toggle = pair.Value.GetComponent<MultiToggle>();
					var node = ControlNodes.Choice(toggle, () => toggle.CurrentState == 1, () => Label(item));
					node.SearchText = item.GetName;
					var id = ControlId.Referenced(pair.Value, "balloon:" + item.GetUniqueId());
					b.AddItem(id, node.WithoutTooltip());
					if (toggle.CurrentState == 1) b.SetStart(id);
				}
			}
			b.Button(j.primaryButton);
		}

		private static string Label(JoyResponseDesignerScreen.GalleryItem item) {
			var permit = item.GetPermitResource();
			return permit.HasValue ? OutfitHelper.GetItemLabel(permit.Value) : item.GetName();
		}
	}
}

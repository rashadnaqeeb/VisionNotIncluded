using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SingleItemSelectionSideScreen</c> (the Storage Tile's item): with
	/// nothing discovered, the game's message alone. Otherwise "Storing: Ice"
	/// (or the game's "Select an item for storage below."), the None row, one
	/// group per category, "Metals, 12 items", holding its items as choices,
	/// and the search field. Enter on an item chooses it.
	///
	/// A category's items can be pressed only once the game has unfolded it
	/// (see <see cref="ItemSelectionLines"/>), so they are declared only while
	/// it is open; the game opens the chosen item's category itself.
	/// </summary>
	internal sealed class SingleItemSelectionSection: SideScreenSection<SingleItemSelectionSideScreen> {
		protected override void Build(GraphBuilder b, SingleItemSelectionSideScreen screen, GameObject target) {
			b.Line(screen.noElementsDiscoveredContainer.transform);
			if (!screen.selectionListSectionContainer.activeInHierarchy) return;

			b.Add(screen.selectedItemLabel, () => {
				var node = GraphNodes.Text(() => string.Format(STRINGS.ONIACCESS.SIDESCREENS.STORING,
					Spoken.Text(screen.selectedItemLabel.contentText)));
				node.Target = screen.selectedItemLabel;
				return node;
			});
			var none = screen.noneOptionRow;
			if (none != null && none.IsVisible) b.AddItem(ItemSelectionLines.RowId(none), ItemSelectionLines.Row(none));
			foreach (var category in screen.categories.Values)
				if (category.IsVisible) ItemSelectionLines.Category(b, category);
			ItemSelectionLines.Search(b, screen);
		}
	}
}

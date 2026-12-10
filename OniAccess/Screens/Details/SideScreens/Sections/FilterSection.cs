using System;
using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>FilterSideScreen</c>, both of its prefabs: the conduit filters (Gas
	/// Filter, Liquid Filter, Solid Filter, rocket port storage access) and the
	/// element sensors. The game's line naming the filtered element ("Filtered
	/// Gas Output: Oxygen", or "None"), the None row, then every element the
	/// game offers, of every category, as one list in alphabetical order, then
	/// the search field. Enter on an element chooses it.
	///
	/// The flat list is the owner's choice over the game's folded categories.
	/// An element in a folded category has never spawned, so its button is not
	/// wired yet (see <see cref="ItemSelectionLines"/>). Pressing it first
	/// unfolds the category with the category's own toggle, as a player would,
	/// then finishes the spawn Unity would otherwise run on the next frame
	/// (<c>KMonoBehaviour.Spawn</c>, which the game's own start calls and which
	/// does nothing the second time), so the click on the element lands on a
	/// wired button at once.
	/// </summary>
	internal sealed class FilterSection: SideScreenSection<FilterSideScreen> {
		protected override void Build(GraphBuilder b, FilterSideScreen screen, GameObject target) {
			b.Line(screen.currentSelectionLabel);
			var none = screen.voidRow;
			if (none != null && none.IsVisible) b.AddItem(ItemSelectionLines.RowId(none), ItemSelectionLines.Row(none));

			var rows = new List<KeyValuePair<SingleItemSelectionSideScreenBase.Category, SingleItemSelectionRow>>();
			foreach (var category in screen.categories.Values) {
				if (!category.IsVisible || category.items == null) continue;
				foreach (var row in category.items)
					if (row.IsVisible) rows.Add(new KeyValuePair<SingleItemSelectionSideScreenBase.Category, SingleItemSelectionRow>(category, row));
			}
			rows.Sort((x, y) => Compare(x.Value.tag.ProperNameStripLink(), y.Value.tag.ProperNameStripLink()));
			foreach (var entry in rows) {
				var category = entry.Key;
				var row = entry.Value;
				b.AddItem(ItemSelectionLines.RowId(row), ItemSelectionLines.Row(row, () => PressRow(category, row)));
			}
			ItemSelectionLines.Search(b, screen);
		}

		/// <summary>The order of the flat list: by name as the player reads it, ignoring case.</summary>
		internal static int Compare(string x, string y) => string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase);

		private static void PressRow(SingleItemSelectionSideScreenBase.Category category, SingleItemSelectionRow row) {
			if (!ItemSelectionLines.IsOpen(category)) Press.Click(category.toggle);
			if (!row.isSpawned) row.Spawn();
			Press.Click(row.button);
		}
	}
}

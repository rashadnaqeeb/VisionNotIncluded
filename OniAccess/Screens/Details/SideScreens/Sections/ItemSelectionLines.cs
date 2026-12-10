using HarmonyLib;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// What the two pick-one-item side screens share
	/// (<c>SingleItemSelectionSideScreenBase</c>: the Storage Tile's item and the
	/// element filters): a row as a choice, a category as a group, and the
	/// search field.
	///
	/// A row wires its button in <c>OnSpawn</c>, which Unity runs on the frame
	/// after the row first becomes active. A row inside a category the game
	/// keeps folded has never been active, so its button does nothing until the
	/// category is opened. Rows and categories are pooled and moved between
	/// targets, so a line's identity is the tag it stands for.
	/// </summary>
	internal static class ItemSelectionLines {
		/// <summary>One row: "name" or "name, selected". Enter presses the row's
		/// button through <paramref name="press"/>, or directly when it is null.</summary>
		public static NodeVtable Row(SingleItemSelectionRow row, System.Action press = null) {
			// The label is read as set, not as laid out: a row in a folded category
			// has never been drawn.
			var node = GraphNodes.ChoiceOption(() => row.labelText.text, () => row.IsSelected,
				press ?? (() => Press.Click(row.button)));
			node.StateText = () => row.IsSelected ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null;
			node.Target = row;
			return node;
		}

		public static ControlId RowId(SingleItemSelectionRow row) => ControlId.Referenced(row, ("item selection row", row.tag));

		/// <summary>Whether the game has the category unfolded.</summary>
		public static bool IsOpen(SingleItemSelectionSideScreenBase.Category category) =>
			category.toggle.CurrentState == (int)SingleItemSelectionSideScreenBase.Category.UnfoldedStates.Unfolded;

		/// <summary>
		/// A category as a group: "Gases, 12 items". Opening and closing it click
		/// its own fold toggle; its rows are declared only while the game has it
		/// open. The count is of the rows the game shows (a search hides some).
		/// </summary>
		public static void Category(GraphBuilder b, SingleItemSelectionSideScreenBase.Category category) {
			var header = GraphNodes.Group(() => category.title.text)
				.WithValue(() => Counted.Of(VisibleCount(category), STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT_ONE, STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT));
			header.OnExpand = () => { if (!IsOpen(category)) Press.Click(category.toggle); };
			header.OnCollapse = () => { if (IsOpen(category)) Press.Click(category.toggle); };
			header.Target = category.toggle;
			b.BeginGroup(ControlId.Referenced(category.toggle, ("item selection category", category.CategoryTag)), header,
				expanded: IsOpen(category));
			foreach (var row in category.items) {
				if (!row.IsVisible) continue;
				b.AddItem(RowId(row), Row(row));
			}
			b.EndGroup();
		}

		private static int VisibleCount(SingleItemSelectionSideScreenBase.Category category) {
			int count = 0;
			foreach (var row in category.items)
				if (row.IsVisible) count++;
			return count;
		}

		/// <summary>The search field, for a player who means to search.</summary>
		public static void Search(GraphBuilder b, SingleItemSelectionSideScreenBase screen) {
			if (screen.searchbar != null)
				b.TextField(screen.searchbar.inputField, () => STRINGS.UI.UISIDESCREENS.TREEFILTERABLESIDESCREEN.SEARCH_PLACEHOLDER);
		}
	}

	// The search bar of the Storage Tile and element filter screens takes the
	// keyboard when it spawns: the player's type-ahead letters went into it,
	// its filter hid rows, and the screen kept the filter across closing and
	// reopening the same building. The player opens it on purpose from its line.
	[HarmonyPatch(typeof(SearchBar), nameof(SearchBar.OnSpawn))]
	internal static class SearchBar_OnSpawn_Patch {
		private static void Postfix(SearchBar __instance) {
			if (ModToggle.IsEnabled) __instance.inputField.DeactivateInputField();
		}
	}
}

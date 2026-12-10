using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using TREEFILTER = STRINGS.UI.UISIDESCREENS.TREEFILTERABLESIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TreeFilterableSideScreen</c> (Storage Bin, Refrigerator, Ration Box,
	/// conveyor loaders): the storage's name where the game shows it, the game's
	/// message when nothing is discovered, the All toggle, Sweep Only and
	/// Seasoned Food Only where the building has them, then one group per
	/// category in the game's order, with the Non-Standard heading before the
	/// categories it covers, and last the search field.
	///
	/// A category is both a check box and a group: "Liquids, mixed". Enter
	/// clicks its check box, Right opens it by clicking its arrow, and its
	/// resources are declared only while the game has it open, since a closed
	/// category's resources are out of the hierarchy. A resource is "Water,
	/// 400 kg, on", with the amount in storage read live (the game's own label
	/// keeps the amount from when it was made).
	///
	/// The check boxes repaint a frame after a change, in the screen's
	/// <c>Update</c>, so every state is read from the filter the boxes show.
	/// Rows are pooled and remade on every discovery, so a line's identity is
	/// the tag it stands for.
	/// </summary>
	internal sealed class TreeFilterableSection: SideScreenSection<TreeFilterableSideScreen> {
		protected override void Build(GraphBuilder b, TreeFilterableSideScreen screen, GameObject target) {
			b.Line(screen.titlebar.transform);
			b.Line(screen.noDiscoveredTagsLabel);
			b.Add(screen.allCheckBox, () => {
				var node = GraphNodes.Switch(() => Spoken.Text(screen.allCheckBoxLabel),
					() => StateWord(screen.GetAllCheckboxState()), () => Press.Click(screen.allCheckBox))
					.WithTooltip(() => Spoken.Tooltip(screen.allCheckBox));
				node.Target = screen.allCheckBox;
				return node;
			});
			b.Toggle(screen.onlyAllowTransportItemsCheckBox, () => screen.storage.GetOnlyFetchMarkedItems(),
				() => TREEFILTER.ONLYALLOWTRANSPORTITEMSBUTTON);
			b.Toggle(screen.onlyAllowSpicedItemsCheckBox, () => screen.storage.GetComponent<FoodStorage>().SpicedFoodOnly,
				() => TREEFILTER.ONLYALLOWSPICEDITEMSBUTTON);

			// The categories in the order the game lays them out; the Non-Standard
			// heading is a sibling placed before the special categories.
			var group = screen.rowGroup.transform;
			for (int i = 0; i < group.childCount; i++) {
				var child = group.GetChild(i);
				if (!child.gameObject.activeSelf) continue;
				if (child.gameObject == screen.specialItemsHeader) {
					b.Line(child);
					continue;
				}
				var row = child.GetComponent<TreeFilterableSideScreenRow>();
				if (row == null) continue;
				Category(b, screen, row, TagOf(screen, row));
			}

			b.TextField(screen.inputField, () => TREEFILTER.SEARCH_PLACEHOLDER);
		}

		private static void Category(GraphBuilder b, TreeFilterableSideScreen screen, TreeFilterableSideScreenRow row, Tag tag) {
			// While a search is typed the game hides the check box and its click does nothing.
			var header = GraphNodes.Switch(() => Spoken.Text(row.elementName), () => StateWord(row.GetState()),
				() => Press.Click(row.checkBoxToggle),
				() => Press.Shown(row.checkBoxToggle) && screen.CurrentSearchValue == "");
			// The arrow is one switch for both; a category with no resources
			// refuses it with the game's sound.
			header.OnExpand = () => { if (!row.ArrowExpanded) Press.Click(row.arrowToggle); };
			header.OnCollapse = () => { if (row.ArrowExpanded) Press.Click(row.arrowToggle); };
			header.Target = row;
			// Type-ahead finds a resource in a closed category, as in 1.8.2, and
			// landing on it opens the category through the game's arrow.
			header.SearchInside = true;
			var id = ControlId.Referenced(row, ("tree filter category", tag));
			b.BeginGroup(id, header, expanded: row.ArrowExpanded);
			// Otherwise a closed category's resources are not lines: a storage bin's
			// would be every solid the colony has found, declared on every render.
			if (row.ArrowExpanded || b.IsExpanded(id)) foreach (var element in row.rowElements) {
				if (!element.gameObject.activeSelf) continue; // left out by a search
				var resource = element.GetElementTag();
				var node = ControlNodes.Toggle(element.GetCheckboxToggle(), () => screen.IsTagAllowed(resource),
					() => resource.ProperName()).WithoutTooltip();
				if (screen.IsStorage)
					node.WithValue(() => GameUtil.GetFormattedMass(screen.GetAmountInStorage(resource)));
				b.AddItem(ControlId.Referenced(element, ("tree filter resource", tag, resource)), node);
			}
			b.EndGroup();
		}

		private static Tag TagOf(TreeFilterableSideScreen screen, TreeFilterableSideScreenRow row) {
			foreach (var entry in screen.tagRowMap)
				if (entry.Value == row) return entry.Key;
			// Every row the game shows is in its map; a row outside it is a change in the game.
			throw new System.InvalidOperationException("tree filter row with no tag: " + row.name);
		}

		/// <summary>A check box over a group of resources, in words: all, some or none of them allowed.</summary>
		internal static string StateWord(TreeFilterableSideScreenRow.State state) {
			switch (state) {
				case TreeFilterableSideScreenRow.State.On: return STRINGS.ONIACCESS.STATES.ON;
				case TreeFilterableSideScreenRow.State.Off: return STRINGS.ONIACCESS.STATES.OFF;
				default: return STRINGS.ONIACCESS.STATES.MIXED;
			}
		}
	}
}

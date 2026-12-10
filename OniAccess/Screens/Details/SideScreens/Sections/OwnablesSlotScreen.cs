using OniAccess.GameHelpers;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using SECOND = STRINGS.UI.UISIDESCREENS.OWNABLESSECONDSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>OwnablesSecondSideScreen</c>: the list of items for one of a
	/// duplicant's slots, opened beside the details screen from the equipment
	/// and amenities screen or the boosters screen. Its name is the slot's.
	/// First the game's Clear, "selected" while the slot is empty; then one
	/// line per item in the order the game shows them: "name, selected" for
	/// the slot's own item, its assignment ("Unassigned", "Assigned",
	/// "Assigned to: Ada") and where it is, with the item's description (a
	/// booster's effects) as the tooltip. Enter clicks the row: an item is
	/// assigned to the slot, or taken out of it if it is the slot's own.
	/// Escape closes the list the way the game does, by clicking the open slot
	/// again.
	///
	/// The game keeps one instance and its rows from the last time it was open,
	/// and fills a row's labels only when it hands it an item; everything here
	/// is read from the items and the slot.
	/// </summary>
	internal sealed class OwnablesSlotScreen: SecondaryScreen<OwnablesSecondSideScreen> {
		public OwnablesSlotScreen(OwnablesSecondSideScreen view) : base(view) { }

		protected override object Subject(OwnablesSecondSideScreen view) => view.Slot;

		protected override void Build(GraphBuilder b, OwnablesSecondSideScreen view) {
			b.BeginStop("slot items");
			b.Choice(view.noneRow, () => !view.HasItem, () => SECOND.NONE_ROW_LABEL);

			// The game orders the rows by their place among their siblings.
			var rows = view.originalRow.transform.parent;
			for (int i = 0; i < rows.childCount; i++) {
				var row = rows.GetChild(i).GetComponent<OwnablesSecondSideScreenRow>();
				if (row == null || row == view.originalRow || !Press.Shown(row) || row.item == null) continue;
				Item(b, view, row);
			}
		}

		private static void Item(GraphBuilder b, OwnablesSecondSideScreen view, OwnablesSecondSideScreenRow row) {
			var item = row.item;
			var toggle = row.GetComponent<MultiToggle>();
			// As the row's toggle shows it.
			System.Func<bool> selected = () => view.Slot != null && !view.Slot.IsUnassigning() && view.Slot.assignable == item;
			// An item destroyed while its row has focus reads as gone until the next
			// render drops the line.
			var node = GraphNodes.ChoiceOption(() => item == null ? null : item.GetProperName(), selected, () => Press.Click(toggle))
				// Values go in before the selected part, each ahead of the one added before it.
				.WithValue(() => item == null ? null : GridCoordinates.Format(Grid.PosToCell(item)))
				.WithValue(() => item == null ? null : Status(view, item))
				.WithTooltip(() => item == null ? null : Description(view, item));
			node.StateText = () => selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : item == null ? null : Status(view, item);
			node.Target = toggle;
			b.AddItem(ControlId.Referenced(row.gameObject, ("slot item", item)), node);
		}

		// The row's status line, as OwnablesSecondSideScreenRow.Refresh writes it.
		private static string Status(OwnablesSecondSideScreen view, Assignable item) {
			if (!item.IsAssigned()) return SECOND.NOT_ASSIGNED;
			bool other = view.Slot != null && !view.Slot.IsUnassigning() && view.Slot.assignable != item;
			return other ? string.Format(SECOND.ASSIGNED_TO_OTHER_STATUS, item.assignee.GetProperName()) : (string)SECOND.ASSIGNED_TO_SELF_STATUS;
		}

		// The row's tooltip, as the row writes it: the item's own text for this
		// duplicant where it has one (a booster), else its description.
		private static string Description(OwnablesSecondSideScreen view, Assignable item) {
			if (item.customAssignmentUITooltipFunc != null && view.Slot != null)
				return Spoken.CleanTooltip(item.customAssignmentUITooltipFunc(view.Slot.assignables));
			var info = item.GetComponent<InfoDescription>();
			return info != null && !string.IsNullOrEmpty(info.description) ? Spoken.CleanTooltip(info.description) : null;
		}

		// The game closes the list when the open slot is clicked again
		// (OwnablesSidescreen.OnSlotRowClicked, BionicSideScreen.OnBionicUpgradeSlotClicked),
		// which also clears the slot's selected look. It has no close button.
		protected override void Close(OwnablesSecondSideScreen view) {
			var slot = view.Slot;
			foreach (var entry in Details.sideScreens) {
				if (entry.screenInstance is OwnablesSidescreen ownables && ownables.lastSelectedSlot == slot && ownables.categoryRows != null) {
					foreach (var category in ownables.categoryRows) {
						if (category.itemRows == null) continue;
						foreach (var row in category.itemRows)
							if (row.SlotInstance == slot && Press.Shown(row.toggle)) {
								Press.Click(row.toggle);
								return;
							}
					}
				}
			}
			foreach (var entry in Details.sideScreens) {
				if (entry.screenInstance is BionicSideScreen bionic && bionic.lastSlotSelected == slot) {
					foreach (var bionicSlot in bionic.bionicSlots)
						if (bionicSlot.upgradeSlot != null && bionicSlot.upgradeSlot.GetAssignableSlotInstance() == slot && Press.Shown(bionicSlot.toggle)) {
							Press.Click(bionicSlot.toggle);
							return;
						}
				}
			}
			Log.Error("OwnablesSlotScreen: no open slot to click for " + (slot == null ? "no slot" : slot.slot.Name) + "; the list cannot be closed");
		}
	}
}

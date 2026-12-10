using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using ASSIGNABLE = STRINGS.UI.UISIDESCREENS.ASSIGNABLESIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AssignableSideScreen</c> (a cot, a toilet, a suit): the game's two sort
	/// buttons, by duplicant and by assignment, then one line per row in the
	/// order the game shows them: Public first where the thing can be public,
	/// the room alone where the room is wrong, else every duplicant. A row says
	/// "name, state" and its tooltip, which carries the reason a duplicant is
	/// ineligible and, for a booster, how many the duplicant has. Enter clicks
	/// the row, which assigns, or unassigns the current owner.
	///
	/// The game makes every row anew on each refresh, so a line's identity is
	/// what the row stands for (the duplicant, the public group, the room).
	/// </summary>
	internal sealed class AssignableSection: SideScreenSection<AssignableSideScreen> {
		protected override void Build(GraphBuilder b, AssignableSideScreen screen, GameObject target) {
			b.StartRow("sort");
			SortButton(b, screen.dupeSortingToggle, () => ASSIGNABLE.SORT_BY_DUPLICANT);
			SortButton(b, screen.generalSortingToggle, () => ASSIGNABLE.SORT_BY_ASSIGNMENT);
			b.EndRow();

			var rows = screen.rowGroup.transform;
			for (int i = 0; i < rows.childCount; i++) {
				var row = rows.GetChild(i).GetComponent<AssignableSideScreenRow>();
				if (row == null || !Press.Shown(row) || row.targetIdentity == null) continue;
				var identity = row.targetIdentity;
				var toggle = row.GetComponent<MultiToggle>();
				var node = ControlNodes.Button(toggle, () => identity == null ? null : identity.GetProperName()).WithValue(() => State(row));
				node.StateText = () => State(row);
				b.AddItem(ControlId.Referenced(row.gameObject, ("assignee", identity)), node);
			}
		}

		// The state the row shows. The game writes "-" for an unassigned row,
		// which is no word to speak.
		private static string State(AssignableSideScreenRow row) {
			switch (row.currentState) {
				case AssignableSideScreenRow.AssignableState.Selected: return ASSIGNABLE.ASSIGNED;
				case AssignableSideScreenRow.AssignableState.Disabled: return ASSIGNABLE.DISABLED;
				// The name of the item of this kind the duplicant already has.
				case AssignableSideScreenRow.AssignableState.AssignedToOther: return Spoken.Text(row.assignmentText);
				default: return STRINGS.ONIACCESS.STATES.UNASSIGNED;
			}
		}

		// A sort button: state 0 is not in use, 1 sorts in order, 2 in reverse. A
		// second press on the button in use reverses it.
		private static void SortButton(GraphBuilder b, MultiToggle toggle, System.Func<string> name) {
			b.Add(toggle, () => {
				var node = GraphSheet.SortHeader(name, () => toggle.CurrentState == 1 ? SheetSort.Ascending
					: toggle.CurrentState == 2 ? SheetSort.Descending : SheetSort.None, () => Press.Click(toggle));
				node.Target = toggle;
				return node;
			});
		}
	}
}

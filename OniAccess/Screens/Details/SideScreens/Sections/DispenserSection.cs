using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>DispenserSideScreen</c> (the Pajama Cubby): the dispense button, whose
	/// label the game switches to cancel while a dispense is ordered, then the
	/// items as lines, "name, selected" for the one dispensed. The game wires no
	/// click on the item rows, so they are text.
	///
	/// The rows are made anew on every refresh: a line's identity is its item.
	/// </summary>
	internal sealed class DispenserSection: SideScreenSection<DispenserSideScreen> {
		protected override void Build(GraphBuilder b, DispenserSideScreen screen, GameObject target) {
			var button = screen.dispenseButton;
			var buttonLabel = button.GetComponentInChildren<LocText>();
			// The game relabels the button inside the click.
			b.Button(button, () => Spoken.Text(buttonLabel)).StateText = () => Spoken.Text(buttonLabel);
			var dispenser = screen.targetDispenser;
			foreach (var row in screen.rows) {
				var item = row.Key;
				var label = row.Value.GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
				var node = GraphNodes.Text(() => Spoken.Text(label))
					.WithValue(() => dispenser.SelectedItem() == item ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null);
				node.Target = row.Value;
				b.AddItem(ControlId.Referenced(row.Value, ("dispenser item", item)), node);
			}
		}
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>FewOptionSideScreen</c> (the Ice Maker, the Water Cooler): one line per
	/// option, "name, selected" for the chosen one, with the option's tooltip.
	/// Enter clicks the option's row.
	///
	/// The game destroys and makes the rows again for each target, so a line's
	/// identity is the option's tag. The selection is read from the building;
	/// on this screen the row's MultiToggle state 1 only mirrors it.
	/// </summary>
	internal sealed class FewOptionSection: SideScreenSection<FewOptionSideScreen> {
		protected override void Build(GraphBuilder b, FewOptionSideScreen screen, GameObject target) {
			foreach (var row in screen.rows) {
				var tag = row.Key;
				var toggle = row.Value.GetComponent<MultiToggle>();
				if (!Press.Shown(toggle)) continue;
				var label = row.Value.GetComponent<HierarchyReferences>().GetReference<LocText>("label");
				b.AddItem(ControlId.Referenced(row.Value, ("few option", tag)),
					ControlNodes.Choice(toggle, () => screen.targetFewOptions.GetSelectedOption() == tag, () => Spoken.Text(label)));
			}
		}
	}
}

using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SingleCheckboxSideScreen</c> (the Critter Drop-Off's auto-wrangle, the
	/// telescope's meteor identification): one checkbox.
	/// </summary>
	internal sealed class SingleCheckboxSection: SideScreenSection<SingleCheckboxSideScreen> {
		protected override void Build(GraphBuilder b, SingleCheckboxSideScreen screen, GameObject target) {
			// The state is the target's own value, which the toggle and its check
			// mark only mirror. The tooltip sits on the toggle's parent.
			b.Toggle(screen.toggle, () => screen.target.GetCheckboxValue(), label: () => Spoken.Text(screen.label))
				.WithTooltip(() => screen.target.CheckboxTooltip);
		}
	}
}

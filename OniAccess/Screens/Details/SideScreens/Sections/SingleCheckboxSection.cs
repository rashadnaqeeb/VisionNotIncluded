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
			b.AddItem(ControlNodes.Id(screen.toggle),
				GraphNodes.Toggle(
					() => ControlNodes.Read(screen.label),
					// The target's own value: the toggle only mirrors it.
					() => screen.target.GetCheckboxValue(),
					() => Press.Click(screen.toggle))
				.WithTooltip(() => screen.target.CheckboxTooltip));
		}
	}
}

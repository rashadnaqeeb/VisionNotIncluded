using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RocketInteriorSectionSideScreen</c> (a rocket module, the rocket, or
	/// the Rocket Control Station or interior door inside it): View Interior or
	/// View Exterior. A press switches the active world and selects what is on
	/// the other side, so the details screen moves to it.
	/// </summary>
	internal sealed class RocketInteriorSectionSection: SideScreenSection<RocketInteriorSectionSideScreen> {
		protected override void Build(GraphBuilder b, RocketInteriorSectionSideScreen screen, GameObject target) {
			b.Button(screen.button, () => Spoken.Text(screen.buttonLabel))
				.WithTooltip(() => Spoken.Tooltip(screen.tooltip));
		}
	}
}

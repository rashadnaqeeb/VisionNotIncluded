using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ButtonMenuSideScreen</c>: one button per <c>ISidescreenButtonControl</c>
	/// of the target. The game keeps a button object per index and rewrites its
	/// text on every press, so a button's text is read from its control, and is
	/// spoken again when a press changes it.
	/// </summary>
	internal sealed class ButtonMenuSection: SideScreenSection<ButtonMenuSideScreen> {
		protected override void Build(GraphBuilder b, ButtonMenuSideScreen screen, GameObject target) {
			var controls = screen.targets;
			for (int i = 0; i < controls.Count; i++) {
				var control = controls[i];
				var button = screen.liveButtons[i].GetComponentInChildren<KButton>();
				bool refused = false;
				b.AddItem(ControlNodes.Id(button), new NodeVtable {
					ControlType = ControlTypes.Button,
					Announcements = new List<NodeAnnouncement> {
						new NodeAnnouncement(() => control.SidescreenButtonText, live: true, kind: AnnouncementKinds.Label),
						// The button's own state, which is what a click meets.
						GraphNodes.DisabledPart(() => Press.Enabled(button)),
						GraphNodes.TooltipPart(() => control.SidescreenButtonTooltip),
					},
					SearchText = () => control.SidescreenButtonText,
					StateText = () => refused ? GraphNodes.Unavailable() : null,
					OnActivate = () => {
						refused = !Press.Enabled(button);
						Press.Click(button);
					},
				});
			}
		}
	}
}

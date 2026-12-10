using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SuitLockerSideScreen</c> (the Atmo Suit Dock and its kin): the panel
	/// the game shows. Before the dock is set up: its question and the two
	/// buttons that answer it. After: the dock's status, with its description,
	/// then request (or cancel the request) and drop the suit.
	///
	/// The game swaps the panels, relabels the request button and enables the
	/// buttons in its <c>Update</c>, a frame after a press, so the buttons'
	/// labels are live: a label that changes under the focus is spoken.
	/// </summary>
	internal sealed class SuitLockerSection: SideScreenSection<SuitLockerSideScreen> {
		protected override void Build(GraphBuilder b, SuitLockerSideScreen screen, GameObject target) {
			b.Line(screen.initialConfigLabel);
			LiveButton(b, screen.initialConfigRequestSuitButton);
			LiveButton(b, screen.initialConfigNoSuitButton);
			// The status line carries the status item's description as its tooltip.
			b.Line((Component)screen.regularConfigLabel);
			LiveButton(b, screen.regularConfigRequestSuitButton);
			LiveButton(b, screen.regularConfigDropSuitButton);
		}

		private static void LiveButton(GraphBuilder b, KButton button) {
			var label = button.GetComponentInChildren<LocText>();
			b.Add(button, () => {
				var node = ControlNodes.Button(button, () => Spoken.Text(label));
				var parts = new List<NodeAnnouncement>(node.Announcements);
				parts[parts.FindIndex(p => p.Kind == AnnouncementKinds.Label)] =
					new NodeAnnouncement(() => Spoken.Text(label), live: true, kind: AnnouncementKinds.Label);
				node.Announcements = parts;
				return node;
			});
		}
	}
}

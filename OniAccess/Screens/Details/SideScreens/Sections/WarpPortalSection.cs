using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>WarpPortalSideScreen</c> (the Teleporter Transmitter): the game's
	/// state line, the start and cancel buttons while the game shows them, and
	/// the recharge percentage while it recharges.
	/// </summary>
	internal sealed class WarpPortalSection: SideScreenSection<WarpPortalSideScreen> {
		protected override void Build(GraphBuilder b, WarpPortalSideScreen screen, GameObject target) {
			b.Line(screen.label);
			b.Button(screen.button, () => Spoken.Text(screen.buttonLabel));
			b.Button(screen.cancelButton, () => Spoken.Text(screen.cancelButtonLabel));
			b.Line(screen.progressLabel);
		}
	}
}

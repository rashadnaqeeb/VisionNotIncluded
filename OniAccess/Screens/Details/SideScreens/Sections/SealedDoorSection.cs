using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SealedDoorSideScreen</c>: the game shows it for every door and hides
	/// its content unless the door is sealed, so it says nothing on an ordinary
	/// door. On a sealed one: the game's text and the unseal button.
	/// </summary>
	internal sealed class SealedDoorSection: SideScreenSection<SealedDoorSideScreen> {
		protected override void Build(GraphBuilder b, SealedDoorSideScreen screen, GameObject target) {
			if (!screen.target.isSealed) return;
			b.Line(screen.label);
			b.Button(screen.button);
		}
	}
}

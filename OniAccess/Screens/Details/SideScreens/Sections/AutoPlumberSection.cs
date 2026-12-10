using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AutoPlumberSideScreen</c> (any building, in instant build debug mode
	/// only): the game's five developer buttons, by their own labels.
	/// </summary>
	internal sealed class AutoPlumberSection: SideScreenSection<AutoPlumberSideScreen> {
		protected override void Build(GraphBuilder b, AutoPlumberSideScreen screen, GameObject target) {
			b.Button(screen.activateButton);
			b.Button(screen.powerButton);
			b.Button(screen.pipesButton);
			b.Button(screen.solidsButton);
			b.Button(screen.minionButton);
		}
	}
}

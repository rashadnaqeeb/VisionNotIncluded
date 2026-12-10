using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ClusterGridWorldSideScreen</c> (an asteroid on the cluster map, Spaced
	/// Out): the button that views the asteroid. The game disables it for an
	/// asteroid not yet discovered and says so in its tooltip.
	/// </summary>
	internal sealed class ClusterGridWorldSection: SideScreenSection<ClusterGridWorldSideScreen> {
		protected override void Build(GraphBuilder b, ClusterGridWorldSideScreen screen, GameObject target) {
			b.Button(screen.viewButton);
		}
	}
}

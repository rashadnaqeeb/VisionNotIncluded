using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TelescopeSideScreen</c> (the base game Telescope): whether an analysis
	/// target is chosen, then the button that opens the starmap.
	/// </summary>
	internal sealed class TelescopeSection: SideScreenSection<TelescopeSideScreen> {
		protected override void Build(GraphBuilder b, TelescopeSideScreen screen, GameObject target) {
			b.Line(screen.DescriptionText);
			b.Button(screen.selectStarmapScreen);
		}
	}
}

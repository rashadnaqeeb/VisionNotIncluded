using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TurboModeSideScreen</c> (Liquid Tepidizer, Astronaut Training Center):
	/// the turbo mode switch, named by the label beside it. The state is the
	/// target's, which the toggle's picture only mirrors.
	/// </summary>
	internal sealed class TurboModeSection: SideScreenSection<TurboModeSideScreen> {
		protected override void Build(GraphBuilder b, TurboModeSideScreen screen, GameObject target) {
			// The game drops its target when it hides the screen, before the line goes.
			var turbo = screen.target;
			b.Toggle(screen.toggle, () => turbo.IsTurboModeActive, () => Spoken.Text(screen.label));
		}
	}
}

using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LaunchButtonSideScreen</c> (any module of a built rocket, or its Rocket
	/// Platform): the launch button, then the launch status.
	///
	/// The game rewrites the button's text and tooltip every second and on a
	/// press: with launch warnings the first press only acknowledges them, the
	/// next launches, and a press while a launch is requested cancels it. The
	/// line speaks the new text when it changes.
	/// </summary>
	internal sealed class LaunchButtonSection: SideScreenSection<LaunchButtonSideScreen> {
		// The prefab's title key has no string, and the game has no title for this screen.
		protected override string Title(LaunchButtonSideScreen screen) => null;

		protected override void Build(GraphBuilder b, LaunchButtonSideScreen screen, GameObject target) {
			// The text the game writes, found as the game finds it.
			b.Button(screen.launchButton, () => Spoken.Text(screen.launchButton.GetComponentInChildren<LocText>())).LiveLabel();
			b.Line(screen.statusText);
		}
	}
}

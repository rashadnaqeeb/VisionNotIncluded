using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SelfDestructButtonSideScreen</c> (a rocket in space): the self-destruct
	/// button, then the game's message. The first press only relabels the button
	/// to ask for confirmation; the second destroys the rocket. The line speaks
	/// the new text when it changes.
	/// </summary>
	internal sealed class SelfDestructButtonSection: SideScreenSection<SelfDestructButtonSideScreen> {
		protected override void Build(GraphBuilder b, SelfDestructButtonSideScreen screen, GameObject target) {
			// The text the game writes, found as the game finds it.
			b.Button(screen.button, () => Spoken.Text(screen.button.GetComponentInChildren<LocText>())).LiveLabel();
			b.Line(screen.statusText);
		}
	}
}

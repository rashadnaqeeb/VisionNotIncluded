using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>GeneShufflerSideScreen</c> (the Neural Vacillator): the game's state
	/// line, then its button (complete the treatment, or ask for a recharge or
	/// cancel it), labelled as the game labels it. While the Vacillator is idle
	/// the game hides both, and nothing is declared.
	/// </summary>
	internal sealed class GeneShufflerSection: SideScreenSection<GeneShufflerSideScreen> {
		protected override void Build(GraphBuilder b, GeneShufflerSideScreen screen, GameObject target) {
			if (!screen.contents.activeInHierarchy) return;
			b.Line(screen.label);
			// Asking for a recharge relabels the button to cancel it.
			b.Button(screen.button, () => Spoken.Text(screen.buttonLabel)).LiveLabel();
		}
	}
}

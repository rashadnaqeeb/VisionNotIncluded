using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LoreBearerSideScreen</c> (a Gravitas desk, computer and the like): the
	/// one button, as the lore object words it, with its tooltip. The game
	/// writes the button only when the screen is given its target and after a
	/// press, so its text, tooltip and state are read from the lore object.
	/// </summary>
	internal sealed class LoreBearerSection: SideScreenSection<LoreBearerSideScreen> {
		protected override void Build(GraphBuilder b, LoreBearerSideScreen screen, GameObject target) {
			var lore = screen.target;
			b.Button(screen.button, () => lore.SidescreenButtonInteractable(), () => lore.SidescreenButtonText)
				.WithTooltip(() => lore.SidescreenButtonTooltip)
				.LiveLabel();
		}
	}
}

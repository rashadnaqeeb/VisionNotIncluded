using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>MonumentSideScreen</c> (a Great Monument part): one line per style of
	/// the part, "name, selected" for the part's chosen style, then the flip
	/// button, and in instant build mode the game's debug victory button. Enter
	/// on a style sets it.
	///
	/// The style buttons are pictures, made in the order of the game's list of
	/// styles for the part, so each is named from the style at its place.
	/// </summary>
	internal sealed class MonumentSection: SideScreenSection<MonumentSideScreen> {
		protected override void Build(GraphBuilder b, MonumentSideScreen screen, GameObject target) {
			var part = screen.target;
			var styles = Db.GetMonumentParts().GetParts(part.part);
			for (int i = 0; i < styles.Count && i < screen.buttons.Count; i++) {
				var button = screen.buttons[i].GetComponent<KButton>();
				if (!Press.Shown(button)) continue;
				var style = styles[i];
				b.AddItem(ControlId.Referenced(style, ("monument style", style.Id)),
					ControlNodes.Choice(button, () => part.chosenState == style.Id, () => style.Name));
			}
			b.Button(screen.flipButton);
			b.Button(screen.debugVictoryButton);
		}
	}
}

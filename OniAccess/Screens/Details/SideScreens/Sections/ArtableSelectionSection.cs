using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ArtableSelectionSideScreen</c> (a finished painting or sculpture): one
	/// line per style the game offers, "name, decor", with "selected" on the
	/// marked one; then Apply and Clear. Enter on a style only marks it. Apply
	/// orders the marked style and Clear clears the artwork; for both the game
	/// deselects the building, which closes the details screen.
	///
	/// The style buttons are pictures. The game makes them anew when the
	/// artwork changes, so a line takes its identity from the style's id. The
	/// game hides the styles of another quality and the locked ones.
	/// </summary>
	internal sealed class ArtableSelectionSection: SideScreenSection<ArtableSelectionSideScreen> {
		protected override void Build(GraphBuilder b, ArtableSelectionSideScreen screen, GameObject target) {
			foreach (var button in screen.buttons) {
				var toggle = button.Value;
				if (!Press.Shown(toggle)) continue;
				string id = button.Key;
				var stage = Db.GetArtableStages().Get(id);
				var node = ControlNodes.Choice(toggle, () => screen.selectedStage == id, () => stage.Name)
					.WithValue(() => Decor(stage.decor));
				b.AddItem(ControlId.Structural(("art style", id)), node);
			}
			// The button's own text does not say what it does.
			b.Button(screen.applyButton, () => (string)STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.APPLYBUTTON);
			// A picture: its tooltip says what it does.
			b.Button(screen.clearButton, () => STRINGS.ONIACCESS.OTHER_SIDESCREENS.CLEAR_ARTWORK);
		}

		// The game's decor line for a material ("Decor: +10"), with the game's sign format.
		private static string Decor(int decor) =>
			string.Format(STRINGS.ELEMENTS.MATERIAL_MODIFIERS.DECOR, GameUtil.AddPositiveSign(decor.ToString(), decor > 0));
	}
}

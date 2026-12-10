using OniAccess.GameHelpers;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>HighEnergyParticleDirectionSideScreen</c> (Spaced Out: the Radbolt
	/// Generator, the Radbolt Reflector, the Manual Radbolt Generator): one line
	/// per direction, "up", "up left" and so on in the game's order, "selected"
	/// on the one the building emits in. Enter clicks the direction's button.
	///
	/// The buttons are pictures only, so the lines take the mod's direction
	/// words, as the I key does. The game marks the chosen direction by making
	/// its button not interactable; the selection is read from the building, and
	/// the chosen line is a choice, not an unavailable button. A click on the
	/// chosen button is refused by the game and changes nothing. The game's own
	/// "Selected direction" line names the direction by compass letter and is
	/// left out: the selected line says the same.
	/// </summary>
	internal sealed class HighEnergyParticleDirectionSection: SideScreenSection<HighEnergyParticleDirectionSideScreen> {
		protected override void Build(GraphBuilder b, HighEnergyParticleDirectionSideScreen screen, GameObject target) {
			for (int i = 0; i < screen.Buttons.Count; i++) {
				var direction = ButtonDirection(i);
				b.Choice(screen.Buttons[i], () => screen.target.Direction == direction,
					() => DirectionNames.EightDirectionToString(direction));
			}
		}

		/// <summary>The direction the game sets for the button at
		/// <paramref name="index"/>: its click sets
		/// <c>EightDirectionUtil.AngleToDirection(index * 45)</c>, which is the
		/// enum value at that index.</summary>
		internal static EightDirection ButtonDirection(int index) => (EightDirection)index;
	}
}

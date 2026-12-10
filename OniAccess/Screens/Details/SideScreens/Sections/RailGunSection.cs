using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RailGunSideScreen</c> (the Interplanetary Launcher, Spaced Out): the
	/// description, the minimum launch mass as one line for the slider and the
	/// number field beside it, then the radbolt cost. A slider step reaches the
	/// launcher through the slider's move event, and a typed value through the
	/// field's end of edit; the game listens to both.
	/// </summary>
	internal sealed class RailGunSection: SideScreenSection<RailGunSideScreen> {
		protected override void Build(GraphBuilder b, RailGunSideScreen screen, GameObject target) {
			b.Line(screen.DescriptionText);
			// The game writes the units into the label as a suffix with its own space.
			b.SliderWithField(screen.slider, screen.numberInput,
				() => (string)STRINGS.UI.UISIDESCREENS.RAILGUNSIDESCREEN.MINIMUM_PAYLOAD_MASS, () => screen.unitsLabel.text);
			b.Line(screen.hepStorageInfo);
		}
	}
}

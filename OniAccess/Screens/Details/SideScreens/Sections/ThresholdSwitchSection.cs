using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using THRESHOLD = STRINGS.UI.UISIDESCREENS.THRESHOLD_SWITCH_SIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ThresholdSwitchSideScreen</c> (the Atmo, Thermo, Hydro, wattage, germ,
	/// mass, light, radiation, radbolt and critter sensors, the pipe sensors):
	/// the current value, Above or Below, the threshold slider and its number
	/// field.
	///
	/// The slider is a <c>NonLinearSlider</c> whose value is a 0 to 100 position;
	/// the setting is the sensor's <c>Threshold</c>, which is what is spoken. The
	/// four step keys move the position, as the player's arrow keys would, and
	/// the screen's <c>onMove</c> turns it into a threshold and snaps the slider.
	/// The game's four step buttons are left to the mouse (rulings: the four step
	/// sizes that set the slider are kept).
	/// </summary>
	internal sealed class ThresholdSwitchSection: SideScreenSection<ThresholdSwitchSideScreen> {
		protected override void Build(GraphBuilder b, ThresholdSwitchSideScreen screen, GameObject target) {
			b.Line(screen.currentValue);
			b.Add(screen.aboveToggle, () => AboveOrBelow(screen));
			b.Slider(screen.thresholdSlider, () => THRESHOLD.THRESHOLD_SUBTITLE,
				() => screen.thresholdSwitch.Format(screen.thresholdSwitch.Threshold, units: true));
			// The field writes the units into its own text.
			SliderLines.NumberField(b, screen.numberInput, () => THRESHOLD.THRESHOLD_SUBTITLE);
		}

		// The two toggles as one choice. Their isOn is the opposite of the choice
		// on this screen; the picture each shows is the truth.
		private static NodeVtable AboveOrBelow(ThresholdSwitchSideScreen screen) {
			var node = GraphNodes.Picker(() => THRESHOLD.ACTIVATE_IF,
				() => Spoken.Texts(Chosen(screen)),
				sign => Press.Click(Chosen(screen) == screen.aboveToggle ? screen.belowToggle : screen.aboveToggle),
				() => Press.Enabled(screen.aboveToggle));
			node.Target = screen.aboveToggle;
			return node;
		}

		private static KToggle Chosen(ThresholdSwitchSideScreen screen) =>
			Spoken.IsOn(screen.aboveToggle) ? screen.aboveToggle : screen.belowToggle;
	}
}

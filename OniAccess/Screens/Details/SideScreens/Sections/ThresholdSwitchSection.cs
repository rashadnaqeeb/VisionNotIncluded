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
			// The toggles' isOn is the opposite of the choice on this screen; the
			// picture each shows is the truth.
			b.Picker(() => THRESHOLD.ACTIVATE_IF, new Component[] { screen.aboveToggle, screen.belowToggle },
				() => Spoken.IsOn(screen.aboveToggle) ? 0 : 1);
			// The field holds the threshold as typed; the slider's value is a position.
			// Some switches (the deprecated Thermo Switch) have the field alone.
			if (Press.Shown(screen.thresholdSlider))
				b.SliderWithField(screen.thresholdSlider, screen.numberInput, () => THRESHOLD.THRESHOLD_SUBTITLE,
					value: () => screen.thresholdSwitch.Format(screen.thresholdSwitch.Threshold, units: true));
			else
				b.NumberField(screen.numberInput, () => THRESHOLD.THRESHOLD_SUBTITLE);
		}
	}
}

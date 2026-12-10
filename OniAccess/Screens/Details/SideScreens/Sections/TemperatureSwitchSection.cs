using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using TEMPERATURE_SWITCH = STRINGS.UI.UISIDESCREENS.TEMPERATURESWITCHSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TemperatureSwitchSideScreen</c> (the deprecated Thermo Switch, which
	/// only an old save holds; it shows the threshold screen as well): the
	/// current temperature, Above or Below, and the target temperature slider.
	///
	/// The game never sets the slider's range or value from the switch, so the
	/// slider shows whatever it last held; the switch's own threshold is what is
	/// spoken. The slider applies through <c>onValueChanged</c>. The target
	/// temperature label says the same as the slider and is not a line of its own.
	/// </summary>
	internal sealed class TemperatureSwitchSection: SideScreenSection<TemperatureSwitchSideScreen> {
		protected override void Build(GraphBuilder b, TemperatureSwitchSideScreen screen, GameObject target) {
			b.Line(screen.currentTemperature);
			b.Add(screen.coolerToggle, () => AboveOrBelow(screen));
			b.Slider(screen.targetTemperatureSlider, () => screen.GetTitle(),
				() => GameUtil.GetFormattedTemperature(screen.targetTemperatureSwitch.thresholdTemperature));
		}

		// The two toggles as one choice, chosen as the switch holds it.
		private static NodeVtable AboveOrBelow(TemperatureSwitchSideScreen screen) {
			var node = GraphNodes.Picker(() => TEMPERATURE_SWITCH.ACTIVATE_IF,
				() => Spoken.Texts(Chosen(screen)),
				sign => Press.Click(Chosen(screen) == screen.warmerToggle ? screen.coolerToggle : screen.warmerToggle),
				() => Press.Enabled(screen.coolerToggle));
			node.Target = screen.coolerToggle;
			return node;
		}

		private static KToggle Chosen(TemperatureSwitchSideScreen screen) =>
			screen.targetTemperatureSwitch.activateOnWarmerThan ? screen.warmerToggle : screen.coolerToggle;
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TimerSideScreen</c> (the Timer Sensor): the mode button, which names
	/// the mode ("Mode: Seconds"), the green and red duration sliders with their
	/// number fields, the time in the current state and the reset button.
	///
	/// In cycles mode the sliders hold cycles (0 to 10) and the sensor holds
	/// seconds; the screen converts in <c>ChangeSetting</c>, which it runs from
	/// <c>onValueChanged</c>. The value spoken is the sensor's, written as the
	/// game writes it in the sliders' tooltips.
	/// </summary>
	internal sealed class TimerSection: SideScreenSection<TimerSideScreen> {
		protected override void Build(GraphBuilder b, TimerSideScreen screen, GameObject target) {
			// A KToggle the game uses as a button: its text is the mode, its isOn nothing.
			b.Button(screen.modeButton);
			b.Slider(screen.onDurationSlider, () => Spoken.Text(screen.labelHeaderOnDuration),
				() => Duration(screen.targetTimedSwitch, screen.targetTimedSwitch.onDuration));
			SliderLines.NumberField(b, screen.onDurationNumberInput, () => Spoken.Text(screen.labelHeaderOnDuration));
			b.Slider(screen.offDurationSlider, () => Spoken.Text(screen.labelHeaderOffDuration),
				() => Duration(screen.targetTimedSwitch, screen.targetTimedSwitch.offDuration));
			SliderLines.NumberField(b, screen.offDurationNumberInput, () => Spoken.Text(screen.labelHeaderOffDuration));
			// "elapsed/duration" of the current state, or "Timer Disabled".
			b.Line(screen.timeLeft);
			b.Button(screen.resetButton);
		}

		// As the screen writes it into the sliders' tooltips, and the building
		// settings readout.
		private static string Duration(LogicTimerSensor timer, float seconds) =>
			timer.displayCyclesMode ? GameUtil.GetFormattedCycles(seconds, "F2") : GameUtil.GetFormattedTime(seconds);
	}
}

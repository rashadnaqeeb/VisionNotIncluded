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
	/// game writes durations, in the mode the player chose.
	/// </summary>
	internal sealed class TimerSection: SideScreenSection<TimerSideScreen> {
		protected override void Build(GraphBuilder b, TimerSideScreen screen, GameObject target) {
			// A KToggle the game uses as a button: its text is the mode, its isOn nothing.
			// The click rewrites the text at once: it is the answer.
			var modeText = screen.modeButton.GetComponentInChildren<LocText>();
			b.Button(screen.modeButton).StateText = () => Spoken.Text(modeText);
			b.SliderWithField(screen.onDurationSlider, screen.onDurationNumberInput, () => Spoken.Text(screen.labelHeaderOnDuration),
				value: () => Duration(screen.targetTimedSwitch, screen.targetTimedSwitch.onDuration));
			b.SliderWithField(screen.offDurationSlider, screen.offDurationNumberInput, () => Spoken.Text(screen.labelHeaderOffDuration),
				value: () => Duration(screen.targetTimedSwitch, screen.targetTimedSwitch.offDuration));
			// "elapsed/duration" of the current state, or "Timer Disabled".
			b.Line(screen.timeLeft);
			b.Button(screen.resetButton);
		}

		// In the game's formats. In cycles mode in cycles even under one cycle,
		// where the game's own tooltip falls back to seconds, and with the two
		// decimals the number field shows: the game's cycles format has one, which
		// reads a step of a hundredth of a cycle as no change.
		private static string Duration(LogicTimerSensor timer, float seconds) =>
			timer.displayCyclesMode
				? ((string)STRINGS.UI.FORMATDAY).Replace("{0}", (seconds / 600f).ToString("F2"))
				: GameUtil.GetFormattedTime(seconds);
	}
}

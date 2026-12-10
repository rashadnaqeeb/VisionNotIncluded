using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TimeRangeSideScreen</c> (the Cycle Sensor): the activation time and
	/// active duration sliders, named by the game's headers.
	///
	/// Both sliders run from 0 to 1 of a cycle and apply through
	/// <c>onValueChanged</c>. The value is read from the sensor and written as
	/// the game writes its value labels, a percent of the cycle; the labels
	/// themselves are rewritten from <c>onValueChanged</c> and lag a frame.
	/// </summary>
	internal sealed class TimeRangeSection: SideScreenSection<TimeRangeSideScreen> {
		protected override void Build(GraphBuilder b, TimeRangeSideScreen screen, GameObject target) {
			b.Slider(screen.startTime, () => Spoken.Text(screen.labelHeaderStart),
				() => GameUtil.GetFormattedPercent(screen.targetTimedSwitch.startTime * 100f));
			b.Slider(screen.duration, () => Spoken.Text(screen.labelHeaderDuration),
				() => GameUtil.GetFormattedPercent(screen.targetTimedSwitch.duration * 100f));
		}
	}
}

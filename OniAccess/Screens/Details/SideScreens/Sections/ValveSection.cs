using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ValveSideScreen</c> (Gas Valve, Liquid Valve): the flow slider and its
	/// number field, named by the screen's title.
	///
	/// The slider is in kilograms per second from 0 to the valve's maximum; the
	/// field is in grams per second. The slider's <c>onMove</c> sets the valve's
	/// flow; a step sends the move (<see cref="Set.Slider"/>). The minimum and
	/// maximum labels are not lines of their own.
	/// </summary>
	internal sealed class ValveSection: SideScreenSection<ValveSideScreen> {
		protected override void Build(GraphBuilder b, ValveSideScreen screen, GameObject target) {
			// As the building settings readout writes the flow.
			b.Slider(screen.flowSlider, () => screen.GetTitle(),
				() => GameUtil.GetFormattedMass(screen.targetValve.DesiredFlow, GameUtil.TimeSlice.PerSecond, GameUtil.MetricMassFormat.Gram));
			SliderLines.NumberField(b, screen.numberInput, () => screen.GetTitle(), () => Spoken.Text(screen.unitsLabel));
		}
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ActiveRangeSideScreen</c> (Smart Battery, the smart reservoirs, Smart
	/// Storage Bin, Massage Table): the activate and deactivate sliders, each with
	/// its number field, named by the game's labels.
	///
	/// The screen applies through the sliders' <c>onValueChanged</c>, and refuses
	/// an activate value below the deactivate value (and the reverse) by putting
	/// the slider back: the step then changes nothing and the value is said again.
	/// </summary>
	internal sealed class ActiveRangeSection: SideScreenSection<ActiveRangeSideScreen> {
		protected override void Build(GraphBuilder b, ActiveRangeSideScreen screen, GameObject target) {
			b.Slider(screen.activateValueSlider, () => Spoken.Text(screen.activateLabel),
				() => Number(screen.target, screen.target.ActivateValue));
			SliderLines.NumberField(b, screen.activateValueLabel, () => Spoken.Text(screen.activateLabel));
			b.Slider(screen.deactivateValueSlider, () => Spoken.Text(screen.deactivateLabel),
				() => Number(screen.target, screen.target.DeactivateValue));
			SliderLines.NumberField(b, screen.deactivateValueLabel, () => Spoken.Text(screen.deactivateLabel));
		}

		// As the building settings readout writes it.
		private static string Number(IActivationRangeTarget range, float value) =>
			value.ToString(range.UseWholeNumbers ? "F0" : "F1");
	}
}

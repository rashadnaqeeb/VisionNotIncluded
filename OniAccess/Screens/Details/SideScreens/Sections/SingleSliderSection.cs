using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SingleSliderSideScreen</c> (the Buffer and Filter gates, Sick Bay,
	/// Manual Generator, Space Heater, radbolt thresholds and the like): per
	/// slider set, the slider and its number field, named by the game's title
	/// over the slider. The value is the target's setting with its units.
	///
	/// <c>SliderSet</c> applies a value only from the slider's <c>onMove</c>,
	/// <c>onDrag</c>, <c>onPointerDown</c> and <c>onReleaseHandle</c>; a step sends
	/// the move (<see cref="Set.Slider"/>). The minimum, maximum and units labels
	/// are not lines of their own: the units are in the value.
	/// </summary>
	internal sealed class SingleSliderSection: SideScreenSection<SingleSliderSideScreen> {
		protected override void Build(GraphBuilder b, SingleSliderSideScreen screen, GameObject target) {
			foreach (var set in screen.sliderSets) {
				var slider = set;
				b.Slider(slider.valueSlider, () => Name(screen, slider), () => {
					var control = screen.target;
					return SliderLines.Format(control.GetSliderValue(slider.index), control.SliderDecimalPlaces(slider.index), control.SliderUnits);
				});
				SliderLines.NumberField(b, slider.numberInput, () => Name(screen, slider), () => Spoken.Text(slider.unitsLabel));
			}
		}

		// The game fills the title over the slider where the prefab has one.
		private static string Name(SingleSliderSideScreen screen, SliderSet slider) =>
			slider.targetLabel != null ? Spoken.Text(slider.targetLabel) : screen.GetTitle();
	}
}

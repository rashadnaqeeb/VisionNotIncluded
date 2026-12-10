using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SingleSliderSideScreen</c> (the Buffer and Filter gates, Sick Bay,
	/// Manual Generator, Space Heater, radbolt thresholds and the like): per
	/// slider set, the slider and its number field, named by the game's title
	/// over the slider (<see cref="SliderLines.ForSet"/>). The value is the
	/// target's setting with its units. The minimum, maximum and units labels
	/// are not lines of their own: the units are in the value.
	/// </summary>
	internal sealed class SingleSliderSection: SideScreenSection<SingleSliderSideScreen> {
		protected override void Build(GraphBuilder b, SingleSliderSideScreen screen, GameObject target) {
			foreach (var set in screen.sliderSets)
				SliderLines.ForSet(b, set, () => screen.GetTitle());
		}
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>DualSliderSideScreen</c>: per slider set, the slider and its number
	/// field. Nothing in the game implements <c>IDualSliderControl</c>, so no
	/// building shows it.
	/// </summary>
	internal sealed class DualSliderSection: SideScreenSection<DualSliderSideScreen> {
		protected override void Build(GraphBuilder b, DualSliderSideScreen screen, GameObject target) {
			foreach (var set in screen.sliderSets)
				b.SliderSet(set, () => screen.GetTitle());
		}
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>IntSliderSideScreen</c>: per slider set, the whole-number slider and its
	/// number field. Nothing in the game implements <c>IIntSliderControl</c>, so
	/// no building shows it.
	/// </summary>
	internal sealed class IntSliderSection: SideScreenSection<IntSliderSideScreen> {
		protected override void Build(GraphBuilder b, IntSliderSideScreen screen, GameObject target) {
			foreach (var set in screen.sliderSets)
				SliderLines.ForSet(b, set, () => screen.GetTitle());
		}
	}
}

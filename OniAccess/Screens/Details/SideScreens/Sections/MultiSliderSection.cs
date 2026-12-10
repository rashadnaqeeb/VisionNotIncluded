using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>MultiSliderSideScreen</c> (only the debug Dev Light Generator): per
	/// slider row, the slider and its number field, each row read through its
	/// own slider control.
	///
	/// The screen makes a row per slider control and keeps them: a row beyond the
	/// selected target's count is deactivated, not destroyed, and so is left out.
	/// </summary>
	internal sealed class MultiSliderSection: SideScreenSection<MultiSliderSideScreen> {
		protected override void Build(GraphBuilder b, MultiSliderSideScreen screen, GameObject target) {
			foreach (var set in screen.sliderSets)
				b.SliderSet(set, () => screen.GetTitle());
		}
	}
}

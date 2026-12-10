using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ProgressBarSideScreen</c> (the Radbolt Generator): one line with the
	/// target's progress, as the game writes it on the bar.
	/// </summary>
	internal sealed class ProgressBarSection: SideScreenSection<ProgressBarSideScreen> {
		// The screen's title key has no string. The game shows the target's own
		// title in the screen's label.
		protected override string Title(ProgressBarSideScreen screen) => screen.targetObject.GetProgressBarTitleLabel();

		protected override void Build(GraphBuilder b, ProgressBarSideScreen screen, GameObject target) {
			// From the target, which is what the game copies onto the bar once a second.
			b.AddItem(ControlNodes.Id(screen.progressBar),
				GraphNodes.Text(() => screen.targetObject.GetProgressBarLabel())
					.WithTooltip(() => screen.targetObject.GetProgressBarTooltip()));
		}
	}
}

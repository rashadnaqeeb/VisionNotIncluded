using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ResearchSideScreen</c> (the research stations): the active research
	/// with its points of each type, as one line, then the button that opens
	/// the research screen.
	/// </summary>
	internal sealed class ResearchSection: SideScreenSection<ResearchSideScreen> {
		protected override void Build(GraphBuilder b, ResearchSideScreen screen, GameObject target) {
			b.Line(screen.DescriptionText);
			b.Button(screen.selectResearchButton);
		}
	}
}

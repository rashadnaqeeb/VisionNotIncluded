using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ReceptacleSideScreen</c> (the Pedestal, the Display Shelf, the Artifact
	/// Transport Module), and the Critter Cargo Bay's screen, which adds only the
	/// folding away of its description while occupied: the subtitle, the
	/// categories of what can be placed, the request button, the description
	/// and its descriptors.
	/// </summary>
	internal sealed class ReceptacleSection: SideScreenSection<ReceptacleSideScreen> {
		protected override void Build(GraphBuilder b, ReceptacleSideScreen screen, GameObject target) {
			ReceptacleLines.Subtitle(b, screen);
			ReceptacleLines.Categories(b, screen);
			ReceptacleLines.RequestButton(b, screen);
			ReceptacleLines.Description(b, screen);
		}
	}
}

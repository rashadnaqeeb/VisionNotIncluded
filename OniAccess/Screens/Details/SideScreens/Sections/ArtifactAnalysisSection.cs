using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ArtifactAnalysisSideScreen</c> (the Artifact Analysis Station): the
	/// game's "no artifacts" row while nothing has been analysed, else one
	/// button per analysed artifact. Enter presses it, and the game opens its
	/// event popup describing the artifact, which its own screen reads.
	///
	/// The game makes one row per artifact id and keeps it, so a line takes its
	/// identity from the id.
	/// </summary>
	internal sealed class ArtifactAnalysisSection: SideScreenSection<ArtifactAnalysisSideScreen> {
		protected override void Build(GraphBuilder b, ArtifactAnalysisSideScreen screen, GameObject target) {
			b.Line(screen.undiscoveredRow.transform);
			foreach (var row in screen.rows) {
				var button = row.Value.GetComponent<KButton>();
				if (!Press.Shown(button)) continue;
				var label = row.Value.GetComponent<HierarchyReferences>().GetReference<LocText>("label");
				b.AddItem(ControlId.Structural(("analysed artifact", row.Key)), ControlNodes.Button(button, () => Spoken.Text(label)));
			}
		}
	}
}

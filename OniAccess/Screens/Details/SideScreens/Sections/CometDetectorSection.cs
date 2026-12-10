using System;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using DetectorState = ClusterCometDetector.Instance.ClusterCometDetectorState;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CometDetectorSideScreen</c> (the Space Scanner): one line per thing the
	/// scanner can watch, "name, selected" for the watched one. Enter clicks the
	/// row. In the base game the rows are meteor showers, then each rocket; in
	/// Spaced Out meteor showers, interplanetary payloads, then each rocket.
	///
	/// The game reuses its rows by position and writes them again on every show
	/// and every click, so a row stands for the entry at the same place in the
	/// game's own lists, and a line takes its identity from that entry. The
	/// selection is read from the scanner, as the game does when it sets the
	/// row's MultiToggle state 1.
	/// </summary>
	internal sealed class CometDetectorSection: SideScreenSection<CometDetectorSideScreen> {
		protected override void Build(GraphBuilder b, CometDetectorSideScreen screen, GameObject target) {
			var rows = screen.rowContainer;
			// The game's own test for which scanner it is showing.
			if (screen.clusterDetector != null) {
				var crafts = Components.Clustercrafts;
				int count = Math.Min(rows.childCount, 2 + crafts.Count);
				for (int i = 0; i < count; i++) {
					var state = i == 0 ? DetectorState.MeteorShower : i == 1 ? DetectorState.BallisticObject : DetectorState.Rocket;
					Clustercraft craft = i < 2 ? null : crafts[i - 2];
					Row(b, rows.GetChild(i), craft, craft != null ? (object)craft : state,
						() => screen.clusterDetector.GetDetectorState() == state && screen.clusterDetector.GetClustercraftTarget() == craft);
				}
			} else {
				var spacecraft = SpacecraftManager.instance.GetSpacecraft();
				int count = Math.Min(rows.childCount, 1 + spacecraft.Count);
				for (int i = 0; i < count; i++) {
					LaunchConditionManager rocket = i == 0 ? null : spacecraft[i - 1].launchConditions;
					Row(b, rows.GetChild(i), rocket, rocket != null ? (object)rocket : "meteor showers",
						() => screen.detector.GetTargetCraft() == rocket);
				}
			}
		}

		private static void Row(GraphBuilder b, Transform row, object thing, object key, Func<bool> selected) {
			var toggle = row.GetComponent<MultiToggle>();
			if (!Press.Shown(toggle)) return;
			var label = row.GetComponent<HierarchyReferences>().GetReference<LocText>("label");
			var id = thing != null ? ControlId.Referenced(thing, ("space scanner", key)) : ControlId.Structural(("space scanner", key));
			b.AddItem(id, ControlNodes.Choice(toggle, selected, () => Spoken.Text(label)));
		}
	}
}

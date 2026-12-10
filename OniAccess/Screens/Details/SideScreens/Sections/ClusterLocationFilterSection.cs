using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ClusterLocationFilterSideScreen</c> (the Starmap Location Sensor,
	/// Spaced Out): the header, then empty space and each asteroid the colony
	/// can see, each "name, on" or "off" for whether the sensor signals there.
	/// The game hides the rows of asteroids not yet revealed.
	///
	/// The game makes the rows anew on every <c>SetTarget</c>, so a row takes
	/// its identity from the location it stands for. The state is the
	/// sensor's, which the row's picture mirrors.
	/// </summary>
	internal sealed class ClusterLocationFilterSection: SideScreenSection<ClusterLocationFilterSideScreen> {
		protected override void Build(GraphBuilder b, ClusterLocationFilterSideScreen screen, GameObject target) {
			var sensor = screen.sensor;
			b.Line(screen.headerLabel);
			Row(b, screen.emptySpaceRow, "empty space", () => sensor.ActiveInSpace);
			foreach (var kv in screen.worldRows) {
				var location = kv.Key;
				Row(b, kv.Value, location, () => sensor.CheckLocationSelected(location));
			}
		}

		private static void Row(GraphBuilder b, GameObject row, object key, System.Func<bool> isOn) {
			if (!row.activeInHierarchy) return;
			var refs = row.GetComponent<HierarchyReferences>();
			var toggle = refs.GetReference<MultiToggle>("Toggle");
			var label = refs.GetReference<LocText>("Label");
			b.AddItem(ControlId.Referenced(toggle, ("cluster location", key)),
				ControlNodes.Toggle(toggle, isOn, label: () => Spoken.Text(label)));
		}
	}
}

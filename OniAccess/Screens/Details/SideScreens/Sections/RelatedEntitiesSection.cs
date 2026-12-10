using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RelatedEntitiesSideScreen</c> (the Geothermal Heat Pump's related
	/// buildings): one line per entity, its name and, when the game shows one,
	/// its main status. Enter presses the row, which makes the game select that
	/// entity, so the details screen moves to it.
	///
	/// The game destroys and makes the rows on every refresh, so a line takes
	/// its identity from the entity.
	/// </summary>
	internal sealed class RelatedEntitiesSection: SideScreenSection<RelatedEntitiesSideScreen> {
		protected override void Build(GraphBuilder b, RelatedEntitiesSideScreen screen, GameObject target) {
			foreach (var row in screen.rows) {
				var entity = row.Key;
				// An entity destroyed while the screen is open keeps its row until the next refresh.
				if (entity == null) continue;
				var button = row.Value.GetComponent<KButton>();
				if (!Press.Shown(button)) continue;
				var references = row.Value.GetComponent<HierarchyReferences>();
				var label = references.GetReference<LocText>("label");
				var status = references.GetReference<LocText>("status");
				var node = ControlNodes.Button(button, () => Spoken.Text(label))
					.WithValue(() => Press.Shown(status) ? Spoken.Text(status) : null);
				b.AddItem(ControlId.ForObject(entity), node);
			}
		}
	}
}

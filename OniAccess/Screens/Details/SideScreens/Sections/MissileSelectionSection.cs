using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>MissileSelectionSideScreen</c> (the Meteor Blaster): one line per
	/// kind of ammunition, "name, on" or "off" for whether the launcher may
	/// use it.
	///
	/// A press makes the game refresh the details screen, which makes the rows
	/// anew and can show or hide the launcher's target filter, so a row takes
	/// its identity from its ammunition. The state is the launcher's, which
	/// the row's picture mirrors.
	/// </summary>
	internal sealed class MissileSelectionSection: SideScreenSection<MissileSelectionSideScreen> {
		protected override void Build(GraphBuilder b, MissileSelectionSideScreen screen, GameObject target) {
			var launcher = screen.targetMissileLauncher;
			// What the toggles choose ("Projectile Selection"), from the prefab.
			b.Line(screen.headerLabel);
			foreach (var kv in screen.rows) {
				var ammunition = kv.Key;
				var row = kv.Value;
				if (!row.activeInHierarchy) continue;
				var refs = row.GetComponent<HierarchyReferences>();
				var toggle = refs.GetReference<MultiToggle>("Toggle");
				var label = refs.GetReference<LocText>("Label");
				b.AddItem(ControlId.Referenced(toggle, ("ammunition", ammunition.Name)),
					ControlNodes.Toggle(toggle, () => launcher.AmmunitionIsAllowed(ammunition), label: () => Spoken.Text(label)));
			}
		}
	}
}

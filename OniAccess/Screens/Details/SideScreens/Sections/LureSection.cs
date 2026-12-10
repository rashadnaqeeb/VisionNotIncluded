using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LureSideScreen</c> (the Airborne Critter Lure): one switch per bait,
	/// "Phosphorite, on" for the bait in use, with the game's tooltip naming the
	/// critter it attracts. Enter clicks the bait's toggle; the game uses at
	/// most one bait, and clicking the one in use takes it out.
	///
	/// The screen keeps a toggle for every bait it has ever shown, so only the
	/// target's baits are declared, and the state is read from the lure (the
	/// toggle's picture says 2 for the bait in use).
	/// </summary>
	internal sealed class LureSection: SideScreenSection<LureSideScreen> {
		protected override void Build(GraphBuilder b, LureSideScreen screen, GameObject target) {
			var lure = screen.target_lure;
			foreach (var bait in lure.baitTypes) {
				var toggle = screen.toggles_by_tag[bait];
				var label = toggle.GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
				b.Toggle(toggle, () => lure.activeBaitSetting == bait, () => Spoken.Text(label));
			}
		}
	}
}

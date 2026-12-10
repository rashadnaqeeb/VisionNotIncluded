using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>FlatTagFilterSideScreen</c> (the Meteor Blaster's targets, the Solid
	/// Oxidizer Tank): the game's header line, its message when nothing is
	/// discovered, then one switch per option, "Oxylite, on". Enter clicks the
	/// option's toggle.
	///
	/// The state is the building's own filter, which the toggle's picture
	/// mirrors. The game destroys and makes the rows again on every discovery,
	/// so a line's identity is the tag it stands for.
	/// </summary>
	internal sealed class FlatTagFilterSection: SideScreenSection<FlatTagFilterSideScreen> {
		protected override void Build(GraphBuilder b, FlatTagFilterSideScreen screen, GameObject target) {
			b.Line(screen.headerLabel);
			b.Line(screen.noDiscoveredTagsLabel);
			foreach (var entry in screen.rows) {
				var tag = entry.Key;
				var references = entry.Value.GetComponent<HierarchyReferences>();
				var toggle = references.GetReference<MultiToggle>("Toggle");
				if (!Press.Shown(toggle)) continue;
				var label = references.GetReference<LocText>("Label");
				b.AddItem(ControlId.Referenced(entry.Value, ("flat tag filter", tag)),
					ControlNodes.Toggle(toggle, () => screen.tagFilterable.selectedTags.Contains(tag), () => Spoken.Text(label)));
			}
		}
	}
}

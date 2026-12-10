using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CheckboxListGroupSideScreen</c> (the story trait checklists: the Fossil
	/// Hunt dig sites, the Hermit's house, the Geothermal Plant): the
	/// description, then one group per checklist, named by the game's title for
	/// it, holding one line per item: the item's text, "met" or "not met", and
	/// its tooltip. Nothing on this screen can be pressed.
	///
	/// The game draws each check mark as an image it enables, and refreshes the
	/// rows when the target says its checklist changed; the state is read from
	/// that image. The game turns the description off by disabling the text,
	/// not its object. Groups and items come from pools and carry no identity
	/// of their own, so a line's identity is its place: the group's among the
	/// target's checklists, the item's within its group.
	/// </summary>
	internal sealed class CheckboxListGroupSection: SideScreenSection<CheckboxListGroupSideScreen> {
		protected override void Build(GraphBuilder b, CheckboxListGroupSideScreen screen, GameObject target) {
			if (screen.descriptionLabel.enabled) b.Line(screen.descriptionLabel);
			for (int g = 0; g < screen.activeChecklistGroups.Count; g++) {
				var group = screen.activeChecklistGroups[g];
				if (!Press.Shown(group.container)) continue;
				var title = group.container.GetReference<LocText>("Text");
				var header = GraphNodes.Group(() => Spoken.Text(title));
				header.Target = group.container;
				b.BeginGroup(ControlId.Structural(("checklist group", g)), header);
				for (int i = 0; i < group.checkboxUIItems.Count; i++) {
					var item = group.checkboxUIItems[i];
					if (!Press.Shown(item)) continue;
					var text = item.GetReference<LocText>("Text");
					var check = item.GetReference<Image>("Check");
					var tooltip = item.GetReference<ToolTip>("Tooltip");
					var node = GraphNodes.Text(() => Spoken.Text(text))
						.WithValue(() => check.enabled
							? (string)STRINGS.ONIACCESS.STATES.CONDITION_MET
							: (string)STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET)
						// The game's callback builds the tooltip when it is read.
						.WithTooltip(() => Spoken.Tooltip(tooltip));
					node.Target = item;
					b.AddItem(ControlId.Structural(("checklist item", g, i)), node);
				}
				b.EndGroup();
			}
		}
	}
}

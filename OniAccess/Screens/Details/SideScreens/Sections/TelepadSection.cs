using System.Linq;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;
using TELEPAD = STRINGS.UI.UISIDESCREENS.TELEPADSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TelepadSideScreen</c> (the Printing Pod): the view duplicants button,
	/// which the game labels with the time until the next printing and
	/// disables until it is ready; the colony summary button, with "new
	/// achievements" while its badge shows; the skills button, with "skill
	/// points available" while its badge shows; the research button. Then one
	/// group per victory condition, each requirement "met" or "not met" with
	/// its progress.
	///
	/// The last three buttons are pictures, named with the game's strings. The
	/// game hides the whole screen while the pod is not operational.
	/// </summary>
	internal sealed class TelepadSection: SideScreenSection<TelepadSideScreen> {
		protected override void Build(GraphBuilder b, TelepadSideScreen screen, GameObject target) {
			b.Button(screen.viewImmigrantsBtn, () => Spoken.Text(screen.viewImmigrantsBtnText));
			b.Button(screen.viewColonySummaryBtn, () => (string)TELEPAD.SUMMARY_TITLE)
				.WithValue(() => Badge(screen.newAchievementsEarned, STRINGS.ONIACCESS.TELEPAD.NEW_ACHIEVEMENTS));
			b.Button(screen.openRolesScreenButton, () => (string)TELEPAD.SKILLS_BUTTON)
				.WithValue(() => Badge(screen.skillPointsAvailable, STRINGS.ONIACCESS.TELEPAD.SKILL_POINTS));
			b.Button(screen.viewResearchBtn, () => (string)TELEPAD.RESEARCH_BUTTON);

			// The game refreshes each requirement's check mark and progress every frame while it shows them.
			foreach (var condition in screen.victoryAchievementWidgets) {
				var achievement = condition.Key;
				// A condition with no requirement the screen can show has no rows.
				if (condition.Value.Count == 0) continue;
				var container = condition.Value.Values.First().transform.parent;
				if (!container.gameObject.activeInHierarchy) continue;
				var title = container.GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
				var header = GraphNodes.Group(() => Spoken.Text(title));
				header.Target = container;
				b.BeginGroup(ControlId.Referenced(achievement, ("victory condition", achievement.Id)), header);
				foreach (var requirement in condition.Value) {
					var row = requirement.Value;
					if (!row.activeInHierarchy) continue;
					var references = row.GetComponent<HierarchyReferences>();
					var label = references.GetReference<LocText>("Label");
					var check = references.GetReference<Image>("Check");
					var tooltip = row.GetComponent<ToolTip>();
					var node = GraphNodes.Text(() => Spoken.Text(label))
						.WithValue(() => check.enabled
							? (string)STRINGS.ONIACCESS.STATES.CONDITION_MET
							: (string)STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET)
						.WithTooltip(() => Spoken.Tooltip(tooltip));
					node.Target = row.transform;
					b.AddItem(ControlId.ForObject(requirement.Key), node);
				}
				b.EndGroup();
			}
		}

		private static string Badge(Image badge, LocString words) => badge.gameObject.activeSelf ? (string)words : null;
	}
}

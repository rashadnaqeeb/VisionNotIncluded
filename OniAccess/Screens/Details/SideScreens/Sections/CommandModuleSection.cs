using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CommandModuleSideScreen</c> (the base game Command Capsule): each
	/// launch condition the game shows, "message, met", "warning" or "not met",
	/// with its tooltip, then the button that opens the starmap.
	///
	/// The game shows a check mark only for a condition that is ready, so the
	/// state is read from the condition, which tells a warning apart. It hides
	/// a condition whose parent condition fails; the rows it shows are the
	/// ones declared.
	/// </summary>
	internal sealed class CommandModuleSection: SideScreenSection<CommandModuleSideScreen> {
		protected override void Build(GraphBuilder b, CommandModuleSideScreen screen, GameObject target) {
			// In the game's order, which is the order of the list its rows are made from.
			foreach (var condition in screen.target.GetLaunchConditionList()) {
				if (!screen.conditionTable.TryGetValue(condition, out var row) || !row.activeInHierarchy) continue;
				var c = condition;
				var node = GraphNodes.Text(() => c.GetStatusMessage(c.EvaluateCondition()))
					.WithValue(() => State(c.EvaluateCondition()))
					.WithTooltip(() => Spoken.CleanTooltip(c.GetStatusTooltip(c.EvaluateCondition())));
				node.Target = row;
				b.AddItem(ControlId.ForObject(c), node);
			}
			b.Button(screen.destinationButton);
			b.Button(screen.debugVictoryButton);
		}

		/// <summary>A condition's state in words: the Status tab's word for a
		/// warning, "met" and "not met" for the others.</summary>
		internal static string State(ProcessCondition.Status status) {
			switch (status) {
				case ProcessCondition.Status.Ready: return STRINGS.ONIACCESS.STATES.CONDITION_MET;
				case ProcessCondition.Status.Warning: return STRINGS.ONIACCESS.STARMAP.CHECK_WARNING;
				default: return STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET;
			}
		}
	}
}

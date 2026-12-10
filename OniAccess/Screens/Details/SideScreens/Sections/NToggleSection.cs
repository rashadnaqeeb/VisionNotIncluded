using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>NToggleSideScreen</c>: one line per option, "name, selected" for the
	/// option in force and "name, queued" for one waiting for a duplicant, then
	/// the target's description. Enter clicks the option's toggle. Nothing in
	/// the game implements <c>INToggleSideScreenControl</c>, so only a Workshop
	/// mod shows this screen.
	///
	/// The game shows the two states as the toggle's picture, steady or
	/// throbbing, so the state is read from the target with the game's own test.
	/// </summary>
	internal sealed class NToggleSection: SideScreenSection<NToggleSideScreen> {
		protected override void Build(GraphBuilder b, NToggleSideScreen screen, GameObject target) {
			// The game keeps a toggle per index and hides the ones past the options.
			for (int i = 0; i < screen.buttonList.Count; i++) {
				int index = i;
				var toggle = screen.buttonList[i];
				b.Add(toggle, () => QueuedChoice(toggle,
					() => State(screen.target.SelectedOption == index, screen.target.QueuedOption == index)));
			}
			b.Line(screen.description);
		}

		/// <summary>What the game shows for one option of a choice that waits for a
		/// duplicant: selected when it is both in force and asked for, queued when
		/// it is only asked for, and nothing otherwise (an option in force while
		/// another is asked for shows as off).</summary>
		internal static string State(bool inForce, bool asked) {
			if (!asked) return null;
			return inForce ? (string)STRINGS.ONIACCESS.STATES.SELECTED : (string)STRINGS.ONIACCESS.STATES.QUEUED;
		}

		/// <summary>One option of such a choice over its toggle: "name, state",
		/// with the new state said after Enter. The door screen uses it too.</summary>
		internal static NodeVtable QueuedChoice(KToggle toggle, Func<string> state) {
			var node = ControlNodes.Choice(toggle, () => false).WithValue(state);
			node.StateText = state;
			return node;
		}
	}
}

using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>DoorToggleSideScreen</c> (every door: Pneumatic, Manual Airlock,
	/// Mechanized Airlock, Bunker Door and the rest): one line each for Open,
	/// Auto and Lock, "selected" on the state in force and "queued" on one
	/// waiting for a duplicant, then the game's description of the door's state.
	/// Enter clicks the state's toggle, which queues the change.
	///
	/// The game marks the asked-for state with the toggle's picture, throbbing
	/// while it waits, so the state is read from the door with the game's own
	/// test (<see cref="NToggleSection.State"/>). Auto is hidden on a door that
	/// does not allow it, all three on the internal doors of points of interest
	/// (the description says why), and the whole content on a sealed door; the
	/// lines follow the game.
	/// </summary>
	internal sealed class DoorToggleSection: SideScreenSection<DoorToggleSideScreen> {
		protected override void Build(GraphBuilder b, DoorToggleSideScreen screen, GameObject target) {
			// The game drops its target when it hides the screen, before the lines go.
			var door = screen.target;
			Option(b, door, screen.openButton, Door.ControlState.Opened);
			Option(b, door, screen.autoButton, Door.ControlState.Auto);
			Option(b, door, screen.closeButton, Door.ControlState.Locked);
			b.Line(screen.description);
		}

		private static void Option(GraphBuilder b, Door door, KToggle toggle, Door.ControlState state) {
			b.Add(toggle, () => NToggleSection.QueuedChoice(toggle,
				() => NToggleSection.State(door.CurrentState == state, door.RequestedState == state)));
		}
	}
}

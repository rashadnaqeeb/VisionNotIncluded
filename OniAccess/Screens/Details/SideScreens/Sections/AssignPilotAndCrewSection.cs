using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AssignPilotAndCrewSideScreen</c> (a Spacefarer or Robo-Pilot module, the
	/// Rocket Control Station): the assigned pilot, then the button that opens
	/// the crew assignment. Without a Spacefarer module the button is unavailable
	/// and its tooltip says why.
	///
	/// When a rocket has both a duplicant pilot and a Robo-Pilot module, the game
	/// shows the Robo-Pilot copilot only as a picture beside the pilot's name.
	/// </summary>
	internal sealed class AssignPilotAndCrewSection: SideScreenSection<AssignPilotAndCrewSideScreen> {
		// The prefab's title key has no string; the game's title for the screen.
		protected override string Title(AssignPilotAndCrewSideScreen screen) => STRINGS.UI.UISIDESCREENS.PILOT_AND_CREW_SIDESCREEN.TITLE;

		protected override void Build(GraphBuilder b, AssignPilotAndCrewSideScreen screen, GameObject target) {
			b.Add(screen.infoLabel, () => {
				var node = GraphNodes.Text(() => Pilot(screen));
				node.Target = screen.infoLabel;
				return node;
			});
			b.Button(screen.editCrewButton).WithTooltip(() => Spoken.Tooltip(screen.editCrewTooltip));
		}

		private static string Pilot(AssignPilotAndCrewSideScreen screen) {
			string pilot = Spoken.Text(screen.infoLabel);
			return screen.copilotImage.gameObject.activeSelf
				? pilot + ", " + STRINGS.ONIACCESS.SIDESCREENS.COPILOT_ROBO
				: pilot;
		}
	}
}

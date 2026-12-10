using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>SummonCrewSideScreen</c> (a Spacefarer or Robo-Pilot module, the Rocket
	/// Control Station): the crew state (no crew, public access, crew boarded so
	/// far, all aboard) with its tooltip, then the button that summons the crew or
	/// cancels the summons. The game relabels the button on a press, and the line
	/// speaks the new text.
	/// </summary>
	internal sealed class SummonCrewSection: SideScreenSection<SummonCrewSideScreen> {
		// The prefab's title key has no string; the game's title for the screen.
		protected override string Title(SummonCrewSideScreen screen) => STRINGS.UI.UISIDESCREENS.SUMMON_CREW_SIDESCREEN.TITLE;

		protected override void Build(GraphBuilder b, SummonCrewSideScreen screen, GameObject target) {
			b.Line(screen.infoLabel).WithTooltip(() => Spoken.Tooltip(screen.infoLabelTooltip));
			b.Button(screen.button, () => Spoken.Text(screen.buttonLabel))
				.WithTooltip(() => Spoken.Tooltip(screen.buttonTooltip))
				.LiveLabel();
		}
	}
}

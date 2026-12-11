using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using DESTINATION = STRINGS.UI.UISIDESCREENS.CLUSTERDESTINATIONSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ClusterDestinationSideScreen</c> (a Spacefarer or Robo-Pilot module, the
	/// Rocket Control Station, the Interplanetary Launcher, the Meteor Blaster):
	/// the destination, Change destination (the game's cluster map pick), Clear
	/// destination; for a rocket also the landing site, as the game's dropdown of
	/// pads (one the rocket can never land on is unavailable, with the game's
	/// reason), the flight plan and its button.
	///
	/// The landing site's line is the game's "Landing Site: pad" text, so the
	/// dropdown's own chosen entry, the same pad, is not said after it. The game
	/// rewrites these texts on show and when the destination changes.
	/// </summary>
	internal sealed class ClusterDestinationSection: SideScreenSection<ClusterDestinationSideScreen> {
		protected override void Build(GraphBuilder b, ClusterDestinationSideScreen screen, GameObject target) {
			b.Line(screen.destinationInfoLabel);
			b.Button(screen.changeDestinationButton,
				() => ControlNodes.NameOf(screen.changeDestinationButton, () => DESTINATION.CHANGE_DESTINATION_BUTTON))
				.WithTooltip(() => Spoken.Tooltip(screen.changeDestinationButtonTooltip));
			b.Button(screen.clearDestinationButton,
				() => ControlNodes.NameOf(screen.clearDestinationButton, () => DESTINATION.CLEAR_DESTINATION_BUTTON));
			b.DropDown(screen.launchPadDropDown, () => Spoken.Text(screen.landingPlatformInfoLabel), value: () => null);
			b.Line(screen.roundTripInfoLabel);
			b.Button(screen.repeatButton, () => Spoken.Text(screen.roundTripButtonLabel))
				.WithTooltip(() => Spoken.Tooltip(screen.roundtripButtonTooltip))
				.LiveLabel();
		}
	}
}

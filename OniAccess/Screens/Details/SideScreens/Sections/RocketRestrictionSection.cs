using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using RESTRICTION = STRINGS.UI.UISIDESCREENS.ROCKETRESTRICTIONSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RocketRestrictionSideScreen</c> (the Rocket Control Station): the
	/// interior building restrictions as one picker, None or Grounded, with the
	/// chosen option's tooltip; Left and Right click the other option's toggle.
	///
	/// With a logic wire on the station the game hides both toggles and shows
	/// only that automation controls it, which is a line of the game's text in
	/// their place.
	/// </summary>
	internal sealed class RocketRestrictionSection: SideScreenSection<RocketRestrictionSideScreen> {
		protected override void Build(GraphBuilder b, RocketRestrictionSideScreen screen, GameObject target) {
			// The game drops its target when it hides the screen, before the line goes.
			var station = screen.controlStation;
			b.Picker(() => RESTRICTION.BUILDING_RESTRICTIONS_LABEL,
				new Component[] { screen.unrestrictedButton, screen.spaceRestrictedButton },
				() => station.RestrictWhenGrounded ? 1 : 0);
			// The game's words for this state are its strings, not a text in the panel.
			b.Add(screen.automationControlled.transform, () => GraphNodes.Text(() => RESTRICTION.AUTOMATION)
				.WithTooltip(() => Spoken.CleanTooltip(RESTRICTION.AUTOMATION_TOOLTIP)));
		}
	}
}

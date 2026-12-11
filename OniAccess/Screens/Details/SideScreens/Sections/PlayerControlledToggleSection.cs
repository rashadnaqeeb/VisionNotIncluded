using HarmonyLib;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>PlayerControlledToggleSideScreen</c> (Switch, Signal Switch, and the
	/// Power Shutoff while no automation wire reaches it): the switch, named by
	/// the screen's title, since its button is a picture with no text.
	///
	/// A click switches it at once while the game runs; while paused it only
	/// requests the switch (or cancels a request), which applies on the next
	/// tick. The state spoken is what the switch will be once a pending
	/// request applies, which is what the game's picture shows, and while a
	/// request waits, the game's status for it after the state.
	/// </summary>
	internal sealed class PlayerControlledToggleSection: SideScreenSection<PlayerControlledToggleSideScreen> {
		protected override void Build(GraphBuilder b, PlayerControlledToggleSideScreen screen, GameObject target) {
			var button = screen.toggleButton;
			b.Add(button, () => {
				var node = GraphNodes.Switch(() => screen.GetTitle(),
					() => State(screen.target.ToggleRequested ^ screen.target.ToggledOn(), screen.target.ToggleRequested),
					() => Press.Click(button), () => Press.Enabled(button))
					.WithTooltip(() => Spoken.Tooltip(button));
				node.Target = button;
				return node;
			});
		}

		/// <summary>"on" or "off" as the switch will be, then, while a request
		/// made while paused waits, the game's status for it.</summary>
		internal static string State(bool willBeOn, bool pending) {
			string state = Spoken.OnOff(willBeOn);
			return pending ? state + ", " + STRINGS.BUILDING.STATUSITEMS.PLAYERCONTROLLEDTOGGLESIDESCREEN.NAME : state;
		}
	}

	// The screen polls Return itself every frame and switches. The mod's Enter
	// presses the button too, and the switch would go over and back.
	[HarmonyPatch(typeof(PlayerControlledToggleSideScreen), nameof(PlayerControlledToggleSideScreen.RenderEveryTick))]
	internal static class PlayerControlledToggleSideScreen_RenderEveryTick_Patch {
		private static bool Prefix() => !ModToggle.IsEnabled;
	}
}

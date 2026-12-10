using HarmonyLib;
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
	/// tick. Either way the state spoken is what the switch will be once a
	/// pending request applies, which is what the game's picture shows.
	/// </summary>
	internal sealed class PlayerControlledToggleSection: SideScreenSection<PlayerControlledToggleSideScreen> {
		protected override void Build(GraphBuilder b, PlayerControlledToggleSideScreen screen, GameObject target) {
			b.Toggle(screen.toggleButton, () => screen.target.ToggleRequested ^ screen.target.ToggledOn(), () => screen.GetTitle());
		}
	}

	// The screen polls Return itself every frame and switches; with the mod's
	// Enter pressing the button too, the switch went over and back.
	[HarmonyPatch(typeof(PlayerControlledToggleSideScreen), nameof(PlayerControlledToggleSideScreen.RenderEveryTick))]
	internal static class PlayerControlledToggleSideScreen_RenderEveryTick_Patch {
		private static bool Prefix() => !ModToggle.IsEnabled;
	}
}

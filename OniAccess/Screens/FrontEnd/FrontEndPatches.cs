using HarmonyLib;
using OniAccess.Util;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// A fix to the game: a menu that hid itself for a dialog of its own shows
	/// itself again when the dialog closes, and when the menu has gone first
	/// (the dialog's close arrives after the menu was destroyed) its panel is
	/// gone and the game's <c>Unhide</c> throws. There is nothing left to show.
	/// </summary>
	[HarmonyPatch(typeof(KModalButtonMenu), nameof(KModalButtonMenu.Unhide))]
	internal static class KModalButtonMenu_Unhide_Patch {
		private static bool Prefix(KModalButtonMenu __instance) {
			if (__instance.panelRoot != null) return true;
			Log.Warn("KModalButtonMenu.Unhide skipped on " + __instance.GetType().Name + ": its panel is gone, the menu was destroyed before its dialog closed");
			return false;
		}
	}
}

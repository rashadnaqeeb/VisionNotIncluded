using HarmonyLib;

namespace OniAccess.Events.Colony {
	/// <summary>
	/// "Saved", once the game has finished writing a save. This overload is the
	/// one manual saves and autosaves both go through.
	///
	/// Game.OnDestroy is intentionally NOT patched for anything. It fires during
	/// scene transitions (loading a save), not just on application quit. A
	/// previous patch shut speech down there, which killed all speech after
	/// loading a save.
	/// </summary>
	[HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), typeof(string), typeof(bool), typeof(bool))]
	internal static class SaveLoader_Save_Patch {
		private static void Postfix() {
			EventDispatcher.Raise(GameEvents.Saved, STRINGS.ONIACCESS.GAME_STATE.SAVED);
		}
	}
}

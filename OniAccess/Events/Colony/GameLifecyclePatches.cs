using HarmonyLib;

namespace OniAccess.Events.Colony {
	/// <summary>
	/// "Saved", once the game has finished writing a save. This overload is the
	/// one manual saves and autosaves both go through. A save of the player's
	/// (the pause menu's Save, Quit with save, Save As) answers their key: it is
	/// spoken at once, also before the game has run after a load, and is not
	/// held in the batch a scene swap clears. An autosave is the game's doing
	/// and queues.
	///
	/// Game.OnDestroy is intentionally NOT patched for anything. It fires during
	/// scene transitions (loading a save), not just on application quit. A
	/// previous patch shut speech down there, which killed all speech after
	/// loading a save.
	/// </summary>
	[HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), typeof(string), typeof(bool), typeof(bool))]
	internal static class SaveLoader_Save_Patch {
		private static void Postfix(bool isAutoSave) => SaveAnnouncement.Saved(isAutoSave);
	}

	/// <summary>"Saved": an answer to the player's key, or the game's own autosave.</summary>
	public static class SaveAnnouncement {
		public static void Saved(bool isAutoSave) {
			if (isAutoSave) EventDispatcher.Raise(GameEvents.Saved, STRINGS.ONIACCESS.GAME_STATE.SAVED);
			else EventDispatcher.RaiseAsAnswer(GameEvents.Saved, STRINGS.ONIACCESS.GAME_STATE.SAVED);
		}
	}
}

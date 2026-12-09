using HarmonyLib;
using OniAccess.Speech;

namespace OniAccess {
	/// <summary>
	/// The game has just loaded its language: load the mod's translation for it,
	/// then say that the mod is running. This is the first line a player hears,
	/// at the main menu.
	/// </summary>
	[HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
	internal static class Localization_Initialize_Patch {
		private static void Postfix() {
			TranslationLoader.Apply();
			Tts.Speak(string.Format(STRINGS.ONIACCESS.SPEECH.MOD_LOADED, Mod.Version), SpeechKind.Event);
		}
	}
}

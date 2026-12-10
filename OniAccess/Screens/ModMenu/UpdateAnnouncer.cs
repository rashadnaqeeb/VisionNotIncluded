using OniAccess.Screens.FrontEnd;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// Speaks the launch update check's result once, queued a few seconds after
	/// the main menu first has the focus, so the menu's own lines come first and
	/// a dialog the game opens over it at boot is read through before the wait
	/// starts. While the mod is switched off the line waits.
	/// </summary>
	internal static class UpdateAnnouncer {
		private const float DelaySeconds = 3f;

		private static float _menuReachedAt = -1f;
		private static bool _done = true;

		/// <summary>Wait for the main menu and the check's result.</summary>
		public static void Arm() {
			_done = false;
			_menuReachedAt = -1f;
		}

		public static void Reset() {
			_done = true;
			_menuReachedAt = -1f;
		}

		public static void Tick() {
			if (_done) return;
			if (_menuReachedAt < 0f) {
				if (ScreenManager.Focused is MainMenuScreen) _menuReachedAt = Time.unscaledTime;
				return;
			}
			if (Time.unscaledTime - _menuReachedAt < DelaySeconds || !ModToggle.IsEnabled) return;
			// Read Finished before taking the result: a check that finished after
			// TakeUpdate looked would otherwise be mistaken for a quiet one.
			bool finished = UpdateCheck.Finished;
			if (UpdateCheck.TakeUpdate()) {
				Tts.Speak(STRINGS.ONIACCESS.SPEECH.MOD_OUT_OF_DATE, SpeechKind.Event);
				Reset();
			} else if (finished) {
				Reset();
			}
		}
	}
}

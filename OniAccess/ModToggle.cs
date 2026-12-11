namespace OniAccess {
	/// <summary>
	/// The mod's on and off switch (Ctrl+Shift+F12, registered in
	/// <see cref="CoreInput"/> in the one category that is live while the mod is
	/// off). Off is a full stop: no speech, no screens, every key passes to the
	/// game. "Off" is spoken before the stop and "on" after the start; turning on
	/// reads no state, the screen manager's next frame finds what is showing.
	/// </summary>
	public static class ModToggle {
		public static bool IsEnabled { get; private set; } = true;

		/// <summary>How many times the mod has been switched back on. Code that does
		/// not run while the mod is off compares it to learn that it was off.</summary>
		public static int TimesSwitchedOn { get; private set; }

		/// <summary>Whether the mod stands aside: switched off, or the game's crash
		/// dialog is up (read by the host). Nothing of the mod reads a screen, takes
		/// a key, speaks an event, holds the mouse or ticks the map then.</summary>
		public static bool StandsAside => !IsEnabled || Mod.CrashDialogUp;

		public static void Toggle() {
			if (IsEnabled) {
				Speech.Tts.Speak(STRINGS.ONIACCESS.SPEECH.MOD_OFF, Speech.SpeechKind.KeyAnswer);
				Speech.SpeechManager.Flush(); // spoken now: nothing is flushed while off
				IsEnabled = false;
			} else {
				IsEnabled = true;
				TimesSwitchedOn++;
				// What happened while the mod was off is not announced now.
				Util.LoadGate.Reset();
				Speech.Tts.Speak(STRINGS.ONIACCESS.SPEECH.MOD_ON, Speech.SpeechKind.KeyAnswer);
			}
		}

		/// <summary>Back on, for a module that starts afresh.</summary>
		internal static void Reset() => IsEnabled = true;
	}
}

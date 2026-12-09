namespace OniAccess.Events {
	/// <summary>
	/// The events area's entry points, called from <see cref="ModuleMain"/>. Events and their
	/// switches register in <see cref="RegisterSettings"/>, the history's keys in
	/// <see cref="RegisterInput"/>. The core itself needs the dispatcher started, ticked and undone.
	/// </summary>
	internal static class EventsRegistration {
		public static void RegisterInput() { }

		/// <summary>Every event and its switch. Before the saved settings load.</summary>
		public static void RegisterSettings() {
			EventRegistry.Settings = new EventSettings();
		}

		public static void RegisterScreens() { }

		/// <summary>After the saved settings have loaded: the dispatcher and the history.</summary>
		public static void Start() {
			EventDispatcher.Now = () => UnityEngine.Time.unscaledTimeAsDouble;
			EventDispatcher.Speak = text => Speech.Tts.Speak(text, Speech.SpeechKind.Event);
			EventDispatcher.Answer = text => Speech.Tts.Speak(text, Speech.SpeechKind.KeyAnswer);
			// True while the mod is off, and from a scene load until the game has
			// run for a second: the
			// dispatcher drops what is raised and empties the history while it holds.
			EventDispatcher.Loading = () => !ModToggle.IsEnabled || !Util.LoadGate.IsReady;
			EventDispatcher.Start();
		}

		public static void Tick() => EventDispatcher.Tick();

		public static void Dispose() {
			EventDispatcher.Dispose();
			EventRegistry.Clear();
		}
	}
}

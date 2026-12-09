namespace OniAccess.Speech {
	/// <summary>
	/// Stand-in until the speech layer lands: lines are recorded for the dev
	/// server and nothing is spoken.
	/// </summary>
	public static class SpeechManager {
		public static void Output(string text, SpeechKind kind) {
#if DEBUG
			Dev.DevServer.Instance.TapSpeech(text);
#endif
		}

		public static void Silence() { }

		public static void Flush() { }
	}
}

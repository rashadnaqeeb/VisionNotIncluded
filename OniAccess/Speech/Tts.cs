namespace OniAccess.Speech {
	/// <summary>What a spoken line is. The caller says which kind it is; the
	/// speech manager alone decides how it is spoken.</summary>
	public enum SpeechKind {
		/// <summary>Answers a key the player just pressed: a focus move, a cursor
		/// move, the result of a command. The only kind that cuts off what is
		/// being spoken.</summary>
		KeyAnswer,
		/// <summary>A screen that opened or closed, and what focus landed on
		/// there. It answers the key that opened it when the player pressed a key
		/// or clicked just before, and then cuts off what is being spoken, as a key
		/// answer does; a screen the game opens on its own is queued.</summary>
		ScreenChange,
		/// <summary>A value that changed under the focus. Queued.</summary>
		LiveChange,
		/// <summary>Something the game did: a notification, an alert, an event.
		/// Queued.</summary>
		Event,
	}

	/// <summary>
	/// The call-site facade over the speech layer (<see cref="SpeechManager"/>).
	/// Everything a frame says is spoken as one utterance when the frame ends.
	/// Game text is passed through as it is: the speech layer strips rich text
	/// and names icons (<see cref="TextFilter"/>), records the line for the dev
	/// server and for line review, and honours mute.
	/// </summary>
	public static class Tts {
		public static void Speak(string text, SpeechKind kind) {
			if (string.IsNullOrEmpty(text)) return;
			if (kind == SpeechKind.KeyAnswer) KeyAnswers++;
			SpeechManager.Output(text, kind);
		}

		/// <summary>How many answers to a key have been spoken. It only grows; two
		/// readings that differ mean a key was answered in between.</summary>
		public static int KeyAnswers { get; private set; }

		/// <summary>Cut what is speaking and what is pending.</summary>
		public static void Stop() => SpeechManager.Silence();
	}
}

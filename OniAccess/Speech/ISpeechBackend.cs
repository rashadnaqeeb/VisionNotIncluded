namespace OniAccess.Speech {
	/// <summary>
	/// A way to speak that is not Loadstar: the direct Prism backend, the Mac
	/// system voice, the Tolk override. <see cref="SpeechManager"/> chooses
	/// between them and decides how a failure is logged; a backend only reports.
	/// </summary>
	public interface ISpeechBackend {
		/// <summary>True between a successful <see cref="Initialize"/> and <see cref="Shutdown"/>.</summary>
		bool IsAvailable { get; }

		/// <summary>What speaks, for the settings row and the log ("NVDA", "AVSpeech"). Null when unavailable.</summary>
		string Name { get; }

		/// <summary>Start. On failure everything is released and <paramref name="reason"/> says why.</summary>
		bool Initialize(out string reason);

		/// <summary>Release everything. Safe to call twice and after a failed <see cref="Initialize"/>.</summary>
		void Shutdown();

		/// <summary>Speak. Null when the line was accepted, else why it was not.</summary>
		string Say(string text, bool interrupt);

		/// <summary>Cut what is speaking and what is queued.</summary>
		void Stop();

		/// <summary>
		/// Once per frame, after the frame's line has been handed over, for
		/// backends that pace speech themselves. Most do nothing.
		/// </summary>
		void Update();
	}
}

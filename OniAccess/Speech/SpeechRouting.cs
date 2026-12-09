namespace OniAccess.Speech {
	/// <summary>What a line is spoken through.</summary>
	internal enum SpeechRoute {
		/// <summary>Nothing can speak.</summary>
		None,
		/// <summary>The Tolk override (Windows).</summary>
		Tolk,
		/// <summary>Loadstar: a screen reader it reaches through Prism, or one of its own voices.</summary>
		Loadstar,
		/// <summary>The direct Prism backend.</summary>
		Prism,
		/// <summary>The Mac system voice, rendered and played without gaps.</summary>
		MacVoice,
	}

	/// <summary>What <see cref="SpeechRouting.Choose"/> decides from, read at the moment of speaking.</summary>
	internal struct RouteFacts {
		/// <summary>The Tolk override is open.</summary>
		public bool Tolk;
		public bool IsMac;
		/// <summary>The player's choice is the system voice, not the screen reader.</summary>
		public bool SystemVoiceMode;
		public bool LoadstarOpen;
		/// <summary>Loadstar's automatic voice is a running screen reader.</summary>
		public bool LoadstarReader;
		public bool PrismOpen;
		/// <summary>The direct Prism backend holds a screen reader, not a system voice.</summary>
		public bool PrismReader;
		/// <summary>The Mac stream is open, or has not been tried yet.</summary>
		public bool MacVoiceUsable;
	}

	/// <summary>
	/// The choice between the ways to speak, as functions of plain facts so the
	/// rules can be tested without a speech library.
	/// </summary>
	internal static class SpeechRouting {
		/// <summary>
		/// THE ARRANGEMENT ON THE MAC. True: Loadstar opens Prism and speaks to
		/// Macaw itself, and a second Prism context (the direct backend) is opened
		/// only for VoiceOver, which Loadstar leaves out. Whether two Prism contexts
		/// can live in one process is not known. If they cannot, set this to false:
		/// Loadstar then opens without Prism on the Mac, and the direct backend
		/// carries both readers as version 1.8.2 did, as the only Prism context.
		/// Nothing else changes.
		/// </summary>
		public const bool MacReadersThroughLoadstar = true;

		/// <summary>Whether Loadstar loads Prism when it opens.</summary>
		public static bool LoadstarLoadsPrism(bool isMac, bool readersThroughLoadstar) => !isMac || readersThroughLoadstar;

		/// <summary>
		/// Whether the direct Prism backend should be open as the route to a screen
		/// reader on the Mac. Only while the player's choice is the screen reader and
		/// a reader it would reach is running: VoiceOver when Loadstar shows no
		/// reader of its own, or either reader when Loadstar does not carry them.
		/// </summary>
		public static bool WantPrismReader(bool isMac, bool systemVoiceMode, bool loadstarOpen, bool loadstarReader,
			bool voiceOverOn, bool macawRunning, bool readersThroughLoadstar) {
			if (!isMac || systemVoiceMode) return false;
			if (readersThroughLoadstar && loadstarOpen) return !loadstarReader && voiceOverOn;
			return voiceOverOn || macawRunning;
		}

		/// <summary>What the next line is spoken through.</summary>
		public static SpeechRoute Choose(RouteFacts f) {
			if (f.Tolk) return SpeechRoute.Tolk;
			if (f.IsMac) {
				if (!f.SystemVoiceMode) {
					if (f.LoadstarOpen && f.LoadstarReader) return SpeechRoute.Loadstar;
					if (f.PrismOpen && f.PrismReader) return SpeechRoute.Prism;
				}
				// A system voice on the Mac, chosen or because no reader runs: the gapless stream.
				if (f.MacVoiceUsable) return SpeechRoute.MacVoice;
			}
			if (f.LoadstarOpen) return SpeechRoute.Loadstar;
			if (f.PrismOpen) return SpeechRoute.Prism;
			return SpeechRoute.None;
		}

		/// <summary>Whether that route ends in a screen reader, whose user owns its
		/// voice and its stop key, and not in a system voice the mod controls.</summary>
		public static bool IsReader(SpeechRoute route, RouteFacts f) {
			switch (route) {
				case SpeechRoute.Tolk: return true;
				case SpeechRoute.Loadstar: return !f.SystemVoiceMode && f.LoadstarReader;
				case SpeechRoute.Prism: return f.PrismReader;
				default: return false;
			}
		}
	}
}

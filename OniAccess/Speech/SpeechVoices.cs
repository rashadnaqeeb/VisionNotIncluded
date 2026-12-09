using System;
using System.Globalization;

namespace OniAccess.Speech {
	/// <summary>
	/// The voice pick vocabulary: a string id over Loadstar's voice tree.
	/// <c>auto</c> is the root auto (the running screen reader, else the default
	/// synthesizer voice); <c>auto:&lt;category&gt;</c> is that category's best;
	/// <c>v:&lt;hex&gt;</c> is one voice (a screen reader or an installed
	/// synthesizer voice).
	///
	/// Loadstar's ids are hashes of fixed texts (its <c>ids.rs</c>), so a pick
	/// resolves to an id without asking the library: a voice's id is the hash of
	/// <c>voice:&lt;backend&gt;/&lt;the backend's own identifier&gt;</c>, a
	/// category's best is the hash of <c>auto:&lt;key&gt;</c>. That is what lets
	/// an AVSpeech identifier saved by version 1.8.2 become a pick, and a pick be
	/// matched back to the AVSpeech voice the Mac stream needs.
	/// </summary>
	internal static class SpeechVoices {
		public const string Auto = "auto";
		private const string CategoryPrefix = "auto:";
		private const string LeafPrefix = "v:";

		public const string Sapi5Key = "sapi5";
		public const string AvSpeechKey = "avspeech";
		public const string ClipboardKey = "clipboard";

		/// <summary>Loadstar's name for its own AVSpeech backend, the first half of a Mac voice's id.</summary>
		public const string AvSpeechBackend = "avspeech";

		public static string CategoryAuto(string categoryKey) => CategoryPrefix + categoryKey;
		public static string Leaf(ulong voiceId) => LeafPrefix + voiceId.ToString("x");

		/// <summary>The Loadstar voice id a pick names (0 is the root auto). An unknown
		/// or absent voice keeps its id: the library's own fallback walk decides what speaks.</summary>
		public static ulong Resolve(string id) {
			if (string.IsNullOrEmpty(id) || id == Auto) return 0;
			if (id.StartsWith(CategoryPrefix, StringComparison.Ordinal))
				return CategoryAutoId(id.Substring(CategoryPrefix.Length));
			if (id.StartsWith(LeafPrefix, StringComparison.Ordinal)
				&& ulong.TryParse(id.Substring(LeafPrefix.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
				return v;
			return 0;
		}

		/// <summary>Loadstar's id for the voice a backend knows as <paramref name="nativeId"/>.</summary>
		public static ulong VoiceId(string backend, string nativeId) => Hash("voice:" + backend + "/" + nativeId);

		/// <summary>The id that means "this category's best voice".</summary>
		public static ulong CategoryAutoId(string categoryKey) => Hash(CategoryPrefix + categoryKey);

		/// <summary>The id of a category itself (<c>SpeechVoice.Category</c>).</summary>
		public static ulong CategoryId(string categoryKey) => Hash("category:" + categoryKey);

		/// <summary>FNV-1a, 64-bit, over the UTF-8 bytes; 0 is reserved for the root auto and becomes 1.</summary>
		public static ulong Hash(string text) {
			ulong h = 0xcbf29ce484222325;
			foreach (byte b in System.Text.Encoding.UTF8.GetBytes(text)) {
				h ^= b;
				h *= 0x100000001b3;
			}
			return h == 0 ? 1 : h;
		}
	}
}

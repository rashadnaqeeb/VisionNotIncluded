using System;
using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>What the player wants speech routed to.</summary>
	public enum SpeechOutputMode {
		/// <summary>The running screen reader, or the system voice when none runs.</summary>
		ScreenReader,
		/// <summary>The platform's own TTS (AVSpeech on Mac, SAPI on Windows), which queues announcements.</summary>
		SystemVoice,
	}

	/// <summary>
	/// The arithmetic and the voice lookups shared by the backends that take a
	/// voice, a rate and a volume (<see cref="IVoiceControl"/>). The 0-100
	/// settings are the player-facing scale; the backends take [0.0, 1.0] and
	/// reject anything outside it. Which backend speaks is
	/// <see cref="SpeechManager"/>'s decision.
	/// </summary>
	public static class SpeechOutputSelector {
		public const int VolumeDefault = 100;

		/// <summary>The rate setting's value where the operating system gives none: the voice's own speed.</summary>
		public const int RateDefault = 50;

		/// <summary>
		/// The Prism registry id of this platform's system TTS, or BACKEND_BEST where
		/// Prism is not the way to it: on Mac the system voice is
		/// <see cref="MacSystemVoiceBackend"/>, so BEST is only reached there when
		/// that backend cannot start.
		/// </summary>
		public static ulong PlatformSystemVoice() {
			switch (Application.platform) {
				case RuntimePlatform.WindowsPlayer: return PrismBackend.BACKEND_SAPI;
				case RuntimePlatform.LinuxPlayer: return PrismBackend.BACKEND_SPEECH_DISPATCHER;
				default: return PrismBackend.BACKEND_BEST;
			}
		}

		/// <summary>
		/// Index of the voice with <paramref name="identifier"/>, else of the voice
		/// named <paramref name="name"/> in <paramref name="language"/>, or -1. An
		/// empty identifier skips the first pass (Prism has none); an empty language
		/// takes the first voice of that name. Voices are stored this way because
		/// indices shift whenever the OS voice list changes, and macOS offers one
		/// name in many languages.
		/// </summary>
		public static int FindVoice(IVoiceControl backend, string identifier, string name, string language) {
			int count = backend.VoiceCount;
			if (!string.IsNullOrEmpty(identifier))
				for (int i = 0; i < count; i++)
					if (backend.GetVoiceIdentifier(i) == identifier) return i;
			if (string.IsNullOrEmpty(name)) return -1;
			for (int i = 0; i < count; i++) {
				if (backend.GetVoiceName(i) != name) continue;
				if (string.IsNullOrEmpty(language) || backend.GetVoiceLanguage(i) == language) return i;
			}
			return -1;
		}

		/// <summary>
		/// Index of the voice a pick names: the one whose own identifier hashes to
		/// the pick's Loadstar id (<see cref="SpeechVoices.VoiceId"/>), or -1. Only a
		/// backend with identifiers can answer.
		/// </summary>
		public static int FindVoiceByPick(IVoiceControl backend, string loadstarBackend, string pick) {
			ulong id = SpeechVoices.Resolve(pick);
			if (id == 0) return -1;
			int count = backend.VoiceCount;
			for (int i = 0; i < count; i++) {
				string identifier = backend.GetVoiceIdentifier(i);
				if (identifier != null && SpeechVoices.VoiceId(loadstarBackend, identifier) == id) return i;
			}
			return -1;
		}

		/// <summary>
		/// Primary language subtag of a game language code ("en", "ru_klei") or a voice
		/// language tag ("en-US", "zh_CN"), lowercased. Null or empty gives "".
		/// </summary>
		public static string PrimaryLanguage(string tag) {
			if (string.IsNullOrEmpty(tag)) return "";
			int cut = tag.IndexOfAny(new[] { '-', '_' });
			return (cut > 0 ? tag.Substring(0, cut) : tag).ToLowerInvariant();
		}

		/// <summary>
		/// The entries of <paramref name="voices"/> that speak <paramref name="languageCode"/>,
		/// compared by primary subtag so "en" takes en-US, en-GB, and en-AU alike.
		/// Every voice when the code is empty or no voice matches: a picker with no
		/// rows would be a dead end.
		/// </summary>
		public static List<VoiceOffer> VoicesForLanguage(List<VoiceOffer> voices, string languageCode) {
			string wanted = PrimaryLanguage(languageCode);
			if (wanted.Length == 0) return voices;
			var matching = voices.FindAll(v => PrimaryLanguage(v.Language) == wanted);
			return matching.Count > 0 ? matching : voices;
		}

		/// <summary>Spoken form of a voice: its name, then its language when known.</summary>
		public static string VoiceLabel(string name, string language) =>
			string.IsNullOrEmpty(language) ? name : name + ", " + language;

		/// <summary>Map a 0-100 setting onto the backend's [0.0, 1.0], clamping out-of-range config values.</summary>
		public static float ToUnit(int percent) {
			return Math.Max(0, Math.Min(100, percent)) / 100f;
		}

		/// <summary>
		/// Map a backend [0.0, 1.0] value onto the 0-100 slider, rounding to the nearest
		/// step (0.9f times 100 is 89.999 in float). A failed read (negative) shows as 0.
		/// </summary>
		public static int ToPercent(float unit) {
			return (int)Math.Round(Math.Max(0f, Math.Min(1f, unit)) * 100f);
		}
	}

	/// <summary>
	/// One system voice a voice list can offer: what to save when the player
	/// keeps it, and what to say for it.
	/// </summary>
	public sealed class VoiceOffer {
		/// <summary>The pick to save (<c>v:&lt;hex&gt;</c>), or empty where the
		/// backend in use has no lasting id for a voice and the name stands in.</summary>
		public string Pick { get; }
		public string Name { get; }
		/// <summary>BCP 47 where known, else empty.</summary>
		public string Language { get; }

		public VoiceOffer(string pick, string name, string language) {
			Pick = pick ?? "";
			Name = name ?? "";
			Language = language ?? "";
		}

		/// <summary>The spoken row: the name, then the language when known.</summary>
		public string Label => SpeechOutputSelector.VoiceLabel(Name, Language);
	}
}

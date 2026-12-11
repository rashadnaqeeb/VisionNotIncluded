using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.Settings;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>
	/// The one place every line comes in through and that decides whether it
	/// interrupts. What speaks it is the <see cref="Speaker"/>'s business.
	///
	/// Every line comes in through <see cref="Output"/> with its kind. Only a
	/// line that answers a key the player just pressed interrupts
	/// (<see cref="SpeechKind.KeyAnswer"/>); everything else queues. What one
	/// frame says is joined and spoken as one utterance by <see cref="Flush"/>,
	/// which the module calls last in every frame.
	/// </summary>
	public static class SpeechManager {
		/// <summary>How version 1.8.2 spoke, on the first run of the new settings;
		/// null otherwise. Set before <see cref="RegisterSettings"/>, which takes it over.</summary>
		public static LegacyImport.SpeechValues Imported { get; set; }

		/// <summary>The Speech settings. Null until <see cref="RegisterSettings"/> runs.</summary>
		public static SpeechConfig Default { get; private set; }

		// Null until Initialize, and again after Shutdown.
		private static Speaker _speaker;
		private static readonly SpeechBatch _batch = new SpeechBatch();
		private static bool _fallbackTold; // told once; not again after a restart of speech in this module

		/// <summary>Tests replace the way out, to hear what would be spoken without a speech library.</summary>
		internal static Action<string, bool> SendOverride;

		internal static bool IsMac => Application.platform == RuntimePlatform.OSXPlayer;

		// ---- lifecycle ----

		/// <summary>Reads the operating system's speech rate. A seam: the offline
		/// tests have no operating system voice to ask.</summary>
		internal static Func<int> ReadSystemRate = SystemSpeechRate.Read;

		/// <summary>
		/// Build the Speech settings and take over version 1.8.2's choices when
		/// <see cref="Imported"/> holds them. Before the saved settings load.
		/// </summary>
		public static void RegisterSettings() {
			// The Tolk override has nothing to switch.
			var speech = new CategorySetting("speech", STRINGS.ONIACCESS.CONFIG.SECTION_SPEECH) {
				VisibleWhen = () => !Mod.UseTolk,
			};
			ModSettings.Root.Add(speech);
			Default = new SpeechConfig(speech, ReadSystemRate());
			if (Imported != null) Default.Import(Imported);
			Imported = null;
		}

		/// <summary>Open what speaks. After the saved settings have loaded, so the
		/// saved voice applies from the first word. Safe to call again.</summary>
		public static void Initialize() {
			if (_speaker != null) return;
			_speaker = new Speaker(Default);
			_speaker.Open();
			// The player finds out that the fallback speaks, through the fallback, once.
			if (_speaker.FellBack && !_fallbackTold) {
				_fallbackTold = true;
				Output(STRINGS.ONIACCESS.SPEECH.FALLBACK_PRISM, SpeechKind.Event);
			}
			Log.Info("Speech: " + Describe().Replace("\n", "; "));
		}

		/// <summary>Release every native handle (the module's Dispose). Safe to call
		/// twice; <see cref="Initialize"/> works again afterwards.</summary>
		public static void Shutdown() {
			if (_speaker != null) {
				try {
					Flush();
				} catch (Exception e) {
					Log.Warn("Speech: the last line could not be spoken at shutdown: " + e.Message);
				}
				_speaker.Close();
				_speaker = null;
			}
			_batch.Clear();
			Default = null;
			Imported = null;
#if DEBUG
			_wasMuted = false;
#endif
		}

		// ---- the lines ----

		/// <summary>
		/// The single way in for every line: the text is filtered
		/// (<see cref="TextFilter"/>) and kept for the frame's utterance. While the
		/// mod is switched off nothing is spoken or recorded.
		/// </summary>
		public static void Output(string text, SpeechKind kind) {
			if (!ModToggle.IsEnabled) return;
			text = TextFilter.FilterForSpeech(text);
			if (text.Length == 0) return;
			_batch.Add(text, Interrupts(kind));
		}

		/// <summary>A key the player pressed is about to be acted on: its first answer
		/// replaces the answers of a key pressed earlier in the same frame. Called by the
		/// input layer for each action it dispatches and by type-ahead for each character.</summary>
		public static void KeyPressed() => _batch.NextKey();

		/// <summary>Whether the player pressed a key or clicked a moment ago. Set by the
		/// module (the events layer knows the game's own record of it); null for never.</summary>
		public static Func<bool> PlayerJustActed;

		// Whether a screen has already answered the player's latest act. Its first line
		// may come a frame after its name, and must not cut the name off.
		private static bool _screenAnswered;

		// Only an answer to a key interrupts. A screen opening or closing is one when
		// the player has just acted: it is what the key did. Once per act: the
		// screen's later lines follow its name.
		private static bool Interrupts(SpeechKind kind) {
			if (kind == SpeechKind.KeyAnswer) {
				_screenAnswered = false;
				return true;
			}
			if (kind != SpeechKind.ScreenChange || _screenAnswered) return false;
			if (PlayerJustActed == null || !PlayerJustActed()) return false;
			_screenAnswered = true;
			return true;
		}

		/// <summary>Speak what this frame has said, as one utterance. Last in every
		/// frame. Lines said before <see cref="Initialize"/> wait for it. In a Debug
		/// build the utterance is recorded for the dev server exactly as it is
		/// sent, muted or not: the tester reads what the player would hear.</summary>
		public static void Flush() {
			if (_screenAnswered && (PlayerJustActed == null || !PlayerJustActed())) _screenAnswered = false;
			if (SendOverride != null) {
				if (Take(out string heard, out bool cut)) SendOverride(heard, cut);
				return;
			}
			if (_speaker == null) return;
			if (Take(out string text, out bool interrupt) && !Muted) _speaker.Say(text, interrupt);
			_speaker.EndFrame();
		}

		private static bool Take(out string text, out bool interrupt) {
			if (!_batch.Take(out text, out interrupt)) return false;
#if DEBUG
			Dev.DevServer.Instance.TapSpeech(text);
#endif
			return true;
		}

		/// <summary>Cut what is speaking and what is pending, this frame's lines included.</summary>
		public static void Silence() {
			_batch.Clear();
			StopSpeaking();
		}

		private static void StopSpeaking() {
			if (!Muted) _speaker?.Stop(); // a muted test rig never stops the player's screen reader
		}

		/// <summary>Once per frame, anywhere in it: the Control key, the Mac's
		/// screen readers, and the lines Loadstar was handed.</summary>
		public static void Tick() {
			if (_speaker == null) return;
#if DEBUG
			MuteWatch();
#endif
			if (ModToggle.IsEnabled) {
				// Control silences a system voice, as it silences a screen reader
				// (which stops itself, so only a voice the mod controls gets the call).
				// This is the one key polled outside the input layer: a modifier
				// pressed alone cannot be a registered key, and it is not taken from
				// the game, since the same key starts the mod's Ctrl combos. Only
				// what is already speaking is cut: this frame's lines may be the
				// answer to the combo it starts.
				if ((UnityEngine.Input.GetKeyDown(KeyCode.LeftControl) || UnityEngine.Input.GetKeyDown(KeyCode.RightControl))
					&& VoiceSettingsApply)
					StopSpeaking();
				_speaker.Tick();
			}
			_speaker.CheckForLostLines();
		}

		// ---- for the settings screens ----

		/// <summary>Whether a voice the mod controls is speaking, and not a screen
		/// reader: the voice, rate and volume settings do something only then.</summary>
		public static bool VoiceSettingsApply => _speaker != null && _speaker.VoiceSettingsApply;

		/// <summary>The name of what is really speaking, for the output row: the
		/// screen reader, or how the system voice is being spoken. Null when nothing speaks.</summary>
		public static string SpeakingThrough => _speaker?.Name;

		/// <summary>The system voice in use, as the voice row says it: its name, then
		/// its language. Null when it cannot be named.</summary>
		public static string CurrentVoiceLabel => _speaker?.VoiceLabel;

		/// <summary>
		/// The system voices a voice list offers: those that speak
		/// <paramref name="languageCode"/> (the game's language code), or all of
		/// them when none does or the code is empty.
		/// </summary>
		public static List<VoiceOffer> SystemVoices(string languageCode) => _speaker == null ? new List<VoiceOffer>()
			: SpeechOutputSelector.VoicesForLanguage(_speaker.SystemVoices(), languageCode);

		/// <summary>Speak in <paramref name="voice"/> from now on without saving it,
		/// so a voice list's rows are each spoken in their own voice. Null goes back
		/// to the saved voice.</summary>
		public static void PreviewVoice(VoiceOffer voice) => _speaker?.Preview(voice);

		// ---- the dev mute ----

		/// <summary>Whether the dev driver has the game and speech is kept from the
		/// player. Only a Debug build with its dev server running can be muted.</summary>
		private static bool Muted {
			get {
#if DEBUG
				return Dev.DevServer.Instance.Enabled && Dev.DevServer.Instance.DriverQuiet;
#else
				return false;
#endif
			}
		}

#if DEBUG
		private static bool _wasMuted;

		// The moment the mute goes on, cut what is already queued, so no line
		// spoken just before it is still heard after it.
		private static void MuteWatch() {
			bool muted = Muted;
			if (muted && !_wasMuted) {
				_batch.Clear();
				_speaker.Stop();
			}
			_wasMuted = muted;
		}
#endif

		// ---- diagnostics ----

		/// <summary>A plain-text account of the speech layer for the dev route and
		/// the log: what speaks and why, what is open, the voice. Not localized: it
		/// is never spoken.</summary>
		public static string Describe() {
			var sb = new StringBuilder();
			try {
				if (_speaker == null) sb.Append("speech is not open");
				else _speaker.Describe(sb);
			} catch (Exception e) {
				sb.Append("\nstate read failed: ").Append(e.Message);
			}
			sb.Append("\nmuted: ").Append(Muted ? "yes" : "no");
			return sb.ToString();
		}
	}
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Loadstar;
using Loadstar.Speech;
using OniAccess.Settings;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>
	/// Owns speech: the one place that decides whether a line interrupts, what
	/// it is spoken through, and what happens when that fails.
	///
	/// Every line comes in through <see cref="Output"/> with its kind. Only a
	/// line that answers a key the player just pressed interrupts
	/// (<see cref="SpeechKind.KeyAnswer"/>); everything else queues. What one
	/// frame says is joined and spoken as one utterance by <see cref="Flush"/>,
	/// which the module calls last in every frame.
	///
	/// What speaks (<see cref="SpeechRouting"/> holds the rules):
	/// - Loadstar, when it loads and has a voice: the running screen reader
	///   through Prism, or its own SAPI voice.
	/// - On the Mac, a system voice goes to the mod's own gapless stream
	///   (<see cref="MacSystemVoiceBackend"/>), and VoiceOver, which Loadstar
	///   leaves out, to the direct Prism backend.
	/// - The direct Prism backend alone when Loadstar cannot load, open or
	///   speak. That switch is a warning with its reason, and
	///   <see cref="Describe"/> says it.
	/// - The Tolk override on Windows, when the host found one: nothing else is
	///   touched then.
	/// No way to speak at all, and a line that was lost, are errors.
	/// </summary>
	public static class SpeechManager {
		// The sequential queue every line goes through. Loadstar always has queue 0.
		private const uint Queue = 0;

		// How long Initialize waits for Loadstar's first probe of the voice tree.
		private const int ProbeWaitMs = 2000;

		// How often the Mac is asked which screen reader runs.
		private const float ReaderProbeSeconds = 1f;

		/// <summary>How version 1.8.2 spoke, on the first run of the new settings;
		/// null otherwise. Set before <see cref="RegisterSettings"/>, which takes it over.</summary>
		public static LegacyImport.SpeechValues Imported { get; set; }

		/// <summary>The Speech settings. Null until <see cref="RegisterSettings"/> runs.</summary>
		public static SpeechConfig Default { get; private set; }

		private static bool _initialized;
		private static readonly SpeechBatch _batch = new SpeechBatch();
		private static readonly UtteranceWatch _watch = new UtteranceWatch();

		private static SpeechContext _loadstar;
		private static PrismBackend _prism;
		private static MacSystemVoiceBackend _mac;
		private static TolkBackend _tolk;

		private enum PrismUse { None, Reader, Fallback }
		private static PrismUse _prismUse;
		private static ulong _prismId;
		private static bool _prismIsReader;
		private static string _prismTried;     // the last state the direct backend was opened for, so a failure is not retried every second
		private static bool _macFailed;        // the stream could not be set up or stopped rendering

		private static string _loadstarWhy;    // why Loadstar is not in use; null while it is
		private static string _prismWhy;       // why the direct backend could not be opened, when it was wanted
		private static string _prismLastError; // the last failure of the direct backend, to open or to speak
		private static int _prismLines;        // lines handed to the direct backend since it was last opened
		private static bool _fallbackPending;  // the player is still to be told that the fallback speaks
		private static bool _fallbackTold;     // told once; not again after a restart of speech in this module
		private static SpeechRoute _lastRoute; // what the last line went through, and so what may still be speaking

		// Read from the Mac once a second while the player's choice is the screen reader.
		private static bool _voiceOverOn;
		private static bool _macawRunning;
		private static float _nextReaderProbe;

		// Worked out from the settings and thrown away when they change.
		private static int _appliedSerial = -1;
		private static VoiceOffer _preview;
		private static ulong _loadstarVoice;
		private static bool _loadstarVoiceKnown;
		private static string _voiceLabel;

		// Loadstar's automatic voice, asked again when its tree is republished.
		private static ulong _readerGeneration;
		private static bool _readerKnown;
		private static bool _autoIsReader;
		private static string _autoName;

		/// <summary>Tests replace the way out, to hear what would be spoken without a speech library.</summary>
		internal static Action<string, bool> SendOverride;

		private static bool IsMac => Application.platform == RuntimePlatform.OSXPlayer;

		// ---- lifecycle ----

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

		/// <summary>Reads the operating system's speech rate. A seam: the offline
		/// tests have no operating system voice to ask.</summary>
		internal static Func<int> ReadSystemRate = SystemRate;

		/// <summary>The operating system's speech rate, 0 to 100: what the rate setting shows and uses until the player moves it.</summary>
		private static int SystemRate() {
			if (IsMac) {
				if (!MacSpokenContent.TryGetDefaultVoice(out string identifier, out _, out _)) return SpeechOutputSelector.RateDefault;
				float rate = MacSpokenContent.DefaultVoiceRate(identifier);
				return rate < 0f ? SpeechOutputSelector.RateDefault : SpeechOutputSelector.ToPercent(rate);
			}
			if (Application.platform == RuntimePlatform.WindowsPlayer && !Mod.UseTolk) {
				try {
					return WindowsSpeechRate();
				} catch (Exception e) {
					Log.Warn("Speech: the Windows speech rate could not be read, the voice's own speed stands in: " + e.Message);
				}
			}
			return SpeechOutputSelector.RateDefault;
		}

		// The Speech control panel's rate, -10 to 10, which SAPI starts a voice at.
		// Loadstar sets a rate with every line, so the mod has to hand it this one.
		// In a method of its own: the registry types are only touched on Windows.
		private static int WindowsSpeechRate() {
			using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Speech\Voices")) {
				object value = key?.GetValue("DefaultTTSRate");
				if (!(value is int rate)) return SpeechOutputSelector.RateDefault;
				return Math.Max(0, Math.Min(100, (rate + 10) * 5));
			}
		}

		/// <summary>Open what speaks. After the saved settings have loaded, so the
		/// saved voice applies from the first word. Safe to call again.</summary>
		public static void Initialize() {
			if (_initialized) return;
			try {
				SelectBackend();
			} catch (Exception e) {
				CloseBackends();
				_prismWhy = "choosing a backend threw: " + e;
			}
			_initialized = true;
			if (SpeechRouting.Choose(Facts()) == SpeechRoute.None)
				Log.Error("Speech: nothing can speak. Loadstar: " + (_loadstarWhy ?? "open, without a voice") + ". Prism: " + (_prismWhy ?? "not tried"));
			// The player finds out that the fallback speaks, through the fallback, once.
			if (_fallbackPending && !_fallbackTold) {
				_fallbackTold = true;
				Output(STRINGS.ONIACCESS.SPEECH.FALLBACK_PRISM, SpeechKind.Event);
			}
			_fallbackPending = false;
			Log.Info("Speech: " + Describe().Replace("\n", "; "));
		}

		/// <summary>Release every native handle (the module's Dispose). Safe after a
		/// partly failed <see cref="Initialize"/> and safe to call twice;
		/// <see cref="Initialize"/> works again afterwards.</summary>
		public static void Shutdown() {
			if (_initialized) {
				try {
					Flush();
				} catch (Exception e) {
					Log.Warn("Speech: the last line could not be spoken at shutdown: " + e.Message);
				}
			}
			_initialized = false;
			_batch.Clear();
			CloseBackends();
			Default = null;
			Imported = null;
			_preview = null;
			_appliedSerial = -1;
			_nextReaderProbe = 0f;
			_voiceOverOn = _macawRunning = false;
#if DEBUG
			_wasMuted = false;
#endif
		}

		private static void CloseBackends() {
			_watch.Forget();
			var loadstar = _loadstar;
			_loadstar = null;
			if (loadstar != null) {
				try {
					loadstar.Dispose();
				} catch (Exception e) {
					Log.Warn("Speech: closing Loadstar failed: " + e.Message);
				}
			}
			ClosePrism();
			_mac?.Shutdown();
			_mac = null;
			_tolk?.Shutdown();
			_tolk = null;
			_macFailed = false;
			_loadstarWhy = _prismWhy = _prismTried = _prismLastError = null;
			_fallbackPending = false;
			_lastRoute = SpeechRoute.None;
			_readerKnown = false;
			_loadstarVoiceKnown = false;
			_voiceLabel = null;
		}

		private static void ClosePrism() {
			_prism?.Shutdown();
			_prism = null;
			_prismUse = PrismUse.None;
			_prismIsReader = false;
			_prismLines = 0;
		}

		// ---- choosing what speaks ----

		private static void SelectBackend() {
			if (Mod.UseTolk) {
				// The host loaded Tolk alone: neither Loadstar nor Prism is in the process.
				var tolk = new TolkBackend();
				if (tolk.Initialize(out string why)) _tolk = tolk;
				else _prismWhy = "the Tolk override is in place and could not start: " + why;
				_loadstarWhy = "the Tolk override is in place";
				return;
			}

			if (OpenLoadstar(out _loadstarWhy)) {
				try {
					_loadstarWhy = LoadstarCannotSpeak();
				} catch (Exception e) {
					_loadstarWhy = "Loadstar opened and could not be asked for its voices: " + e.Message;
				}
				if (_loadstarWhy != null) {
					var loadstar = _loadstar;
					_loadstar = null;
					try {
						loadstar.Dispose();
					} catch (Exception e) {
						Log.Warn("Speech: closing Loadstar failed: " + e.Message);
					}
				}
			}
			if (_loadstar == null) {
				string line = "Speech: Loadstar is not in use (" + _loadstarWhy + "); speaking through the direct Prism backend";
				// Linux has no Loadstar library: nothing went wrong there.
				if (Application.platform == RuntimePlatform.LinuxPlayer) {
					Log.Info(line);
				} else {
					Log.Warn(line);
					_fallbackPending = true;
				}
			}

			if (IsMac) ProbeReaders();
			UpdatePrism();
		}

		private static string PrismPath() {
			string file = Application.platform == RuntimePlatform.WindowsPlayer ? Path.Combine("win-x64", "prism.dll")
				: Path.Combine("osx", "libprism.dylib");
			return Path.Combine(Mod.ModDir, "native", file);
		}

		private static bool WantsPrismInLoadstar =>
			Mod.PrismLoaded && SpeechRouting.LoadstarLoadsPrism(IsMac, SpeechRouting.MacReadersThroughLoadstar);

		private static bool OpenLoadstar(out string reason) {
			reason = null;
			if (!Mod.LoadstarLoaded) {
				reason = "the host could not load the Loadstar library";
				return false;
			}
			SpeechContext ctx = null;
			try {
				var timer = System.Diagnostics.Stopwatch.StartNew();
				// Prism's full path, so nothing is left to Loadstar's own search.
				bool prism = WantsPrismInLoadstar;
				ctx = SpeechContext.Open(prism ? PrismPath() : null, prism);
				while (ctx.Generation == 0 && timer.ElapsedMilliseconds < ProbeWaitMs)
					Thread.Sleep(2);
				_loadstar = ctx;
				string version = ctx.PrismVersion;
				Log.Info("Speech: Loadstar open in " + timer.ElapsedMilliseconds + " ms"
					+ (ctx.Generation == 0 ? " (first probe not published yet)" : "")
					+ "; Prism inside it: " + (version.Length == 0 ? "not loaded" : version));
				return true;
			} catch (DllNotFoundException e) {
				reason = "the Loadstar library could not be bound: " + e.Message;
			} catch (EntryPointNotFoundException e) {
				reason = "the Loadstar library is too old (a speech export is missing): " + e.Message;
			} catch (Exception e) {
				reason = "Loadstar failed to open: " + e.Message;
			}
			_loadstar = null;
			try {
				ctx?.Dispose();
			} catch (Exception e) {
				Log.Warn("Speech: closing Loadstar after a failed open: " + e.Message);
			}
			return false;
		}

		// Null when Loadstar can be spoken through; otherwise why not.
		private static string LoadstarCannotSpeak() {
			if (WantsPrismInLoadstar && _loadstar.PrismVersion.Length == 0)
				return "Loadstar could not load Prism, so no screen reader is in its reach";
			var status = _loadstar.Resolve(Profile.Default, SpeechFeature.Speak, out ulong voice, out _, out _);
			if (status != Status.Ok) return "Loadstar has no voice that can speak (" + status + ")";
			if (_loadstar.Generation == 0) return null; // not probed yet: trust it
			var leaf = _loadstar.GetVoice(voice);
			if (leaf != null && leaf.Category == SpeechVoices.CategoryId(SpeechVoices.ClipboardKey))
				return "Loadstar's best voice is the clipboard";
			return null;
		}

		private static void ProbeReaders() {
			_voiceOverOn = MacReaders.VoiceOverOn;
			_macawRunning = MacReaders.MacawRunning;
		}

		/// <summary>
		/// Open, keep or close the direct Prism backend, by what it is wanted for
		/// right now: the route to a screen reader on the Mac (only while that
		/// reader runs, so a second Prism context exists only then), or the whole
		/// fallback when Loadstar is not in use.
		/// </summary>
		private static void UpdatePrism() {
			bool systemMode = Default != null && Default.Mode == SpeechOutputMode.SystemVoice;
			var want = PrismUse.None;
			if (_tolk == null) {
				if (IsMac) {
					if (SpeechRouting.WantPrismReader(true, systemMode, _loadstar != null, LoadstarReader(),
							_voiceOverOn, _macawRunning, SpeechRouting.MacReadersThroughLoadstar))
						want = PrismUse.Reader;
					else if (_loadstar == null && _macFailed)
						want = PrismUse.Fallback; // nothing else is left to speak the system voice
				} else if (_loadstar == null) {
					want = PrismUse.Fallback;
				}
			}
			ulong id = want == PrismUse.Fallback && systemMode ? SpeechOutputSelector.PlatformSystemVoice() : PrismBackend.BACKEND_BEST;
			if (want == PrismUse.None) {
				_prismTried = null; // wanted again later, it is tried again
				if (_prism != null) ClosePrism();
				return;
			}
			if (_prism != null && want == _prismUse && id == _prismId) return;

			ClosePrism();
			string state = want + " " + id.ToString("X") + " " + _voiceOverOn + " " + _macawRunning;
			if (state == _prismTried) return;
			_prismTried = state;

			if (!Mod.PrismLoaded) {
				_prismWhy = "the host could not load the Prism library";
			} else {
				// On a Mac the Macaw screen reader's Prism plugin joins the registry, so
				// the best backend is Macaw while it runs and VoiceOver or AVSpeech otherwise.
				var prism = new PrismBackend(id, IsMac ? PrismBackend.MacawPluginPath() : null);
				if (!prism.Initialize(out _prismWhy)) {
					// As the whole fallback, Initialize reports that nothing can speak.
				} else if (want == PrismUse.Reader && !prism.IsScreenReader) {
					_prismWhy = "Prism's best backend is " + prism.Name + ", not a screen reader";
					prism.Shutdown();
				} else {
					_prism = prism;
					_prismUse = want;
					_prismId = id;
					_prismIsReader = prism.IsScreenReader;
					_prismWhy = null;
					_appliedSerial = -1; // its voice settings are still to be applied
					return;
				}
			}
			_prismLastError = _prismWhy;
			// The player's screen reader is running and cannot be spoken through.
			if (want == PrismUse.Reader) Log.Error("Speech: the screen reader cannot be reached through Prism: " + _prismWhy);
			else if (_initialized) Log.Error("Speech: the direct Prism backend could not be opened: " + _prismWhy);
		}

		/// <summary>Whether Loadstar's automatic voice is a running screen reader.
		/// Asked of the library again only when it has republished its voice tree.</summary>
		private static bool LoadstarReader() {
			if (_loadstar == null) return false;
			ulong generation = _loadstar.Generation;
			if (!_readerKnown || generation != _readerGeneration) {
				_readerKnown = true;
				_readerGeneration = generation;
				_loadstar.Resolve(Profile.Default, SpeechFeature.Speak, out ulong voice, out _, out _);
				var leaf = voice == 0 ? null : _loadstar.GetVoice(voice);
				_autoIsReader = leaf != null && leaf.Has(SpeechFeature.ScreenReader);
				_autoName = leaf?.Name;
			}
			return _autoIsReader;
		}

		private static RouteFacts Facts() {
			return new RouteFacts {
				Tolk = _tolk != null,
				IsMac = IsMac,
				SystemVoiceMode = Default != null && Default.Mode == SpeechOutputMode.SystemVoice,
				LoadstarOpen = _loadstar != null,
				LoadstarReader = LoadstarReader(),
				PrismOpen = _prism != null,
				PrismReader = _prismIsReader,
				MacVoiceUsable = IsMac && !_macFailed,
			};
		}

		// ---- speaking ----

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
			if (!_initialized) return;
			if (Take(out string text, out bool interrupt) && !Muted) Send(text, interrupt);
			// The Mac stream collects finished renders and schedules them, after the
			// frame's line has been handed to it.
			_mac?.Update();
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

		/// <summary>Once per frame, anywhere in it: the Control key, the Mac's
		/// screen readers, and the lines Loadstar was handed.</summary>
		public static void Tick() {
			if (!_initialized) return;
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

				SyncSettings();
				if (IsMac && Time.unscaledTime >= _nextReaderProbe) {
					_nextReaderProbe = Time.unscaledTime + ReaderProbeSeconds;
					if (Default.Mode == SpeechOutputMode.ScreenReader) ProbeReaders();
					UpdatePrism();
				}
			}
			if (_loadstar != null && _watch.Count > 0) _watch.Check(_loadstar.State, LostToLoadstar);
		}

		private static void LostToLoadstar(string text) =>
			Log.Error("Speech: Loadstar accepted a line and did not speak it: \"" + text + "\"");

		private static void Send(string text, bool interrupt) {
			SyncSettings();
			// A route that turns out to be unusable is struck off and the line tried again.
			for (int attempt = 0; attempt < 3; attempt++) {
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				if (route == SpeechRoute.MacVoice && !EnsureMac()) continue;
				// What the last line went through may still be speaking it.
				if (interrupt && _lastRoute != route) StopRoute(_lastRoute);

				string error;
				try {
					switch (route) {
						case SpeechRoute.Loadstar: error = SendToLoadstar(text, interrupt, facts); break;
						case SpeechRoute.MacVoice: error = _mac.Say(text, interrupt); break;
						case SpeechRoute.Prism: error = _prism.Say(text, interrupt); break;
						case SpeechRoute.Tolk: error = _tolk.Say(text, interrupt); break;
						default: error = "nothing can speak"; break;
					}
				} catch (Exception e) {
					error = e.ToString();
				}
				if (error != null && route == SpeechRoute.MacVoice && !_mac.IsAvailable) {
					MacVoiceFailed(error);
					continue;
				}
				_lastRoute = route;
				if (route == SpeechRoute.Prism) {
					_prismLines++;
					if (error != null) _prismLastError = error;
				}
				if (error != null) Log.Error("Speech: a line was lost (" + route + ": " + error + "): \"" + text + "\"");
				return;
			}
			Log.Error("Speech: a line was lost (no way to speak was left): \"" + text + "\"");
		}

		private static string SendToLoadstar(string text, bool interrupt, RouteFacts facts) {
			var profile = Profile.Default;
			// The automatic voice while it is the player's screen reader; else the
			// system voice, so its settings apply whenever one speaks.
			profile.Voice = !facts.SystemVoiceMode && facts.LoadstarReader ? 0 : LoadstarSystemVoice();
			profile.Rate = SpeechOutputSelector.ToUnit(Default.Rate);
			profile.Volume = SpeechOutputSelector.ToUnit(Default.Volume);
			var flags = SpeakFlags.BrailleToo | (interrupt ? SpeakFlags.Interrupt : SpeakFlags.None);
			// The interrupt cancels what was handed over before: that is meant.
			if (interrupt) _watch.Forget();
			var status = _loadstar.Speak(Queue, profile, text, flags, out ulong utterance);
			if (status != Status.Ok) return "refused, " + status;
			_watch.Track(utterance, text);
			return null;
		}

		private static void StopSpeaking() {
			if (Muted || !_initialized) return; // a muted test rig never stops the player's screen reader
			StopRoute(_lastRoute);
		}

		private static void StopRoute(SpeechRoute route) {
			try {
				switch (route) {
					case SpeechRoute.Loadstar:
						if (_loadstar == null) break;
						_watch.Forget();
						_loadstar.Stop(Queue);
						_loadstar.Flush(Queue);
						break;
					case SpeechRoute.MacVoice: _mac?.Stop(); break;
					case SpeechRoute.Prism: _prism?.Stop(); break;
					case SpeechRoute.Tolk: _tolk?.Stop(); break;
				}
			} catch (Exception e) {
				Log.Error("Speech: silencing failed: " + e);
			}
		}

		// ---- the system voice and its settings ----

		// The saved voice, or the one being tried in the voice list.
		private static string VoicePick => _preview != null ? _preview.Pick : Default.VoicePick;
		private static string VoiceName => _preview != null ? _preview.Name : Default.VoiceName;
		private static string VoiceLanguage => _preview != null ? _preview.Language : Default.VoiceLanguage;
		private static bool HasVoice => _preview != null || Default.HasSavedVoice;

		/// <summary>The settings changed since they were last applied: forget what
		/// was worked out from them and push them into the backends that hold them.</summary>
		private static void SyncSettings() {
			if (Default == null || Default.Serial == _appliedSerial) return;
			_appliedSerial = Default.Serial;
			_loadstarVoiceKnown = false;
			_voiceLabel = null;
			UpdatePrism(); // the output may have changed
			if (_mac != null) ApplyVoice(_mac, SpeechVoices.AvSpeechBackend);
			if (_prism != null && !_prismIsReader) ApplyVoice(_prism, null);
		}

		/// <summary>
		/// Push the voice, rate and volume into a backend that takes them. With no
		/// voice saved, the macOS Spoken Content voice on a Mac and the backend's
		/// own elsewhere. <paramref name="loadstarBackend"/> names the Loadstar
		/// backend whose ids the backend's identifiers hash to, or is null where
		/// the backend has no identifiers and the saved name finds the voice.
		/// </summary>
		private static void ApplyVoice(IVoiceControl backend, string loadstarBackend) {
			if (HasVoice) {
				int index = loadstarBackend == null ? -1 : SpeechOutputSelector.FindVoiceByPick(backend, loadstarBackend, VoicePick);
				if (index < 0) index = SpeechOutputSelector.FindVoice(backend, null, VoiceName, VoiceLanguage);
				if (index >= 0) backend.SetVoice(index);
				else Log.Error($"Speech: the configured voice \"{VoiceName}\" ({VoiceLanguage}, {VoicePick}) is not installed, the default voice stands in");
			} else if (IsMac && MacSpokenContent.TryGetDefaultVoice(out string identifier, out string name, out string language)) {
				int index = SpeechOutputSelector.FindVoice(backend, identifier, name, language);
				if (index >= 0) backend.SetVoice(index);
				else Log.Error($"Speech: the macOS Spoken Content voice {name} ({language}) is not in the voice list, the default voice stands in");
			}
			// A rate the player never moved: on the Mac it is the Spoken Content
			// rate, which the backend does not know; elsewhere the backend already
			// starts at the system's.
			if (IsMac || !Default.RateIsSystems) backend.SetRate(SpeechOutputSelector.ToUnit(Default.Rate));
			backend.SetVolume(SpeechOutputSelector.ToUnit(Default.Volume));
		}

		private static bool EnsureMac() {
			if (_mac != null) return true;
			if (_macFailed) return false;
			var mac = new MacSystemVoiceBackend();
			if (!mac.Initialize(out string reason)) {
				MacVoiceFailed(reason);
				return false;
			}
			_mac = mac;
			ApplyVoice(_mac, SpeechVoices.AvSpeechBackend);
			return true;
		}

		private static void MacVoiceFailed(string reason) {
			_mac?.Shutdown();
			_mac = null;
			_macFailed = true;
			// The player loses the gapless voice for the session.
			Log.Error("Speech: the Mac system voice cannot be streamed, lines are spoken with pauses between them from now on: " + reason);
			UpdatePrism();
		}

		/// <summary>The Loadstar voice id of the system voice: the saved voice by its
		/// pick, else by its name and language, else the system's own.</summary>
		private static ulong LoadstarSystemVoice() {
			if (_loadstarVoiceKnown) return _loadstarVoice;
			string category = IsMac ? SpeechVoices.AvSpeechKey : SpeechVoices.Sapi5Key;
			ulong own = SpeechVoices.CategoryAutoId(category);
			if (!HasVoice) return Remember(own);
			ulong picked = SpeechVoices.Resolve(VoicePick);
			// Before the first probe nothing can be looked up: hand over the pick as it is, and ask again.
			if (_loadstar.Generation == 0) return picked != 0 ? picked : own;
			if (picked != 0) {
				var leaf = _loadstar.GetVoice(picked);
				if (leaf != null && leaf.Available) return Remember(picked);
			}
			// No pick, or a pick that names nothing now: a voice saved by version
			// 1.8.2 on Windows has only its name and language.
			foreach (var voice in LoadstarVoices(category)) {
				if (voice.Name != VoiceName) continue;
				if (VoiceLanguage.Length == 0 || voice.Language == VoiceLanguage) return Remember(voice.Id);
			}
			Log.Error($"Speech: the configured voice \"{VoiceName}\" ({VoiceLanguage}, {VoicePick}) is not installed, the system's voice stands in");
			return Remember(own);
		}

		private static ulong Remember(ulong voice) {
			_loadstarVoice = voice;
			_loadstarVoiceKnown = true;
			return voice;
		}

		private static List<SpeechVoice> LoadstarVoices(string categoryKey) {
			foreach (var category in _loadstar.GetTree())
				if (category.Key == categoryKey) return category.Voices;
			return new List<SpeechVoice>();
		}

		// ---- for the settings screens ----

		/// <summary>Whether a voice the mod controls is speaking, and not a screen
		/// reader: the voice, rate and volume settings do something only then.</summary>
		public static bool VoiceSettingsApply {
			get {
				if (!_initialized || _tolk != null) return false;
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				return route != SpeechRoute.None && !SpeechRouting.IsReader(route, facts);
			}
		}

		/// <summary>The name of what is really speaking, for the output row: the
		/// screen reader, or how the system voice is being spoken. Null when nothing speaks.</summary>
		public static string SpeakingThrough {
			get {
				if (!_initialized) return null;
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				switch (route) {
					case SpeechRoute.Tolk: return _tolk.Name;
					case SpeechRoute.Prism: return _prism.Name;
					case SpeechRoute.MacVoice: return STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_STREAMED;
					case SpeechRoute.Loadstar:
						if (SpeechRouting.IsReader(route, facts)) return _autoName;
						return IsMac ? (string)STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_AVSPEECH_QUEUE : "SAPI";
					default: return null;
				}
			}
		}

		/// <summary>The system voice in use, as the voice row says it: its name, then
		/// its language. Null when it cannot be named.</summary>
		public static string CurrentVoiceLabel {
			get {
				if (!_initialized || Default == null) return null;
				SyncSettings();
				if (_voiceLabel == null) _voiceLabel = NameVoice() ?? "";
				return _voiceLabel.Length == 0 ? null : _voiceLabel;
			}
		}

		private static string NameVoice() {
			if (HasVoice) return SpeechOutputSelector.VoiceLabel(VoiceName, VoiceLanguage);
			if (IsMac)
				return MacSpokenContent.TryGetDefaultVoice(out _, out string name, out string language)
					? SpeechOutputSelector.VoiceLabel(name, language) : null;
			if (_loadstar != null) {
				var profile = Profile.Default;
				profile.Voice = SpeechVoices.CategoryAutoId(SpeechVoices.Sapi5Key);
				_loadstar.Resolve(profile, SpeechFeature.Speak, out ulong voice, out _, out _);
				var leaf = voice == 0 ? null : _loadstar.GetVoice(voice);
				return leaf == null ? null : SpeechOutputSelector.VoiceLabel(leaf.Name, leaf.Language);
			}
			if (_prism != null && !_prismIsReader) {
				int current = _prism.CurrentVoice;
				return current < 0 ? null : SpeechOutputSelector.VoiceLabel(_prism.GetVoiceName(current), _prism.GetVoiceLanguage(current));
			}
			return null;
		}

		/// <summary>
		/// The system voices a voice list offers: those that speak
		/// <paramref name="languageCode"/> (the game's language code), or all of
		/// them when none does or the code is empty.
		/// </summary>
		public static List<VoiceOffer> SystemVoices(string languageCode) {
			var voices = new List<VoiceOffer>();
			if (!_initialized) return voices;
			if (IsMac && EnsureMac()) {
				for (int i = 0; i < _mac.VoiceCount; i++)
					voices.Add(new VoiceOffer(
						SpeechVoices.Leaf(SpeechVoices.VoiceId(SpeechVoices.AvSpeechBackend, _mac.GetVoiceIdentifier(i))),
						_mac.GetVoiceName(i), _mac.GetVoiceLanguage(i)));
			} else if (_loadstar != null) {
				foreach (var voice in LoadstarVoices(IsMac ? SpeechVoices.AvSpeechKey : SpeechVoices.Sapi5Key))
					voices.Add(new VoiceOffer(SpeechVoices.Leaf(voice.Id), voice.Name, voice.Language));
			} else if (_prism != null && !_prismIsReader) {
				int count = _prism.VoiceCount;
				for (int i = 0; i < count; i++)
					voices.Add(new VoiceOffer("", _prism.GetVoiceName(i), _prism.GetVoiceLanguage(i)));
			}
			return SpeechOutputSelector.VoicesForLanguage(voices, languageCode);
		}

		/// <summary>Speak in <paramref name="voice"/> from now on without saving it,
		/// so a voice list's rows are each spoken in their own voice. Null goes back
		/// to the saved voice.</summary>
		public static void PreviewVoice(VoiceOffer voice) {
			_preview = voice;
			_appliedSerial = -1;
		}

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
				StopRoute(_lastRoute);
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
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				sb.Append("speaking through: ").Append(route.ToString().ToLowerInvariant());
				string name = _initialized ? SpeakingThrough : null;
				if (name != null) sb.Append(" (").Append(name).Append(')');
				sb.Append("\ninitialized: ").Append(_initialized ? "yes" : "no");
				sb.Append("\noutput setting: ").Append(Default == null ? "not registered" : Default.Mode.ToString());
				sb.Append("\nloadstar: ");
				if (_loadstar == null) {
					sb.Append("not in use, ").Append(_loadstarWhy ?? "not opened").Append(_tolk == null ? "; the direct Prism backend is the fallback" : "");
				} else {
					string version = _loadstar.PrismVersion;
					sb.Append("open, tree generation ").Append(_loadstar.Generation)
						.Append(", prism inside it: ").Append(version.Length == 0 ? "not loaded" : version)
						.Append(", automatic voice: ").Append(LoadstarReader() ? _autoName + " (screen reader)" : (_autoName ?? "none"));
				}
				sb.Append("\ndirect prism: ");
				if (_prism != null) sb.Append("open as ").Append(_prismUse == PrismUse.Reader ? "the route to a screen reader" : "the fallback")
					.Append(", its backend: ").Append(_prism.Name).Append(_prismIsReader ? " (screen reader)" : " (system voice)")
					.Append(", lines handed to it: ").Append(_prismLines);
				else sb.Append("closed").Append(_prismWhy == null ? "" : ", " + _prismWhy);
				// Two Prism contexts in the process: Loadstar's own and the direct backend's.
				bool second = _prism != null && _loadstar != null && _loadstar.PrismVersion.Length > 0;
				sb.Append("\nsecond prism context: ").Append(second ? "open" : "no");
				sb.Append("\ndirect prism's last error: ").Append(_prismLastError ?? "none");
				if (facts.IsMac) {
					sb.Append("\nmac readers through loadstar: ").Append(SpeechRouting.MacReadersThroughLoadstar ? "yes" : "no")
						.Append(", voiceover: ").Append(_voiceOverOn ? "on" : "off").Append(", macaw: ").Append(_macawRunning ? "running" : "not running");
					sb.Append("\nmac stream: ").Append(_mac != null ? "open" : _macFailed ? "failed" : "not opened yet");
				}
				if (_tolk != null) sb.Append("\ntolk: open, ").Append(_tolk.Name);
				if (Default != null && _initialized)
					sb.Append("\nsystem voice: ").Append(CurrentVoiceLabel ?? "the default").Append(", rate ").Append(Default.Rate)
						.Append(Default.RateIsSystems ? " (the system's)" : "").Append(", volume ").Append(Default.Volume);
				sb.Append("\nlines awaiting loadstar: ").Append(_watch.Count);
			} catch (Exception e) {
				sb.Append("\nstate read failed: ").Append(e.Message);
			}
			sb.Append("\nmuted: ").Append(Muted ? "yes" : "no");
			return sb.ToString();
		}
	}
}

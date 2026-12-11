using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>
	/// What lines are spoken through: the ways to speak that are open, the
	/// choice between them for each line, the voice, and what happens when one
	/// fails. <see cref="SpeechManager"/> opens one and drops it on shutdown.
	///
	/// <see cref="SpeechRouting"/> holds the rules:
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
	internal sealed class Speaker {
		// How often the Mac is asked which screen reader runs.
		private const float ReaderProbeSeconds = 1f;

		private readonly SpeechConfig _config;
		private bool _opened; // opening is over

		private LoadstarBackend _loadstar;
		private string _loadstarWhy; // why Loadstar is not in use; null while it is
		private DirectPrism _prism = new DirectPrism();
		private MacSystemVoiceBackend _mac;
		private bool _macFailed; // the stream could not be set up or stopped rendering
		private TolkBackend _tolk;

		private SpeechRoute _lastRoute; // what the last line went through, and so what may still be speaking

		// Read from the Mac once a second while the player's choice is the screen reader.
		private bool _voiceOverOn;
		private bool _macawRunning;
		private float _nextReaderProbe;

		// Worked out from the settings and thrown away when they change.
		private int _appliedSerial = -1;
		private VoiceOffer _preview;
		private string _voiceLabel;

		public Speaker(SpeechConfig config) {
			_config = config;
		}

		/// <summary>Loadstar failed, and the player is to be told that the direct
		/// Prism backend stands in.</summary>
		public bool FellBack { get; private set; }

		// ---- opening and closing ----

		/// <summary>Open what speaks.</summary>
		public void Open() {
			try {
				OpenBackends();
			} catch (Exception e) {
				Close();
				_prism.Why = "choosing a backend threw: " + e;
			}
			_opened = true;
			if (SpeechRouting.Choose(Facts()) == SpeechRoute.None)
				Log.Error("Speech: nothing can speak. Loadstar: " + (_loadstarWhy ?? "open, without a voice") + ". Prism: " + (_prism.Why ?? "not tried"));
		}

		private void OpenBackends() {
			if (Mod.UseTolk) {
				// The host loaded Tolk alone: neither Loadstar nor Prism is in the process.
				var tolk = new TolkBackend();
				if (tolk.Initialize(out string why)) _tolk = tolk;
				else _prism.Why = "the Tolk override is in place and could not start: " + why;
				_loadstarWhy = "the Tolk override is in place";
				return;
			}

			_loadstar = LoadstarBackend.Open(out _loadstarWhy);
			if (_loadstar == null) {
				string line = "Speech: Loadstar is not in use (" + _loadstarWhy + "); speaking through the direct Prism backend";
				// Linux has no Loadstar library: nothing went wrong there.
				if (Application.platform == RuntimePlatform.LinuxPlayer) {
					Log.Info(line);
				} else {
					Log.Warn(line);
					FellBack = true;
				}
			}

			if (SpeechManager.IsMac) ProbeReaders();
			UpdatePrism();
		}

		/// <summary>Release every native handle.</summary>
		public void Close() {
			_loadstar?.Shutdown();
			_loadstar = null;
			_loadstarWhy = null;
			_prism.Close();
			_prism = new DirectPrism();
			_mac?.Shutdown();
			_mac = null;
			_macFailed = false;
			_tolk?.Shutdown();
			_tolk = null;
			FellBack = false;
		}

		// ---- choosing what speaks ----

		private bool SystemVoiceMode => _config.Mode == SpeechOutputMode.SystemVoice;

		private bool LoadstarReader => _loadstar != null && _loadstar.IsScreenReader;

		private RouteFacts Facts() => new RouteFacts {
			Tolk = _tolk != null,
			IsMac = SpeechManager.IsMac,
			SystemVoiceMode = SystemVoiceMode,
			LoadstarOpen = _loadstar != null,
			LoadstarReader = LoadstarReader,
			PrismOpen = _prism.Backend != null,
			PrismReader = _prism.IsReader,
			MacVoiceUsable = SpeechManager.IsMac && !_macFailed,
		};

		private void ProbeReaders() {
			_voiceOverOn = MacReaders.VoiceOverOn;
			_macawRunning = MacReaders.MacawRunning;
		}

		private void UpdatePrism() {
			var use = WantedPrism();
			ulong id = use == PrismUse.Fallback && SystemVoiceMode ? SpeechOutputSelector.PlatformSystemVoice() : PrismBackend.BACKEND_BEST;
			// While opening, Open reports that nothing can speak.
			if (_prism.Want(use, id, _voiceOverOn + " " + _macawRunning, reportFallback: _opened)) _appliedSerial = -1;
		}

		private PrismUse WantedPrism() {
			if (_tolk != null) return PrismUse.None;
			if (!SpeechManager.IsMac) return _loadstar == null ? PrismUse.Fallback : PrismUse.None;
			if (SpeechRouting.WantPrismReader(true, SystemVoiceMode, _loadstar != null, LoadstarReader,
					_voiceOverOn, _macawRunning, SpeechRouting.MacReadersThroughLoadstar))
				return PrismUse.Reader;
			// With no Loadstar and no stream, nothing else is left to speak the system voice.
			return _loadstar == null && _macFailed ? PrismUse.Fallback : PrismUse.None;
		}

		// ---- speaking ----

		/// <summary>Speak a line now, on the best way there is.</summary>
		public void Say(string text, bool interrupt) {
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
					if (route == SpeechRoute.None) error = "nothing can speak";
					else if (route == SpeechRoute.Loadstar) error = SayThroughLoadstar(text, interrupt, facts);
					else error = Backend(route).Say(text, interrupt);
				} catch (Exception e) {
					error = e.ToString();
				}
				if (error != null && route == SpeechRoute.MacVoice && !_mac.IsAvailable) {
					MacVoiceFailed(error);
					continue;
				}
				_lastRoute = route;
				if (route == SpeechRoute.Prism) _prism.Spoke(error);
				if (error != null) Log.Error("Speech: a line was lost (" + route + ": " + error + "): \"" + text + "\"");
				return;
			}
			Log.Error("Speech: a line was lost (no way to speak was left): \"" + text + "\"");
		}

		// The open backend of a route, or null. Loadstar is not one: it is told the voice with every line.
		private ISpeechBackend Backend(SpeechRoute route) {
			switch (route) {
				case SpeechRoute.MacVoice: return _mac;
				case SpeechRoute.Prism: return _prism.Backend;
				case SpeechRoute.Tolk: return _tolk;
				default: return null;
			}
		}

		private string SayThroughLoadstar(string text, bool interrupt, RouteFacts facts) {
			// The automatic voice while it is the player's screen reader; else the
			// system voice, so its settings apply whenever one speaks.
			ulong voice = SpeechRouting.IsReader(SpeechRoute.Loadstar, facts) ? 0 : _loadstar.SystemVoice(Voice);
			return _loadstar.Say(text, interrupt, voice, SpeechOutputSelector.ToUnit(_config.Rate), SpeechOutputSelector.ToUnit(_config.Volume));
		}

		/// <summary>Cut what is speaking.</summary>
		public void Stop() => StopRoute(_lastRoute);

		private void StopRoute(SpeechRoute route) {
			try {
				if (route == SpeechRoute.Loadstar) _loadstar?.Stop();
				else Backend(route)?.Stop();
			} catch (Exception e) {
				Log.Error("Speech: silencing failed: " + e);
			}
		}

		/// <summary>Once per frame while the mod is on: the settings, and the Mac's screen readers.</summary>
		public void Tick() {
			SyncSettings();
			if (!SpeechManager.IsMac || Time.unscaledTime < _nextReaderProbe) return;
			_nextReaderProbe = Time.unscaledTime + ReaderProbeSeconds;
			if (!SystemVoiceMode) ProbeReaders();
			UpdatePrism();
		}

		/// <summary>Once per frame, always: the lines Loadstar was handed.</summary>
		public void CheckForLostLines() => _loadstar?.CheckForLostLines();

		/// <summary>Once per frame, after the frame's line: the Mac stream collects
		/// finished renders and schedules them.</summary>
		public void EndFrame() => _mac?.Update();

		// ---- the system voice and its settings ----

		// The saved voice, or the one being tried in the voice list; null for the system's own.
		private VoiceOffer Voice => _preview ?? _config.SavedVoice;

		/// <summary>The settings changed since they were last applied: forget what
		/// was worked out from them and push them into the backends that hold them.</summary>
		private void SyncSettings() {
			if (_config.Serial == _appliedSerial) return;
			_appliedSerial = _config.Serial;
			_loadstar?.ForgetSystemVoice();
			_voiceLabel = null;
			UpdatePrism(); // the output may have changed
			if (_mac != null) ApplyVoice(_mac, SpeechVoices.AvSpeechBackend);
			if (_prism.Backend != null && !_prism.IsReader) ApplyVoice(_prism.Backend, null);
		}

		/// <summary>
		/// Push the voice, rate and volume into a backend that takes them. With no
		/// voice saved, the macOS Spoken Content voice on a Mac and the backend's
		/// own elsewhere. <paramref name="loadstarBackend"/> names the Loadstar
		/// backend whose ids the backend's identifiers hash to, or is null where
		/// the backend has no identifiers and the saved name finds the voice.
		/// </summary>
		private void ApplyVoice(IVoiceControl backend, string loadstarBackend) {
			var voice = Voice;
			if (voice != null) {
				int index = loadstarBackend == null ? -1 : SpeechOutputSelector.FindVoiceByPick(backend, loadstarBackend, voice.Pick);
				if (index < 0) index = SpeechOutputSelector.FindVoice(backend, null, voice.Name, voice.Language);
				if (index >= 0) backend.SetVoice(index);
				else Log.Error($"Speech: the configured voice \"{voice.Name}\" ({voice.Language}, {voice.Pick}) is not installed, the default voice stands in");
			} else if (SpeechManager.IsMac && MacSpokenContent.TryGetDefaultVoice(out string identifier, out string name, out string language)) {
				int index = SpeechOutputSelector.FindVoice(backend, identifier, name, language);
				if (index >= 0) backend.SetVoice(index);
				else Log.Error($"Speech: the macOS Spoken Content voice {name} ({language}) is not in the voice list, the default voice stands in");
			}
			// A rate the player never moved: on the Mac it is the Spoken Content
			// rate, which the backend does not know; elsewhere the backend already
			// starts at the system's.
			if (SpeechManager.IsMac || !_config.RateIsSystems) backend.SetRate(SpeechOutputSelector.ToUnit(_config.Rate));
			backend.SetVolume(SpeechOutputSelector.ToUnit(_config.Volume));
		}

		private bool EnsureMac() {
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

		private void MacVoiceFailed(string reason) {
			_mac?.Shutdown();
			_mac = null;
			_macFailed = true;
			// The player loses the gapless voice for the session.
			Log.Error("Speech: the Mac system voice cannot be streamed, lines are spoken with pauses between them from now on: " + reason);
			UpdatePrism();
		}

		// ---- for the settings screens ----

		/// <summary>Whether a voice the mod controls is speaking, and not a screen reader.</summary>
		public bool VoiceSettingsApply {
			get {
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				return route != SpeechRoute.None && !SpeechRouting.IsReader(route, facts);
			}
		}

		/// <summary>The name of what is really speaking. Null when nothing speaks.</summary>
		public string Name {
			get {
				var facts = Facts();
				var route = SpeechRouting.Choose(facts);
				switch (route) {
					case SpeechRoute.Tolk: return _tolk.Name;
					case SpeechRoute.Prism: return _prism.Backend.Name;
					case SpeechRoute.MacVoice: return STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_STREAMED;
					case SpeechRoute.Loadstar:
						if (SpeechRouting.IsReader(route, facts)) return _loadstar.AutomaticName;
						return SpeechManager.IsMac ? (string)STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_AVSPEECH_QUEUE : "SAPI";
					default: return null;
				}
			}
		}

		/// <summary>The system voice in use, as the voice row says it. Null when it cannot be named.</summary>
		public string VoiceLabel {
			get {
				SyncSettings();
				if (_voiceLabel == null) _voiceLabel = NameVoice() ?? "";
				return _voiceLabel.Length == 0 ? null : _voiceLabel;
			}
		}

		private string NameVoice() {
			if (Voice != null) return Voice.Label;
			if (SpeechManager.IsMac)
				return MacSpokenContent.TryGetDefaultVoice(out _, out string name, out string language)
					? SpeechOutputSelector.VoiceLabel(name, language) : null;
			if (_loadstar != null) {
				var voice = _loadstar.WindowsDefaultVoice;
				return voice == null ? null : SpeechOutputSelector.VoiceLabel(voice.Name, voice.Language);
			}
			if (_prism.Backend != null && !_prism.IsReader) {
				var prism = _prism.Backend;
				int current = prism.CurrentVoice;
				return current < 0 ? null : SpeechOutputSelector.VoiceLabel(prism.GetVoiceName(current), prism.GetVoiceLanguage(current));
			}
			return null;
		}

		/// <summary>Every system voice a voice list can offer.</summary>
		public List<VoiceOffer> SystemVoices() {
			var voices = new List<VoiceOffer>();
			if (SpeechManager.IsMac && EnsureMac()) {
				for (int i = 0; i < _mac.VoiceCount; i++)
					voices.Add(new VoiceOffer(
						SpeechVoices.Leaf(SpeechVoices.VoiceId(SpeechVoices.AvSpeechBackend, _mac.GetVoiceIdentifier(i))),
						_mac.GetVoiceName(i), _mac.GetVoiceLanguage(i)));
			} else if (_loadstar != null) {
				foreach (var voice in _loadstar.SystemVoiceList())
					voices.Add(new VoiceOffer(SpeechVoices.Leaf(voice.Id), voice.Name, voice.Language));
			} else if (_prism.Backend != null && !_prism.IsReader) {
				int count = _prism.Backend.VoiceCount;
				for (int i = 0; i < count; i++)
					voices.Add(new VoiceOffer("", _prism.Backend.GetVoiceName(i), _prism.Backend.GetVoiceLanguage(i)));
			}
			return voices;
		}

		/// <summary>Speak in this voice until further notice; null for the saved one.</summary>
		public void Preview(VoiceOffer voice) {
			_preview = voice;
			_appliedSerial = -1;
		}

		// ---- diagnostics ----

		public void Describe(StringBuilder into) {
			into.Append("speaking through: ").Append(SpeechRouting.Choose(Facts()).ToString().ToLowerInvariant());
			if (Name != null) into.Append(" (").Append(Name).Append(')');
			into.Append("\noutput setting: ").Append(_config.Mode);
			into.Append("\nloadstar: ");
			if (_loadstar != null) _loadstar.Describe(into);
			else into.Append("not in use, ").Append(_loadstarWhy ?? "not opened").Append(_tolk == null ? "; the direct Prism backend is the fallback" : "");
			_prism.Describe(into);
			// Two Prism contexts in the process: Loadstar's own and the direct backend's.
			bool second = _prism.Backend != null && _loadstar != null && _loadstar.HasPrism;
			into.Append("\nsecond prism context: ").Append(second ? "open" : "no");
			if (SpeechManager.IsMac) {
				into.Append("\nmac readers through loadstar: ").Append(SpeechRouting.MacReadersThroughLoadstar ? "yes" : "no")
					.Append(", voiceover: ").Append(_voiceOverOn ? "on" : "off").Append(", macaw: ").Append(_macawRunning ? "running" : "not running");
				into.Append("\nmac stream: ").Append(_mac != null ? "open" : _macFailed ? "failed" : "not opened yet");
			}
			if (_tolk != null) into.Append("\ntolk: open, ").Append(_tolk.Name);
			into.Append("\nsystem voice: ").Append(VoiceLabel ?? "the default").Append(", rate ").Append(_config.Rate)
				.Append(_config.RateIsSystems ? " (the system's)" : "").Append(", volume ").Append(_config.Volume);
			into.Append("\nlines awaiting loadstar: ").Append(_loadstar == null ? 0 : _loadstar.LinesAwaited);
		}
	}
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Loadstar;
using Loadstar.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>
	/// Speech through an open Loadstar, which the <see cref="Speaker"/> chooses
	/// the voice for. It remembers what is asked of the library for every line
	/// until it may have changed (which voice Loadstar would choose by itself,
	/// the id of the system voice), and the lines handed over, to find one that
	/// was never spoken.
	/// </summary>
	internal sealed class LoadstarBackend {
		// The sequential queue every line goes through. Loadstar always has queue 0.
		private const uint Queue = 0;

		// How long opening waits for Loadstar's first probe of the voice tree.
		private const int ProbeWaitMs = 2000;

		// The category of the operating system's own voices.
		private static string SystemCategory => SpeechManager.IsMac ? SpeechVoices.AvSpeechKey : SpeechVoices.Sapi5Key;

		private readonly SpeechContext _context;
		private readonly UtteranceWatch _watch = new UtteranceWatch();

		// Loadstar's automatic voice, asked again when its tree is republished.
		private ulong? _automaticGeneration;
		private SpeechVoice _automatic;

		private ulong? _systemVoice;

		private LoadstarBackend(SpeechContext context) {
			_context = context;
		}

		// ---- opening ----

		/// <summary>Open Loadstar. Null when it cannot be spoken through, with the
		/// <paramref name="reason"/>.</summary>
		public static LoadstarBackend Open(out string reason) {
			var context = OpenContext(out reason);
			if (context == null) return null;
			try {
				reason = CannotSpeak(context);
			} catch (Exception e) {
				reason = "Loadstar opened and could not be asked for its voices: " + e.Message;
			}
			if (reason == null) return new LoadstarBackend(context);
			Close(context);
			return null;
		}

		private static bool WantsPrism =>
			Mod.PrismLoaded && SpeechRouting.LoadstarLoadsPrism(SpeechManager.IsMac, SpeechRouting.MacReadersThroughLoadstar);

		private static string PrismPath() {
			string file = Application.platform == RuntimePlatform.WindowsPlayer ? Path.Combine("win-x64", "prism.dll")
				: Path.Combine("osx", "libprism.dylib");
			return Path.Combine(Mod.ModDir, "native", file);
		}

		private static SpeechContext OpenContext(out string reason) {
			reason = null;
			if (!Mod.LoadstarLoaded) {
				reason = "the host could not load the Loadstar library";
				return null;
			}
			SpeechContext context = null;
			try {
				var timer = System.Diagnostics.Stopwatch.StartNew();
				// Prism's full path, so nothing is left to Loadstar's own search.
				bool prism = WantsPrism;
				context = SpeechContext.Open(prism ? PrismPath() : null, prism);
				while (context.Generation == 0 && timer.ElapsedMilliseconds < ProbeWaitMs)
					Thread.Sleep(2);
				Log.Info("Speech: Loadstar open in " + timer.ElapsedMilliseconds + " ms"
					+ (context.Generation == 0 ? " (first probe not published yet)" : "")
					+ "; Prism inside it: " + PrismIn(context));
				return context;
			} catch (DllNotFoundException e) {
				reason = "the Loadstar library could not be bound: " + e.Message;
			} catch (EntryPointNotFoundException e) {
				reason = "the Loadstar library is too old (a speech export is missing): " + e.Message;
			} catch (Exception e) {
				reason = "Loadstar failed to open: " + e.Message;
			}
			if (context != null) Close(context);
			return null;
		}

		private static string PrismIn(SpeechContext context) {
			string version = context.PrismVersion;
			return version.Length == 0 ? "not loaded" : version;
		}

		// Null when Loadstar can be spoken through; otherwise why not.
		private static string CannotSpeak(SpeechContext context) {
			if (WantsPrism && context.PrismVersion.Length == 0)
				return "Loadstar could not load Prism, so no screen reader is in its reach";
			var status = context.Resolve(Profile.Default, SpeechFeature.Speak, out ulong voice, out _, out _);
			if (status != Status.Ok) return "Loadstar has no voice that can speak (" + status + ")";
			if (context.Generation == 0) return null; // not probed yet: trust it
			var leaf = context.GetVoice(voice);
			if (leaf != null && leaf.Category == SpeechVoices.CategoryId(SpeechVoices.ClipboardKey))
				return "Loadstar's best voice is the clipboard";
			return null;
		}

		public void Shutdown() => Close(_context);

		private static void Close(SpeechContext context) {
			try {
				context.Dispose();
			} catch (Exception e) {
				Log.Warn("Speech: closing Loadstar failed: " + e.Message);
			}
		}

		// ---- speaking ----

		/// <summary>Speak in a voice by its Loadstar id (0 is the automatic one).
		/// Null when the line was accepted, else why it was not.</summary>
		public string Say(string text, bool interrupt, ulong voice, float rate, float volume) {
			var profile = Profile.For(voice);
			profile.Rate = rate;
			profile.Volume = volume;
			var flags = SpeakFlags.BrailleToo | (interrupt ? SpeakFlags.Interrupt : SpeakFlags.None);
			// The interrupt cancels what was handed over before: that is meant.
			if (interrupt) _watch.Forget();
			var status = _context.Speak(Queue, profile, text, flags, out ulong utterance);
			if (status != Status.Ok) return "refused, " + status;
			_watch.Track(utterance, text);
			return null;
		}

		/// <summary>Cut what is speaking and what is queued.</summary>
		public void Stop() {
			_watch.Forget();
			_context.Stop(Queue);
			_context.Flush(Queue);
		}

		/// <summary>Once per frame: the lines accepted and then not spoken.</summary>
		public void CheckForLostLines() {
			if (_watch.Count > 0) _watch.Check(_context.State, Lost);
		}

		private static void Lost(string text) =>
			Log.Error("Speech: Loadstar accepted a line and did not speak it: \"" + text + "\"");

		// ---- voices ----

		/// <summary>Whether Loadstar's automatic voice is a running screen reader.</summary>
		public bool IsScreenReader {
			get {
				var voice = Automatic();
				return voice != null && voice.Has(SpeechFeature.ScreenReader);
			}
		}

		/// <summary>The name of Loadstar's automatic voice, or null.</summary>
		public string AutomaticName => Automatic()?.Name;

		private SpeechVoice Automatic() {
			ulong generation = _context.Generation;
			if (_automaticGeneration != generation) {
				_automaticGeneration = generation;
				_automatic = Resolved(0);
			}
			return _automatic;
		}

		// The voice that would speak for an id, or null.
		private SpeechVoice Resolved(ulong id) {
			_context.Resolve(Profile.For(id), SpeechFeature.Speak, out ulong voice, out _, out _);
			return voice == 0 ? null : _context.GetVoice(voice);
		}

		/// <summary>The id of the system voice: the saved voice by its pick, else by
		/// its name and language, else (and for null) the system's own.</summary>
		public ulong SystemVoice(VoiceOffer saved) {
			if (_systemVoice != null) return _systemVoice.Value;
			ulong own = SpeechVoices.CategoryAutoId(SystemCategory);
			ulong picked = saved == null ? 0 : SpeechVoices.Resolve(saved.Pick);
			// Before the first probe nothing can be looked up: hand over the pick as it is, and ask again.
			if (saved != null && _context.Generation == 0) return picked != 0 ? picked : own;
			ulong voice = saved == null ? own : Find(saved, picked) ?? own;
			_systemVoice = voice;
			return voice;
		}

		/// <summary>The saved voice may have changed.</summary>
		public void ForgetSystemVoice() => _systemVoice = null;

		private ulong? Find(VoiceOffer saved, ulong picked) {
			if (picked != 0) {
				var leaf = _context.GetVoice(picked);
				if (leaf != null && leaf.Available) return picked;
			}
			// No pick, or a pick that names no voice: one taken over from version
			// 1.8.2 on Windows has only its name and language.
			foreach (var voice in SystemVoiceList()) {
				if (voice.Name != saved.Name) continue;
				if (saved.Language.Length == 0 || voice.Language == saved.Language) return voice.Id;
			}
			Log.Error($"Speech: the configured voice \"{saved.Name}\" ({saved.Language}, {saved.Pick}) is not installed, the system's voice stands in");
			return null;
		}

		/// <summary>The voice that speaks as the Windows system voice when the player saved none, or null.</summary>
		public SpeechVoice WindowsDefaultVoice => Resolved(SpeechVoices.CategoryAutoId(SpeechVoices.Sapi5Key));

		/// <summary>The operating system's own voices.</summary>
		public List<SpeechVoice> SystemVoiceList() {
			foreach (var category in _context.GetTree())
				if (category.Key == SystemCategory) return category.Voices;
			return new List<SpeechVoice>();
		}

		// ---- diagnostics ----

		/// <summary>Whether Loadstar has Prism loaded, a Prism context of its own.</summary>
		public bool HasPrism => _context.PrismVersion.Length > 0;

		public int LinesAwaited => _watch.Count;

		public void Describe(StringBuilder into) {
			into.Append("open, tree generation ").Append(_context.Generation)
				.Append(", prism inside it: ").Append(PrismIn(_context))
				.Append(", automatic voice: ").Append(AutomaticName ?? "none").Append(IsScreenReader ? " (screen reader)" : "");
		}
	}
}

using System;
using System.Collections.Generic;
using OniAccess.Util;

namespace OniAccess.Speech {
	/// <summary>
	/// The macOS system voice, spoken by the mod itself. <see cref="MacSpeechStream"/>
	/// renders each message through AVSpeech and plays the audio back-to-back
	/// through an engine of the mod's own, because AVSpeech's own queue leaves
	/// well over 100 ms of silence between utterances, which a screen reader user
	/// hears as speech stopping and restarting on every line. When the stream
	/// cannot be set up or can no longer render, the backend is unavailable and
	/// <see cref="SpeechManager"/> speaks the system voice another way. Voice,
	/// rate, and volume are on AVSpeech's own [0, 1] scales. Only constructed on
	/// macOS; every call happens on the game's main thread.
	/// </summary>
	public class MacSystemVoiceBackend: ISpeechBackend, IVoiceControl {
		// The name is AVSpeech's own, which already carries "(Enhanced)" or
		// "(Premium)" for a downloaded voice quality, as System Settings shows it.
		private class Voice {
			public string Identifier;
			public string Name;
			public string Language;
		}

		private MacSpeechStream _stream;      // also marks the backend as available
		private readonly List<Voice> _voices = new List<Voice>();
		private int _current = -1;            // index into _voices; -1 speaks AVSpeech's default voice
		private float _rate = 0.5f;
		private float _volume = 1f;

		public bool IsAvailable => _stream != null;

		public string Name => "AVSpeech";

		public bool Initialize(out string reason) {
			reason = null;
			if (_stream != null) return true;
			try {
				ObjC.LoadSpeechFrameworks();
				ReadVoices();
				_stream = new MacSpeechStream();
				_stream.SetVolume(_volume);
				Log.Info($"Mac system voice initialized: {_voices.Count} voices");
				return true;
			} catch (Exception ex) {
				reason = "the streamed queue could not be set up: " + ex;
				Shutdown();
				return false;
			}
		}

		/// <summary>Every installed AVSpeech voice.</summary>
		private void ReadVoices() {
			_voices.Clear();
			IntPtr pool = ObjC.AutoreleasePoolPush();
			try {
				IntPtr all = ObjC.Send(ObjC.Class("AVSpeechSynthesisVoice"), ObjC.Sel("speechVoices"));
				long count = ObjC.Count(all);
				for (long i = 0; i < count; i++) {
					IntPtr voice = ObjC.Send(all, ObjC.Sel("objectAtIndex:"), (IntPtr)i);
					string id = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("identifier")));
					string name = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("name")));
					if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name)) continue;
					string language = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("language")));
					_voices.Add(new Voice { Identifier = id, Name = name, Language = string.IsNullOrEmpty(language) ? null : language });
				}
			} finally {
				ObjC.AutoreleasePoolPop(pool);
			}
		}

		public void Shutdown() {
			_stream?.Dispose();
			_stream = null;
			_voices.Clear();
			_current = -1;
		}

		public string Say(string text, bool interrupt) {
			if (_stream == null) return "the Mac system voice is not open";
			try {
				if (interrupt) _stream.Clear();
				if (_stream.Enqueue(text, CurrentIdentifier, _rate)) return null;
				// The stream has said why in the log. It cannot be used again.
				Shutdown();
				return "the Mac system voice's streamed queue can no longer render";
			} catch (Exception ex) {
				return "the Mac system voice: " + ex;
			}
		}

		public void Stop() {
			if (_stream == null) return;
			try {
				_stream.Clear();
			} catch (Exception ex) {
				Log.Error($"Mac system voice: stop failed: {ex}");
			}
		}

		/// <summary>Once per frame: drive the streamed queue.</summary>
		public void Update() {
			_stream?.Update();
		}

		// ---- IVoiceControl ----

		private string CurrentIdentifier => _current >= 0 ? _voices[_current].Identifier : null;

		public int VoiceCount => _voices.Count;

		public string GetVoiceName(int index) => index >= 0 && index < _voices.Count ? _voices[index].Name : null;

		public string GetVoiceLanguage(int index) => index >= 0 && index < _voices.Count ? _voices[index].Language : null;

		public string GetVoiceIdentifier(int index) => index >= 0 && index < _voices.Count ? _voices[index].Identifier : null;

		public int CurrentVoice => _current;

		/// <summary>Switch later messages to a voice (-1 for AVSpeech's default); ones already queued keep the voice they were queued with.</summary>
		public bool SetVoice(int index) {
			if (index < -1 || index >= _voices.Count) {
				Log.Warn($"Mac system voice: no voice at index {index}");
				return false;
			}
			_current = index;
			return true;
		}

		public bool SetRate(float rate) {
			if (rate < 0f || rate > 1f) {
				Log.Warn($"Mac system voice: rate {rate} is outside [0, 1]");
				return false;
			}
			_rate = rate;
			return true;
		}

		public float GetRate() => _rate;

		public bool SetVolume(float volume) {
			if (volume < 0f || volume > 1f) {
				Log.Warn($"Mac system voice: volume {volume} is outside [0, 1]");
				return false;
			}
			_volume = volume;
			_stream?.SetVolume(volume);
			return true;
		}
	}
}

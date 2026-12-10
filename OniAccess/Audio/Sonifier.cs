using System;
using FMOD;
using FMODUnity;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Audio {
	/// <summary>
	/// The flow tone: one looping sine at 262 Hz (about C4) in a one-second
	/// buffer, so the loop holds whole cycles and has no seam. Its pitch is
	/// 2 to the power of the fill, so empty is C4 and full is C5. Its loudness
	/// is the share of the last 6 frames in which anything was there, mapped
	/// from silence (-60 dB) to the volume setting, eased over 100 ms; it fades
	/// in and out over 10 ms when it starts and stops, so it never clicks.
	/// <see cref="SonifierController"/> says what to play.
	/// </summary>
	internal static class Sonifier {
		private const float BaseFrequencyHz = 262f;
		private const float OctaveRatio = 2.0f;
		private const float SilenceDb = -60f;
		private const float VolumeFadeSeconds = 0.1f;
		private const float FadeSeconds = 0.01f;
		private const int PresenceBufferSize = 6;

		private static readonly float[] _presence = new float[PresenceBufferSize];
		private static int _presenceIndex, _presenceCount;

		private static Sound _tone;
		private static Channel _channel;
		private static bool _playing;
		private static float _fadeGain, _fadeTarget, _smoothedVolume;

		public static bool Playing => _playing;

		public static void Start() => _tone = ToneGenerator.CreateLoopingSineWave(BaseFrequencyHz, 1.0f);

		public static void Dispose() {
			StopChannel();
			if (_tone.hasHandle()) _tone.release();
			_tone = default;
		}

		/// <summary>Every frame while a cell is sonified: its fill (0 is empty,
		/// 1 full, more for an overloaded circuit) and whether anything is there.</summary>
		public static void UpdateTone(float fillRatio, bool hasContents) {
			if (!_playing) StartChannel();
			RecordPresence(hasContents ? 1f : 0f);
			if (_channel.hasHandle()) _channel.setPitch(Mathf.Pow(OctaveRatio, fillRatio));
		}

		/// <summary>Fade out and stop.</summary>
		public static void Stop() {
			if (!_playing) return;
			if (_fadeTarget > 0f) AudioTrace.Write("flow tone: stop");
			_fadeTarget = 0f;
			if (_fadeGain <= 0f) StopChannel();
		}

		/// <summary>Stop at once, without the fade.</summary>
		public static void StopNow() => StopChannel();

		/// <summary>Every frame: the fades.</summary>
		public static void Tick() {
			if (!_playing) return;
			float delta = Time.unscaledDeltaTime;
			if (_fadeGain != _fadeTarget) {
				_fadeGain = Mathf.MoveTowards(_fadeGain, _fadeTarget, delta / FadeSeconds);
				if (_fadeGain <= 0f && _fadeTarget <= 0f) {
					StopChannel();
					return;
				}
			}
			if (_channel.hasHandle()) {
				_smoothedVolume = Mathf.MoveTowards(_smoothedVolume, TargetVolume(), delta / VolumeFadeSeconds);
				_channel.setVolume(_smoothedVolume * _fadeGain);
			}
		}

		private static void StartChannel() {
			if (!_tone.hasHandle()) return;
			var result = RuntimeManager.CoreSystem.playSound(_tone, default(ChannelGroup), true, out _channel);
			if (result != RESULT.OK) {
				// The player hears no flow until the next cell tries again.
				Log.Warn($"Sonifier: playSound failed: {result}");
				return;
			}
			_channel.setVolume(0f);
			_channel.setPitch(1f);
			_channel.setPaused(false);
			_playing = true;
			_fadeGain = 0f;
			_fadeTarget = 1f;
			Array.Clear(_presence, 0, _presence.Length);
			_presenceIndex = 0;
			_presenceCount = 0;
			AudioTrace.Write($"flow tone: start, volume {AudioSettings.FlowVolume:0.00} at full presence");
		}

		private static void StopChannel() {
			if (_channel.hasHandle()) _channel.stop();
			_channel = default;
			_playing = false;
			_fadeGain = 0f;
			_fadeTarget = 0f;
			_smoothedVolume = 0f;
		}

		private static void RecordPresence(float value) {
			if (_presenceIndex >= _presence.Length) _presenceIndex = 0;
			_presence[_presenceIndex++] = value;
			if (_presenceCount < _presence.Length) _presenceCount++;
		}

		private static float TargetVolume() {
			if (_presenceCount == 0) return 0f;
			float sum = 0f;
			for (int i = 0; i < _presenceCount; i++) sum += _presence[i];
			float average = sum / _presenceCount;
			return Mathf.Pow(10f, SilenceDb * (1f - average) / 20f) * AudioSettings.FlowVolume;
		}
	}
}

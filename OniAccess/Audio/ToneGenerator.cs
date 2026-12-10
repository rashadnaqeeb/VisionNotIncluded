using System;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using OniAccess.Util;

namespace OniAccess.Audio {
	/// <summary>
	/// Builds the mod's tones as FMOD sounds in memory: mono, 48 kHz, float
	/// PCM. The samples are worked out here (<see cref="SegmentSamples"/>,
	/// <see cref="LoopSamples"/>) and handed to FMOD by one routine. Tones are
	/// built once, when the module starts, never while the cursor moves.
	/// </summary>
	internal static class ToneGenerator {
		public const int SampleRate = 48000;

		/// <summary>
		/// A short tone with a linear fade in and out, so it starts and ends
		/// without a click. <paramref name="harmonics"/> are the amplitudes of
		/// the fundamental and its overtones (index 0 is the fundamental).
		/// </summary>
		public static float[] SegmentSamples(float frequencyHz, float durationSeconds, float fadeSeconds, float[] harmonics) {
			int count = (int)(SampleRate * durationSeconds);
			int fade = (int)(SampleRate * fadeSeconds);
			var samples = new float[count];
			for (int i = 0; i < count; i++) {
				double t = (double)i / SampleRate;
				float sample = 0f;
				for (int h = 0; h < harmonics.Length; h++) {
					if (harmonics[h] == 0f) continue;
					sample += harmonics[h] * (float)Math.Sin(2.0 * Math.PI * frequencyHz * (h + 1) * t);
				}
				float envelope = 1f;
				if (i < fade) envelope = (float)i / fade;
				else if (i > count - fade) envelope = (float)(count - i) / fade;
				samples[i] = sample * envelope;
			}
			return samples;
		}

		/// <summary>
		/// A pure sine for a looping sound. The loop has no seam only when the
		/// buffer holds whole cycles: 262 Hz in one second does.
		/// </summary>
		public static float[] LoopSamples(float frequencyHz, float durationSeconds) {
			int count = (int)(SampleRate * durationSeconds);
			var samples = new float[count];
			for (int i = 0; i < count; i++)
				samples[i] = (float)Math.Sin(2.0 * Math.PI * frequencyHz * i / SampleRate);
			return samples;
		}

		public static Sound CreateSegmentTone(float frequencyHz, float durationSeconds, float fadeSeconds, float[] harmonics) =>
			Create(SegmentSamples(frequencyHz, durationSeconds, fadeSeconds, harmonics), loop: false);

		public static Sound CreateLoopingSineWave(float frequencyHz, float durationSeconds) =>
			Create(LoopSamples(frequencyHz, durationSeconds), loop: true);

		/// <summary>The three direction tones with the given harmonics, indexed
		/// by <see cref="DirectionTones.ToneUp"/> and its siblings.</summary>
		public static Sound[] GenerateSet(float[] harmonics) {
			var tones = new Sound[DirectionTones.TonesPerSet];
			for (int i = 0; i < tones.Length; i++)
				tones[i] = CreateSegmentTone(DirectionTones.Frequencies[i], DirectionTones.SegmentSeconds,
					DirectionTones.FadeSeconds, harmonics);
			return tones;
		}

		public static void Release(Sound[] sounds) {
			if (sounds == null) return;
			foreach (var sound in sounds)
				if (sound.hasHandle()) sound.release();
		}

		// The player loses the sound built here, so a failure is an error.
		private static Sound Create(float[] samples, bool loop) {
			uint byteLength = (uint)(samples.Length * sizeof(float));
			var exinfo = new CREATESOUNDEXINFO();
			exinfo.cbsize = Marshal.SizeOf(exinfo);
			exinfo.length = byteLength;
			exinfo.numchannels = 1;
			exinfo.defaultfrequency = SampleRate;
			exinfo.format = SOUND_FORMAT.PCMFLOAT;
			var mode = MODE.OPENRAW | MODE.OPENUSER | (loop ? MODE.LOOP_NORMAL : MODE.DEFAULT);

			var result = RuntimeManager.CoreSystem.createSound((string)null, mode, ref exinfo, out var sound);
			if (result != RESULT.OK) {
				Log.Error($"ToneGenerator: createSound failed: {result}");
				return default;
			}
			result = sound.@lock(0, byteLength, out var ptr1, out var ptr2, out var len1, out var len2);
			if (result != RESULT.OK) {
				Log.Error($"ToneGenerator: lock failed: {result}");
				sound.release();
				return default;
			}
			int first = (int)(len1 / sizeof(float));
			Marshal.Copy(samples, 0, ptr1, first);
			if (ptr2 != IntPtr.Zero && len2 > 0)
				Marshal.Copy(samples, first, ptr2, (int)(len2 / sizeof(float)));
			result = sound.unlock(ptr1, ptr2, len1, len2);
			if (result != RESULT.OK) {
				Log.Error($"ToneGenerator: unlock failed: {result}");
				sound.release();
				return default;
			}
			if (loop) sound.setLoopCount(-1);
			return sound;
		}
	}
}

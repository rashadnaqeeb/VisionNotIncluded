using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using FMODUnity;
using OniAccess.Util;

namespace OniAccess.Audio {
	/// <summary>
	/// The mod's recorded earcons: every <c>.ogg</c> in the mod's <c>audio</c>
	/// folder, loaded into the game's FMOD core system when the module starts
	/// and keyed by file name without its extension.
	/// </summary>
	internal static class AudioLibrary {
		private static readonly Dictionary<string, Sound> _sounds = new Dictionary<string, Sound>();

		public static void Load(string audioDir) {
			if (!Directory.Exists(audioDir)) {
				// Every recorded earcon is lost.
				Log.Error($"AudioLibrary: audio directory not found: {audioDir}");
				return;
			}
			foreach (string file in Directory.GetFiles(audioDir, "*.ogg")) {
				try {
					var result = RuntimeManager.CoreSystem.createSound(file, MODE.DEFAULT, out var sound);
					if (result != RESULT.OK) {
						Log.Error($"AudioLibrary: FMOD createSound failed for {file}: {result}");
						continue;
					}
					_sounds[Path.GetFileNameWithoutExtension(file)] = sound;
				} catch (Exception ex) {
					Log.Error($"AudioLibrary: failed to load {file}: {ex}");
				}
			}
			Log.Info($"AudioLibrary: loaded {_sounds.Count} sound(s) from {audioDir}");
		}

		/// <summary>The clip, or false with an error logged: the player misses an earcon.</summary>
		public static bool TryGet(string clipName, out Sound sound) {
			if (_sounds.TryGetValue(clipName, out sound)) return true;
			Log.Error($"AudioLibrary: clip not found: {clipName}");
			return false;
		}

		/// <summary>After every channel playing them has been stopped.</summary>
		public static void ReleaseAll() {
			foreach (var sound in _sounds.Values) sound.release();
			_sounds.Clear();
		}
	}
}

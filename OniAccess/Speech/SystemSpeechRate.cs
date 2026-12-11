using System;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Speech {
	/// <summary>The operating system's speech rate, 0 to 100: what the rate
	/// setting shows and uses until the player moves it.</summary>
	internal static class SystemSpeechRate {
		public static int Read() {
			if (SpeechManager.IsMac) {
				if (!MacSpokenContent.TryGetDefaultVoice(out string identifier, out _, out _)) return SpeechOutputSelector.RateDefault;
				float rate = MacSpokenContent.DefaultVoiceRate(identifier);
				return rate < 0f ? SpeechOutputSelector.RateDefault : SpeechOutputSelector.ToPercent(rate);
			}
			if (Application.platform == RuntimePlatform.WindowsPlayer && !Mod.UseTolk) {
				try {
					return ReadWindows();
				} catch (Exception e) {
					Log.Warn("Speech: the Windows speech rate could not be read, the voice's own speed stands in: " + e.Message);
				}
			}
			return SpeechOutputSelector.RateDefault;
		}

		// The Speech control panel's rate, -10 to 10, which SAPI starts a voice at.
		// Loadstar sets a rate with every line, so the mod has to hand it this one.
		// In a method of its own: the registry types are only touched on Windows.
		private static int ReadWindows() {
			using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Speech\Voices")) {
				object value = key?.GetValue("DefaultTTSRate");
				if (!(value is int rate)) return SpeechOutputSelector.RateDefault;
				return Math.Max(0, Math.Min(100, (rate + 10) * 5));
			}
		}
	}
}

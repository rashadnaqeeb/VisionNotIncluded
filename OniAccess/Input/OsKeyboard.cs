using System;
using System.Runtime.InteropServices;
using OniAccess.Util;

namespace OniAccess.Input {
	/// <summary>
	/// Reads the operating system's key repeat settings (initial delay and
	/// repeat rate) so held navigation keys repeat as the rest of the player's
	/// system does. Windows: user32 SystemParametersInfo. macOS: the global
	/// InitialKeyRepeat and KeyRepeat defaults. Where neither is available the
	/// defaults below stand. Read once and cached (<see cref="Refresh"/> reads again).
	/// </summary>
	public static class OsKeyboard {
		public const float DefaultInitialDelay = 0.4f;    // seconds before repeat starts
		public const float DefaultRepeatInterval = 0.06f; // seconds between repeats

		private static bool _loaded;
		private static float _initialDelay = DefaultInitialDelay;
		private static float _repeatInterval = DefaultRepeatInterval;

		public static float InitialDelay {
			get {
				EnsureLoaded();
				return _initialDelay;
			}
		}

		public static float RepeatInterval {
			get {
				EnsureLoaded();
				return _repeatInterval;
			}
		}

		public static void Refresh() {
			_loaded = false;
			EnsureLoaded();
		}

		private const uint SPI_GETKEYBOARDDELAY = 0x0016; // 0..3
		private const uint SPI_GETKEYBOARDSPEED = 0x000A; // 0..31

		[DllImport("user32.dll", SetLastError = false)]
		private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);

		private static void EnsureLoaded() {
			if (_loaded) return;
			_loaded = true;
			_initialDelay = DefaultInitialDelay;
			_repeatInterval = DefaultRepeatInterval;
			switch (UnityEngine.Application.platform) {
				case UnityEngine.RuntimePlatform.OSXPlayer: LoadMac(); break;
				case UnityEngine.RuntimePlatform.WindowsPlayer: LoadWindows(); break;
			}
		}

		private static void LoadWindows() {
			try {
				int delay = 0, speed = 0;
				if (!SystemParametersInfo(SPI_GETKEYBOARDDELAY, 0, ref delay, 0)
					|| !SystemParametersInfo(SPI_GETKEYBOARDSPEED, 0, ref speed, 0)) {
					Log.Warn("OS key repeat query returned false; using the defaults");
					return;
				}
				// Delay 0..3 is about 250..1000 ms. Speed 0..31 is about 2.5..30 repeats a second.
				delay = Math.Max(0, Math.Min(3, delay));
				speed = Math.Max(0, Math.Min(31, speed));
				_initialDelay = (delay + 1) * 0.25f;
				_repeatInterval = 1f / (2.5f + (speed / 31f) * (30f - 2.5f));
				Log.Info($"OS key repeat: delay={_initialDelay:0.###}s, interval={_repeatInterval:0.###}s");
			} catch (Exception e) {
				// The defaults stand; play is not touched.
				Log.Warn("OS key repeat unavailable, using the defaults: " + e.Message);
			}
		}

		/// <summary>macOS: System Settings' Keyboard sliders write InitialKeyRepeat
		/// and KeyRepeat to the global preferences domain, in 15 ms units. They are
		/// absent until the user moves a slider; then the mod keeps its own defaults
		/// instead of guessing the system's unwritten ones.</summary>
		private static void LoadMac() {
			int delay = ReadGlobalDefault("InitialKeyRepeat");
			int rate = ReadGlobalDefault("KeyRepeat");
			if (delay > 0) _initialDelay = delay * 0.015f;
			if (rate > 0) _repeatInterval = rate * 0.015f;
			Log.Info($"OS key repeat (macOS): delay={_initialDelay:0.###}s, interval={_repeatInterval:0.###}s (raw {delay}, {rate}; -1 is unset)");
		}

		private static int ReadGlobalDefault(string key) {
			try {
				var psi = new System.Diagnostics.ProcessStartInfo("/usr/bin/defaults", "read -g " + key) {
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					CreateNoWindow = true,
				};
				using (var p = System.Diagnostics.Process.Start(psi)) {
					string output = p.StandardOutput.ReadToEnd();
					// A missing key exits non-zero: that is the unset case, not a fault.
					if (!p.WaitForExit(2000) || p.ExitCode != 0) return -1;
					return int.TryParse(output.Trim(), out int value) ? value : -1;
				}
			} catch (Exception e) {
				Log.Warn("OS key repeat: could not read the macOS default " + key + ": " + e.Message);
				return -1;
			}
		}
	}
}

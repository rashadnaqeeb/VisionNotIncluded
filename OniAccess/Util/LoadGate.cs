using System;

namespace OniAccess.Util {
	/// <summary>
	/// Keeps a loading save from being announced. During a save load the game
	/// restores state through the same code paths it uses for live events, which
	/// would all be spoken. The gate closes when a scene starts loading, when
	/// the mod is switched on and when the module starts, and opens once the
	/// game has been unpaused for one second. The module ticks it every frame;
	/// the event dispatcher asks it.
	/// </summary>
	internal static class LoadGate {
		private const float DelayAfterUnpause = 1.0f;

		internal static bool IsReady { get; private set; }

		private static bool _sawUnpause;
		private static float _unpauseTime;

		/// <summary>
		/// Injectable time source for offline testing.
		/// </summary>
		internal static Func<float> TimeSource = () => UnityEngine.Time.unscaledTime;

		/// <summary>
		/// Injectable pause check for offline testing.
		/// </summary>
		internal static Func<bool> IsPaused = () =>
			SpeedControlScreen.Instance != null && SpeedControlScreen.Instance.IsPaused;

		/// <summary>Injectable load check for offline testing.</summary>
		internal static Func<bool> IsLoading = () => App.isLoading;

		internal static void Tick() {
			if (IsLoading()) {
				Reset();
				return;
			}
			if (IsReady) return;
			if (!_sawUnpause) {
				if (IsPaused()) return;
				_sawUnpause = true;
				_unpauseTime = TimeSource();
			}
			if (TimeSource() - _unpauseTime >= DelayAfterUnpause)
				IsReady = true;
		}

		internal static void Reset() {
			IsReady = false;
			_sawUnpause = false;
			_unpauseTime = 0f;
		}
	}
}

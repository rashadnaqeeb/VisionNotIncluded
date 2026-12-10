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
		// The game the gate last saw: another one is a load, even one no tick saw happen.
		private static object _game;
		private static float _unpauseTime;

		/// <summary>
		/// Injectable time source for offline testing.
		/// </summary>
		internal static Func<float> TimeSource = () => UnityEngine.Time.unscaledTime;

		/// <summary>The loaded game, or null outside one. Injectable for offline testing.</summary>
		internal static Func<object> CurrentGame = () => {
			var game = Game.Instance;
			return game != null ? game : null;
		};

		/// <summary>
		/// Whether the game is paused. A game whose speed controls do not exist yet
		/// is still coming up, and counts as paused; outside a game nothing is.
		/// Injectable for offline testing.
		/// </summary>
		internal static Func<bool> IsPaused = () => {
			var speed = SpeedControlScreen.Instance;
			return speed != null ? speed.IsPaused : CurrentGame() != null;
		};

		/// <summary>Injectable load check for offline testing.</summary>
		internal static Func<bool> IsLoading = () => App.isLoading;

		internal static void Tick() {
			var game = CurrentGame();
			if (!ReferenceEquals(game, _game)) {
				_game = game;
				Reset();
			}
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

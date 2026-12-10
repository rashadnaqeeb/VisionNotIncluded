using System;

namespace OniAccess.Util {
	/// <summary>
	/// Keeps a loading save from being announced. During a save load the game
	/// restores state through the same code paths it uses for live events, which
	/// would all be spoken. The gate closes when a scene starts loading, when
	/// the mod is switched on and when the module starts. It opens one second
	/// after the player first unpauses a game that has been seen paused, even
	/// if they pause again (as 1.8.2), or once the game has run for one second
	/// without a pause (a game that was never paused: a module reload while it
	/// runs). The module ticks it every frame; the event dispatcher asks it.
	///
	/// A load is seen two ways, neither of them the game's own flag:
	/// <c>App.isLoading</c> is set by the Update that asks for a scene and
	/// cleared in the LateUpdate of the same frame, and the gate ticks before
	/// anything of that frame can set it, so a tick never sees it. The game's
	/// call before it swaps scenes (<see cref="SceneLoading"/>) closes the gate
	/// at that moment and tells whoever must act before the old scene is gone;
	/// and a game object other than the one last seen is a load whenever the
	/// gate is asked.
	/// </summary>
	internal static class LoadGate {
		private const float DelayAfterUnpause = 1.0f;

		/// <summary>Open: the game the gate last saw has run for a second. A game
		/// that has come up since the last tick (its objects spawning, the
		/// save's state being restored, all in one frame) finds it closed.</summary>
		internal static bool IsReady => _ready && ReferenceEquals(CurrentGame(), _game);

		private static bool _ready;

		// The game has been seen paused since the gate closed.
		private static bool _sawPause;
		// The player's first unpause after that, and when.
		private static bool _sawUnpause;
		private static float _unpauseTime;
		// Running without a pause since when.
		private static bool _running;
		private static float _runStart;
		// The game the gate last saw: another one is a load, even one no tick saw happen.
		private static object _game;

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

		internal static void Tick() {
			var game = CurrentGame();
			if (!ReferenceEquals(game, _game)) {
				_game = game;
				Reset();
				Log.Debug("[load gate] closed: " + (game == null ? "no game" : "a game was loaded"));
			}
			if (_ready) return;
			// Running before the game was ever seen paused does not count as an
			// unpause: a game coming up can answer "running" for a frame or two
			// before it settles paused.
			float now = TimeSource();
			if (IsPaused()) {
				_sawPause = true;
				_running = false;
			} else {
				if (!_running) {
					_running = true;
					_runStart = now;
				}
				if (_sawPause && !_sawUnpause) {
					_sawUnpause = true;
					_unpauseTime = now;
				}
			}
			if ((_sawUnpause && now - _unpauseTime >= DelayAfterUnpause) || (_running && now - _runStart >= DelayAfterUnpause)) {
				_ready = true;
				Log.Debug("[load gate] open");
			}
		}

		/// <summary>Raised when the game is about to swap scenes, from its own
		/// <c>App.OnPreLoadScene</c>, with the scene being left still whole: the
		/// last moment to speak of it or to drop what belongs to it.</summary>
		internal static event System.Action BeforeSceneLoad;

		/// <summary>The game is about to swap scenes. Hooked to <c>App.OnPreLoadScene</c> by the module.</summary>
		internal static void SceneLoading() {
			if (_ready) Log.Debug("[load gate] closed: the scene is being swapped");
			Reset();
			BeforeSceneLoad?.Invoke();
		}

		internal static void Reset() {
			_ready = false;
			_sawPause = false;
			_sawUnpause = false;
			_unpauseTime = 0f;
			_running = false;
			_runStart = 0f;
		}
	}
}

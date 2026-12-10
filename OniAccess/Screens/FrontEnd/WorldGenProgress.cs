using System;
using OniAccess.Events;
using OniAccess.Speech;
using OniAccess.UI.Graph;
using OniAccess.Util;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The world generation screen. It has nothing to press, and the game
	/// ignores Escape on it; its progress is an event (<see cref="WorldGenProgress"/>).
	/// </summary>
	public sealed class WorldGenProgressScreen: GameScreen<WorldGenScreen> {
		public WorldGenProgressScreen(WorldGenScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.WORLD_GEN;

		protected override void Build(GraphBuilder b, WorldGenScreen view) { }
	}

	/// <summary>
	/// World generation progress, every 25 percent, and its completion, as an
	/// event of its own: it queues behind what is being said and has a switch
	/// in the settings. Read every frame from the game's generator
	/// (<c>OfflineWorldGen.currentPercent</c>, 0 to 1, written by its thread).
	///
	/// The completion is said when the game itself ends the generation and
	/// asks for the colony's scene (<see cref="SceneLoading"/>), and is sent to
	/// speech at once: an event raised then would wait in the dispatcher's
	/// batch through the load and be heard after the name of the screen that
	/// follows, or be dropped with everything else of the scene being left.
	///
	/// What is kept is the mod's own: the step last announced, for the
	/// generator it was announced for.
	/// </summary>
	internal static class WorldGenProgress {
		internal static readonly EventGroup Group = new EventGroup("new_game", () => STRINGS.ONIACCESS.EVENTS.GROUP_NEW_GAME, 8);

		internal static EventDef Progress { get; private set; }

		// The generator announced for: a reference to the live component, kept
		// only to notice that a new generation has started.
		private static OfflineWorldGen _generator;
		private static int _lastStep;

		internal static void RegisterEvent() {
			Progress = EventRegistry.Register(new EventDef("world_gen_progress", Group, () => STRINGS.ONIACCESS.HANDLERS.WORLD_GEN));
		}

		internal static void Tick() {
			var screen = WorldGenScreen.Instance; // null outside world generation
			if (screen == null || !screen.IsScreenActive()) return;
			var generator = screen.offlineWorldGen;
			if (!ReferenceEquals(generator, _generator)) {
				_generator = generator;
				_lastStep = 0;
			}
			int step = NextStep(generator.currentPercent, _lastStep);
			if (step < 0 || step == Complete) return; // the end is said by SceneLoading
			_lastStep = step;
			EventDispatcher.Raise(Progress, string.Format(STRINGS.ONIACCESS.WORLD_GEN.PERCENT, step));
		}

		/// <summary>The game is about to swap scenes. If that is the world
		/// generator loading the colony it has made, the generation is complete:
		/// said now, and sent to speech before the load holds the game up.</summary>
		internal static void SceneLoading() {
			var screen = WorldGenScreen.Instance; // null outside world generation
			// A failed generation leaves for the main menu instead.
			if (screen == null || App.loadingSceneName != screen.offlineWorldGen.mainGameLevel) return;
			if (!ModToggle.IsEnabled || !EventRegistry.Enabled(Progress)) return;
			_lastStep = Complete;
			Tts.Speak(STRINGS.ONIACCESS.WORLD_GEN.COMPLETE, SpeechKind.Event);
			SpeechManager.Flush();
		}

		internal static void Reset() {
			_generator = null;
			_lastStep = 0;
			Progress = null;
		}

		internal const int Complete = 100;
		private const int StepSize = 25;

		/// <summary>
		/// What to announce for <paramref name="fraction"/> (0 to 1) when
		/// <paramref name="lastStep"/> was the last thing announced (0 for
		/// nothing yet): <see cref="Complete"/>, a new 25 percent step, or -1 for
		/// nothing. Completion is checked first, so a jump straight to the end
		/// is announced as complete. A negative fraction is the game's failure,
		/// which it shows in a dialog of its own.
		/// </summary>
		internal static int NextStep(float fraction, int lastStep) {
			if (lastStep >= Complete || fraction < 0f) return -1;
			if (fraction >= 1f) return Complete;
			int step = (int)Math.Round(fraction * 100f) / StepSize * StepSize;
			if (step >= Complete) step = Complete - StepSize; // rounded up short of the end
			return step > lastStep ? step : -1;
		}
	}
}

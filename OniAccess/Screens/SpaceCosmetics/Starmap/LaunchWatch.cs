using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// After the starmap's launch button is pressed: "launched" once the game has the rocket off
	/// the ground, or, when it has not within a moment, why not. <c>LaunchConditionManager.Launch</c>
	/// refuses in silence, so the refusal is read from the conditions it checks.
	/// </summary>
	internal static class LaunchWatch {
		internal enum Outcome { Waiting, Launched, Refused }

		/// <summary>How long the game has to take the rocket off the ground, in seconds of real time.</summary>
		internal const float Window = 0.5f;

		/// <summary>Launched as soon as the rocket has left the ground; refused once the window
		/// has passed with it still there.</summary>
		internal static Outcome Decide(bool leftGround, float now, float until) =>
			leftGround ? Outcome.Launched : now >= until ? Outcome.Refused : Outcome.Waiting;

		private static Spacecraft _rocket;
		private static float _until;

		public static void Start(Spacecraft rocket) {
			_rocket = rocket;
			_until = Time.unscaledTime + Window;
		}

		public static void Tick() {
			if (_rocket == null) return;
			var outcome = Decide(_rocket.state != Spacecraft.MissionState.Grounded, Time.unscaledTime, _until);
			if (outcome == Outcome.Waiting) return;
			var rocket = _rocket;
			_rocket = null;
			if (outcome == Outcome.Launched) {
				Tts.Speak(string.Format(STRINGS.ONIACCESS.STARMAP.LAUNCHED, rocket.GetRocketName()), SpeechKind.KeyAnswer);
				return;
			}
			string why = StarmapHelper.RefusalText(StarmapHelper.FailingConditions(rocket.launchConditions));
			if (why == null) {
				Log.Error("Starmap: the game did not launch " + rocket.GetRocketName() + " and none of its launch conditions fails; the player is told nothing");
				return;
			}
			Tts.Speak(why, SpeechKind.KeyAnswer);
		}

		public static void Reset() => _rocket = null;
	}
}

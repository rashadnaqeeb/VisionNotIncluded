using System.Collections.Generic;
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

		// Each launch pressed and not yet answered, with the time its window closes. A second
		// launch inside the window gets its own answer; the first keeps its own.
		private static readonly List<KeyValuePair<Spacecraft, float>> _watching = new List<KeyValuePair<Spacecraft, float>>();

		public static void Start(Spacecraft rocket) =>
			_watching.Add(new KeyValuePair<Spacecraft, float>(rocket, Time.unscaledTime + Window));

		public static void Tick() {
			for (int i = 0; i < _watching.Count; i++) {
				var rocket = _watching[i].Key;
				var outcome = Decide(rocket.state != Spacecraft.MissionState.Grounded, Time.unscaledTime, _watching[i].Value);
				if (outcome == Outcome.Waiting) continue;
				_watching.RemoveAt(i--);
				Tts.Speak(Answer(rocket, outcome), SpeechKind.KeyAnswer);
			}
		}

		private static string Answer(Spacecraft rocket, Outcome outcome) {
			if (outcome == Outcome.Launched) return string.Format(STRINGS.ONIACCESS.STARMAP.LAUNCHED, rocket.GetRocketName());
			string why = StarmapHelper.RefusalText(StarmapHelper.LaunchProblems(rocket.launchConditions));
			if (why != null) return why;
			// The game refused for a reason its conditions do not show: the player hears that it did,
			// without the reason, which is an error.
			Log.Error("Starmap: the game did not launch " + rocket.GetRocketName() + " and none of its launch conditions fails");
			return string.Format(STRINGS.ONIACCESS.STARMAP.NOT_LAUNCHED, rocket.GetRocketName());
		}

		public static void Reset() => _watching.Clear();
	}
}

using System.Collections.Generic;
using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The reader for achievements earned. The notification of new achievements opens the
	/// colony summary; its owner (the events area) hands the achievement ids here before it
	/// presses the notification. When the colony summary shows, each is spoken as
	/// "achievement earned: name", the first after 1.5 seconds and then every 2 seconds, on
	/// the game's flourish. They stop when the screen closes.
	/// </summary>
	public static class AchievementsEarned {
		private static readonly List<string> Pending = new List<string>();
		private static bool _showing;
		private static float _next;

		/// <summary>The ids of the achievements the notification is about to show.</summary>
		public static void Announce(IEnumerable<string> achievementIds) {
			Pending.Clear();
			foreach (string id in achievementIds) Pending.Add(id);
		}

		internal static void ScreenShown() {
			if (Pending.Count == 0 || _showing) return;
			_showing = true;
			_next = Time.unscaledTime + 1.5f;
		}

		internal static void ScreenGone() {
			_showing = false;
			Pending.Clear();
		}

		internal static void Tick() {
			if (!_showing || Time.unscaledTime < _next) return;
			if (Pending.Count == 0) {
				_showing = false;
				return;
			}
			string id = Pending[0];
			Pending.RemoveAt(0);
			var achievement = Db.Get().ColonyAchievements.TryGet(id);
			if (achievement != null)
				Tts.Speak(string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.ACHIEVEMENT_EARNED, achievement.Name), SpeechKind.Event);
			else
				Log.Error("An achievement earned has no entry in the game's achievements: " + id);
			if (Pending.Count == 0) _showing = false;
			else _next = Time.unscaledTime + 2f;
		}
	}
}

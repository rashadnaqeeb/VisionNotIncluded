using System;
using System.Collections.Generic;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Lines the game's answers from Klei's server bring (a revealed blueprint,
	/// a barter's outcome). The patches that notice an answer run inside the
	/// game's own callbacks; they hand the line here, and it is worked out and
	/// spoken in the area's tick, queued: it answers the player's key, but
	/// arrives after it.
	/// </summary>
	internal static class ClosetSpeech {
		private struct Pending {
			public Func<string> Text;
			public System.Action After;
		}

		private static readonly List<Pending> _pending = new List<Pending>();

		/// <summary>Speak <paramref name="text"/> on the next tick, then run
		/// <paramref name="after"/> (where focus should go).</summary>
		internal static void Later(Func<string> text, System.Action after = null) =>
			_pending.Add(new Pending { Text = text, After = after });

		internal static void Tick() {
			if (_pending.Count == 0) return;
			var due = new List<Pending>(_pending);
			_pending.Clear();
			foreach (var line in due) {
				try {
					string text = line.Text();
					if (string.IsNullOrWhiteSpace(text))
						Log.Error("The supply closet had an answer from the server with no words to say");
					else
						Tts.Speak(text, SpeechKind.LiveChange);
					line.After?.Invoke();
				} catch (Exception e) {
					Log.Error("The supply closet could not say the server's answer: " + e);
				}
			}
		}

		internal static void Clear() => _pending.Clear();
	}
}

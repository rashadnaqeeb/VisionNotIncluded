using System.Collections.Generic;

namespace OniAccess.Input {
	/// <summary>
	/// Which actions cannot share a key, and who gives way when two of them do
	/// after the saved keys were loaded. No Unity and no game types, so the
	/// rules are unit tested.
	/// </summary>
	public static class KeyClashes {
		/// <summary>Whether two actions of these categories could both answer one
		/// key: they are of the same category, or one category is live whenever the
		/// other is.</summary>
		public static bool Clash(InputCategory a, InputCategory b) => a == b || a.Covers(b) || b.Covers(a);

		/// <summary>One action's keys as they stand after loading.</summary>
		public sealed class ActionKeys {
			public string Action;
			public InputCategory Category;
			/// <summary>The player has changed the keys.</summary>
			public bool Changed;
			/// <summary>The action may not be left without a key.</summary>
			public bool Essential;
			public List<string> Chords = new List<string>();
		}

		/// <summary>A new version of the mod can bring a default key the player has
		/// long given to another action. The player's choice stands and the default
		/// gives way, unless that would leave an essential action with no key: then
		/// the player's action loses it, if it can. Answers who loses which key.</summary>
		public static List<(string action, string chord)> GiveWay(IReadOnlyList<ActionKeys> all) {
			var losses = new List<(string, string)>();
			foreach (var theirs in all) {
				if (theirs.Changed) continue;
				foreach (var mine in all) {
					if (!mine.Changed || !Clash(theirs.Category, mine.Category)) continue;
					foreach (string chord in theirs.Chords.ToArray()) {
						if (!mine.Chords.Contains(chord)) continue;
						var loser = CanLose(theirs) ? theirs : CanLose(mine) ? mine : null;
						if (loser == null) continue;
						loser.Chords.Remove(chord);
						losses.Add((loser.Action, chord));
					}
				}
			}
			return losses;
		}

		/// <summary>The default keys that clash as registered: two actions that can
		/// be live together and share a chord. A test runs this over every
		/// registration, so a new key that takes an old one's place fails the build.</summary>
		public static List<(string first, string second, string chord)> Defaults(IReadOnlyList<ActionKeys> all) {
			var clashes = new List<(string, string, string)>();
			for (int i = 0; i < all.Count; i++) {
				for (int j = i + 1; j < all.Count; j++) {
					if (!Clash(all[i].Category, all[j].Category)) continue;
					foreach (string chord in all[i].Chords)
						if (all[j].Chords.Contains(chord)) clashes.Add((all[i].Action, all[j].Action, chord));
				}
			}
			return clashes;
		}

		private static bool CanLose(ActionKeys keys) => !keys.Essential || keys.Chords.Count > 1;
	}
}

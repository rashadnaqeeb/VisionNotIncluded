using System;
using OniAccess.Util;

namespace OniAccess.Map.Scanner.Core {
	/// <summary>
	/// How a typed word is matched against names: by the scanner's search, by
	/// the keywords of the player's own categories, and by the cluster map's
	/// search, so all three agree on what matches and how well.
	///
	/// Case and diacritics do not count, and link markup is stripped from the
	/// name. A name matches when it starts with the word (rank 0), when the word
	/// is a whole word later in it (rank 1), or when a later word starts with it
	/// (rank 2). Lower ranks come first.
	/// </summary>
	public static class ScannerSearch {
		/// <summary>One word, normalized once, ranked against many names.</summary>
		public readonly struct NameMatcher {
			private readonly string _query;

			public NameMatcher(string query) {
				_query = NormalizeForMatch(query);
			}

			/// <summary>The rank of a raw name, or -1 for no match.</summary>
			public int Match(string itemName) => MatchPlain(PlainForMatch(itemName));

			/// <summary>The rank of a name already passed through <see cref="PlainForMatch"/>.</summary>
			public int MatchPlain(string plainName) => MatchNormalized(plainName, _query);
		}

		/// <summary>A name with its link markup stripped, lowercased and without diacritics.</summary>
		public static string PlainForMatch(string itemName) =>
			NormalizeForMatch(STRINGS.UI.StripLinkFormatting(itemName ?? ""));

		private static string NormalizeForMatch(string s) =>
			StringUtil.RemoveDiacritics(s.ToLowerInvariant());

		/// <summary>The rank of a raw name against a raw word, both normalized here.
		/// Link markup is not stripped.</summary>
		internal static int MatchSortKey(string itemName, string query) =>
			MatchNormalized(NormalizeForMatch(itemName), NormalizeForMatch(query));

		// Both arguments already normalized. Every position is tried for the best rank.
		private static int MatchNormalized(string name, string query) {
			if (name.StartsWith(query, StringComparison.Ordinal))
				return 0;

			int best = -1;
			int idx = 0;
			while (true) {
				int pos = name.IndexOf(query, idx, StringComparison.Ordinal);
				if (pos < 0) break;

				if (pos > 0 && name[pos - 1] == ' ') {
					int end = pos + query.Length;
					if (end >= name.Length || name[end] == ' ')
						return 1; // a whole word: only a prefix ranks better
					if (best < 0) best = 2;
				}

				idx = pos + 1;
			}

			return best;
		}
	}
}

using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OniAccess.UI {
	/// <summary>
	/// Which candidates type-ahead search ranges over.
	/// </summary>
	public enum SearchScope {
		/// <summary>
		/// Every candidate with no children, at any depth, in the order given. A depth-one
		/// tool and a depth-two building are both leaves, so one search covers them. Leaves
		/// inside groups that have not been opened are candidates like any other.
		/// </summary>
		Leaves,

		/// <summary>
		/// Only the candidates at the focused item's depth. Used by screens that search
		/// the level you are on rather than the leaves.
		/// </summary>
		CurrentLevel,

		/// <summary>
		/// Always the root level, however deep the focus is. A match moves the focus back
		/// out to that root.
		/// </summary>
		Roots,
	}

	/// <summary>
	/// One thing type-ahead can land on, as plain data. The navigator builds these from the
	/// graph's nodes, opened or not, on each key; the search never looks behind them.
	/// </summary>
	public sealed class SearchCandidate {
		/// <summary>The name, as spoken, without markup. Null or empty is never matched.</summary>
		public string Label;

		/// <summary>
		/// Other text the item is found by (a description, what a research unlocks), or null.
		/// A match in the label always ranks ahead of a match here.
		/// </summary>
		public string Secondary;

		/// <summary>Whatever the navigator needs to find the item again. Handed back untouched.</summary>
		public object Id;

		/// <summary>0 at the root level.</summary>
		public int Depth;

		/// <summary>The labels of the groups the item is inside, outermost first. Empty at the root level.</summary>
		public IReadOnlyList<string> GroupPath = System.Array.Empty<string>();

		/// <summary>The item is a group with items inside it, so it is not a leaf.</summary>
		public bool HasChildren;
	}

	/// <summary>
	/// Type-ahead search: the typed text, the matching and the results. Keys, typed characters
	/// and speech belong to the navigator, which feeds characters in, steps the results and is
	/// told what happened through the callbacks and return values here.
	///
	/// Match priority: start-of-string whole word, start-of-string prefix, mid-string whole
	/// word, mid-string word prefix, substring anywhere, then space-delimited word-prefix
	/// abbreviation ("ga pi" matches "gas pipe"). A match in the name ranks ahead of a match
	/// in the description, whatever the tier. Within a tier the shorter name comes first.
	/// Case and accents are ignored and ligatures are spelled out.
	///
	/// Typing the same letter again steps through the names that start with it. A letter that
	/// takes the text past every candidate is kept aside: the search stays on its hit and
	/// reports no match, and later letters join the unmatched ones until Backspace takes them
	/// off or the search is cleared.
	/// </summary>
	public class TypeAheadSearch {
		private readonly StringBuilder _buffer = new StringBuilder(32);
		// Letters typed after the buffer stopped matching. While there are any, the search stays on
		// its current hit and every further letter is part of an attempt that matches nothing.
		private readonly StringBuilder _unmatched = new StringBuilder(16);

		// Filtered results state
		private bool _isSearchActive;
		private List<int> _resultIndices = new List<int>();
		private int _resultCursor;
		// How many results, from the top, match at the start of the name: the ones a repeated
		// letter steps through.
		private int _startOfStringCount;
		// The candidates the result indices point into. They are the list given to the search
		// that produced the results, not the latest list, so a letter that leaves the results
		// standing cannot shift them onto other items.
		private IReadOnlyList<SearchCandidate> _resultSource;

		// Working lists for search, one set per match tier (avoids allocation)
		private const int TierCount = 6;
		private readonly List<int>[] _tierIndices;
		private readonly List<int>[] _tierPositions;
		private readonly List<int>[] _tierSortLengths;
		private readonly List<int>[] _tierInSegment;
		private List<int> _workIndices = new List<int>();

		// Called with the original index of the result landed on
		private System.Action<int> _announceResult;

		private float _lastSearchKey = float.NegativeInfinity;

		/// <summary>
		/// How long after its last key a search stays live, in seconds. After that the keys it
		/// held are free again and the next letter starts a new search.
		/// </summary>
		public const float SearchEditWindow = 2f;

		/// <summary>
		/// Called when the typed text matches nothing, with everything typed in this search.
		/// </summary>
		public System.Action<string> OnNoMatch { get; set; }

		/// <summary>
		/// Optional grouping function for the index form of <see cref="Search(int, System.Func{int, string}, System.Action{int})"/>:
		/// maps an original item index to a group number. All group-0 results appear before
		/// group-1 results, and so on. When null, all items are in a single group.
		/// </summary>
		public System.Func<int, int> GroupOf { get; set; }

		public TypeAheadSearch() {
			_tierIndices = new List<int>[TierCount];
			_tierPositions = new List<int>[TierCount];
			_tierSortLengths = new List<int>[TierCount];
			_tierInSegment = new List<int>[TierCount];
			for (int t = 0; t < TierCount; t++) {
				_tierIndices[t] = new List<int>();
				_tierPositions[t] = new List<int>();
				_tierSortLengths[t] = new List<int>();
				_tierInSegment[t] = new List<int>();
			}
		}

		/// <summary>The letters that match: what the search is landed on.</summary>
		public string Buffer => _buffer.ToString();

		/// <summary>Everything typed in this search, the letters that match nothing included.</summary>
		public string Typed => _buffer.ToString() + _unmatched.ToString();

		/// <summary>Whether anything has been typed.</summary>
		public bool HasBuffer => _buffer.Length > 0 || _unmatched.Length > 0;

		/// <summary>
		/// Whether a search is under way: it has results, or letters that match nothing.
		/// </summary>
		public bool IsSearchActive => _isSearchActive || _unmatched.Length > 0;

		/// <summary>Letters were typed that match nothing (the search stays on its hit).</summary>
		public bool HasUnmatched => _unmatched.Length > 0;

		/// <summary>
		/// Number of filtered results.
		/// </summary>
		public int ResultCount => _resultIndices.Count;

		/// <summary>
		/// The original-list index of the currently selected result, or -1 if no results.
		/// </summary>
		public int SelectedOriginalIndex =>
			_isSearchActive && _resultCursor >= 0 && _resultCursor < _resultIndices.Count
				? _resultIndices[_resultCursor]
				: -1;

		/// <summary>The candidate the search is landed on, or null when it has no results.</summary>
		public SearchCandidate CurrentResult =>
			_resultSource != null && _resultIndices.Count > 0
				? _resultSource[_resultIndices[_resultCursor]]
				: null;

		/// <summary>The candidates the search stands on, best first. A new list on each read.</summary>
		public IReadOnlyList<SearchCandidate> Results {
			get {
				var results = new List<SearchCandidate>(_resultIndices.Count);
				if (_resultSource != null)
					for (int i = 0; i < _resultIndices.Count; i++)
						results.Add(_resultSource[_resultIndices[i]]);
				return results;
			}
		}

		// ========================================
		// TIMING
		// ========================================

		/// <summary>
		/// Note a search key (a letter typed or taken off, a step through the results) at
		/// <paramref name="now"/>, in seconds on the caller's clock.
		/// </summary>
		public void SearchKeyNow(float now) => _lastSearchKey = now;

		/// <summary>
		/// Whether the last search key was within <see cref="SearchEditWindow"/> of
		/// <paramref name="now"/>. A search that is not fresh is over, even before it is cleared.
		/// </summary>
		public bool SearchFresh(float now) => now - _lastSearchKey <= SearchEditWindow;

		// ========================================
		// TYPING
		// ========================================

		/// <summary>
		/// Add a character to the search. It joins the letters kept aside when there are any.
		/// </summary>
		public void AddChar(char c) {
			if (_unmatched.Length > 0) _unmatched.Append(c);
			else _buffer.Append(c);
		}

		/// <summary>
		/// Take the last character off and forget the results, so the next search looks for the
		/// shorter text afresh (not as a repeat of one letter). A letter that matched nothing
		/// goes first, and the search stays where it is. Returns whether anything is left to
		/// search for; when nothing is, the caller clears the search and says so.
		/// </summary>
		public bool Backspace() {
			if (_unmatched.Length > 0) {
				_unmatched.Length--;
				if (_unmatched.Length > 0 || _isSearchActive) return true;
				return _buffer.ToString().Trim().Length > 0;
			}
			if (_buffer.Length > 0) _buffer.Length--;
			_isSearchActive = false;
			_resultIndices.Clear();
			_resultSource = null;
			_resultCursor = 0;
			_startOfStringCount = 0;
			return _buffer.ToString().Trim().Length > 0;
		}

		/// <summary>
		/// Clear the typed text and all results state.
		/// </summary>
		public void Clear() {
			_buffer.Length = 0;
			_unmatched.Length = 0;
			_isSearchActive = false;
			_resultIndices.Clear();
			_resultSource = null;
			_resultCursor = 0;
			_startOfStringCount = 0;
			_announceResult = null;
		}

		// ========================================
		// SCOPE
		// ========================================

		/// <summary>
		/// The candidates a search ranges over, in the order given.
		/// </summary>
		/// <param name="candidates">Everything the screen part offers to search, opened or not.</param>
		/// <param name="scope">Which of them to search.</param>
		/// <param name="currentDepth">The focused item's depth, for <see cref="SearchScope.CurrentLevel"/>.</param>
		/// <param name="searchDepth">When 0 or more, search the candidates at exactly this depth,
		/// whatever the scope and the focus (a report always searches its stat level).</param>
		public static List<SearchCandidate> InScope(IReadOnlyList<SearchCandidate> candidates,
				SearchScope scope, int currentDepth, int searchDepth = -1) {
			var inScope = new List<SearchCandidate>();
			for (int i = 0; i < candidates.Count; i++) {
				var candidate = candidates[i];
				bool included;
				if (searchDepth >= 0) included = candidate.Depth == searchDepth;
				else if (scope == SearchScope.Roots) included = candidate.Depth == 0;
				else if (scope == SearchScope.CurrentLevel) included = candidate.Depth == currentDepth;
				else included = !candidate.HasChildren;
				if (included) inScope.Add(candidate);
			}
			return inScope;
		}

		// ========================================
		// SEARCH
		// ========================================

		/// <summary>
		/// Search the candidates for the typed text and land on the best one.
		/// </summary>
		/// <param name="candidates">The candidates in scope (see <see cref="InScope"/>).</param>
		/// <param name="groupByRoot">Keep the results of one root group together: every match
		/// under the first root, best first, then every match under the second, and so on.</param>
		/// <param name="announceResult">Called with the candidate landed on, now and on each
		/// later step through the results.</param>
		/// <returns>The candidates the search stands on, best first. They are the earlier
		/// results when this letter matched nothing or only stepped to the next one.</returns>
		public IReadOnlyList<SearchCandidate> Search(IReadOnlyList<SearchCandidate> candidates,
				bool groupByRoot, System.Action<SearchCandidate> announceResult) {
			_announceResult = i => announceResult(_resultSource[i]);
			RunSearch(candidates.Count, i => candidates[i].Label, i => candidates[i].Secondary,
				groupByRoot ? RootGroups(candidates) : null, candidates);
			return Results;
		}

		/// <summary>
		/// Search a list of labels for the typed text and land on the best one. A label's name
		/// is the part before its first comma; the rest is its description.
		/// </summary>
		/// <param name="itemCount">Number of items to search.</param>
		/// <param name="nameByIndex">Function returning the searchable label for an index, or null to skip.</param>
		/// <param name="announceResult">Called with the original index of the result landed on,
		/// now and on each later step through the results. When null, the callback of the
		/// previous search stays.</param>
		public void Search(int itemCount, System.Func<int, string> nameByIndex, System.Action<int> announceResult = null) {
			if (announceResult != null)
				_announceResult = announceResult;
			RunSearch(itemCount, nameByIndex, null, GroupOf, null);
		}

		private void RunSearch(int itemCount, System.Func<int, string> nameByIndex,
				System.Func<int, string> secondaryByIndex, System.Func<int, int> groupOf,
				IReadOnlyList<SearchCandidate> source) {
			// Letters typed after the search stopped matching: still nothing, and the search stays put.
			if (_unmatched.Length > 0) {
				OnNoMatch?.Invoke(Typed);
				return;
			}

			// Repeat single-letter: typing the same letter again cycles through results
			// e.g., b -> Beaver, b -> Bat, b -> Brewery
			string bufferStr = _buffer.ToString();
			if (_isSearchActive && _resultIndices.Count > 0 && _buffer.Length > 1 && IsAllSameChar(bufferStr)) {
				_buffer.Length = 1;
				CycleStartsWithResults();
				return;
			}

			string trimmed = bufferStr.TrimEnd();
			if (itemCount == 0 || trimmed.Length == 0) {
				// Nothing to search, or nothing to search for: the search ends, and the next
				// letter starts a new one.
				Clear();
				OnNoMatch?.Invoke(bufferStr);
				return;
			}

			// Classify each item into a match tier
			for (int t = 0; t < TierCount; t++) {
				_tierIndices[t].Clear();
				_tierPositions[t].Clear();
				_tierSortLengths[t].Clear();
				_tierInSegment[t].Clear();
			}
			string foldedBuffer = RemoveDiacritics(trimmed.ToLowerInvariant());

			for (int i = 0; i < itemCount; i++) {
				string name = nameByIndex(i);
				if (string.IsNullOrEmpty(name)) continue;
				string folded = RemoveDiacritics(name.ToLowerInvariant());
				// Matches inside the name rank ahead of matches inside the description. Folding
				// changes lengths (a ligature grows, a Korean syllable becomes its letters), so
				// the end of the name is measured in the folded text, where the match position
				// is. The sort length is the name as written, so descriptions don't muddy the
				// order and no script is counted longer than it reads.
				int foldedNameLength;
				int sortLength;
				if (secondaryByIndex == null) {
					int foldedComma = folded.IndexOf(',');
					foldedNameLength = foldedComma >= 0 ? foldedComma : folded.Length;
					int comma = name.IndexOf(',');
					sortLength = comma >= 0 ? comma : name.Length;
				} else {
					foldedNameLength = folded.Length;
					sortLength = name.Length;
					string secondary = secondaryByIndex(i);
					// Joined with a comma, which the matcher treats as a segment end: no match
					// runs from the name into the description.
					if (!string.IsNullOrEmpty(secondary))
						folded = folded + ", " + RemoveDiacritics(secondary.ToLowerInvariant());
				}
				int tier = MatchFolded(folded, foldedBuffer, out int pos);
				if (tier >= 0) {
					_tierIndices[tier].Add(i);
					_tierPositions[tier].Add(pos);
					_tierSortLengths[tier].Add(sortLength);
					_tierInSegment[tier].Add(pos < foldedNameLength ? 0 : 1);
				}
			}

			// Sort each tier by name length, position as tiebreaker
			for (int t = 0; t < TierCount; t++) {
				if (_tierIndices[t].Count > 1)
					SortByLength(_tierIndices[t], _tierPositions[t], _tierSortLengths[t], _tierInSegment[t]);
			}

			// Merge: name (inSegment=0) matches across all tiers come before description
			// (inSegment=1) matches. With groups, each group is still the outermost ordering.
			int maxGroup = 0;
			if (groupOf != null)
				for (int t = 0; t < TierCount; t++)
					for (int i = 0; i < _tierIndices[t].Count; i++) {
						int g = groupOf(_tierIndices[t][i]);
						if (g > maxGroup) maxGroup = g;
					}
			_workIndices.Clear();
			int startOfStringCount = 0;
			bool atStart = true;
			for (int g = 0; g <= maxGroup; g++)
				for (int inSeg = 0; inSeg <= 1; inSeg++)
					for (int t = 0; t < TierCount; t++)
						for (int i = 0; i < _tierIndices[t].Count; i++) {
							if (_tierInSegment[t][i] != inSeg) continue;
							if (groupOf != null && groupOf(_tierIndices[t][i]) != g) continue;
							_workIndices.Add(_tierIndices[t][i]);
							if (atStart && t <= 1) startOfStringCount++;
							else atStart = false;
						}

			if (_workIndices.Count == 0) {
				// The last letter took the text past every candidate: it is kept aside, the
				// search stays on its current hit, and further letters join it until a pause
				// ends the search or Backspace takes them off.
				_unmatched.Insert(0, _buffer[_buffer.Length - 1]);
				_buffer.Length--;
				OnNoMatch?.Invoke(Typed);
			} else {
				var tempIndices = _resultIndices;
				_resultIndices = _workIndices;
				_workIndices = tempIndices;
				_resultSource = source;
				_startOfStringCount = startOfStringCount;
				_resultCursor = 0;
				_isSearchActive = true;
				AnnounceCurrentResult();
			}
		}

		// The group number of each candidate: its root group, numbered in order of appearance.
		// A root-level candidate is its own group.
		private static System.Func<int, int> RootGroups(IReadOnlyList<SearchCandidate> candidates) {
			var numbers = new Dictionary<string, int>();
			var groups = new int[candidates.Count];
			for (int i = 0; i < candidates.Count; i++) {
				var candidate = candidates[i];
				// A null label is never matched, so its group never shows.
				string root = candidate.GroupPath.Count > 0 ? candidate.GroupPath[0] : candidate.Label ?? "";
				if (!numbers.TryGetValue(root, out int number)) {
					number = numbers.Count;
					numbers[root] = number;
				}
				groups[i] = number;
			}
			return i => groups[i];
		}

		/// <summary>
		/// Cycle forward within start-of-string results only (tiers 0-1).
		/// Used for single-letter repeat navigation so holding a key
		/// doesn't wrap into mid-string or substring matches. When no name starts with the
		/// letter, the repeat steps through every result, so the key is never dead.
		/// </summary>
		private void CycleStartsWithResults() {
			int count = _startOfStringCount > 0 ? _startOfStringCount : _resultIndices.Count;
			_resultCursor = (_resultCursor + 1) % count;
			AnnounceCurrentResult();
		}

		/// <summary>
		/// Navigate within filtered results (wrapping).
		/// </summary>
		/// <param name="direction">1 for next, -1 for previous.</param>
		public void NavigateResults(int direction) {
			if (_resultIndices.Count == 0) return;

			int count = _resultIndices.Count;
			_resultCursor = ((_resultCursor + direction) % count + count) % count;
			AnnounceCurrentResult();
		}

		/// <summary>
		/// Jump to the first filtered result.
		/// </summary>
		public void JumpToFirstResult() {
			if (_resultIndices.Count == 0) return;

			_resultCursor = 0;
			AnnounceCurrentResult();
		}

		/// <summary>
		/// Jump to the last filtered result.
		/// </summary>
		public void JumpToLastResult() {
			if (_resultIndices.Count == 0) return;

			_resultCursor = _resultIndices.Count - 1;
			AnnounceCurrentResult();
		}

		private void AnnounceCurrentResult() {
			if (_resultIndices.Count == 0) return;

			_announceResult?.Invoke(_resultIndices[_resultCursor]);
		}

		private static bool IsAllSameChar(string s) {
			char first = s[0];
			for (int i = 1; i < s.Length; i++) {
				if (s[i] != first) return false;
			}
			return true;
		}

		/// <summary>
		/// Insertion-sort parallel lists by the provided sort length ascending, with position as tiebreaker (stable, in-place).
		/// </summary>
		private static void SortByLength(List<int> indices, List<int> positions, List<int> sortLengths, List<int> inSegment) {
			for (int i = 1; i < positions.Count; i++) {
				int pos = positions[i];
				int idx = indices[i];
				int len = sortLengths[i];
				int seg = inSegment[i];
				int j = i - 1;
				while (j >= 0 && (sortLengths[j] > len || (sortLengths[j] == len && positions[j] > pos))) {
					positions[j + 1] = positions[j];
					indices[j + 1] = indices[j];
					sortLengths[j + 1] = sortLengths[j];
					inSegment[j + 1] = inSegment[j];
					j--;
				}
				positions[j + 1] = pos;
				indices[j + 1] = idx;
				sortLengths[j + 1] = len;
				inSegment[j + 1] = seg;
			}
		}

		// ========================================
		// MATCHING
		// ========================================

		/// <summary>
		/// Returns the match tier for a prefix against a name (both lowercase), or -1 for no match.
		/// 0 = start of string, whole word ("wood" in "wood club")
		/// 1 = start of string, prefix ("wood" in "wooden club")
		/// 2 = mid-string whole word ("wood" in "pine wood")
		/// 3 = mid-string word prefix ("wood" in "a wooden thing")
		/// 4 = substring anywhere ("wood" in "plywood")
		/// 5 = space-delimited word-prefix abbreviation ("ga pi" in "gas pipe")
		/// </summary>
		public static int MatchTier(string lowerName, string lowerPrefix) {
			return MatchTier(lowerName, lowerPrefix, out _);
		}

		/// <summary>
		/// As <see cref="MatchTier(string, string)"/>. <paramref name="position"/> is where the
		/// match starts in the name once its accents are stripped and its ligatures spelled out.
		/// </summary>
		public static int MatchTier(string lowerName, string lowerPrefix, out int position) {
			return MatchFolded(RemoveDiacritics(lowerName), RemoveDiacritics(lowerPrefix), out position);
		}

		private static int MatchFolded(string lowerName, string lowerPrefix, out int position) {
			position = -1;
			int prefixLen = lowerPrefix.Length;
			if (prefixLen > lowerName.Length)
				return -1;

			// Check start of string
			if (string.Compare(lowerName, 0, lowerPrefix, 0, prefixLen, System.StringComparison.Ordinal) == 0) {
				position = 0;
				bool wholeWord = lowerName.Length == prefixLen || lowerName[prefixLen] == ' ' || lowerName[prefixLen] == ',';
				return wholeWord ? 0 : 1;
			}

			// Check word starts after spaces
			for (int i = 1; i < lowerName.Length; i++) {
				char prev = lowerName[i - 1];
				if (prev != ' ' && prev != ',') continue;
				if (lowerName[i] == ' ') continue;
				if (lowerName.Length - i < prefixLen) break;
				if (string.Compare(lowerName, i, lowerPrefix, 0, prefixLen, System.StringComparison.Ordinal) == 0) {
					int afterMatch = i + prefixLen;
					bool wholeWord = afterMatch >= lowerName.Length || lowerName[afterMatch] == ' ' || lowerName[afterMatch] == ',';
					position = i;
					return wholeWord ? 2 : 3;
				}
			}

			// Substring anywhere
			int idx = lowerName.IndexOf(lowerPrefix, System.StringComparison.Ordinal);
			if (idx >= 0) {
				position = idx;
				return 4;
			}

			// Space-delimited word-prefix abbreviation ("ga pi" in "gas pipe")
			if (lowerPrefix.IndexOf(' ') >= 0) {
				int abbrevPos = MatchWordPrefixTokens(lowerName, lowerPrefix);
				if (abbrevPos >= 0) {
					position = abbrevPos;
					return 5;
				}
			}

			return -1;
		}

		/// <summary>
		/// Returns the position of the first matched word if every space-delimited token in
		/// <paramref name="lowerPrefix"/> is a prefix of a distinct word in <paramref name="lowerName"/>,
		/// consumed in order and all within a single comma-delimited segment. Returns -1 otherwise.
		/// All tokens must fall within the same segment so the returned position meaningfully
		/// identifies where the match is (pre-comma or post-comma); that position feeds the
		/// caller's name-vs-description ranking.
		/// </summary>
		private static int MatchWordPrefixTokens(string lowerName, string lowerPrefix) {
			// Collect non-empty tokens
			string[] rawTokens = lowerPrefix.Split(' ');
			int tokenCount = 0;
			for (int t = 0; t < rawTokens.Length; t++)
				if (rawTokens[t].Length > 0) rawTokens[tokenCount++] = rawTokens[t];
			if (tokenCount == 0) return -1;

			int tokenIdx = 0;
			int firstPos = -1;
			int i = 0;
			while (i < lowerName.Length) {
				char c = lowerName[i];
				if (c == ',') {
					// End of segment: if not all tokens matched, restart in the next segment
					tokenIdx = 0;
					firstPos = -1;
					i++;
					continue;
				}
				if (c == ' ') { i++; continue; }

				if (tokenIdx < tokenCount) {
					string token = rawTokens[tokenIdx];
					bool fits = i + token.Length <= lowerName.Length
						&& string.Compare(lowerName, i, token, 0, token.Length, System.StringComparison.Ordinal) == 0;
					if (fits) {
						if (tokenIdx == 0) firstPos = i;
						tokenIdx++;
						if (tokenIdx == tokenCount) return firstPos;
						i += token.Length;
					}
				}
				// Advance past the current word to its terminating space or comma
				while (i < lowerName.Length && lowerName[i] != ' ' && lowerName[i] != ',') i++;
			}

			return -1;
		}

		/// <summary>
		/// Strips diacritics and expands ligatures so accented and composed
		/// characters match their plain Latin equivalents
		/// (é→e, ç→c, œ→oe, æ→ae, etc.). A Korean syllable becomes its letters, so the
		/// syllable being composed matches the start of the finished one.
		/// </summary>
		private static string RemoveDiacritics(string text) {
			var decomposed = text.Normalize(NormalizationForm.FormD);
			var sb = new StringBuilder(decomposed.Length);
			for (int i = 0; i < decomposed.Length; i++) {
				char c = decomposed[i];
				switch (c) {
					case 'œ': sb.Append("oe"); break;
					case 'Œ': sb.Append("oe"); break;
					case 'æ': sb.Append("ae"); break;
					case 'Æ': sb.Append("ae"); break;
					default:
						if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
							sb.Append(c);
						break;
				}
			}
			return sb.ToString();
		}
	}
}

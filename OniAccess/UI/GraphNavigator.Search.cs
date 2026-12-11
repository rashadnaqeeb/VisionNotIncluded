using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	// Type-ahead search: the typed characters and the speech are here, the matching in
	// TypeAheadSearch. The keys that step through the results are in OnInputJustPressed.
	public sealed partial class GraphNavigator {
		private readonly TypeAheadSearch _search = new TypeAheadSearch();
		private ControlId _searchFocusId; // where the last result landed
		private Screens.Screen _lastTypeaheadScreen;
		// The table column focus was on when the search began: every result lands in it.
		private int _searchColumn = -1;

		/// <summary>Whether typed letters go to the type-ahead search now: a node is focused on a
		/// screen that allows the search and does not take the raw keyboard, and the focused part
		/// of the screen has something to search. The input layer reads this: while it holds, bare
		/// letters are the search's and no key bound to one fires. A part with nothing searchable
		/// lets letters fall through to the screen's own keys.</summary>
		public bool TypeaheadLive {
			get {
				if (Screen == null || Screen.CapturesRawInput || !Screen.AllowsTypeahead) return false;
				var node = _graph?.CurrentNode;
				if (node == null) return false;
				if (!node.Vtable.ExcludeFromSearch) return true;
				foreach (var n in _graph.Current.Order)
					if (!n.Vtable.ExcludeFromSearch && Equals(n.StopKey, node.StopKey)) return true;
				return false;
			}
		}

		/// <summary>A search is under way: Space and Backspace are part of it.</summary>
		public bool Searching => _search.HasBuffer;

		// Focus is no longer on the line the search last landed on: its results are stale.
		private bool SearchStale => _searchFocusId != null && !_searchFocusId.Equals(_graph?.CurrentNode?.Id);

		public override void TickTypeahead() {
			string typed = TypedText.Take();
			if (!TypeaheadLive) {
				if (_search.HasBuffer) ClearSearch(announce: false);
				_lastTypeaheadScreen = Screen;
				return;
			}
			// The frame a screen opens: the key that opened it is not a search letter.
			if (!ReferenceEquals(Screen, _lastTypeaheadScreen)) {
				_lastTypeaheadScreen = Screen;
				if (_search.HasBuffer) ClearSearch(announce: false);
				return;
			}
			if (typed.Length == 0 || Navigation.ChordHeld() || Navigation.Composing()) return;

			foreach (char c in typed) {
				// Each character is a key of its own: its answer replaces the one before.
				Navigation.KeyPressed();
				if (char.IsLetter(c)) TypeChar(c);
				else if (_search.IsSearchActive && JoinsSearch(c)) TypeChar(c);
				else if ((c == '\b' || c == (char)127) && _search.HasBuffer) SearchBackspace();
			}
		}

		/// <summary>
		/// Whether a typed character that is not a letter joins a search under way. Only a letter
		/// starts a search; once one runs, everything a name is written with is part of it: a
		/// space, a digit, and the marks in the game's names ("Mini-Pod", "Russell's Teapot",
		/// "Sweep &amp; Mop"). Never a control character.
		/// </summary>
		internal static bool JoinsSearch(char c) =>
			c == ' ' || char.IsDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c);

		private void TypeChar(char c) {
			if (_search.HasBuffer && SearchStale) ClearSearch(announce: false);
			// A new search remembers the column focus is in, before the first result moves it.
			// A search across a row's cells lands on the cell found, whatever its column.
			if (!_search.HasBuffer) {
				var at = _graph.CurrentNode?.Vtable;
				_searchColumn = at == null || at.SearchAcross ? -1 : at.Column;
			}
			var inScope = Candidates();
			// Nothing to search and no search under way: the letter is not the search's.
			if (inScope.Count == 0 && !_search.HasBuffer) return;
			_search.AddChar(c);
			_search.Search(inScope, Screen.SearchGroupsByRoot, Land);
		}

		// Backspace in a search: one letter fewer, searched again and the landing read; with
		// nothing left the search ends and says so.
		private void SearchBackspace() {
			if (!_search.Backspace()) {
				ClearSearch(announce: false);
				Speak(STRINGS.ONIACCESS.SEARCH.CLEARED, SpeechKind.KeyAnswer);
				return;
			}
			// Letters that matched nothing are still there: say so again. Focus stays on the hit.
			if (_search.HasUnmatched) {
				Speak(string.Format(STRINGS.ONIACCESS.SEARCH.NO_MATCH, _search.Typed), SpeechKind.KeyAnswer);
				return;
			}
			var inScope = Candidates();
			if (inScope.Count == 0) {
				ClearSearch(announce: true);
				return;
			}
			_search.Search(inScope, Screen.SearchGroupsByRoot, Land);
		}

		// What the search ranges over: the focused stop's nodes in the scope the screen states,
		// opened or not, read from a render with every group open. A table row is one candidate,
		// and a node marked ExcludeFromSearch is none.
		private List<UI.SearchCandidate> Candidates() {
			var found = _graph.SearchCandidates(Screen.SearchScope, Screen.SearchDepth);
			var candidates = new List<UI.SearchCandidate>(found.Count);
			foreach (var item in found) {
				string label = SearchText(item.Node.Vtable.SearchText, item.Node);
				if (string.IsNullOrEmpty(label)) continue;
				candidates.Add(new UI.SearchCandidate {
					Label = label,
					Secondary = SearchText(item.Node.Vtable.SearchSecondary, null),
					Id = item,
					Depth = item.Depth,
					GroupPath = item.GroupLabels(),
					First = item.First,
				});
			}
			return candidates;
		}

		// A node's search text as it is spoken, without the game's markup: matching against raw
		// markup would push a marked-up name out of the start-of-name tiers.
		private static string SearchText(Func<string> text, GraphNode fallback) {
			string value;
			if (text != null) {
				try {
					value = text();
				} catch (Exception e) {
					GraphErrors.Report("a node's search text threw", e);
					return null;
				}
			} else value = fallback != null ? GraphAnnouncer.FirstPartText(fallback) : null;
			if (value == null) return null;
			return GraphAnnouncer.SpokenForm != null ? GraphAnnouncer.SpokenForm(value) : value;
		}

		// Move focus onto a result and read it. The result may sit in a group that is not open,
		// and may be gone by now: then nothing moves.
		private void Land(UI.SearchCandidate result) {
			var wanted = ((Graph.SearchCandidate)result.Id).Node;
			if (!_graph.FocusInSubmenu(wanted, _searchColumn)) return;
			var node = _graph.CurrentNode;
			// The group a result is in opens without a word: the player asked for the thing in it.
			var from = KeyGraph.SubmenuOf(node) ?? _lastSpokenNode;
			Speak(ComposeMove(from, node, entry: false), SpeechKind.KeyAnswer);
			Spoke(node);
			_searchFocusId = node.Id;
		}

		private void ClearSearch(bool announce) {
			bool had = _search.HasBuffer;
			_search.Clear();
			_searchFocusId = null;
			_searchColumn = -1;
			if (announce && had) Speak(STRINGS.ONIACCESS.SEARCH.CLEARED, SpeechKind.KeyAnswer);
		}
	}
}

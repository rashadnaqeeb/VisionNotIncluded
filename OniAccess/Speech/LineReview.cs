using System.Collections.Generic;
using System.Text.RegularExpressions;
using OniAccess.UI.Controls;

namespace OniAccess.Speech {
	/// <summary>
	/// Line-by-line review of the current navigation focus (Alt+Up / Alt+Down).
	///
	/// Some controls pack a lot into a single announcement -- the Vitals morale
	/// cell, a building's status panel, a long tooltip. Stepping through that
	/// announcement one line at a time lets the user parse it without re-reading
	/// the whole blob.
	///
	/// The reviewer pulls the focused item's announcement live from the
	/// navigator (<see cref="FocusedText"/>) every time the user steps. Nothing
	/// is cached: re-pulling means a value that has since changed is read fresh,
	/// and framing the user never navigated to (the screen name, an incidental
	/// notification) is never the review target because it was never the focus.
	///
	/// Splitting is on the announcement string handed back: on its line breaks,
	/// and on the ". " that joins an item's parts (its label, its tooltip
	/// fields, its counts). Each fragment is filtered again (idempotent) before
	/// it is spoken.
	/// </summary>
	public static class LineReview {
		/// <summary>The focused item's full announcement, read at each press; null
		/// or empty when nothing is focused. Set by the navigator's owner.</summary>
		public static System.Func<string> FocusedText;

		/// <summary>What the focus is on, so the position rewinds when focus moves
		/// and stays when the item's text changes. Set by the navigator's owner.</summary>
		public static System.Func<object> FocusedIdentity;

		/// <summary>The next line of the focused item.</summary>
		public static void Next() => Step(FocusedText?.Invoke(), FocusedIdentity?.Invoke(), 1);

		/// <summary>The previous line of the focused item.</summary>
		public static void Previous() => Step(FocusedText?.Invoke(), FocusedIdentity?.Invoke(), -1);

		// Split on hard line breaks, on bullets (the game's list marker, which
		// speech turns into a pause) and on sentence terminators followed by
		// whitespace. The lookbehind keeps the terminator attached to its line.
		private static readonly Regex SplitRegex =
			new Regex(@"\r\n|\r|\n|\u2022|(?<=[.!?])\s+", RegexOptions.Compiled);

		// Identity of the focus the cursor is currently walking. The cursor rewinds
		// only when this changes (the user moved to a different item), NOT when the
		// content string changes -- a focus whose value ticks (a status panel's live
		// temperature, a morale total) rewrites its announcement every press, and
		// resetting on that would trap the user on the first line.
		private static object _focusKey;
		// The announcement string the current line list was split from. Re-split when
		// it changes so live values read fresh, but without disturbing the cursor.
		private static string _source;
		private static List<string> _lines = new List<string>();
		// -1 means "before the first line": the next step in either direction
		// lands on line 0.
		private static int _cursor = -1;

		/// <summary>Forget the position and the navigator's hooks (the module's Dispose, and tests).</summary>
		internal static void Reset() {
			FocusedText = null;
			FocusedIdentity = null;
			_focusKey = null;
			_source = null;
			_lines = new List<string>();
			_cursor = -1;
		}

		/// <summary>
		/// Step through the focused item's announcement. <paramref name="content"/>
		/// is the focused item's live announcement (null/empty when nothing
		/// is focused); <paramref name="focusKey"/> identifies which item that is, so
		/// the cursor rewinds on a move but not on a live value change;
		/// <paramref name="direction"/> is +1 for next, -1 for previous. A step past
		/// either end plays the game's slider boundary sound and says nothing; from the
		/// fresh state either direction enters at the first line. Speaks a short notice
		/// when there is nothing to review.
		/// </summary>
		public static void Step(string content, object focusKey, int direction) {
			if (string.IsNullOrEmpty(content)) {
				Tts.Speak(STRINGS.ONIACCESS.HELP.NOTHING_TO_REVIEW, SpeechKind.KeyAnswer);
				return;
			}

			if (!object.Equals(focusKey, _focusKey)) {
				_focusKey = focusKey;
				_cursor = -1;
			}

			if (content != _source) {
				_source = content;
				_lines = Segment(content);
			}

			if (_lines.Count == 0) {
				Tts.Speak(STRINGS.ONIACCESS.HELP.NOTHING_TO_REVIEW, SpeechKind.KeyAnswer);
				return;
			}

			if (_cursor < 0) {
				_cursor = 0;
			} else {
				int next = _cursor + direction;
				if (next < 0 || (direction > 0 && next >= _lines.Count)) {
					Press.Sound(direction > 0 ? "Slider_Boundary_High" : "Slider_Boundary_Low");
					return;
				}
				// The text may have lost lines since the last step: back from beyond its end is its last.
				_cursor = System.Math.Min(next, _lines.Count - 1);
			}

			Tts.Speak(_lines[_cursor], SpeechKind.KeyAnswer);
		}

		/// <summary>
		/// Split an announcement into spoken lines: break on line and sentence
		/// boundaries, filter each fragment, and drop any that filter to nothing.
		/// Exposed for tests.
		/// </summary>
		internal static List<string> Segment(string content) {
			var lines = new List<string>();
			if (string.IsNullOrEmpty(content)) return lines;
			foreach (var fragment in SplitRegex.Split(content)) {
				string filtered = TextFilter.FilterForSpeech(fragment);
				if (!string.IsNullOrEmpty(filtered))
					lines.Add(filtered);
			}
			return lines;
		}
	}
}

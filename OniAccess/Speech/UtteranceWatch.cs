using System;
using System.Collections.Generic;
using Loadstar.Speech;

namespace OniAccess.Speech {
	/// <summary>
	/// Finds the lines Loadstar accepted and then did not speak. Its worker
	/// marks such a line cancelled and tells nobody; a line the mod cut off
	/// itself is cancelled too. So the lines handed over are remembered by their
	/// utterance ids until they finish, an interrupt or a silence forgets them
	/// (their cancelling is meant), and one that turns up cancelled all the same
	/// was lost.
	/// </summary>
	internal sealed class UtteranceWatch {
		// More than a reader's queue ever holds; an older line is given up on.
		private const int Capacity = 32;

		private struct Line {
			public ulong Id;
			public string Text;
		}

		private readonly List<Line> _lines = new List<Line>();

		public int Count => _lines.Count;

		public void Track(ulong id, string text) {
			if (_lines.Count == Capacity) _lines.RemoveAt(0);
			_lines.Add(new Line { Id = id, Text = text });
		}

		/// <summary>The mod is about to cut everything it handed over.</summary>
		public void Forget() => _lines.Clear();

		/// <summary>Ask the state of each remembered line: one call per line, no waiting.
		/// <paramref name="lost"/> gets the text of each line that was cancelled.</summary>
		public void Check(Func<ulong, UtteranceState> state, Action<string> lost) {
			for (int i = _lines.Count - 1; i >= 0; i--) {
				switch (state(_lines[i].Id)) {
					case UtteranceState.Pending:
					case UtteranceState.Speaking:
						break;
					case UtteranceState.Cancelled:
						string text = _lines[i].Text;
						_lines.RemoveAt(i);
						lost(text);
						break;
					default: // done, or too old for the library to remember
						_lines.RemoveAt(i);
						break;
				}
			}
		}
	}
}

using System.Collections.Generic;
using System.Text;

namespace OniAccess.Speech {
	/// <summary>
	/// The lines of one frame, spoken as one utterance when the frame ends.
	/// Lines handed over one by one each wait for the last to finish, so a
	/// screen reader's own stop key silences only the first and the next one
	/// starts; joined, one stop silences them all, and a system voice makes no
	/// pause between them.
	///
	/// An interrupting line answers a key: the first answer of a key drops what
	/// the frame had before it, as it would have cut it off, and makes the whole
	/// frame interrupt. Every line after it stays, interrupting or not: one key
	/// may have several answers (a building's name, then its materials), and all
	/// of them are spoken, in order. Where one key ends and the next begins is
	/// told by <see cref="NextKey"/>: a second key in the same frame (fast
	/// typing, a frame hitch) has its first answer drop the first key's answers,
	/// as it would have cut them off a frame later.
	/// </summary>
	internal sealed class SpeechBatch {
		private readonly List<string> _lines = new List<string>();
		private bool _interrupts;
		private bool _keyAnswered;

		public void Add(string line, bool interrupt) {
			if (interrupt && !_keyAnswered) {
				_lines.Clear();
				_interrupts = true;
				_keyAnswered = true;
			}
			_lines.Add(line);
		}

		/// <summary>A key has been pressed: its first answer starts the frame's speech afresh.</summary>
		public void NextKey() => _keyAnswered = false;

		public void Clear() {
			_lines.Clear();
			_interrupts = false;
			_keyAnswered = false;
		}

		/// <summary>The frame's utterance, and whether it interrupts. Empties the batch. False when the frame said nothing.</summary>
		public bool Take(out string text, out bool interrupt) {
			text = null;
			interrupt = _interrupts;
			if (_lines.Count == 0) return false;
			text = Join(_lines);
			Clear();
			return true;
		}

		/// <summary>The lines as one text: a full stop between two lines, unless the
		/// first already ends in punctuation. A line the next one starts with, followed by
		/// a comma, is said once, in the next: a screen's name and the line focus lands on
		/// when that line's label is the same words ("SAVE NAME", then "SAVE NAME, my
		/// colony"), as a group and its control of the same name are said once.</summary>
		public static string Join(IReadOnlyList<string> lines) {
			if (lines.Count == 1) return lines[0];
			var text = new StringBuilder();
			for (int i = 0; i < lines.Count; i++) {
				string line = lines[i].Trim();
				if (line.Length == 0) continue;
				if (i + 1 < lines.Count && Leads(line, lines[i + 1].Trim())) continue;
				if (text.Length > 0) {
					char last = text[text.Length - 1];
					text.Append(last == '.' || last == '!' || last == '?' || last == ':' || last == ';' || last == ',' ? " " : ". ");
				}
				text.Append(line);
			}
			return text.ToString();
		}

		// Whether a line is the whole first part of the next: the same words, then a comma.
		private static bool Leads(string line, string next) {
			string words = line.TrimEnd('.');
			return words.Length > 0 && next.Length > words.Length + 1
				&& next.StartsWith(words, System.StringComparison.OrdinalIgnoreCase)
				&& next[words.Length] == ',';
		}
	}
}

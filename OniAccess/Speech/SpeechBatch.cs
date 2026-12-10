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
	/// The first interrupting line answers the key just pressed: it drops what
	/// the frame had before it, as it would have cut it off, and makes the whole
	/// frame interrupt. Every line after it stays, interrupting or not: one key
	/// may have several answers (a building's name, then its materials), and
	/// all of them are spoken, in order.
	/// </summary>
	internal sealed class SpeechBatch {
		private readonly List<string> _lines = new List<string>();
		private bool _interrupts;

		public bool IsEmpty => _lines.Count == 0;

		public void Add(string line, bool interrupt) {
			if (interrupt && !_interrupts) {
				_lines.Clear();
				_interrupts = true;
			}
			_lines.Add(line);
		}

		public void Clear() {
			_lines.Clear();
			_interrupts = false;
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
		/// first already ends in punctuation.</summary>
		public static string Join(IReadOnlyList<string> lines) {
			if (lines.Count == 1) return lines[0];
			var text = new StringBuilder();
			for (int i = 0; i < lines.Count; i++) {
				string line = lines[i].Trim();
				if (line.Length == 0) continue;
				if (text.Length > 0) {
					char last = text[text.Length - 1];
					text.Append(last == '.' || last == '!' || last == '?' || last == ':' || last == ';' || last == ',' ? " " : ". ");
				}
				text.Append(line);
			}
			return text.ToString();
		}
	}
}

using System.Collections.Generic;

namespace OniAccess.CrashDialog {
	/// <summary>
	/// One line of the crash dialog as the reader walks it: what it says now,
	/// what Enter does on it, and the game object it stands for.
	/// </summary>
	public sealed class DialogLine {
		public readonly object Thing;
		public readonly System.Func<string> Text;
		public readonly System.Action Press;

		public DialogLine(object thing, System.Func<string> text, System.Action press = null) {
			Thing = thing;
			Text = text;
			Press = press;
		}
	}

	/// <summary>
	/// The cursor over the crash dialog's lines. The lines are read fresh from
	/// the live dialog before every move, and the dialog changes under the
	/// player (More Info adds the stack trace, an upload adds its progress), so
	/// the cursor remembers the thing it is on, not its position: after a change
	/// it is still on the same line, or on the nearest one left. It also tells
	/// which line is new, so that what a press brings up is read. No Unity and no
	/// game types, so it is tested offline.
	/// </summary>
	public sealed class LineList {
		private object _thing;
		private int _index = -1;
		private HashSet<object> _seen;

		/// <summary>The line the cursor is on in <paramref name="lines"/>, or null when there are none.</summary>
		public DialogLine Current(IReadOnlyList<DialogLine> lines) {
			if (lines.Count == 0) {
				_index = -1;
				_thing = null;
				return null;
			}
			int at = -1;
			for (int i = 0; i < lines.Count; i++) {
				if (!ReferenceEquals(lines[i].Thing, _thing)) continue;
				at = i;
				break;
			}
			if (at < 0) at = _index < 0 ? 0 : System.Math.Min(_index, lines.Count - 1);
			_index = at;
			_thing = lines[at].Thing;
			return lines[at];
		}

		/// <summary>Move by <paramref name="step"/> lines, stopping at the ends.</summary>
		public DialogLine Move(IReadOnlyList<DialogLine> lines, int step) {
			if (Current(lines) == null) return null;
			return Place(lines, System.Math.Max(0, System.Math.Min(lines.Count - 1, _index + step)));
		}

		public DialogLine First(IReadOnlyList<DialogLine> lines) => lines.Count == 0 ? null : Place(lines, 0);

		public DialogLine Last(IReadOnlyList<DialogLine> lines) => lines.Count == 0 ? null : Place(lines, lines.Count - 1);

		private DialogLine Place(IReadOnlyList<DialogLine> lines, int index) {
			_index = index;
			_thing = lines[index].Thing;
			return lines[index];
		}

		/// <summary>Put the cursor on <paramref name="line"/>, one of <paramref name="lines"/>.</summary>
		public DialogLine MoveTo(IReadOnlyList<DialogLine> lines, DialogLine line) {
			for (int i = 0; i < lines.Count; i++)
				if (ReferenceEquals(lines[i].Thing, line.Thing)) return Place(lines, i);
			return Current(lines);
		}

		/// <summary>The lines of <paramref name="lines"/> that were not there at
		/// the last call, in order; empty when none. The first call after a reset
		/// only notes what is there: the dialog as it opened is not news.</summary>
		public List<DialogLine> Appeared(IReadOnlyList<DialogLine> lines) {
			var fresh = new List<DialogLine>();
			if (_seen == null) {
				_seen = new HashSet<object>();
			} else {
				for (int i = 0; i < lines.Count; i++)
					if (!_seen.Contains(lines[i].Thing)) fresh.Add(lines[i]);
				_seen.Clear();
			}
			for (int i = 0; i < lines.Count; i++) _seen.Add(lines[i].Thing);
			return fresh;
		}

		public void Reset() {
			_thing = null;
			_index = -1;
			_seen = null;
		}
	}
}

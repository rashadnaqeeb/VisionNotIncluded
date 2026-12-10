using System.Collections.Generic;
using System.Text;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The game writes some panels as a line followed by indented lines that
	/// belong to it (a requirement and its conditions, an effect and its
	/// amounts): the indented ones start with a space. A run of them is spoken
	/// with the line before it, as one item. No game types, so it is unit tested.
	/// </summary>
	public static class IndentFold {
		/// <summary>The runs: for each item, the index of its first line and the
		/// index after its last. A line belongs to the line before it when it
		/// starts with a space; a first line that is indented stands alone.</summary>
		public static List<(int start, int end)> Runs(IReadOnlyList<string> lines) {
			var runs = new List<(int, int)>();
			int at = 0;
			while (at < lines.Count) {
				int next = at + 1;
				while (next < lines.Count && Indented(lines[next])) next++;
				runs.Add((at, next));
				at = next;
			}
			return runs;
		}

		private static bool Indented(string line) => !string.IsNullOrEmpty(line) && line[0] == ' ';

		/// <summary>One run as it is spoken: the first line, then each following
		/// line trimmed, with a comma between so each is heard apart (a line that
		/// ends in a colon already leads into the next). Blank lines are left out.</summary>
		public static string Join(IReadOnlyList<string> lines, int start, int end) {
			if (end - start == 1) return lines[start];
			var sb = new StringBuilder(lines[start]);
			for (int i = start + 1; i < end; i++) {
				string text = lines[i]?.Trim();
				if (string.IsNullOrEmpty(text)) continue;
				sb.Append(sb.Length > 0 && sb[sb.Length - 1] == ':' ? " " : ", ").Append(text);
			}
			return sb.ToString();
		}
	}
}

using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.Speech;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	// What a press says: Enter, a screen's own key on the focused line (RunKey), and Left and
	// Right on a value. The answer is the node's state line where it has one, and otherwise the
	// first change of the line's own text.
	public sealed partial class GraphNavigator {
		// A press is answered by the node's state line where it has one. Where it has none, the
		// press may still have changed what the line says: a button the game relabels when it is
		// pressed ("Enable Building" becomes "Disable Building"), a value the click handler
		// sets. The game does that in the click itself or within a few frames, or later (a
		// button whose work waits on a save). So the line's own text from before the press is
		// kept while focus stays on the line, and its first change is spoken once: as the
		// answer to the key within a moment of the press, as a change the game made after it.
		// A label is not otherwise watched (a line of text may change all the time); a value
		// is, and what is said here is not said again by the live watch.
		private ControlId _pressedLine;
		private List<string> _pressedText;
		private float _pressedUntil;

		// Run the focused node's activation, then speak its state line at once when it has one.
		private bool VtableActivate() {
			var node = _graph.CurrentNode;
			if (node?.Vtable.OnActivate == null) return false;
			_pressedHere = node.Id;
			Acted(node.Id);
			Pressed();
			var before = OwnParts(node);
			_graph.Activate();
			AfterPress(node.Id, before, _graph.CurrentNode?.Vtable.StateText);
			return true;
		}

		/// <summary>Run what one of the screen's own keys does on the focused control (see
		/// <see cref="Navigation.RunKey"/>). False when nothing is focused or the focused control
		/// has nothing for this key.</summary>
		public bool RunKey(string actionKey) {
			if (_graph == null || !_graph.Rerender()) return false;
			var node = _graph.CurrentNode;
			ChooseLanded(node);
			System.Action run = null;
			if (node?.Vtable.KeyActions == null || !node.Vtable.KeyActions.TryGetValue(actionKey, out run) || run == null) return false;
			ClearSearch(announce: false);
			Pressed();
			var before = OwnParts(node);
			run();
			Func<string> state = null;
			node.Vtable.KeyStates?.TryGetValue(actionKey, out state);
			AfterPress(node.Id, before, state);
			return true;
		}

		private void VtableAdjust(int sign, AdjustStep step) {
			Pressed();
			_graph.TryAdjust(sign, step);
			var node = _graph.CurrentNode;
			var state = node?.Vtable.StateText;
			if (state != null) Answered(node, state());
		}

		// Speak a press's answer, with whatever else on the control changed at the same moment
		// (its live parts, as the live watch sees them). A changed part the answer already says
		// whole is left out: it would be the same answer twice ("on", then the toggle's state
		// part "on"). A press with nothing to say leaves the live watch alone and is watched for
		// what it changes on its line (see AnswerPress). False when there was nothing to say.
		private bool Answered(GraphNode node, string text, SpeechKind kind = SpeechKind.KeyAnswer) {
			if (string.IsNullOrEmpty(text)) return false;
			var line = new StringBuilder(text);
			var also = node != null ? _live.Poll(node, Navigation.Now(), answered: true) : null;
			if (also != null)
				foreach (string part in also)
					if (!GraphAnnouncer.Says(text, part) && !Extends(part, text)) line.Append(GraphAnnouncer.Joint(line)).Append(part);
			Speak(line.ToString(), kind);
			_pressedLine = null;
			return true;
		}

		// Whether a text the live watch gives is the whole line that begins with the answer (a
		// part went blank, and the watch reads the line as it is now): the same answer again.
		internal static bool Extends(string line, string answer) =>
			line.Length > answer.Length && line.StartsWith(answer, StringComparison.OrdinalIgnoreCase)
			&& (line[answer.Length] == ',' || line[answer.Length] == '.');

		private void AfterPress(ControlId pressed, List<string> before, Func<string> state) {
			var node = _graph.CurrentNode;
			if (state != null && Answered(node, state())) return;
			_pressedLine = pressed;
			_pressedText = before;
			_pressedUntil = Navigation.Now() + PressAnswerWindow;
			AnswerPress();
		}

		// Say what the last press changed on its line, once it has. Asked every frame while the
		// moment lasts.
		private void AnswerPress() {
			if (_pressedLine == null) return;
			var node = _graph?.CurrentNode;
			if (node == null || !_pressedLine.Equals(node.Id)) {
				_pressedLine = null;
				return;
			}
			var now = OwnParts(node);
			string changed = Changed(_pressedText, now);
			if (changed == null) return;
			Answered(node, changed, Navigation.Now() <= _pressedUntil ? SpeechKind.KeyAnswer : SpeechKind.LiveChange);
		}

		// The texts of a line's own parts (label, value, state, whether it is available), in
		// spoken order.
		private static List<string> OwnParts(GraphNode node) {
			var texts = new List<string>();
			foreach (var part in GraphAnnouncer.EffectiveAnnouncements(node)) {
				if (!GraphAnnouncer.IsOwnText(part.Kind)) continue;
				texts.Add(GraphAnnouncer.PartText(part) ?? "");
			}
			return texts;
		}

		// The parts that differ, joined as a line is; the whole line where its parts are not
		// the same ones any more, or where a part went blank (a state word the press took away
		// has no words of its own: the line as it is now says it is gone). Null when nothing
		// the line says changed (the parts were made again with the same words), or the line
		// is blank.
		internal static string Changed(List<string> before, List<string> now) {
			bool sameShape = before.Count == now.Count;
			var sb = new StringBuilder();
			bool any = false, blanked = false;
			for (int i = 0; i < now.Count; i++) {
				bool differs = !sameShape || before[i] != now[i];
				any |= differs;
				if (sameShape && !differs) continue;
				if (now[i].Length == 0) {
					blanked = true;
					continue;
				}
				if (sb.Length > 0) sb.Append(GraphAnnouncer.Joint(sb));
				sb.Append(now[i]);
			}
			if (!sameShape && string.Join("\n", before) == string.Join("\n", now)) return null;
			if (!any) return null;
			if (!blanked) return sb.Length > 0 ? sb.ToString() : null;
			sb.Length = 0;
			foreach (string part in now) {
				if (part.Length == 0) continue;
				if (sb.Length > 0) sb.Append(GraphAnnouncer.Joint(sb));
				sb.Append(part);
			}
			return sb.Length > 0 ? sb.ToString() : null;
		}
	}
}

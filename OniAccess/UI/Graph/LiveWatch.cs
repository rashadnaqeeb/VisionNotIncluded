using System.Collections.Generic;

namespace OniAccess.UI.Graph {
	/// <summary>
	/// Watches the FOCUSED node's live announcement parts and reports each part whose text changed,
	/// so a value the game flips under focus is spoken without re-reading the whole control. It
	/// baselines silently whenever focus lands on a new node (the focus announcement already spoke
	/// the initial state) and whenever <see cref="Rebaseline"/> is called (the change was just spoken
	/// synchronously). A node that keeps its identity but changes its number of parts is read again
	/// as a whole, when what it says has changed. Every change is reported, a button greying itself
	/// out when pressed included; a part that went blank, by reading the line as it is now.
	///
	/// A part that throws reads as empty and is reported through <see cref="GraphErrors"/>. The
	/// caller supplies the clock, so the class needs no engine type.
	/// </summary>
	public sealed class LiveWatch {
		private ControlId _key;
		private readonly List<string> _values = new List<string>();
		private GraphNode _mergedFor;
		private IReadOnlyList<NodeAnnouncement> _mergedFrom;
		private List<NodeAnnouncement> _merged;
		// The object the watched node stood over at the last poll (its control).
		private object _target;

		/// <summary>Forget the baseline: the next <see cref="Poll"/> records the current values in
		/// silence.</summary>
		public void Rebaseline() {
			_key = null;
			_mergedFor = null;
		}

		/// <summary>Compare the node's live parts with the last poll. Returns the texts to speak, in
		/// part order, or null when nothing is to be said. <paramref name="answered"/>: the poll
		/// made as a press is answered, whose answer has just read the line as it is now; a
		/// control the press made anew is then taken as it stands.</summary>
		public List<string> Poll(GraphNode node, float now, bool answered = false) {
			if (node == null) return null;
			// Asked every frame for the same node of the cached render: the merged list is made
			// once per node, not once per frame.
			var declared = node.Vtable?.Announcements;
			if (!ReferenceEquals(node, _mergedFor) || !ReferenceEquals(declared, _mergedFrom)) {
				_merged = GraphAnnouncer.EffectiveAnnouncements(node); // type-merged and settings-filtered
				_mergedFor = node;
				_mergedFrom = declared;
			}
			var anns = _merged;
			if (anns.Count == 0) return null;
			// The same node with another number of parts has changed its shape under the focus (a
			// button that became a line of text, a line that gained a counter). The parts cannot be
			// compared one by one, so the node is read again as a whole, if what it says changed.
			bool reshaped = _key != null && _key.Equals(node.Id) && _values.Count != anns.Count;
			// The same line over a control the game has just made anew (a panel rebuilt around a
			// save). Until its first frame has run, the new control shows its prefab's text, not
			// the setting: it is compared from the next poll on, with what the old one said.
			object target = node.Vtable?.Target;
			bool remade = _key != null && _key.Equals(node.Id) && !reshaped && !ReferenceEquals(target, _target);
			_target = target;
			if (remade && !answered) return null;
			bool baseline = _key == null || !_key.Equals(node.Id) || reshaped || remade;
			string whole = baseline ? Whole(node) : null;
			string before = _whole;
			if (baseline) {
				_key = node.Id;
				_values.Clear();
				_whole = whole;
			}

			List<string> spoken = null;
			bool blanked = false;
			for (int i = 0; i < anns.Count; i++) {
				if (anns[i] == null || !anns[i].Live) {
					if (baseline) _values.Add(null);
					continue;
				}
				string v = GraphAnnouncer.PartText(anns[i]);
				if (baseline) {
					_values.Add(v);
					continue;
				}
				if (string.Equals(_values[i], v)) continue;
				_values[i] = v;
				if (string.IsNullOrEmpty(v)) {
					blanked = true;
					continue;
				}
				if (spoken == null) spoken = new List<string>();
				spoken.Add(v);
			}
			if (reshaped && !string.IsNullOrEmpty(whole) && whole != before) return new List<string> { whole };
			// A part that went blank has no words of its own ("unavailable" or "selected" gone):
			// the line as it is now says it is gone.
			if (blanked) {
				string line = Whole(node);
				if (!string.IsNullOrEmpty(line)) return new List<string> { line };
			}
			return spoken;
		}

		// What the node says in full, at the last baseline.
		private string _whole;

		// The line as focus landing on the node reads it.
		private static string Whole(GraphNode node) => GraphAnnouncer.LeafText(node) ?? "";
	}
}

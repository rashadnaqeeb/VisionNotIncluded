using System;
using System.Collections.Generic;
using System.Text;

namespace OniAccess.UI.Graph {
	/// <summary>
	/// Composes the spoken line for a focus change by diffing the old and new focus PATHS: each node's
	/// ancestor chain (<see cref="GraphNode.Parent"/>) plus the node itself, compared by identity. Newly-
	/// entered levels read outermost-first, then the landing control: "Difficulty settings, list, Normal,
	/// radio button, selected", recursing as deep as the hierarchy goes. Sibling moves share the whole
	/// prefix and read just the control; ascends likewise; and descending from a group onto its own child
	/// re-announces nothing but the child: the group is on the child's chain AND is the from-node, so the
	/// prefix swallows it. The paths are rebuilt on every render from the parent pointers.
	/// </summary>
	public static class GraphAnnouncer {
		/// <summary>The line for landing on <paramref name="to"/> having come from <paramref name="from"/>
		/// (null = from nothing: the full path reads). <paramref name="transitionLabel"/> is the crossed
		/// edge's spoken line, when it had one. Null when there is nothing to say.</summary>
		public static string Compose(GraphNode from, GraphNode to, string transitionLabel = null) {
			if (to == null) return null;

			var toPath = PathOf(to);
			var fromPath = from != null ? PathOf(from) : EmptyPath;

			// Common prefix by identity: levels we were already inside (or ON: descending from a group
			// onto its child keeps the group in the prefix) stay silent.
			int i = 0;
			while (i < fromPath.Count && i < toPath.Count && fromPath[i].Id.Equals(toPath[i].Id)) i++;

			var parts = new List<string>();
			if (!string.IsNullOrEmpty(transitionLabel)) parts.Add(transitionLabel);

			if (i >= toPath.Count) {
				// Ascended (or same node): announce just the now-innermost focus.
				var text = LeafText(to);
				if (!string.IsNullOrEmpty(text)) parts.Add(text);
			} else {
				for (int j = i; j < toPath.Count; j++) {
					// A submenu gone into by stepping on from the one before it: its name.
					var text = SubmenuText != null && j + 1 < toPath.Count && toPath[j].Expandable ? FirstPartText(toPath[j]) : LeafText(toPath[j]);
					if (string.IsNullOrEmpty(text)) continue;
					// Dedupe: a level whose label just duplicates the next level down (or the control
					// itself: "a 'Game difficulty' section wrapping the 'Game difficulty' control").
					if (j + 1 < toPath.Count) {
						var label = FirstPartText(toPath[j]);
						var next = FirstPartText(toPath[j + 1]);
						if (!string.IsNullOrEmpty(label) && !string.IsNullOrEmpty(next)
							&& DuplicatesNext(label, next)) continue;
					}
					parts.Add(text);
				}
				// What the entered levels are about comes last, after the control.
				for (int j = i; j < toPath.Count; j++)
					foreach (var part in EffectiveAnnouncements(toPath[j]))
						if (part.Kind == AnnouncementKinds.Hint) {
							var hint = PartText(part);
							// Not when the control's own description has just said it.
							if (!string.IsNullOrEmpty(hint) && !parts.Exists(p => Says(p, hint))) parts.Add(hint);
						}
			}

			if (parts.Count == 0) return null;
			var sb = new StringBuilder();
			for (int p = 0; p < parts.Count; p++) {
				if (p > 0) sb.Append(Joint(sb));
				sb.Append(parts[p]);
			}
			return sb.ToString();
		}

		/// <summary>The full readout for a landing with no prior focus (screen entry, focus restore).</summary>
		public static string ComposeFull(GraphNode to) => Compose(null, to);

		private static readonly List<GraphNode> EmptyPath = new List<GraphNode>();

		// The node's path: ancestors outermost-first, then the node itself.
		private static List<GraphNode> PathOf(GraphNode node) {
			var path = new List<GraphNode>();
			for (var n = node; n != null; n = n.Parent) path.Add(n);
			path.Reverse();
			return path;
		}

		/// <summary>Pluggable per-part filter: installed by the module to consult the user's announcement
		/// settings (per control type + per kind); null (tests, boot) = everything speaks. Returning false
		/// drops the part from readouts AND from the live watch.</summary>
		public static Func<ControlType, NodeAnnouncement, bool> PartFilter;

		/// <summary>
		/// A node's EFFECTIVE announcement parts: the control type's common parts (the role word) merged
		/// with the node's own, a node part overrides a common part of the same kind, sorted by the
		/// type's kind order (unknown/kindless parts append in declaration order), then filtered by the
		/// user's settings. This is the single list readouts and the live watch operate on.
		/// </summary>
		public static List<NodeAnnouncement> EffectiveAnnouncements(GraphNode node) {
			var result = new List<NodeAnnouncement>();
			var vt = node?.Vtable;
			if (vt == null) return result;
			var type = vt.ControlType;

			IEnumerable<NodeAnnouncement> common = null;
			try {
				common = type?.Common?.Invoke();
			} catch (Exception e) {
				GraphErrors.Report("control type " + type.Key + " common parts threw", e);
			}
			if (common != null)
				foreach (var c in common)
					if (c != null && !HasKind(vt.Announcements, c.Kind)) result.Add(c);
			if (vt.Announcements != null)
				foreach (var a in vt.Announcements)
					if (a != null) result.Add(a);

			if (type?.Order != null && type.Order.Length > 0 && result.Count > 1) {
				// Stable: composite key = (kind's order index, declaration index): List.Sort alone is
				// unstable and would scramble same-bucket (kindless) parts.
				var keyed = new List<KeyValuePair<long, NodeAnnouncement>>(result.Count);
				for (int i = 0; i < result.Count; i++)
					keyed.Add(new KeyValuePair<long, NodeAnnouncement>(
						(long)OrderIndex(type.Order, result[i].Kind) << 32 | (uint)i, result[i]));
				keyed.Sort((x, y) => x.Key.CompareTo(y.Key));
				result.Clear();
				foreach (var kv in keyed) result.Add(kv.Value);
			}

			if (PartFilter != null)
				result.RemoveAll(a => !PartFilter(type, a));
			return result;
		}

		private static bool HasKind(IReadOnlyList<NodeAnnouncement> anns, string kind) {
			if (anns == null || kind == null) return false;
			foreach (var a in anns)
				if (a != null && a.Kind == kind) return true;
			return false;
		}

		// Sort key: declared kinds by their order index; everything else after (one shared bucket, with
		// the declaration-index tie-break above keeping their relative order).
		private static int OrderIndex(string[] order, string kind) {
			// A position is never in front of what it is the position of.
			if (kind == AnnouncementKinds.Position) return order.Length + 1;
			if (kind != null)
				for (int i = 0; i < order.Length; i++)
					if (order[i] == kind) return i;
			return order.Length;
		}

		/// <summary>A node's own readout: its effective announcement parts, resolved live, non-empty ones
		/// joined: plus, for an expandable group, its expanded/collapsed state word. The first part is
		/// the control's label, so path dedupe's prefix check applies.</summary>
		public static string LeafText(GraphNode node) => LeafText(node, null);

		/// <summary>The node's own readout without the parts of one kind (null = all parts).</summary>
		public static string LeafText(GraphNode node, string withoutKind) {
			var anns = EffectiveAnnouncements(node);
			var sb = new StringBuilder();
			var own = new StringBuilder(); // the control's own text: what a tooltip is compared with
			for (int i = 0; i < anns.Count; i++) {
				if (anns[i].Kind == AnnouncementKinds.Hint) continue; // Compose puts it last
				if (withoutKind != null && anns[i].Kind == withoutKind) continue;
				string t = PartText(anns[i]);
				if (string.IsNullOrEmpty(t)) continue;
				if (anns[i].Kind == AnnouncementKinds.Tooltip) {
					// Only what the tooltip adds to the line.
					t = NovelTooltip(own.ToString(), t);
					if (string.IsNullOrEmpty(t)) continue;
				} else if (IsOwnText(anns[i].Kind)) {
					if (own.Length > 0) own.Append(", ");
					own.Append(t);
				}
				if (sb.Length > 0) sb.Append(Joint(sb));
				sb.Append(t);
			}
			if (node != null && node.Expandable && !node.Vtable.SpeaksOwnExpansion && (SubmenuText != null || ExpandedStateText != null)) {
				// Nothing opens or closes in submenus. That the line leads into one is a role word.
				var state = SubmenuText == null ? ExpandedStateText(node.Expanded)
					: PartFilter == null || PartFilter(node.Vtable.ControlType, RoleProbe) ? SubmenuText() : null;
				if (!string.IsNullOrEmpty(state)) {
					if (sb.Length > 0) sb.Append(Joint(sb));
					sb.Append(state);
				}
			}

			// The auto-stamped sibling position, unless the node carries its own (a position-kind
			// part, or a label that already says it). Honors the user's per-kind setting.
			if (node != null && node.PositionCount > 1 && PositionText != null
				&& !node.Vtable.SpeaksOwnPosition && !HasKind(node.Vtable.Announcements, AnnouncementKinds.Position)
				&& (PartFilter == null || PartFilter(node.Vtable.ControlType, AutoPositionProbe))) {
				var pos = PositionText(node.PositionIndex, node.PositionCount);
				if (!string.IsNullOrEmpty(pos)) {
					if (sb.Length > 0) sb.Append(Joint(sb));
					sb.Append(pos);
				}
			}
			return sb.Length > 0 ? sb.ToString() : null;
		}

		/// <summary>Pluggable: a text as it will be spoken, with the game's markup gone (installed by
		/// the module from its speech filter). Only used to compare two texts; nothing spoken is
		/// changed by it. Null = texts are compared as they are.</summary>
		public static Func<string, string> SpokenForm;

		/// <summary>Pluggable: one line of a tooltip as it is to be kept once the tooltip's lines
		/// are joined (installed by the module: the key hint that ends a line is settled, since
		/// after the join it no longer ends one). Null = lines are kept as they are.</summary>
		public static Func<string, string> LineForm;

		/// <summary>
		/// What goes between a line's text so far and its next part: a comma and a space, or only
		/// a space after text that ends in punctuation that pauses by itself. A colon leads into
		/// what follows ("Threshold: 1000 g", not "Threshold:, 1000 g"); many of the game's
		/// labels end in one. A full stop, a question mark or an exclamation mark ends a sentence
		/// ("Plant domestication. 1 of 7", not "Plant domestication., 1 of 7"). The text is
		/// judged as it will be spoken, so punctuation inside closing markup counts.
		/// </summary>
		public static string Joint(StringBuilder soFar) {
			// Only the tail matters; a tag after the punctuation is short.
			int from = Math.Max(0, soFar.Length - 64);
			string tail = Spoken(soFar.ToString(from, soFar.Length - from)).TrimEnd();
			return tail.Length > 0 && PausesItself(tail[tail.Length - 1]) ? " " : ", ";
		}

		/// <summary>Texts joined into one line as the announcer joins a line's parts (see
		/// <see cref="Joint"/>): for a screen that writes a line of several texts itself, so a
		/// text ending in a full stop is not followed by a comma. Blank texts are left out.</summary>
		public static string Join(IEnumerable<string> parts) {
			var line = new StringBuilder();
			foreach (string part in parts) {
				if (string.IsNullOrEmpty(part)) continue;
				if (line.Length > 0) line.Append(Joint(line));
				line.Append(part);
			}
			return line.ToString();
		}

		private static bool PausesItself(char c) =>
			c == ':' || c == '.' || c == '!' || c == '?'
			|| c == '\uFF1A' || c == '\u3002' || c == '\uFF01' || c == '\uFF1F';

		/// <summary>Whether a part of this kind is the control's own text (its label, its value,
		/// its state), which a tooltip may only repeat. A role word and a position are not: a
		/// tooltip sentence is never dropped for matching one of those.</summary>
		public static bool IsOwnText(string kind) =>
			kind != AnnouncementKinds.Role && kind != AnnouncementKinds.Position
			&& kind != AnnouncementKinds.Tooltip && kind != AnnouncementKinds.Hint;

		// A tooltip handed over as the game wrote it still has its line breaks: each line is a
		// sentence of its own, as it is once cleaned.
		private static readonly string[] SentenceBreak = { ". ", "\r\n", "\n" };
		private static readonly string[] SegmentBreak = { ", " };

		/// <summary>
		/// A tooltip as far as it adds to the control's own text. The tooltip is taken sentence by
		/// sentence (a line of its own is a sentence); a sentence that is the whole of
		/// <paramref name="own"/>, or one of its comma-separated parts, is left out (a storage
		/// row's tooltip starts with the item's name, which the row has just said). What is left
		/// is the game's own text, each sentence still ending where it ended: after a full stop a
		/// full stop and a space, after a line break a line break, which the speech filter makes
		/// a pause, or reads on through before a lower-case letter as it does anywhere. The last
		/// sentence loses its full stop. Null when nothing is left.
		///
		/// Texts are compared as they will be spoken (<see cref="SpokenForm"/>), without regard to
		/// case and without the pauses the speech filter makes of line breaks.
		/// </summary>
		public static string NovelTooltip(string own, string tooltip) {
			if (string.IsNullOrEmpty(tooltip)) return null;
			string ownSpoken = Comparable(own ?? "");
			// The tooltip as a whole says what the control says.
			if (ownSpoken.Length > 0 && string.Equals(Comparable(tooltip), ownSpoken, StringComparison.OrdinalIgnoreCase)) return null;
			var said = Spoken(own ?? "").Split(SegmentBreak, StringSplitOptions.None);
			StringBuilder novel = null;
			int at = 0;
			string endedBy = null; // the break that ended the sentence before this one
			while (at <= tooltip.Length) {
				int end = tooltip.Length;
				string breakHere = null;
				foreach (string mark in SentenceBreak) {
					int i = tooltip.IndexOf(mark, at, StringComparison.Ordinal);
					if (i >= 0 && i < end) {
						end = i;
						breakHere = mark;
					}
				}
				string sentence = tooltip.Substring(at, end - at);
				string before = endedBy;
				endedBy = breakHere;
				at = breakHere == null ? tooltip.Length + 1 : end + breakHere.Length;

				string kept = (LineForm != null ? LineForm(sentence) : sentence).Trim().TrimEnd('.', ' ');
				string spoken = Comparable(kept);
				if (spoken.Length == 0) continue;
				if (string.Equals(spoken, ownSpoken, StringComparison.OrdinalIgnoreCase)) continue;
				bool repeats = false;
				foreach (string part in said)
					if (string.Equals(spoken, Comparable(part), StringComparison.OrdinalIgnoreCase)) { repeats = true; break; }
				if (repeats) continue;
				if (novel == null) novel = new StringBuilder();
				else novel.Append(before == ". " ? ". " : "\n");
				novel.Append(kept);
			}
			return novel?.ToString();
		}

		// A text as it is compared: as spoken, and without the pauses a line break becomes
		// when spoken, so "A", new line, "B" in a label and "A B" in its tooltip are one text.
		private static string Comparable(string text) =>
			Spoken(text).Replace(". ", " ").Trim().TrimEnd('.', ' ');

		// Compared as spoken: a text may still have the game's markup.
		private static string Spoken(string text) => SpokenForm != null ? SpokenForm(text) : text;

		// Whether a part of the line already says a text whole: the part itself, or one of its
		// sentences or comma-separated pieces (a hint that is the control's own tooltip would
		// otherwise be said twice in a row). A text that only appears inside other words is not
		// said by it.
		internal static bool Says(string part, string text) {
			string said = Comparable(text);
			if (string.Equals(Comparable(part), said, StringComparison.OrdinalIgnoreCase)) return true;
			foreach (string sentence in part.Split(SentenceBreak, StringSplitOptions.None))
				foreach (string piece in sentence.Split(SegmentBreak, StringSplitOptions.None))
					if (string.Equals(Comparable(piece), said, StringComparison.OrdinalIgnoreCase)) return true;
			return false;
		}

		/// <summary>Pluggable "n of m" wording (localized by the module); null = no auto positions.</summary>
		public static Func<int, int, string> PositionText;

		// A stand-in part handed to the PartFilter so the user's position-kind toggle governs the
		// auto-stamped position too.
		private static readonly NodeAnnouncement AutoPositionProbe =
			new NodeAnnouncement(() => null, kind: AnnouncementKinds.Position);

		/// <summary>Pluggable expanded/collapsed wording for group headers (localized by the module);
		/// null = groups don't speak their state.</summary>
		public static Func<bool, string> ExpandedStateText;

		/// <summary>Set while groups are submenus and not a tree: the role word of a line that leads into
		/// one.</summary>
		public static Func<string> SubmenuText;

		private static readonly NodeAnnouncement RoleProbe = new NodeAnnouncement(() => null, kind: AnnouncementKinds.Role);

		/// <summary>The first announcement part's text (the label): for dedupe and search fallbacks.</summary>
		public static string FirstPartText(GraphNode node) {
			var anns = node?.Vtable?.Announcements;
			if (anns == null || anns.Count == 0) return null;
			return PartText(anns[0]);
		}

		/// <summary>One part's text resolved live, or null. A part whose closure throws is skipped (it
		/// reads as empty) and reported through <see cref="GraphErrors"/>, so one broken label cannot
		/// silence the whole control or abort the frame.</summary>
		public static string PartText(NodeAnnouncement part) {
			if (part?.Text == null) return null;
			try {
				return part.Text();
			} catch (Exception e) {
				GraphErrors.Report("announcement part threw", e);
				return null;
			}
		}

		// The next part "starts as" this label: equal, or its first comma-separated segment is the label
		// (a control's readout leads with its label: "Game difficulty, menu button").
		private static bool DuplicatesNext(string label, string next) {
			if (!next.StartsWith(label, StringComparison.Ordinal)) return false;
			return next.Length == label.Length || next[label.Length] == ',';
		}
	}
}

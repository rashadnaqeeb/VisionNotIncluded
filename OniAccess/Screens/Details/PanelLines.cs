using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Reads the game's detail panels into a tab: the collapsible panels the
	/// Status, Bio and Properties tabs are made of, and their rows.
	///
	/// The game keeps a pool of row objects per panel and switches off the ones
	/// it does not use, so a panel's lines are the active children of its
	/// content, in the game's order, and a line's identity is its row object.
	/// </summary>
	internal static class PanelLines {
		/// <summary>The panel's header, as the game shows it.</summary>
		public static string Header(CollapsibleDetailContentPanel panel) => Spoken.Text(panel.HeaderLabel);

		/// <summary>Whether the game is showing the panel: it hides a panel with no rows.</summary>
		public static bool Shown(CollapsibleDetailContentPanel panel) => panel != null && panel.gameObject.activeSelf;

		/// <summary>Start a section for a panel the game is showing, headed by the
		/// panel's own header. False when the panel is hidden.</summary>
		public static bool Begin(TabWriter w, CollapsibleDetailContentPanel panel) {
			if (!Shown(panel)) return false;
			w.Section(DetailsIds.For(panel, "section"), () => Header(panel));
			return true;
		}

		/// <summary>A panel of plain text rows (<c>DetailLabel</c>): a section with
		/// the panel's header and its rows, an indented run spoken with the row
		/// before it.</summary>
		public static void Labels(TabWriter w, CollapsibleDetailContentPanel panel) {
			if (!Begin(w, panel)) return;
			LabelRows(w, panel);
		}

		/// <summary>The plain text rows of a panel, into the section already begun.</summary>
		public static void LabelRows(TabWriter w, CollapsibleDetailContentPanel panel) {
			var rows = new List<DetailLabel>();
			var content = panel.Content;
			for (int i = 0; i < content.childCount; i++) {
				var child = content.GetChild(i);
				if (!child.gameObject.activeSelf) continue;
				var row = child.GetComponent<DetailLabel>();
				if (row != null) rows.Add(row);
			}
			Folded(w, rows, row => row.label, row => Spoken.Tooltip(row.toolTip));
		}

		/// <summary>
		/// Text rows where an indented run belongs to the row before it: each run
		/// is one line, read live from the rows it was made of. A row that is
		/// blank and has no run of its own (a spacer) is left out.
		/// </summary>
		public static void Folded<T>(TabWriter w, IReadOnlyList<T> rows, Func<T, LocText> text,
			Func<T, string> tooltip = null) where T : Component {
			// The raw text decides the indentation: the parsed text has no leading space.
			var raw = new string[rows.Count];
			for (int i = 0; i < rows.Count; i++) raw[i] = text(rows[i]).text;
			foreach (var (start, end) in IndentFold.Runs(raw)) {
				if (end - start == 1 && Spoken.IsBlank(raw[start])) continue;
				var head = rows[start];
				int first = start, last = end;
				Func<string> line = () => {
					var parts = new string[last - first];
					for (int i = first; i < last; i++) parts[i - first] = text(rows[i]).text;
					return IndentFold.Join(parts, 0, parts.Length);
				};
				var node = GraphNodes.Text(line);
				if (tooltip != null) node = node.WithTooltip(() => tooltip(head));
				w.Line(DetailsIds.For(head.gameObject), node);
			}
		}
	}
}

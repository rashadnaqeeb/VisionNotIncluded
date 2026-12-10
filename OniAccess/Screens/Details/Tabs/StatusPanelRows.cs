using System.Collections.Generic;
using System.Text;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Reads the rows of one of the Status tab's collapsible panels, whatever
	/// kind each row is, in the order the game shows them:
	/// - a <c>DetailLabel</c> is a line of text;
	/// - a <c>DetailLabelWithButton</c> is a button reading its up to three texts;
	/// - a <c>DetailCollapsableLabel</c> (stored items of one kind) is a group
	///   whose lines are its rows;
	/// - a row of name, value and description labels (the starmap and asteroid
	///   panels) is a line of text.
	/// Anything else (a spacer, a descriptor panel) is passed over.
	///
	/// The game keeps a pool of rows per panel and switches off the ones it does
	/// not use, so a line's identity is its row object.
	/// </summary>
	internal static class StatusPanelRows {
		/// <summary>A section for a panel the game is showing: its header, then its rows.</summary>
		public static void Panel(TabWriter w, CollapsibleDetailContentPanel panel) {
			if (!PanelLines.Begin(w, panel)) return;
			Rows(w, panel);
		}

		/// <summary>The rows of a panel, into the section already begun.</summary>
		public static void Rows(TabWriter w, CollapsibleDetailContentPanel panel) {
			var content = panel.Content;
			var shown = new List<Transform>();
			// A group puts its rows beside itself in the panel, not under itself:
			// they are declared under the group and passed over here.
			HashSet<GameObject> inGroups = null;
			for (int i = 0; i < content.childCount; i++) {
				var child = content.GetChild(i);
				if (!child.gameObject.activeSelf) continue;
				shown.Add(child);
				var group = child.GetComponent<DetailCollapsableLabel>();
				if (group == null) continue;
				if (inGroups == null) inGroups = new HashSet<GameObject>();
				foreach (var row in group.contentRows) inGroups.Add(row.label.gameObject);
			}
			foreach (var child in shown) {
				if (inGroups != null && inGroups.Contains(child.gameObject)) continue;
				Row(w, child);
			}
		}

		private static void Row(TabWriter w, Transform child) {
			var group = child.GetComponent<DetailCollapsableLabel>();
			if (group != null) {
				Group(w, group);
				return;
			}
			var button = child.GetComponent<DetailLabelWithButton>();
			if (button != null) {
				ButtonRow(w, button);
				return;
			}
			var label = child.GetComponent<DetailLabel>();
			if (label != null) {
				LabelRow(w, label);
				return;
			}
			var references = child.GetComponent<HierarchyReferences>();
			if (references != null && references.HasReference("NameLabel"))
				WorldRow(w, references, DetailsIds.For(child.gameObject));
		}

		// The game writes these rows through the label's text property, so that is
		// what is shown. A blank one is a spacer.
		private static void LabelRow(TabWriter w, DetailLabel row) {
			if (Spoken.IsBlank(row.label.text)) return;
			w.Line(DetailsIds.For(row.gameObject), GraphNodes.Text(() => row.label.text)
				.WithTooltip(() => Spoken.Tooltip(row.toolTip)));
		}

		// Enter clicks the row's button (the game selects the stored or moving thing).
		// The game numbers these rows and gives row n to whatever is n-th now, so
		// the thing a row stands for can change under the focus. The text is
		// watched: when it does, the new one is spoken before Enter can act on it.
		private static void ButtonRow(TabWriter w, DetailLabelWithButton row) {
			var node = ControlNodes.Button(row.button,
				label: () => Join(Shown(row.label), Shown(row.label2), Shown(row.label3)))
				.WithTooltip(() => Spoken.Tooltip(row.toolTip));
			var parts = new List<NodeAnnouncement>(node.Announcements);
			for (int i = 0; i < parts.Count; i++)
				if (parts[i].Kind == AnnouncementKinds.Label) parts[i] = new NodeAnnouncement(parts[i].Text, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			w.Line(DetailsIds.For(row.gameObject), node);
		}

		/// <summary>
		/// Stored items of one kind: "name, amount", leading into one line per
		/// item. The game makes the item rows when the group's own toggle is
		/// switched on and drops them when it is switched off, so whether the
		/// group is open is the toggle's state, and going in and coming out
		/// click the toggle. Only the rows the game is using are read.
		/// </summary>
		private static void Group(TabWriter w, DetailCollapsableLabel group) {
			var header = GraphNodes.Group(() => Join(Shown(group.nameLabel), Shown(group.valueLabel)))
				.WithTooltip(() => Spoken.Tooltip(group.toolTip));
			header.OnExpand = () => SetOpen(group, true);
			header.OnCollapse = () => SetOpen(group, false);
			w.BeginGroup(DetailsIds.For(group.gameObject), header, expanded: group.IsExpanded);
			var rows = new List<DetailLabelWithButton>();
			foreach (var row in group.contentRows)
				if (row.inUse && row.label.gameObject.activeSelf) rows.Add(row.label);
			// The game places each row straight after the group, so the list is not in the order shown.
			rows.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
			foreach (var row in rows) ButtonRow(w, row);
			w.EndGroup();
		}

		private static void SetOpen(DetailCollapsableLabel group, bool open) {
			if (group.IsExpanded == open) return;
			Press.Click(group.toggle);
			if (group.IsExpanded == open) return;
			string name = Shown(group.nameLabel);
			// A group that will not open reads as empty: the player loses its contents.
			if (open) Log.Error("The stored items group " + name + " did not open when its toggle was clicked: its items are not read");
			else Log.Warn("The stored items group " + name + " did not close when its toggle was clicked");
		}

		/// <summary>A row of the starmap and asteroid panels: "name, value,
		/// description", each part only while the game shows it, with the row's
		/// own tooltip (a world trait's description).</summary>
		public static void WorldRow(TabWriter w, HierarchyReferences row, ControlId id) {
			var name = row.GetReference<LocText>("NameLabel");
			// The two row prefabs differ: one has a value, the other a description.
			var value = row.HasReference("ValueLabel") ? row.GetReference<LocText>("ValueLabel") : null;
			var description = row.HasReference("DescriptionLabel") ? row.GetReference<LocText>("DescriptionLabel") : null;
			w.Line(id, GraphNodes.Text(() => Join(Shown(name), Shown(value), Shown(description)))
				.WithTooltip(() => OwnTooltip(row)));
		}

		/// <summary>A text as the game shows it, or null while the game hides it
		/// (it hides the empty parts of a row) or the row has no such text.</summary>
		public static string Shown(LocText text) =>
			text == null || !text.gameObject.activeSelf ? null : Spoken.Text(text);

		/// <summary>The tooltip on a row's own object, or null when it has none
		/// or the game has switched it off.</summary>
		public static string OwnTooltip(Component row) {
			var tooltip = row.GetComponent<ToolTip>();
			return tooltip != null && tooltip.enabled ? Spoken.Tooltip(tooltip) : null;
		}

		/// <summary>The parts that have something to say, with commas between.</summary>
		/// <summary>The texts of one row as one line: each with the white space at
		/// its ends left out, joined with commas, a blank one skipped. The game
		/// writes a space after a stored item's name before its icons, which are
		/// pictures and not spoken.</summary>
		public static string Join(params string[] parts) {
			var sb = new StringBuilder();
			foreach (string part in parts) {
				if (Spoken.IsBlank(part)) continue;
				if (sb.Length > 0) sb.Append(", ");
				sb.Append(part.Trim());
			}
			return sb.ToString();
		}
	}
}

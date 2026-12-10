using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Adjustments to a node that thread S3's side screen sections share.
	/// </summary>
	internal static class SideScreenNodes {
		/// <summary>
		/// For a button the game relabels when it is pressed (Deconstruct, then
		/// Cancel Deconstruct; self-destruct, then confirm): the new label is the
		/// answer to Enter, and the label is watched while the line is focused,
		/// so a relabel the game makes on its own (every second, on the launch
		/// button) is spoken too.
		/// </summary>
		public static NodeVtable LiveLabel(this NodeVtable node) {
			var parts = new List<NodeAnnouncement>(node.Announcements);
			int at = parts.FindIndex(p => p.Kind == AnnouncementKinds.Label);
			// A control the game is not showing was left out, and its node has no parts.
			if (at < 0) return node;
			var label = parts[at].Text;
			parts[at] = new NodeAnnouncement(label, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			return node.AnswersWith(label);
		}

		/// <summary>
		/// What Enter on the line is answered with: <paramref name="answer"/>, read
		/// after the press, where the press changes something the line says (a
		/// pixel's new colour). The game makes these changes in its click handler,
		/// so they are there to read at once. A refused press keeps its own answer.
		/// </summary>
		public static NodeVtable AnswersWith(this NodeVtable node, Func<string> answer) {
			var own = node.StateText;
			node.StateText = () => own?.Invoke() ?? answer();
			return node;
		}
	}
}

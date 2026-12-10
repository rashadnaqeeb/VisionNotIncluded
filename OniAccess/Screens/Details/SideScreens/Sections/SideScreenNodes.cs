using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Adjustments to a node that thread S3's side screen sections share.
	/// </summary>
	internal static class SideScreenNodes {
		/// <summary>
		/// For a button the game relabels on its own as well as when it is pressed
		/// (the launch button, every second): the label is watched while the line
		/// is focused, so a relabel is spoken whenever it comes.
		/// </summary>
		public static NodeVtable LiveLabel(this NodeVtable node) {
			var parts = new List<NodeAnnouncement>(node.Announcements);
			int at = parts.FindIndex(p => p.Kind == AnnouncementKinds.Label);
			// A control the game is not showing was left out, and its node has no parts.
			if (at < 0) return node;
			var label = parts[at].Text;
			parts[at] = new NodeAnnouncement(label, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			return node;
		}
	}
}

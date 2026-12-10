using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Adjustments to a node that thread S3's side screen sections share.
	/// </summary>
	internal static class SideScreenNodes {
		/// <summary>
		/// For a button the game relabels when it is pressed (launch, then launch
		/// with warnings acknowledged; self-destruct, then confirm): the label is
		/// watched while the line is focused, so the new one is spoken when it
		/// changes.
		/// </summary>
		public static NodeVtable LiveLabel(this NodeVtable node) {
			var parts = new List<NodeAnnouncement>(node.Announcements);
			int at = parts.FindIndex(p => p.Kind == AnnouncementKinds.Label);
			// A control the game is not showing was left out, and its node has no parts.
			if (at < 0) return node;
			parts[at] = new NodeAnnouncement(parts[at].Text, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			return node;
		}
	}
}

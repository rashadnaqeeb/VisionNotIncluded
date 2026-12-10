using System;
using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Helpers the rocket module, launch and crew sections share.
	/// </summary>
	internal static class RocketSections {
		/// <summary>The text the game shows inside a button, or
		/// <paramref name="fallback"/>, the game's own string for it, while the
		/// button shows none.</summary>
		public static Func<string> TextOr(Component control, Func<string> fallback) => () => {
			string text = Spoken.Texts(control);
			return Spoken.IsBlank(text) ? fallback() : text;
		};

		/// <summary>Take the value away from a node whose label already says it.</summary>
		public static NodeVtable WithoutValue(this NodeVtable node) {
			var parts = new List<NodeAnnouncement>(node.Announcements);
			parts.RemoveAll(p => p.Kind == AnnouncementKinds.Value);
			node.Announcements = parts;
			return node;
		}

		/// <summary>
		/// Which thing each of a list of rows stands for, where a row shows only
		/// the thing's name: for each row, the index of the first thing of that
		/// name not already taken by an earlier row, or -1 where none is left.
		/// Two things of one name go to their rows in order.
		/// </summary>
		public static int[] MatchByName(IReadOnlyList<string> rowNames, IReadOnlyList<string> thingNames) {
			var taken = new bool[thingNames.Count];
			var match = new int[rowNames.Count];
			for (int i = 0; i < rowNames.Count; i++) {
				match[i] = -1;
				for (int j = 0; j < thingNames.Count; j++) {
					if (taken[j] || thingNames[j] != rowNames[i]) continue;
					taken[j] = true;
					match[i] = j;
					break;
				}
			}
			return match;
		}
	}
}
